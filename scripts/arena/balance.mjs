// Check a catalog exported by the Rust executable against the same run's measurements.
// Usage: node scripts/arena/balance.mjs arena/out/balance-tune arena/out/balance-verify
import assert from "node:assert/strict"
import { readFileSync } from "node:fs"
import { join } from "node:path"
import { fileURLToPath } from "node:url"

const data = fileURLToPath(new URL("../../arena/data/", import.meta.url))
const read = (dir, name) => readFileSync(join(dir, name), "utf8").trim()
const json = (dir, name) => JSON.parse(read(dir, name))
function rows(dir, name, separator = ",") {
  // The lab writes unquoted identifiers, numbers and fixed terminal labels.
  const [header, ...lines] = read(dir, name).split(/\r?\n/)
  const keys = header.split(separator)
  return lines.map((line, i) => {
    const values = line.split(separator)
    assert.equal(values.length, keys.length, name + " #" + (i + 2))
    return Object.fromEntries(keys.map((key, j) => [key, values[j]]))
  })
}

const source = json(data, "source.json")
const { decks } = json(data, "presets.json")
const rules = rows(data, "rules.tsv", "\t")
const plans = rows(data, "strategy.tsv", "\t")
assert.deepEqual(decks.map(d => d.id), source.decks.map(d => d.id))
assert.deepEqual(plans.map(d => d.id), decks.map(d => d.id))
assert.equal(rules.length, source.cards.length)
assert.equal(new Set(rules.map(c => c.code)).size, rules.length)

const related = (c, a) => a.theme === c.theme ||
  (a.family === c.family && c.family !== "trung-lap") ||
  c.tags.some(t => t !== "trung-lap" && a.tags.includes(t))

// A conservative recipe check using only the units in the Main Deck.
// The simulation independently tests zones, timing and actual card movement.
function canSynchro(units, total) {
  const sums = new Map([[0, 0]])
  for (const u of units.filter(c => !c.tuner)) {
    for (const [value, count] of [...sums]) {
      const sum = value + u.level
      if (sum < total && count < 4) sums.set(sum, Math.min(sums.get(sum) ?? Infinity, count + 1))
    }
  }
  return units.some(u => u.tuner && u.level < total && sums.has(total - u.level))
}

function checkDeck(deck, cards, included) {
  const copies = new Map()
  const main = deck.main.map(id => cards.get(id))
  const extra = deck.extra.map(id => cards.get(id))
  const all = main.concat(extra)
  const has = code => main.some(c => c.code === code)
  assert.equal(main.length, 40, deck.id)
  assert(extra.length <= 15, deck.id)
  assert(main.every(c => c && !c.extra) && extra.every(c => c?.extra), deck.id)
  const units = main.filter(c => c.kind === "monster" && c.style !== "ritual")
  assert(units.some(c => c.level <= 4), deck.id)
  for (const c of all) {
    const label = deck.id + " / " + c.code
    const copiesUsed = (copies.get(c.id) ?? 0) + 1
    copies.set(c.id, copiesUsed)
    assert(copiesUsed <= c.limit, label)
    if (copiesUsed !== 1) continue
    included.set(c.code, (included.get(c.code) ?? 0) + 1)
    const allies = units.filter(a => c.id !== a.id && related(c, a))
    const small = allies.filter(a => a.level <= 4)
    if (c.route === "Cross" || c.route === "CrossDraw") {
      assert(allies.some(a => a.family !== c.family), label + " cần khách mời")
    }
    if (["Pair", "Heritage"].includes(c.route) || c.skill === "Recruit") assert(small.length, label)
    if (c.route === "PassOn") assert(small.some(a => a.level <= 3), label)
    if (["Kin", "Relay", "Leader", "Returnee", "Sting", "Sip", "Crowd"].includes(c.route) ||
        ["Pact", "Hype"].includes(c.skill) || ["field", "continuous"].includes(c.style)) {
      assert(allies.length, label + " thiếu đồng minh")
    }
    if (c.route === "Salvage") assert(main.some(a => a.kind !== "monster" && related(c, a)), label)
    const cap = { Swarm: 1200, Phoenix: 1400, Rescue: 1700, Raise: 1700 }[c.skill]
    if (cap) assert(units.some(a => a.atk <= cap), label)
    if (c.skill === "Gather" && c.code !== "TL-03") assert(small.length, label)
    if (c.skill === "Merge") assert(extra.some(a => a.style === "fusion"), label)
    if (c.skill === "Rite") assert(main.some(a => a.ritual === c.id), label)
    if (c.skill === "Archive") assert.equal(new Set(main.filter(a => a.skill === "Archive").map(a => a.id)).size, 6)
    if (c.kind !== "monster") continue
    switch (c.style) {
      case "ritual":
        assert(main.some(a => a.id === c.ritual && a.skill === "Rite"), label)
        if (c.code === "PK5") assert(has("PK4"), label)
        else if (c.code === "PK16") assert(has("PK18") || has("PK22"), label)
        else assert(units.reduce((n, a) => n + a.level, 0) >= c.level, label)
        break
      case "synchro":
        assert(canSynchro(units, c.level), label)
        break
      case "fusion":
        assert(allies.length && units.length >= Number(c.recipe.match(/\d+/)?.[0]), label)
        break
      case "link":
        assert(c.materials <= c.level && units.length >= c.level && (c.level > 1 || allies.length), label)
        break
      case "xyz":
        assert(units.filter(a => a.level === c.level).length >= c.materials, label)
        break
    }
  }
  return new Set(deck.main).size
}

