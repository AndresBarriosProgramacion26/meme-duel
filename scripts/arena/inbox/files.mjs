// Keep limits and numbering in sync with ../ingest.py. The receiving end
// decodes each image independently. Client checks only aid the person sending.
export const MIB = 1024 * 1024, FILE_LIMIT = 20 * MIB, TOTAL_LIMIT = 256 * MIB;

// A card's serial number differs from its printed code. A title like
// "100 Người Đấu 1 Khỉ Đột" even starts with another card's serial number.
const titleKey = s => s.normalize('NFD').toLowerCase().replace(/[\u0300-\u036f]/g, '')
    .replaceAll('đ', 'd').replace(/[^a-z0-9]+/g, ' ').trim();

export function fileHints(rows) {
    const codes = [...rows].sort((a, b) => b.code.length - a.code.length);
    const titles = rows.filter(r => /^[0-9]+[ ._\t-]/.test(r.title)).map(r => [titleKey(r.title), r])
        .sort(([a], [b]) => b.length - a.length);
    return {codes, titles};
}

// Keep “100 Người Đấu 1 Khỉ Đột - Copy” attached to the title, not slot 100.
// Prefer the longest complete title, allowing only a separate suffix.
function titleHint(stem, hints) {
    if (!hints) return;
    const key = titleKey(stem);
    for (const [title, row] of hints.titles) {
        if (key === title || key.startsWith(title + ' ')) return row;
    }
}

export function hiddenPath(path) {
    return path.split('/').some(s => s.startsWith('.') || s.toUpperCase() === '__MACOSX');
}

export function position(path, available, hints) {
    const parts = path.split('/');
    const name = parts.pop();
    // Browsers commonly append " (1)" when downloading another copy.
    const stem = name.replace(/\.[^.]+$/, '').replace(/\s*\([0-9]+\)$/, '');
    const title = titleHint(stem, hints);
    const prefix = !title && stem.match(/^([0-9]+)(?=$|[ ._\t-])/);
    const labels = parts.filter(s => /^[0-9]+$/.test(s));
    if (prefix) labels.push(prefix[1]);
    const ids = [...new Set(labels.map(n => String(Number(n)).padStart(2, '0')))];
    if (ids.some(no => !available.has(no))) return {reason: 'Số này nằm ngoài danh sách. Hãy kiểm tra lại.'};
    if (ids.length > 1) return {reason: 'Tên ảnh và thư mục ghi hai số khác nhau.'};
    if (hints) {
        const rest = (prefix ? stem.slice(prefix[1].length).replace(/^[ ._\t-]+/, '') : stem).toUpperCase();
        const row = title || titleHint(rest, hints) || hints.codes.find(({code}) =>
            rest.startsWith(code) && (rest.length === code.length || /[ ._\t-]/.test(rest[code.length])));
        if (row && ids[0] !== row.no) {
            const label = 'Tên tệp nhắc đến ' + row.code + ' ở số ' + row.no;
            const reason = label + (ids.length ? ', khác số ' + ids[0] + '.' : '.') + ' Hãy đối chiếu ảnh rồi chọn số.';
            return {reason, hint: row.no, conflict: ids.length > 0};
        }
    }
    if (!ids.length) return {unnamed: true, reason: 'Chưa có số. Hãy chọn lá phù hợp.'};
    return {no: ids[0]};
}

const tag = (view, offset) => String.fromCharCode(...new Uint8Array(view.buffer, view.byteOffset + offset, 4));

// Same container-only check as ingest.check_movie. A partial download can
// still have the right magic bytes. Don't invoke a decoder on file selection.
export function movieContainer(bytes) {
    const view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
    const brands = ['isom', 'iso2', 'iso4', 'iso5', 'iso6', 'avc1', 'mp41', 'mp42', 'M4V ', 'MSNV', 'dash'];
    let moov = false, mdat = false, count = 0;
    for (let at = 0; at < view.byteLength;) {
        const left = view.byteLength - at;
        if (left < 8 || ++count > 4096) return false;
        const type = tag(view, at + 4);
        let size = view.getUint32(at), header = 8;
        if (size === 1) {
            if (left < 16 || view.getUint32(at + 8) !== 0) return false;
            size = view.getUint32(at + 12);
            header = 16;
        } else if (!size) size = left;
        if (size < header || size > left) return false;
        if (!at && (type !== 'ftyp' || size < header + 8 || !brands.includes(tag(view, at + header)))) return false;
        if (type === 'moov' || type === 'mdat') {
            if (size === header) return false;
            if (type === 'moov') moov = true;
            else mdat = true;
        }
        at += size;
    }
    return moov && mdat;
}

