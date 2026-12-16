// Aggregate the Unity recorder's measurements, without combining different
// hardware, display settings or collection sizes in one median.
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {join, resolve} from 'node:path';
import {fileURLToPath} from 'node:url';

const qa = fileURLToPath(new URL('../../arena/out/qa/', import.meta.url));
const settings = ['unity', 'cpu', 'gpu', 'driver', 'width', 'height', 'antiAliasing',
    'vsync', 'targetFps', 'frameTimingEnabled', 'development', 'pages', 'forwardCards'];
const scan = ['library_read', 'library_next', 'library_reread', 'library_previous', 'library_return'];
const columns = [
    ['start', 'Đến sảnh'], ['warmP95', 'Sảnh p95'], ['warmMax', 'Sảnh chậm nhất'], ['open', 'Mở kho'], ['next', 'Tiến'], ['previous', 'Lùi'],
    ['read', 'Đọc tới'], ['reread', 'Đọc lùi'], ['over20', '>20 ms'], ['over33', '>33,33 ms'],
    ['textureMiB', 'MiB'], ['loads', 'Nạp mặt'], ['archive', 'Mở cảnh'], ['gpuCoverage', 'GPU có mẫu (%)'],
];

function nonnegative(x) {
    assert(Number.isFinite(x) && x >= 0, 'Thiếu số đo hoặc giá trị âm');
    return x;
}

function summary(record) {
    assert.equal(record.schema, 1);
    assert(Number.isInteger(record.pages) && record.pages > 1, 'Số trang không hợp lệ');
    for (const key of settings) assert(record[key] != null && record[key] !== '', 'Thiếu cấu hình ' + key);
    assert(record.forwardCards > 0 && record.forwardCards === record.returnCards, 'Thiếu lá khi đi hết kho');
    const phases = new Map(record.phases.map(p => [p.name, p]));
    assert.equal(phases.size, record.phases.length, 'Trùng giai đoạn đo');
    const phase = name => {
        const row = phases.get(name);
        assert(row?.frames > 0, 'Thiếu giai đoạn ' + name);
        return row;
    };
    const metric = (name, key) => phase(name).metrics.find(m => m.name === key);
    const duration = name => {
        const frame = metric(name, 'frame_ms');
        assert.equal(frame?.samples, phase(name).frames, 'Thiếu khung trong ' + name);
        return nonnegative(frame.p95);
    };
    for (const name of ['library_next', 'library_previous'])
        assert.equal(phase(name).frames, record.pages - 1, 'Số lần lật không khớp với số trang');
    const sum = key => scan.reduce((a, name) => a + nonnegative(phase(name)[key]), 0);
    const gpu = scan.reduce((a, name) => {
        const row = phase(name);
        assert(row.over33Ms <= row.over20Ms && row.over20Ms <= row.frames, 'Số khung chậm không hợp lệ');
        const samples = nonnegative(metric(name, 'gpu_ms')?.samples ?? 0);
        assert(samples <= row.frames, 'Thừa mẫu GPU');
        return a + samples;
    }, 0);
    return {
        start: nonnegative(record.processToHomeMs),
        warmP95: duration('home_warm'), warmMax: nonnegative(metric('home_warm', 'frame_ms').max),
        open: duration('library_open'), next: duration('library_next'), previous: duration('library_previous'),
        read: duration('library_read'), reread: duration('library_reread'),
        over20: sum('over20Ms'), over33: sum('over33Ms'),
        textureMiB: Math.max(...scan.map(name => nonnegative(metric(name, 'texture_bytes')?.max))) / 1048576,
        loads: nonnegative(phase('library_open').loaded) + sum('loaded'),
        archive: duration('archive_open'), gpuCoverage: 100 * gpu / sum('frames'),
    };
}

export function summarize(trials) {
    assert(trials.length, 'Cần ít nhất một lượt đo');
    assert.equal(new Set(trials.map(t => t.name)).size, trials.length, 'Mỗi lượt chỉ được tính một lần');
    const config = Object.fromEntries(settings.map(k => [k, trials[0].record[k]]));
    const rows = trials.map(({name, record}) => {
        for (const key of settings) assert.equal(record[key], config[key], name + ' khác cấu hình ở ' + key);
        return {name, ...summary(record)};
    });
    const median = {name: 'Trung vị'};
    for (const [key] of columns) {
        const values = rows.map(row => row[key]).sort((a,b) => a-b);
        median[key] = (values[Math.floor((values.length-1)/2)] + values[Math.floor(values.length/2)]) / 2;
    }
    return {config, rows, median};
}

function main(args) {
    const json = args.includes('--json');
    const trials = args.filter(name => name !== '--json').map(name => {
        assert(/^[A-Za-z0-9_-]{1,60}$/.test(name), 'Dùng nhãn của check-player.ps1');
        return {name, record: JSON.parse(readFileSync(join(qa, name, 'performance.json'), 'utf8').replace(/^\uFEFF/, ''))};
    });
    const result = summarize(trials);
    if (json) return console.log(JSON.stringify(result));
    const cfg = result.config;
    console.log(`${cfg.forwardCards} lá · ${cfg.pages} trang · ${cfg.width} × ${cfg.height} · ${cfg.gpu} · ${cfg.unity}`);
    console.log('Thời gian tính theo ms. Sảnh đo 2 giây đầu. Tiến, lùi và hai cột đọc là p95 của từng lượt.\n');
    const print = items => console.log('| ' + items.join(' | ') + ' |');
    print(['Lượt', ...columns.map(([,name]) => name)]);
    print(['---', ...columns.map(() => '---:')]);
    for (const row of [...result.rows, result.median])
        print([row.name, ...columns.map(([key]) => row[key].toLocaleString('vi-VN', {maximumFractionDigits:1}))]);
}
if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) main(process.argv.slice(2));