function checkCatalog(dir) {
  const catalog = json(dir, "library.json")
  assert.deepEqual(catalog.decks, decks)
  assert.deepEqual(catalog.plans, plans.map(({ id, motif, plan, backup }) => ({ id, theme: motif, plan, backup })))
  const cards = new Map(catalog.cards.map(c => [c.original.id, { ...c.original, ...c }]))
  assert.equal(cards.size, rules.length)
  for (const row of rules) {
    const card = cards.get(row.id)
    assert(card, row.id)
    for (const [key, value] of Object.entries(row)) assert.equal(String(card[key]), value, row.code + "/" + key)
  }
  const included = new Map()
  const sizes = decks.map(deck => checkDeck(deck, cards, included))
  assert.equal(included.size, cards.size, "Có lá ngoài tất cả các bộ mẫu")
  console.log(dir, "·", cards.size, "mã ·", decks.length, "bộ ·", Math.min(...sizes), "đến", Math.max(...sizes), "mã chính mỗi bộ")
  return included
}

function checkTournament(dir, included, knownSeeds) {
  const summary = json(dir, "summary.json")
  const rates = rows(dir, "decks.csv")
  const cards = rows(dir, "cards.csv")
  const games = rows(dir, "games.csv")
  const n = summary.seeds_per_pair
  const base = BigInt(read(dir, "summary.json").match(/"base_seed"\s*:\s*(\d+)/)[1])
  const step = BigInt(summary.seed_step)
  const expected = n * decks.length * (decks.length - 1)
  assert.equal(games.length, expected)
  assert.equal(summary.games, expected)
  assert.equal(summary.draws, games.filter(g => g.winner === "-1").length)
  assert.equal(summary.first_wins, games.filter(g => g.winner === g.first).length)
  assert.deepEqual(rates.map(r => r.deck), decks.map(d => d.id))
  assert.equal(cards.length, included.size)
  assert.equal(new Set(cards.map(c => c.code)).size, included.size)
  for (const c of cards) assert.equal(+c.presets, included.get(c.code), c.code)
  assert.equal(summary.distinct_offered, cards.filter(c => +c.offered_turns > 0).length)
  assert.equal(summary.distinct_played, cards.filter(c => +c.played > 0).length)

  let k = 0
  const wins = new Array(decks.length).fill(0)
  const pairs = []
  for (let i = 0; i < decks.length; ++i) {
    for (let j = i + 1; j < decks.length; ++j) {
      const a = decks[i].id, b = decks[j].id, score = [0, 0]
      for (let rep = 0; rep < n; ++rep) {
        const seed = String(base + BigInt(rep) * step + BigInt(i * 1009 + j * 41))
        assert(!knownSeeds.has(seed), "Seed trùng " + seed)
        knownSeeds.add(seed)
        for (const first of ["0", "1"]) {
          const g = games[k++]
          assert(g.home === a && g.away === b && g.seed === seed && g.first === first, "Cặp lệch tại " + k)
          assert(["-1", "0", "1"].includes(g.winner))
          if (g.winner !== "-1") ++score[+g.winner]
        }
      }
      wins[i] += score[0]
      wins[j] += score[1]
      pairs.push({ a, b, score, spread: Math.abs(score[0] - score[1]) })
    }
  }

  const scores = rates.map((r, i) => {
    assert.equal(+r.games, n * 2 * (decks.length - 1))
    assert.equal(+r.wins, wins[i])
    const win = 100 * wins[i] / +r.games
    assert(Math.abs(+r.win_pct - win) <= 0.00501)
    return win
  })
  const mean = scores.reduce((s, x) => s + x, 0) / scores.length
  const sd = Math.sqrt(scores.reduce((s, x) => s + (x - mean) ** 2, 0) / scores.length)
  const best = Math.max(...scores), worst = Math.min(...scores)
  const inBand = scores.filter(x => x >= 40 && x <= 60).length
  const out = cards.filter(c => +c.played === 0).map(c => c.code)
  const inactive = rates.filter(d => +d.extra_summoned_pct === 0).map(d => d.deck)
  console.log(games.length, "ván ·", inBand + "/" + decks.length, "trong 40–60% · độ lệch chuẩn", sd.toFixed(2), "điểm %")
  console.log(rates[scores.indexOf(worst)].deck, worst.toFixed(2), "đến", rates[scores.indexOf(best)].deck, best.toFixed(2), "· đi trước", summary.first_pct.toFixed(2) + "%")
  console.log("Chạm giới hạn lượt", summary.turn_limit, "· hòa", summary.draws, "· mã được chọn", summary.distinct_played)
  if (out.length) console.warn("Chưa chọn", out.join(", "))
  if (inactive.length) console.warn("Chưa gọi quái bộ phụ", inactive.join(", "))
  const peak = pairs.sort((x, y) => y.spread - x.spread)[0]
  console.log("Cặp lệch nhất", peak.a, "gặp", peak.b, "· số ván thắng", peak.score.join("–"))
}

const dirs = process.argv.slice(2)
if (!dirs.length) dirs.push("arena/out/balance-tune", "arena/out/balance-verify")
const seeds = new Set()
for (const dir of dirs) checkTournament(dir, checkCatalog(dir), seeds)
console.log(seeds.size, "seed riêng biệt, mỗi seed dùng hai lần đổi người đi trước.")