function malformed() { throw Error('Ảnh bị hỏng hoặc không đúng định dạng.'); }
function animated() { throw Error('Đây là ảnh động. Hãy chọn một ảnh tĩnh.'); }

function png(view, checksum) {
    if (view.getUint32(0) !== 0x89504e47 || view.getUint32(4) !== 0x0d0a1a0a || tag(view, 12) !== 'IHDR') malformed();
    let exif = false;
    for (let at = 8; at + 12 <= view.byteLength;) {
        const size = view.getUint32(at), type = tag(view, at + 4);
        const next = at + 12 + size;
        if (next > view.byteLength ||
            checksum(new Uint8Array(view.buffer, view.byteOffset + at + 4, 4 + size)) !== view.getUint32(next - 4))
            malformed();
        if (type === 'acTL') animated();
        if (type === 'eXIf') exif = true;
        if (type === 'IEND') {
            if (size || next !== view.byteLength) malformed();
            return {width: view.getUint32(16), height: view.getUint32(20), exif};
        }
        at = next;
    }
    malformed();
}

function jpeg(view) {
    if (view.getUint16(0) !== 0xffd8 || view.getUint16(view.byteLength - 2) !== 0xffd9) malformed();
    let exif = false;
    for (let at = 2; at + 4 < view.byteLength;) {
        if (view.getUint8(at++) !== 0xff) malformed();
        while (at < view.byteLength && view.getUint8(at) === 0xff) at++;
        const marker = view.getUint8(at++);
        const size = view.getUint16(at);
        if (size < 2 || at + size > view.byteLength) malformed();
        if (marker === 0xe1 && size >= 8 && tag(view, at + 2) === 'Exif') exif = true;
        if (marker >= 0xc0 && marker <= 0xcf && ![0xc4, 0xc8, 0xcc].includes(marker)) {
            if (size < 8) malformed();
            return {width: view.getUint16(at + 5), height: view.getUint16(at + 3), exif};
        }
        at += size;
    }
    malformed();
}

function webp(view) {
    if (tag(view, 0) !== 'RIFF' || tag(view, 8) !== 'WEBP' || view.getUint32(4, true) + 8 !== view.byteLength) malformed();
    const type = tag(view, 12);
    if (type === 'VP8X') {
        const flags = view.getUint8(20);
        if (flags & 2) animated();
        const val = at => view.getUint16(at, true) + 65536 * view.getUint8(at + 2) + 1;
        return {width: val(24), height: val(27), exif: Boolean(flags & 8)};
    }
    if (type === 'VP8L') {
        const bits = view.getUint32(21, true);
        return {width: (bits & 16383) + 1, height: ((bits >>> 14) & 16383) + 1};
    }
    if (type === 'VP8 ') return {width: view.getUint16(26, true) & 16383, height: view.getUint16(28, true) & 16383};
    malformed();
}

export function inspect(bytes, ext, checksum) {
    if (bytes.length < 24) malformed();
    const view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
    const result = ext === 'png' ? png(view, checksum) : ext === 'webp' ? webp(view) : jpeg(view);
    const {width, height} = result;
    if (!width || !height) malformed();
    if (width * height > 32_000_000 || Math.max(width, height) > 12_000)
        throw Error('Ảnh quá lớn. Tối đa 32 triệu điểm ảnh và 12.000 px mỗi chiều.');
    const warnings = [];
    if (Math.min(width, height) < 600) warnings.push('Cạnh ngắn dưới 600 px');
    if (Math.max(width, height) > 1.8 * Math.min(width, height)) warnings.push('Khung rất dài, dễ mất chi tiết');
    if (result.exif) warnings.push('Có EXIF, kiểm tra vị trí và hướng ảnh');
    return {width, height, warnings};
}
