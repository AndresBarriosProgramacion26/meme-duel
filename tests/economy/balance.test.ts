// Mô phỏng cân đối kinh tế (DESIGN.md mục 5): người chơi ~1 giờ/ngày, dùng mã thật của ví và gacha.
import { describe, expect, it } from 'vitest';
import { HELD } from '../../src/cards/identity';
import { buildCatalog, systemNames, type GachaCard } from '../../src/ui/gacha/catalog';
import * as G from '../../src/ui/gacha/gacha';
import * as W from '../../src/economy/wallet';
import { withGachaSave } from '../../src/economy/gacha-bridge';
// Mục tiêu sưu tập chỉ tính lá còn nhận hoặc chế tạo được trong bản hiện tại.
const MD = import.meta.glob<string>(['../../docs/card-list-v1.md', '../../docs/cards/expansion-*.md'], { query: '?raw', import: 'default', eager: true });
const SC = import.meta.glob<string>('../../docs/balance/scores-*.md', { query: '?raw', import: 'default', eager: true });
const files = Object.entries(MD).map(([p, md]) => ({ set: p.includes('card-list-v1') ? 'v1' : 'exp-' + p.match(/expansion-(\w+)\.md/)![1], md }));
const catalog = buildCatalog(files, Object.values(SC)).filter(c => !HELD.has(c.id));
const PACKS = G.packsFor(catalog, systemNames(files.map((f) => f.md)));
/** Hệ có pack riêng và ít nhất 20 lá (bỏ mini-hệ). */
const HE = PACKS.filter((p) => p.id.startsWith('he:')).map((p) => p.id.slice(3)).filter((t) => catalog.filter(PACKS.find((p) => p.id === 'he:' + t)!.filter).length >= 20);
const packOf = (tag: string): G.PackDef => PACKS.find((p) => p.id === 'he:' + tag)!;
const isExtra = (c: GachaCard) => ['fusion', 'synchro', 'xyz', 'link'].includes(c.monsterType ?? '');

/** Rng tất định (mulberry32). */
function rng(seed: number) {
  return () => { seed = (seed + 0x6d2b79f5) | 0; let t = Math.imul(seed ^ (seed >>> 15), 1 | seed); t ^= t + Math.imul(t ^ (t >>> 7), 61 | t); return ((t ^ (t >>> 14)) >>> 0) / 2 ** 32; };
}

/** Một ngày chơi ~1 giờ: điểm danh, 8 trận (5 thắng: 4 bot + 1 bạn, 3 thua), nhận mọi nhiệm vụ/Pass đạt được. */
function playDay(s: W.EconomyState, day: Date) {
  W.checkIn(s, day);
  for (let i = 0; i < 8; i++) W.recordDuel(s, { won: i < 5, vs: i === 4 ? 'friend' : 'bot' }, day);
  const claimAll = () => { for (const m of [...s.daily.slots, ...s.weekly.slots]) W.claimMission(s, m.id, day); for (let l = 1; l <= W.passLevel(s); l++) W.claimPass(s, l, day); };
  claimAll();
  return claimAll;
}

/** Bộ hoàn chỉnh: mọi UR + SR của hệ, Main 3 bản, Extra 1 bản. Trả số ngày (ngày 0 = ngày tải game). */
function daysToFullDeck(tag: string, seed: number) {
  const r = rng(seed);
  const start = new Date(2026, 11, 1, 20);
  const s = W.fresh(start);
  const g = G.fresh();
  G.claimStarter(g, catalog, tag);
  const pack = packOf(tag);
  const want = catalog.filter((c) => c.tags.includes(tag) && (c.rarity === 'UR' || c.rarity === 'SR')).map((c) => [c, isExtra(c) ? 1 : 3] as const);
  const missing = () => want.filter(([c, n]) => G.copies(g, c.id) < n);
  let firstUR = -1;
  for (let d = 0; d < 60; d++) {
    const day = new Date(2026, 11, 1 + d, 20);
    const claimAll = playDay(s, day);
    while (s.bal.like >= G.PACK_PRICE) { withGachaSave(s, g, 'pack', day, () => G.openPack(g, pack, catalog, r), 'pack'); claimAll(); }
    withGachaSave(s, g, 'phá dư', day, () => G.dismantleExtras(g, catalog));
    // Chế lá thiếu, ưu tiên UR (đắt) khi đủ Bụi.
    for (const [c] of missing().sort((a, b) => G.DUST_COST[b[0].rarity] - G.DUST_COST[a[0].rarity])) {
      while (G.copies(g, c.id) < (isExtra(c) ? 1 : 3) && withGachaSave(s, g, 'chế', day, () => G.craft(g, c, r), 'craft'));
    }
    if (firstUR < 0 && want.some(([c]) => c.rarity === 'UR' && G.copies(g, c.id) > 0)) firstUR = d;
    if (missing().length === 0) return { full: d, firstUR, packs: s.stats.pack ?? 0, pool: catalog.filter(pack.filter).length };
  }
  return { full: 60, firstUR };
}

