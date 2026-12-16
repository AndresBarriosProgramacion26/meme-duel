// node scripts/arena/balance-replay.mjs [--out <new-directory>]
// Keep the Rust reports intact. Timing samples vary and are not part of the CSV comparison.
import assert from 'node:assert/strict';
import {execFileSync} from 'node:child_process';
import {lstatSync, mkdirSync, readFileSync, writeFileSync} from 'node:fs';
import {dirname, join, resolve} from 'node:path';
import {fileURLToPath} from 'node:url';
import {botSchedules, compare, sealSchedules} from './balance-book.mjs';

const root = fileURLToPath(new URL('../../', import.meta.url));
const files = ['phong-an-16-12.csv', 'bot-bo-16-12.csv', 'bot-16-12.csv'];
const workers = 3;
const usage = 'node scripts/arena/balance-replay.mjs [--out <thư mục mới>]';

function lines(text) {
    // A saved report can also have Cargo's non-quiet build preamble.
    const rows = text.trimEnd().split(/\r?\n/);
    while (/^\s*(Compiling|Finished|Running)\s/.test(rows[0])) rows.shift();
    return rows;
}

function fields(line, pattern) {
    const match = line?.match(pattern);
    assert(match, 'Dòng Rust thiếu hoặc sai định dạng · ' + (line ?? '(hết tệp)'));
    return match.slice(1);
}

function result(line, label) {
    const [name, ...raw] = fields(line,
        /^(.+?)\s+(\d+)\s+W\s+(\d+)\s+D\s+(\d+)\s+L\s+(\d+)\s+(\d+\.\d{2})%(?: vs\s+(\d+\.\d{2})%, ([+-]\d+\.\d{2}) pp)?$/);
    const [games, wins, draws, losses, score_pct, ref, delta] = raw.map(Number);
    const score = (wins + draws / 2) * 100 / games;
    assert(wins + draws + losses === games && Math.abs(score - score_pct) <= .00501, 'Sai tổng hoặc điểm · ' + name);
    const stats = {games, wins, draws, losses, score_pct};
    if (label) {
        assert.equal(name, label);
        assert.equal(raw[5], undefined);
        return stats;
    }
    // Rust rounds the reference score and the difference separately.
    assert(/^[\w-]+$/.test(name) && ref <= 100 && Math.abs(score - ref - delta) <= .01001,
        'Sai bộ hoặc điểm đối chứng · ' + name);
    return {deck:name, ...stats, opponent_on_this_deck_pct:ref};
}

export function parseBot(text, schedule) {
    const [header, all, first, second, paired, left, right, ...decks] = lines(text);
    const {level, opponent_level, rounds, offset} = schedule;
    const [a, b, r, seed, threads, steps, turns, fingerprint] = fields(header,
        /^levels (\d+) vs (\d+) rounds (\d+) offset (\d+) workers (\d+), elapsed \d+\.\d+s, steps (\d+), turns (\d+), fingerprint ([0-9a-f]{16})$/);
    assert.deepEqual([+a, +b, +r, +seed, +threads], [level, opponent_level, rounds, offset, workers], 'Sai lịch bot');
    const total = result(all, 'All games'), one = result(first, 'First'), two = result(second, 'Second');
    const pair = result(paired, 'Paired score');
    assert.equal(total.games, 2 * rounds * decks.length * (decks.length - 1), 'Thiếu bộ hoặc sai số ván');
    for (const part of [one, two, pair]) assert.equal(2 * part.games, total.games);
    for (const key of ['wins', 'draws', 'losses']) assert.equal(one[key] + two[key], total[key], key);
    const choices = [left, right].map((line, i) => {
        const [bot, count] = fields(line, /^Level (\d+): (\d+) choices,/);
        assert.equal(bot, [a, b][i]);
        return +count;
    });
    assert.equal(choices[0] + choices[1], +steps, 'Sai số hành động');
    const summary = {...schedule, actions:+steps, turns:+turns, fingerprint, ...total,
        first_pct:one.score_pct, second_pct:two.score_pct, paired_w:pair.wins, paired_d:pair.draws, paired_l:pair.losses};
    return {summary, entries:decks.map(line => ({...schedule, ...result(line)}))};
}

