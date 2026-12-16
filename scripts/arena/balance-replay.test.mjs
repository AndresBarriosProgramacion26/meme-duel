import assert from 'node:assert/strict';
import {test} from 'node:test';
import {parseBot, parseSeal, replay} from './balance-replay.mjs';

const bot = {rounds:1, offset:123, level:2, opponent_level:1};
const botLog = [
    'levels 2 vs 1 rounds 1 offset 123 workers 3, elapsed 0.010s, steps 140, turns 20, fingerprint 00abcdeffedcba12',
    'All games                4 W 2 D 1 L 1   62.50%',
    'First                    2 W 1 D 1 L 0   75.00%',
    'Second                   2 W 1 D 0 L 1   50.00%',
    'Paired score             2 W 1 D 1 L 0   75.00%',
    'Level 2: 80 choices, us mean 2.3',
    'Level 1: 60 choices, us mean 1.9',
    'ai-hoi                   2 W 1 D 1 L 0   75.00% vs  50.00%, +25.00 pp',
    '500bro                   2 W 1 D 0 L 1   50.00% vs  25.00%, +25.00 pp'
].join('\r\n');

test('keeps pair outcomes, seat scores and the reference playing each deck separate', () => {
    const {summary, entries} = parseBot(botLog, bot);
    assert.deepEqual(summary, {...bot, actions:140, turns:20, fingerprint:'00abcdeffedcba12',
        games:4, wins:2, draws:1, losses:1, score_pct:62.5, first_pct:75, second_pct:50,
        paired_w:1, paired_d:1, paired_l:0});
    assert.deepEqual(entries[0], {...bot, deck:'ai-hoi', games:2, wins:1, draws:1, losses:0,
        score_pct:75, opponent_on_this_deck_pct:50});
    assert.equal(entries[1].deck, '500bro');
});

test('rejects bot reports from another schedule, malformed or inconsistent results', () => {
    for (const [from, to] of [
        ['offset 123','offset 321'], ['workers 3','workers 1'], ['00abcde','00abcz'],
        ['First','Second'], ['75.00%','75.01%'], ['80 choices','20 choices'],
        ['2 W 1 D 1 L 0   75.00%', '2 W 2 D 0 L 0  100.00%'], ['+25.00 pp','+15.00 pp']
    ]) assert.throws(() => parseBot(botLog.replace(from, to), bot), undefined, from);
    assert.throws(() => parseBot(botLog.slice(0, botLog.indexOf('500bro')), bot));
});

const seal = {offset:123, level:3, seat:1, games_per_variant:4, variant_a:'default', variant_b:'set'};
const sealLog = [
    '     Running seal_match',
    'rounds 2 offset 123 level 3 seat 1, 8 games per variant',
    'opponent,default wins,set wins,default seal wins,set seal wins',
    'ai-hoi,2,3,2,2',
    '500bro,1,2,1,2',
    'default: wins 3 (first 2, second 1), draws 1, seal wins 3 (turn 1 0)',
    'set: wins 5 (first 2, second 3), draws 0, seal wins 4 (turn 1 0)',
    'wins delta +25.000 pp, approximate 95% CI',
    'seal wins delta +12.500 pp, approximate 95% CI'
].join('\n');

test('counts seal games per opponent and arm, cross-checking summaries and deltas', () => {
    assert.deepEqual(parseSeal(sealLog, seal), [
        {...seal, opponent:'ai-hoi', wins_a:2, wins_b:3, seals_a:2, seals_b:2},
        {...seal, opponent:'500bro', wins_a:1, wins_b:2, seals_a:1, seals_b:2}
    ]);
    for (const [from, to] of [
        ['seat 1','seat 0'], ['rounds 2','rounds 4'], ['set wins','summon wins'],
        ['8 games','4 games'], ['2,3,2,2','2,3,2,3'], ['first 2','first 3'], ['+12.500','-12.500']
    ]) assert.throws(() => parseSeal(sealLog.replace(from, to), seal), undefined, from);
});

test('refuses existing output, incomplete options and typos before running cargo', () => {
    let calls = 0;
    for (const argv of [['--out','.'], ['--out'], ['--out',''], ['--output','new']]) {
        assert.throws(() => replay(argv, () => { calls++; }));
    }
    assert.equal(calls, 0);
});