describe('cân đối: chơi ~1 giờ/ngày', () => {
  it('bộ hệ hoàn chỉnh trong khoảng 1 tuần (trung vị 4–10 ngày), UR đầu tiên trong 1–2 ngày', () => {
    const rows = HE.map((tag) => {
      const runs = [1, 2, 3, 4, 5].map((k) => daysToFullDeck(tag, k * 7919));
      const med = (xs: number[]) => xs.sort((a, b) => a - b)[2];
      return { tag, full: med(runs.map((x) => x.full)), firstUR: med(runs.map((x) => x.firstUR)), packs: med(runs.map((x: any) => x.packs)), pool: (runs[0] as any).pool };
    });
    console.table(rows);
    const big = rows.filter((r) => r.pool >= 45);
    const small = rows.filter((r) => r.pool < 45);
    const medOf = (xs: number[]) => [...xs].sort((a, b) => a - b)[Math.floor(xs.length / 2)];
    console.log(`${catalog.length} lá, ${HE.length} hệ. Hệ lớn (≥45 lá, ${big.length} hệ): trung vị ${medOf(big.map((r) => r.full))} ngày. Hệ nhỏ (${small.length} hệ): trung vị ${medOf(small.map((r) => r.full))} ngày.`);
    // Mục tiêu "cày nhẹ ~1 tuần" áp cho hệ lớn; hệ nhỏ chỉ 23–39 lá nên bộ phải ghép lá ngoài hệ, xong sớm là bình thường.
    expect(medOf(big.map((r) => r.full))).toBeGreaterThanOrEqual(4);
    expect(medOf(big.map((r) => r.full))).toBeLessThanOrEqual(10);
    for (const r of rows) expect(r.full).toBeLessThanOrEqual(14);
    for (const r of rows) expect(r.firstUR).toBeLessThanOrEqual(2);
  });

  it('cả kho là mục tiêu dài hạn: tháng đầu dưới 50%, đủ hết sau hơn 4 tháng', () => {
    const r = rng(42);
    const s = W.fresh(new Date(2026, 11, 1, 20));
    const g = G.fresh();
    const all: G.PackDef = { id: 'all', name: 'all', blurb: '', hue: 0, filter: () => true };
    const need = (c: GachaCard) => (isExtra(c) ? 1 : 3);
    const totalNeed = catalog.reduce((a, c) => a + need(c), 0);
    const have = () => catalog.reduce((a, c) => a + Math.min(need(c), G.copies(g, c.id)), 0);
    const marks: Record<number, string> = {};
    let doneDay = -1;
    for (let d = 0; d < 365; d++) {
      const day = new Date(2026, 11, 1 + d, 20);
      const claimAll = playDay(s, day);
      while (s.bal.like >= G.PACK_PRICE) { withGachaSave(s, g, 'pack', day, () => G.openPack(g, all, catalog, r), 'pack'); claimAll(); }
      withGachaSave(s, g, 'phá dư', day, () => G.dismantleExtras(g, catalog));
      for (const c of catalog) while (G.copies(g, c.id) < need(c) && withGachaSave(s, g, 'chế', day, () => G.craft(g, c, r), 'craft'));
      if ([29, 89, 179].includes(d)) marks[d + 1] = `${Math.round((100 * have()) / totalNeed)}%`;
      if (doneDay < 0 && have() === totalNeed) { doneDay = d; break; }
    }
    console.log('Bộ sưu tập toàn kho theo ngày:', marks, 'đủ hết ở ngày', doneDay);
    expect(parseInt(marks[30])).toBeLessThan(50);
    // Đủ cả kho mất hơn 4 tháng; sau đó Bụi dư đổi sang Điểm Flex (W.exchangeDust).
    expect(doneDay < 0 || doneDay > 120).toBe(true);
  });
});
