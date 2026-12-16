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
  const { artId, RENAMED_IDS, HELD } = await load('src/cards/identity');
  const { cards, problems } = parseCatalog(files);
  const gacha = buildCatalog(files, ['docs/balance/scores-v1.md','docs/balance/scores-expansion.md'].map(read));
  assert.deepEqual(problems, []);
  const game = Object.keys(CARD_DB).sort();
  for (const list of [cards, gacha]) assert.deepEqual(list.map(c => c.id).sort(), game);
  for (const [id, substitute] of HELD) {
    assert.ok(CARD_DB[id] && CARD_DB[substitute] && !HELD.has(substitute), 'Invalid hold ' + id);
  }
  const packs = new Map(gacha.map(c => [c.id, c]));
  const src = new Map(cards.map(c => [c.id, c]));
  const idx = JSON.parse(read('public/cards/_candidates/index.json'));
  const illustration = JSON.parse(read('arena/data/illustrations.json'));
  const systems = Object.fromEntries([...DECKS.map(d => [d.id,d.name]),['trung-lap','Trung lập']]);
  const entries = game.map(id => {
    const d = CARD_DB[id], v = src.get(id), pack = packs.get(id);
    assert.equal(d.name, v.name, id + ' rendered name differs');
    assert.equal(d.name, pack.name, id + ' pack name differs');
    const media = existsSync(join(root,'public/cards/',id+'.webp')) ? id : artId(id);
    const code = /^[RE]?\d+$/.test(v.code) ? pack.code : v.code;
    // The source index records the archived file. Display permissions are separate.
    const art = existsSync(join(root, 'public/cards/', media+'.webp')) ? media : null;
    assert.ok(art || illustration[code]?.mode === 'pending', id + ' lacks a source or a pending record');
    if (art) {
      assert.match(art, /^[a-z0-9-]+$/);
      assert(existsSync(join(root,'public/cards/',art+'.webp')), id + ' lacks approved WebP');
      if (id !== art) assert.equal(idx[art]?.code, v.code, id + ' art mapping drift');
    }
    const family = d.tags.find(t => systems[t]) ?? (systems[v.system] ? v.system : 'trung-lap');
    return { id, name: d.name, code, ...(HELD.has(id) && { held: true }), family, art, kind: d.kind, style: d.monsterType ?? d.subtype ?? 'normal',
      level: d.level ?? d.rank ?? d.linkRating ?? 0, atk: d.atk ?? 0, def: d.def ?? 0, limit: d.limit ?? 3, rarity: pack.rarity,
      tags: d.tags, element: d.attribute ?? '', tuner: !!d.tuner, scale: d.pendulumScale ?? 0,
      arrows: d.linkArrows ?? [], materials: d.linkMaterials?.min ?? d.xyzMaterials?.count ?? 0,
      ritual: d.ritualSpell ?? '', reference: v.text || v.flavor || '' };
  });
  const decks = DECKS.map(({id,name,list}) => ({id,name,...list}));
  for (const deck of decks) {
    assert.equal(deck.main.length,40);
    assert(deck.extra.length<=15);
    for (const id of [...deck.main,...deck.extra]) assert(CARD_DB[id] && !HELD.has(id), id);
  }
  const out = 'arena/data/source.json';
  // Small lookup for public faces. Common cards need no entry, and a held id never gets a rim.
  const ranksFile = 'src/cards/web-rarity.json';
  const ranks = Object.fromEntries(['R','SR','UR'].map(rank=>[
    rank,entries.filter(c=>!c.held && c.rarity===rank).map(c=>c.id)
  ]));
  const ranksDoc = JSON.stringify(ranks,null,2)+'\n';
  const webFile = 'src/cards/pending-art.json';
  const pending = entries.filter(c=>illustration[c.code]?.mode === 'pending');
  const publishedFile = 'src/cards/web-pictures.json';
  const art = entries.filter(c=>!c.held && illustration[c.code]?.mode !== 'pending').map(c=>c.art);
  assert(art.every(id => typeof id==='string' && /^[a-z0-9-]+$/.test(id)), 'Unsafe or missing public card identifier');
  const publishedDoc = JSON.stringify([...new Set(art)].sort(),null,2)+'\n';
  const webDoc = JSON.stringify(Object.fromEntries(pending.map(c=>[c.id,c.code])),null,2)+'\n';
  const doc = JSON.stringify({ version: 1, aliases: RENAMED_IDS, systems, cards: entries, decks }, null, 2)+'\n';
  if (process.argv.includes('--check')) {
    assert.equal(ranksDoc, read(ranksFile).replace(/\r\n/g,'\n'), 'Chạy node scripts/arena/export.mjs để đồng bộ độ hiếm.');
    assert.equal(publishedDoc === read(publishedFile).replace(/\r\n/g,'\n'), true, 'Chạy node scripts/arena/export.mjs để đồng bộ danh sách ảnh web.');
    assert.equal(webDoc === read(webFile).replace(/\r\n/g,'\n'),true,'Chạy node scripts/arena/export.mjs để đồng bộ các lá chờ ảnh.');
    assert.equal(doc === read(out).replace(/\r\n/g,'\n'), true, 'Chạy node scripts/arena/export.mjs để đồng bộ kho Rust.');
  } else {
    mkdirSync(join(root, 'arena/data'), {recursive:true});
    writeFileSync(join(root,out), doc);
    if (!existsSync(join(root,ranksFile)) || read(ranksFile).replace(/\r\n/g,'\n') !== ranksDoc) writeFileSync(join(root,ranksFile),ranksDoc);
    if (!existsSync(join(root,publishedFile)) || read(publishedFile).replace(/\r\n/g,'\n') !== publishedDoc) writeFileSync(join(root,publishedFile),publishedDoc);
    if (!existsSync(join(root,webFile)) || read(webFile).replace(/\r\n/g,'\n') !== webDoc) writeFileSync(join(root,webFile),webDoc);
  }
  console.log(JSON.stringify({ ids: game.length, archived: entries.filter(c=>c.art).length, visible: entries.length-pending.length,
    pending:pending.filter(c=>!c.held).length, held:HELD.size,
    remappedArt: entries.filter(c=>c.art && c.art!==c.id).length, decks: decks.length }));
} finally { await server.close(); }
