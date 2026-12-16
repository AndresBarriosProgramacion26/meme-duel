// No browser, server, network or Unity dependency.
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { isMainThread, parentPort, Worker, workerData } from "node:worker_threads";
import { once } from "node:events";
import { runStudio } from "../bridge.mjs";
import { enginePath } from "../build.mjs";

const probe = { op: "preview", code: "MM-01" };
const match = {
  op: "simulate", code: "MM-01", home: "meo", away: "ai-hoi",
  seed: "0123456789abcdef", pairs: 4, bot: 1,
};
const draft = { name: "Mèo chấm công", skill: "Double", atk: 3600, route: "Chase" };

if (!isMainThread) {
  // Pass a compiled Module to a real worker, then run two unrelated views.
  const a = await runStudio(workerData, { ...match, draft });
  const b = await runStudio(workerData, probe);
  parentPort.postMessage([a, b]);
} else {
  const bytes = readFileSync(enginePath);
  const module = await WebAssembly.compile(bytes);
  assert.deepEqual(WebAssembly.Module.imports(module), []);
  const exports = WebAssembly.Module.exports(module).map(x => x.name).sort();
  assert.deepEqual(exports, ["memory", "sim_input", "sim_run", "sim_size"]);
  const run = q => runStudio(module, q);

  // Check the raw byte ABI separately from JSON.stringify, which cannot
  // produce malformed UTF-8 or duplicate keys.
  for (const raw of [
    Uint8Array.of(255, 255), Buffer.from('{"op":'),
    Buffer.from('{"op":"preview","code":"X1","code":"MM-01"}'),
    Buffer.from('{"op":"preview","code":"MM-01","draft":{"skill":"Draw","skill":"Pop"}}'),
  ]) {
    const api = (await WebAssembly.instantiate(module, {})).exports;
    assert.equal(api.sim_input(0), 0);
    assert.equal(api.sim_input(4097), 0);
    assert.equal(api.sim_input(-1), 0);
    const addr = api.sim_input(raw.length);
    new Uint8Array(api.memory.buffer, addr, raw.length).set(raw);
    const ptr = api.sim_run();
    const result = JSON.parse(new TextDecoder().decode(new Uint8Array(api.memory.buffer, ptr, api.sim_size())));
    assert.equal(result.ok, false);
    assert.equal(api.sim_input(2), 0, "a second configuration must get a fresh instance");
  }

  const base = await runStudio(bytes, probe);
  assert.equal(base.ok, true);
  assert.deepEqual(base.card, base.base);
  assert.equal(base.decks.find(d => d.id === "meo")?.copies, 2);
  assert.equal(base.decks.find(d => d.id === "trieu-dinh")?.copies, 1);
  const unchanged = await run({ ...match, draft: base.suggested });
  assert.deepEqual(unchanged.before, unchanged.after);
  assert.equal(unchanged.changed, 0);

  const result = await run({ ...match, draft });
  checkStats(result, match.pairs);
  assert.deepEqual(result.base, base.base);
  assert.equal(result.card.name, draft.name);
  assert.ok(result.changed > 0);
  // A different sample changes our effect but cannot change baseline play.
  assert.equal(result.before.turns, unchanged.before.turns);
  assert.equal(result.before.wins, unchanged.before.wins);
  assert.notEqual(result.before.turns, result.after.turns);
  const sleepy = await run({ ...probe, draft: {
    name: "Mèo xin thêm 5 phút", skill: "Focus", route: "Cover", atk: 900, def: 1200,
  } });
  assert.equal(sleepy.ok, true);
  assert.match(sleepy.card.text, /250 công/);
  assert.match(sleepy.card.text, /500 thủ/);
  const quiet = await run({ ...match, seed: "0000000000000000", code: "MM-E5", pairs: 1 });
  assert.equal(quiet.after.playedGames, 0);
  assert.ok(quiet.warnings.some(text => text.includes("chưa trực tiếp dùng")));
  // Same public "cancel" cue, two different windows. In the second game
  // MM-E1 was already on the board when AH-11 answered its attack.
  for (const [seed, first, turn, lead] of [
    ["0000000000000104", 0, 3, "Lần gọi"],
    ["000000000000006b", 1, 10, "Đòn đánh của"],
  ]) {
    const name = "Trưởng hội ngủ nướng";
    const r = await run({ ...match, code: "MM-E1", seed, pairs: 1, draft: { name } });
    checkStats(r, 1);
    assert.equal(r.changed, 0);
    for (const [sample, label] of [[r.before, "Hoàng Thượng"], [r.after, name]]) {
      const ex = sample.examples[first];
      assert.equal(ex.plays, 1);
      assert.equal(ex.log[1], `Lượt ${turn} • ${lead} ${label} bị chặn.`);
    }
  }
  const missingFields = await run({ ...probe, draft: { kind: "spell", style: "normal", skill: "Ping" } });
  assert.equal(missingFields.ok, false);
  assert.ok(missingFields.issues.some(item => item.field === "level"));
  const accepted = await run({ ...probe, draft: missingFields.suggested });
  assert.equal(accepted.ok, true);
  assert.deepEqual(accepted.card, missingFields.card);
  assert.equal(accepted.card.level, 0);
  assert.equal(accepted.card.tuner, false);

  const worker = new Worker(new URL(import.meta.url), { workerData: module });
  try {
    const [[other, check]] = await once(worker, "message");
    assert.deepEqual(other, result);
    assert.deepEqual(check, base);
  } finally {
    await worker.terminate();
  }
  for (const bad of [
    null, [], {}, { ...probe, code: "not-a-card" },
    { ...probe, draft: { name: "ơ".repeat(2300) } },
    { ...probe, draft: { skill: "Archive" } }, { ...probe, draft: { atk: NaN } },
    { ...probe, draft: { script: "not accepted" } },
    { ...probe, draft: { name: "<b>a</b>" } }, { ...probe, draft: { id: "MM-02" } },
    { ...match, pairs: 17 }, { ...match, bot: 4 }, { ...match, seed: "+123456789abcdef" },
    { ...match, home: "brainrot" }, { ...match, away: "" },
    { ...match, code: "X2", home: "phong-an" },
  ]) {
    const r = await run(bad);
    assert.equal(r.ok, false);
    assert.ok(r.issues.length > 0);
    assert.equal(Object.hasOwn(r, "after"), false);
  }

  for (const kind of ["monster", "spell", "trap"]) {
    const options = (await run({ ...probe, draft: { kind } })).options;
    for (const style of options.styles) {
      const candidate = await run({ ...probe, draft: { kind, style } });
      const valid = await run({ ...match, draft: candidate.suggested, pairs: 1 });
      checkStats(valid, 1);
      assert.equal(valid.card.kind, kind);
      assert.equal(valid.card.style, style);
    }
  }
  for (const bot of [0, 1, 2, 3]) {
    const mirror = await run({ ...match, bot, pairs: 16, seed: "ffffffffffffffff", away: match.home });
    checkStats(mirror, 16);
    assert.equal(mirror.changed, 0);
    assert.deepEqual(mirror.before, mirror.after);
  }
  assert.deepEqual(await run(probe), base);
  console.log("Passed WASM ABI, independent worker, invalid inputs, changed draft, class changes and mirror duels.");
  if (process.argv.includes("--all")) await fullMatrix(run);
}

