// Offline bridge between web authoring files and the Rust client. No Node.js in the shipped game.
import { createServer } from 'vite';
import { readFileSync, readdirSync, writeFileSync, mkdirSync, existsSync } from 'node:fs';
import { join, resolve } from 'node:path';
import assert from 'node:assert/strict';

const root = resolve(import.meta.dirname, '../..');
const read = file => readFileSync(join(root, file), 'utf8');
const files = ['docs/card-list-v1.md', ...readdirSync(join(root, 'docs/cards'))
  .filter(f => /^expansion-.*\.md$/.test(f)).sort().map(f => 'docs/cards/' + f)]
  .map((file, i) => ({ file, set: i ? file.replace(/.*expansion-(.+)\.md$/, 'exp-$1') : 'v1', md: read(file) }));
const server = await createServer({ root, configFile: false, logLevel: 'error', appType: 'custom',
  server: { middlewareMode: true, hmr: false, watch: null }, optimizeDeps: { noDiscovery: true } });
try {
  const load = file => server.ssrLoadModule('/' + file + '.ts');
  const { CARD_DB, DECKS } = await load('src/game/decks');
  const { parseCatalog } = await load('design/data/catalog-md');
  const { buildCatalog } = await load('src/ui/gacha/catalog');
  const { artId, waitingForArt, RENAMED_IDS } = await load('src/cards/identity');
  const { cards, problems } = parseCatalog(files);
  const gacha = buildCatalog(files, ['docs/balance/scores-v1.md','docs/balance/scores-expansion.md'].map(read));
  assert.deepEqual(problems, []);
  const game = Object.keys(CARD_DB).sort();
  for (const list of [cards, gacha]) assert.deepEqual(list.map(c => c.id).sort(), game);
  const packs = new Map(gacha.map(c => [c.id, c]));
  const src = new Map(cards.map(c => [c.id, c]));
  const idx = JSON.parse(read('public/cards/_candidates/index.json'));
  const systems = Object.fromEntries([...DECKS.map(d => [d.id,d.name]),['trung-lap','Trung lập']]);
  const entries = game.map(id => {
    const d = CARD_DB[id], v = src.get(id), pack = packs.get(id);
    const media = existsSync(join(root,'public/cards/',id+'.webp')) ? id : artId(id);
    const art = waitingForArt(id) ? null : media;
    if (art) {
      assert.match(art, /^[a-z0-9-]+$/);
      assert(existsSync(join(root,'public/cards/',art+'.webp')), id + ' lacks approved WebP');
      if (id !== art) assert.equal(idx[art]?.code, v.code, id + ' art mapping drift');
    }
    const family = d.tags.find(t => systems[t]) ?? (systems[v.system] ? v.system : 'trung-lap');
    const code = /^[RE]?\d+$/.test(v.code) ? pack.code : v.code;
    return { id, name: d.name, code, family, art, kind: d.kind, style: d.monsterType ?? d.subtype ?? 'normal',
      level: d.level ?? d.rank ?? d.linkRating ?? 0, atk: d.atk ?? 0, def: d.def ?? 0, limit: d.limit ?? 3, rarity: pack.rarity,
      tags: d.tags, element: d.attribute ?? '', tuner: !!d.tuner, scale: d.pendulumScale ?? 0,
      arrows: d.linkArrows ?? [], materials: d.linkMaterials?.min ?? d.xyzMaterials?.count ?? 0,
      ritual: d.ritualSpell ?? '', reference: v.text || v.flavor || '' };
  });
  const decks = DECKS.map(({id,name,list}) => ({id,name,...list}));
  for (const deck of decks) {
    assert.equal(deck.main.length,40);
    assert(deck.extra.length<=15);
    for (const id of [...deck.main,...deck.extra]) assert(CARD_DB[id], id);
  }
  const out = 'arena/data/source.json';
  const doc = JSON.stringify({ version: 1, aliases: RENAMED_IDS, systems, cards: entries, decks }, null, 2)+'\n';
  if (process.argv.includes('--check')) {
    assert.equal(doc === read(out).replace(/\r\n/g,'\n'), true, 'Chạy node scripts/arena/export.mjs để đồng bộ kho Rust.');
  } else {
    mkdirSync(join(root, 'arena/data'), {recursive:true});
    writeFileSync(join(root,out), doc);
  }
  console.log(JSON.stringify({ ids: game.length, official: entries.filter(c=>c.art).length, pending: entries.filter(c=>!c.art).map(c=>c.code),
    remappedArt: entries.filter(c=>c.art && c.art!==c.id).length, decks: decks.length }));
} finally { await server.close(); }
