// Shared by the offline HTML file and its packager. ZIP32 / STORE keeps input
// blobs intact, without a compressor, service worker or third-party library.
const textEncoder = new TextEncoder();
const checksums = Uint32Array.from({length: 256}, (_, n) => {
    for (let bit = 0; bit < 8; bit++) n = (n >>> 1) ^ (n & 1 ? 0xedb88320 : 0);
    return n;
});

export function crc32(bytes) {
    let n = 0xffffffff;
    for (let i = 0; i < bytes.length; i++) n = (n >>> 8) ^ checksums[(n ^ bytes[i]) & 255];
    return (n ^ 0xffffffff) >>> 0;
}

export function zip(entries, {subfolders = false} = {}) {
    const local = [], central = [], names = new Set();
    let offset = 0, indexSize = 0;
    for (const item of entries) {
        const {name} = item;
        const parts = name.replace(/\/$/, '').split('/');
        if ((!subfolders && parts.length !== 1) || names.has(name.toLowerCase()) ||
            !parts.every(s => /^[a-zA-Z0-9][a-zA-Z0-9_.-]*$/.test(s) && !s.endsWith('.')))
            throw Error('Tên trùng hoặc không hợp lệ trong tệp ZIP.');
        names.add(name.toLowerCase());
        const filename = textEncoder.encode(name);
        const bytes = typeof item.data === 'string' ? textEncoder.encode(item.data) : item.data;
        const size = bytes instanceof Blob ? bytes.size : bytes.byteLength;
        const crc = item.crc ?? crc32(bytes);
        if ((bytes instanceof Blob && item.crc == null) || (name.endsWith('/') && size))
            throw Error('Dữ liệu không hợp lệ khi đóng gói.');
        const header = new DataView(new ArrayBuffer(30)), index = new DataView(new ArrayBuffer(46));
        header.setUint32(0, 0x04034b50, true);
        header.setUint16(4, 20, true);
        header.setUint16(6, 0x0800, true); // UTF-8
        header.setUint16(12, 0x21, true); // 1980-01-01, deterministic and no source timestamps
        header.setUint32(14, crc, true);
        header.setUint32(18, size, true);
        header.setUint32(22, size, true);
        header.setUint16(26, filename.length, true);
        index.setUint32(0, 0x02014b50, true);
        index.setUint16(4, 20, true);
        new Uint8Array(index.buffer, 6, 26).set(new Uint8Array(header.buffer, 4));
        index.setUint32(38, name.endsWith('/') ? 16 : 0, true);
        index.setUint32(42, offset, true);
        local.push(header, filename, bytes);
        central.push(index, filename);
        offset += 30 + filename.length + size;
        indexSize += 46 + filename.length;
        if (filename.length > 65535 || names.size >= 65535 || offset + indexSize >= 0xffffffff)
            throw Error('Tệp ZIP quá lớn. Hãy chia nhỏ số ảnh.');
    }
    const end = new DataView(new ArrayBuffer(22));
    end.setUint32(0, 0x06054b50, true);
    end.setUint16(8, names.size, true);
    end.setUint16(10, names.size, true);
    end.setUint32(12, indexSize, true);
    end.setUint32(16, offset, true);
    return new Blob([...local, ...central, end], {type: 'application/zip'});
}