export function parseSeal(text, schedule) {
    const [header, labels, ...rest] = lines(text);
    const {offset, level, seat, games_per_variant:n, variant_a:a, variant_b:b} = schedule;
    const [rounds, seed, bot, side, games] = fields(header,
        /^rounds (\d+) offset (\d+) level (\d+) seat (\d+), (\d+) games per variant$/).map(Number);
    assert.deepEqual([rounds, seed, bot, side], [n/2, offset, level, seat], 'Sai lịch Phong Ấn');
    assert.equal(labels, 'opponent,' + [a+' wins', b+' wins', a+' seal wins', b+' seal wins'].join(','));
    const totals = rest.splice(-4);
    assert(rest.length > 0 && games === n * rest.length, 'Sai số ván theo phương án');
    const rows = rest.map(line => {
        const [opponent, ...raw] = fields(line, /^([\w-]+),(\d+),(\d+),(\d+),(\d+)$/);
        const [wins_a, wins_b, seals_a, seals_b] = raw.map(Number);
        assert(seals_a <= wins_a && wins_a <= n && seals_b <= wins_b && wins_b <= n, 'Sai số thắng · ' + opponent);
        return {...schedule, opponent, wins_a, wins_b, seals_a, seals_b};
    });
    const sum = key => rows.reduce((v, row) => v + row[key], 0);
    for (const [i, suffix] of ['a','b'].entries()) {
        const [name, ...raw] = fields(totals[i],
            /^([\w-]+): wins (\d+) \(first (\d+), second (\d+)\), draws (\d+), seal wins (\d+) /);
        const [wins, first, second, draws, seals] = raw.map(Number);
        assert.equal(name, [a, b][i]);
        assert(first + second === wins && Math.max(first, second) <= games/2 && wins + draws <= games, name);
        assert.equal(wins, sum('wins_' + suffix), name);
        assert.equal(seals, sum('seals_' + suffix), name);
    }
    for (const [i, key] of ['wins','seals'].entries()) {
        const [metric, delta] = fields(totals[2+i], /^(wins|seal wins) delta ([+-]\d+\.\d{3}) pp,/);
        assert.equal(metric, i ? 'seal wins' : 'wins');
        assert(Math.abs((sum(key+'_b') - sum(key+'_a')) * 100 / games - delta) <= .00051, 'Sai chênh lệch · ' + key);
    }
    return rows;
}

// Use the reference only to order the columns and rows. Every value comes from Rust.
function table(file, original, rows, firstMetric, changes) {
    const [header, ...records] = original.trimEnd().split(/\r?\n/);
    const columns = header.split(',');
    const key = cells => cells.slice(0, columns.indexOf(firstMetric)).join(',');
    const index = new Map(rows.map(row => {
        const cells = columns.map(name => String(row[name]));
        return [key(cells), cells];
    }));
    assert.equal(index.size, rows.length, 'Trùng dòng · ' + file);
    assert.equal(index.size, records.length, 'Sai số dòng · ' + file);
    const lines = records.map(line => {
        const old = line.split(','), id = key(old), current = index.get(id);
        assert(current, 'Thiếu lịch hoặc bộ · ' + file + ' · ' + id);
        current.forEach((value, i) => {
            if (value !== old[i]) changes.push([file, id, columns[i], old[i] + ' → ' + value].join(' · '));
        });
        return current.join(',');
    });
    return [header, ...lines, ''].join('\n');
}

function cargo(example, args) {
    console.error(example, ...args);
    return execFileSync('cargo', ['run', '--release', '--locked', '-q', '-p', 'meme-duel-core',
        '--example', example, '--', ...args], {cwd:root, encoding:'utf8', stdio:['ignore','pipe','inherit']});
}

export function replay(argv, run = cargo) {
    assert(!argv.length || (argv.length === 2 && argv[0] === '--out' && argv[1].trim() && !argv[1].startsWith('-')), usage);
    const out = argv.length ? resolve(argv[1]) : null;
    if (out) assert(!lstatSync(out, {throwIfNoEntry:false}), 'Đường dẫn đã tồn tại · ' + out);
    const original = files.map(name => readFileSync(join(root, 'docs/rust', name), 'utf8'));
    compare(original);
    const logs = new Map();
    function measure(example, args) {
        const text = run(example, args.map(String));
        logs.set([example, ...args].join('-').replace('---', '-') + '.txt', text);
        return text;
    }
    const seals = sealSchedules.flatMap(s => {
        const args = [s.games_per_variant/2, s.offset, s.level, s.seat, workers];
        if (s.variant_a === 'default') args.push('--novice-' + s.variant_b);
        return parseSeal(measure('seal_match', args), s);
    });
    const bots = botSchedules.map(s => parseBot(measure('bot_match',
        [s.level, s.opponent_level, s.rounds, s.offset, workers]), s));
    const tables = [seals, bots.flatMap(b => b.entries), bots.map(b => b.summary)];
    const changes = [];
    const csv = files.map((name, i) => table(name, original[i], tables[i], ['wins_a','games','actions'][i], changes));
    compare(csv);
    if (out) {
        mkdirSync(dirname(out), {recursive:true});
        mkdirSync(out);
        for (const [name, text] of logs) writeFileSync(join(out, name), text, {flag:'wx'});
        files.forEach((name, i) => writeFileSync(join(out, name), csv[i], {flag:'wx'}));
    }
    return {csv, changes, runs:logs.size, out};
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
    try {
        const {changes, runs, out} = replay(process.argv.slice(2));
        if (changes.length) {
            console.error(runs + ' lịch · ' + changes.length + ' ô khác bản gốc');
            for (const line of changes.slice(0, 10)) console.error(line);
            if (!out) process.exitCode = 1;
        } else console.log(runs + ' lịch · Khớp cả 3 CSV');
        if (out) console.log('Đã ghi 3 CSV và ' + runs + ' báo cáo Rust vào ' + out);
    } catch (error) {
        console.error(error.message);
        process.exitCode = 1;
    }
}