function checkStats(r, pairs) {
  assert.equal(r.ok, true, JSON.stringify(r.issues));
  for (const x of [r.before, r.after]) {
    assert.equal(x.games, pairs * 2);
    assert.equal(x.errors, 0);
    assert.equal(x.wins + x.losses + x.draws, x.games);
    assert.equal(x.firstWins + x.secondWins, x.wins);
    assert.ok(x.turn1Wins <= x.wins);
    assert.ok(x.playedGames <= x.plays && x.playedGames <= x.games);
    assert.ok(x.meanTurns >= 1);
    assert.deepEqual(x.examples.map(row => row.first), [0, 1]);
    for (const row of x.examples) {
      assert.match(row.seed, /^[0-9a-f]{16}$/);
      assert.equal(row.seed, r.before.examples[row.first].seed);
      assert.ok(row.log.length >= 1 && row.log.length <= 3);
    }
  }
}

async function fullMatrix(run) {
  const read = name => readFileSync(new URL("../../../arena/data/" + name, import.meta.url), "utf8");
  const sources = ["source.json", "rules.tsv", "presets.json", "strategy.tsv"];
  const snapshot = sources.map(read);
  const cards = JSON.parse(snapshot[0]).cards;
  const codes = cards.map(c => c.code);
  const held = cards.filter(c => c.held).map(c => c.code).sort();
  assert.deepEqual(held, ["BR-12", "BR-13", "N22", "N4"]);
  const decks = JSON.parse(snapshot[2]).decks;
  assert.equal(codes.length, 933);
  let locked = 0, duels = 0, played = 0, changed = 0, maxBytes = 0;
  const skills = new Set(), styles = new Set(), routes = new Set();
  for (const [i, code] of codes.entries()) {
    const out = await run({ op: "preview", code });
    assert.equal(out.ok, true, code);
    assert.deepEqual(out.card, out.base);
    assert.equal(out.code, code);
    if (held.includes(code)) {
      assert.deepEqual(out.decks, []);
      assert.equal((await run({ ...match, code, draft:out.suggested })).ok, false);
      continue;
    }
    if (out.locked) { locked++; continue; }
    const home = out.decks[0].id;
    const q = { ...match, code, home, away: home, pairs: 1, bot: i % 4, draft: out.suggested };
    const same = await run(q);
    checkStats(same, 1);
    assert.deepEqual(same.before, same.after, code);
    const { skills: allowed, routes: branches } = out.options;
    const choices = allowed.filter(s => s.id !== "Merge" || out.card.skill === "Merge");
    const skill = out.card.skill === "Merge"
      ? "Merge" : (choices.find(s => !skills.has(s.id)) || choices[(i * 31) % choices.length]).id;
    const route = branches[(i * 23) % branches.length].id;
    const draft = { ...out.suggested, name: "Thử " + code, skill, route };
    if (draft.kind === "monster") draft.atk = (i % 41) * 100;
    const away = decks[(i + 7) % decks.length].id;
    const trial = await run({ ...q, away, draft });
    checkStats(trial, 1);
    assert.equal(trial.card.skill, skill);
    assert.equal(trial.card.route, route);
    assert.deepEqual(trial.base, out.base);
    skills.add(skill);
    routes.add(route);
    styles.add(draft.kind + "/" + draft.style);
    if (trial.after.plays) played++;
    changed += trial.changed;
    duels += same.before.games + same.after.games + trial.before.games + trial.after.games;
    maxBytes = Math.max(maxBytes, Buffer.byteLength(JSON.stringify(trial)));
  }
  assert.equal(locked, 19);
  assert.equal(skills.size, 89);
  assert.equal(routes.size, 22);
  assert.equal(styles.size, 14);
  assert.deepEqual(sources.map(read), snapshot);
  console.log(JSON.stringify({
    prints: codes.length, held:held.length, locked, duels, played, changed, maxBytes,
    draftSkills: skills.size, draftRoutes: routes.size, subtypes: styles.size,
  }));
}
