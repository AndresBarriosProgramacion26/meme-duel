// Generate a self-contained, offline intake kit. Do not read local contributions.
import {createHash} from 'node:crypto';
import {existsSync, mkdirSync, readFileSync, writeFileSync} from 'node:fs';
import {join, resolve} from 'node:path';
import {fileURLToPath} from 'node:url';
import {zip} from './zip.mjs';
import {reviews, labels} from '../review.mjs';

const here = fileURLToPath(new URL('.', import.meta.url));
const root = resolve(here, '../../..');
const args = process.argv.slice(2);
if (args.length && (args.length !== 2 || args[0] !== '--output'))
    throw Error('Cách dùng: node scripts/arena/inbox/build.mjs [--output thư-mục]');
const out = args.length ? resolve(args[1]) : join(root, 'arena/out/guide');
const read = path => readFileSync(path, 'utf8').replaceAll('\r\n', '\n');
const local = name => read(join(here, name));
const data = name => JSON.parse(read(join(root, 'arena/data', name + '.json')));
const inline = (path, mime) => 'data:' + mime + ';base64,' + readFileSync(path).toString('base64');
const cards = data('source').cards;
const held = new Set(cards.filter(c => c.held).map(c => c.code));
const source = new Map(cards.map(c => [c.code, c]));
const edits = data('illustrations');
const {version, batch, rows: raw} = data('art-inbox');
if (version !== 1 || !/^[A-Z0-9-]{1,20}$/.test(batch) || !Array.isArray(raw) || !raw.length || raw.length > 999)
    throw Error('Kiểm tra phiên bản và đợt nhận ảnh.');
const seen = new Set();
const rows = raw.map(({no, code, title, need, category, preview}, index) => {
    if (no !== String(index + 1).padStart(2, '0') || source.get(code)?.name !== title || seen.has(code) ||
        !/^[A-Z0-9-]+$/.test(code) || ![title, need].every(s => typeof s === 'string' && s.trim()) ||
        !['missing', 'replacement', 'reserved'].includes(category) ||
        (held.has(code) !== (category === 'reserved')) ||
        (preview !== undefined && typeof preview !== 'boolean'))
        throw Error('Kiểm tra dòng ' + (index + 1) + ' trong art-inbox.json.');
    seen.add(code);
    if ((category !== 'replacement') !== (edits[code]?.mode === 'pending'))
        throw Error('Trạng thái ảnh cần đồng bộ với kho ' + code);
    const item = {no, code, title, need, category};
    // Only reviewed public references. The draft ZIP itself carries none of these.
    if (category !== 'reserved') {
        const {meme, note, status, sources} = reviews[code];
        item.origin = {meme, note, status: labels.status[status],
            sources: sources.filter(href => !new URL(href).pathname.includes('/sensitive/'))};
    }
    // Only include a public, already-rendered game JPEG. Never embed raw files,
    // unapproved candidates, alternate images or assets marked private/pending.
    if (category === 'replacement' && preview !== false && edits[code]?.mode !== 'pending') {
        const card = source.get(code);
        const stem = card.art || card.id;
        if (!/^[a-zA-Z0-9_-]+$/.test(stem)) throw Error('Tên ảnh không hợp lệ ' + code);
        const jpg = join(root, 'unity/MemeDuel/Assets/StreamingAssets/Art', stem + '.jpg');
        if (existsSync(jpg)) {
            const bytes = readFileSync(jpg);
            // art.rs writes a 16-hex fingerprint and sRGB as its only EXIF tags.
            const stamp = bytes.indexOf('Exif\0\0');
            const known = stamp === 24 && bytes.readUInt16BE(22) === 81 &&
                /^[a-f0-9]{16}\0$/.test(bytes.toString('latin1', 86, 103)) && bytes.indexOf('Exif\0\0', 25) === -1;
            if (bytes.readUInt16BE(0) !== 0xffd8 || bytes.readUInt16BE(bytes.length - 2) !== 0xffd9 ||
                (stamp >= 0 && !known) || bytes.includes('http://ns.adobe.com/xap/'))
                throw Error('Cần kiểm lại ảnh thu nhỏ ' + code);
            item.sample = 'data:image/jpeg;base64,' + bytes.toString('base64');
        }
    }
    return item;
});
// New requests are appended. Never renumber the initial 01–41 batch.
for (const [code, entry] of Object.entries(edits))
    if (entry.mode === 'pending' && !seen.has(code) && !held.has(code)) throw Error('Chưa có số nhận ảnh ' + code);
const spans = [];
for (const {no, category} of rows) {
    if (spans.at(-1)?.category === category) spans.at(-1).last = no;
    else spans.push({category, first: no, last: no});
}
const groups = spans.map(({category, first, last}) =>
    (first === last ? first : first + '–' + last) + (category === 'reserved' ? ' giữ chỗ' : category === 'missing' ? ' ưu tiên' : ' tùy chọn')
).join(', ') + '.';

const script = [
    'const catalog = ' + JSON.stringify({version, batch, rows}).replaceAll('<', '\\u003c') + ';',
    ...['zip.mjs', 'files.mjs', 'credit.mjs'].map(name => local(name).replace(/^export /gm, '')),
    local('timing.js'), local('page.js')
].join('\n');
if (/<\/script/i.test(script)) throw Error('Lỗi ghép mã vào HTML.');
const fonts = join(root, 'arena/assets/fonts');
const inject = (text, values) => text.replace(/\{\{([A-Z]+)\}\}/g, (_, key) => {
    if (!Object.hasOwn(values, key)) throw Error('Thiếu nội dung ' + key);
    return values[key];
});
const css = inject(local('style.css'), {
    REGULAR: inline(join(fonts, 'BeVietnamPro-Medium.ttf'), 'font/ttf'),
    BOLD: inline(join(fonts, 'BeVietnamPro-ExtraBold.ttf'), 'font/ttf'),
    PLAY: inline(join(fonts, 'BeVietnamPro-BlackItalic.ttf'), 'font/ttf')
});
const html = inject(local('template.html'), {
    HASH: createHash('sha256').update(script).digest('base64'),
    BRAND: inline(join(root, 'arena/brand/meme-duel.svg'), 'image/svg+xml'),
    MARK: inline(join(root, 'arena/brand/mark.svg'), 'image/svg+xml'),
    LICENSE: read(join(fonts, 'bevietnampro-OFL.txt')).replaceAll('&', '&amp;').replaceAll('<', '&lt;'),
    COUNT: rows.length, SLOTS: rows.filter(r=>r.category!=='reserved').length, BATCH: batch, GROUPS: groups, STYLE: css, JS: script
});

const bom = '\ufeff';
const column = text => '"' + (/^[\s]*[=+\-@]/.test(text) ? "'" : '') + text.replaceAll('"', '""') + '"';
const csv = bom + [
    ['Số', 'Mã lá', 'Tên lá', 'Mức ưu tiên', 'Ảnh cần tìm', 'Ví dụ tên ảnh', 'Đợt'],
    ...rows.map(r => [r.no, r.code, r.title, r.category === 'reserved' ? 'Giữ chỗ' : r.category === 'missing' ? 'Ưu tiên' : 'Tùy chọn', r.need, r.category === 'reserved' ? '' : r.no + '.jpg', batch])
].map(cols => cols.map(column).join(',')).join('\r\n') + '\r\n';
const help = bom + [
    'MEME DUEL · GOM ẢNH · ' + batch, '', groups,
    '1. Giải nén tệp này. Đặt một ảnh vào từng thư mục có số trùng với danh sách bên dưới.',
    '2. Bỏ qua các số giữ chỗ. Thiếu số nào cứ để trống. Dùng ảnh tĩnh JPG, PNG hoặc WebP, tối đa 20 MiB/ảnh và 256 MiB/gói.',
    '3. Nếu có đúng clip X1 của vũ công đeo khăn đỏ, đặt một X1.mp4 tối đa 64 MiB cạnh các thư mục. Các số khác chỉ nhận ảnh tĩnh.',
    '4. Nén ảnh và clip đã chọn thành một tệp ZIP rồi gửi cho đội Meme Duel.',
    'Nếu có nguồn, quyền dùng hoặc mốc video, bấm Ghi nguồn trên trang Gom-anh.html. Nếu tự nén, ghi kèm số ảnh trong tin nhắn gửi ZIP.',
    'Hoặc đặt tên ảnh theo số như 01.jpg, 04_ten.webp rồi nén thẳng. Không cần dùng ứng dụng.',
    'Nếu tên ảnh đã bắt đầu bằng số, hãy để đúng số thư mục. Không nén lồng nhiều tệp ZIP.',
    'Số thứ tự nằm trước mã lá trong danh sách. Khi dễ nhầm, dùng tên chỉ gồm số và đuôi ảnh.',
    'Chỉ nén các tệp đã kiểm tra. Bỏ các thư mục ẩn, ảnh xem trước và bản sao lưu.',
    'Giữ nguyên ảnh gốc được phép dùng. Kiểm tra thông tin cá nhân và vị trí trong ảnh trước khi gửi.',
    '',
    ...rows.map(r => r.no + ' · ' + r.code + ' · ' + r.title + '\r\n' + r.need + '\r\n')
].join('\r\n');
const empty = zip([
    {name: 'HUONG-DAN.txt', data: help},
    ...rows.map(row => ({name: row.no + '/', data: ''}))
]);
const entries = [
    {name: 'Gom-anh.html', data: html}, {name: 'Danh-sach-anh.csv', data: csv},
    {name: 'Thu-muc-anh.zip', data: new Uint8Array(await empty.arrayBuffer())}
];
const pack = zip(entries);
mkdirSync(out, {recursive: true});
for (const {name, data} of entries) writeFileSync(join(out, name), data);
writeFileSync(join(out, 'Gom-anh.zip'), new Uint8Array(await pack.arrayBuffer()));
console.log('Gom ảnh · ' + batch + ' · ' + rows.length + ' số · ' + rows.filter(r => r.sample).length +
    ' ảnh mẫu · ' + (pack.size / 1048576).toFixed(2) + ' MiB');
