"""Compare the six mixed replacements with the stock a0a077c engine. Python 3.10+."""
import argparse
import csv
import ctypes
import json
import math
import statistics
from concurrent.futures import ProcessPoolExecutor
from copy import deepcopy
from itertools import combinations
from pathlib import Path

ROOT = Path(__file__).resolve().parents[4]
# One-based main-deck slots, as printed in CAN-BANG-TAM-RUT.md.
SWAPS = {
    "ai-hoi": [(37, "N4", "CK-02")],
    "hoi-ae": [(32, "N22", "AE-08")],
    "brainrot": [(17, "BR-12", "BR-06"), (18, "BR-13", "US5")],
    "500bro": [(32, "N22", "AE-08")],
    "naruto": [(39, "N22", "AE-08")],
}
FIELDS = ("profile", "home", "away", "seed", "first", "winner", "turns", "commands",
          "home_lp", "away_lp", "open0", "open1", "early0", "early1", "extra0", "extra1",
          "attack0", "attack1")


class Engine:
    def __init__(self, path):
        self.lib = ctypes.CDLL(str(path.resolve()))
        self.lib.md_request.argtypes = [ctypes.c_char_p]
        self.lib.md_request.restype = ctypes.c_void_p
        self.lib.md_release.argtypes = [ctypes.c_void_p]
        self.lib.md_release.restype = None

    def call(self, op, **fields):
        data = json.dumps({"op": op, **fields}, separators=(",", ":")).encode()
        ptr = self.lib.md_request(data)
        if not ptr:
            raise MemoryError("md_request returned null")
        try:
            reply = json.loads(ctypes.string_at(ptr))
        finally:
            self.lib.md_release(ptr)
        if "error" in reply:
            raise ValueError(f"{op} failed. {reply['error']}")
        return reply


def prepare(game, path):
    catalog = game.call("library")
    ids = {c["original"]["code"]: c["original"]["id"] for c in catalog["cards"]}
    mixed = json.loads(path.read_bytes())["decks"]
    old = deepcopy(mixed)
    by_id = {d["id"]: d for d in old}
    if catalog["version"] != 2 or len(by_id) != 35 or len(mixed) != 35:
        raise ValueError("Expected 35 presets and ruleset 2.")
    for key, changes in SWAPS.items():
        for pos, previous, replacement in changes:
            main = by_id[key]["main"]
            if main[pos - 1] != ids[replacement]:
                raise ValueError(f"Expected {replacement} in {key} slot {pos}.")
            main[pos - 1] = ids[previous]
    # Do not use a saved-game exception to admit a held card in a newer build.
    for deck in mixed + old:
        game.call("validate", deck=deck)
    if old != catalog["decks"]:
        raise ValueError("Reverting the six slots did not reproduce the reference presets.")
    return old, mixed


def play(game, pair, seed, first):
    # The reference ABI's start accepts only a custom home deck. Resume accepts both.
    tape = dict(version=2, decks=pair, seed=seed, first=first, moves=[])
    packet = game.call("resume", tape=tape)
    opened, early, extra, attacks = ([0, 0] for _ in range(4))
    for rev in range(1801):
        state = packet["state"]
        if state["rev"] != rev:
            raise ValueError("Replay revision mismatch.")
        for event in state["cues"]:
            side, kind = event["side"], event["kind"]
            if kind == "attack":
                attacks[side] += 1
            if kind == "extra":
                extra[side] = 1
                if state["turn"] <= 2:
                    early[side] = 1
            if state["turn"] <= 2 and kind in ("summon", "setunit", "extra"):
                opened[side] = 1
        if state["winner"] != -2:
            left, right = state["sides"]
            return (state["winner"], state["turn"], rev, left["lp"], right["lp"],
                    *opened, *early, *extra, *attacks)
        if state["actor"] == 0:
            packet = game.call("play", rev=rev, index=packet["hint"])
        else:
            packet = game.call("bot", rev=rev, level=1)
    raise RuntimeError(f"Too many commands at seed {seed}.")


def matchup(task):
    dll, old, mixed, seeds, offset = task
    game = Engine(dll)
    home, away = (d["id"] for d in old)
    rows = []
    for rep in range(seeds):
        seed = 73061417 + rep * 104729 + offset
        for first in (0, 1):
            for label, pair in (("old", old), ("mixed", mixed)):
                result = play(game, pair, seed, first)
                rows.append(dict(zip(FIELDS, (label, home, away, seed, first, *result), strict=True)))
    return rows


def summary(rows):
    # Rows stay paired by matchup, seed, starting player and then old/mixed.
    old, mixed = rows[::2], rows[1::2]
    print("profile games draws first_wins turns commands attacks")
    for sample in (old, mixed):
        print(sample[0]["profile"], len(sample), sum(r["winner"] < 0 for r in sample),
              sum(r["winner"] == r["first"] for r in sample),
              sum(r["turns"] for r in sample), sum(r["commands"] for r in sample),
              sum(r["attack0"] + r["attack1"] for r in sample))
    print("outcome_changes", sum(a["winner"] != b["winner"] for a, b in zip(old, mixed)))
    print("deck profile games wins win_pct opened early_extra extra attacks")
    for deck in SWAPS:
        diffs = {}
        for sample, sign in ((old, -1), (mixed, 1)):
            n = wins = opened = early = extra = attacks = 0
            for r in sample:
                pair = (r["home"], r["away"])
                if deck not in pair:
                    continue
                seat = pair.index(deck)
                win = int(r["winner"] == seat)
                n += 1
                wins += win
                opened += r[f"open{seat}"]
                early += r[f"early{seat}"]
                extra += r[f"extra{seat}"]
                attacks += r[f"attack{seat}"]
                by_seed = diffs.setdefault(pair[1 - seat], {})
                by_seed[r["seed"]] = by_seed.get(r["seed"], 0) + sign * win / 2
            print(deck, sample[0]["profile"], n, wins, f"{100*wins/n:.2f}", opened, early, extra, attacks)
        delta = statistics.mean(statistics.mean(s.values()) for s in diffs.values())
        print(deck, "delta_pp", f"{100*delta:+.2f}", end="")
        if min(map(len, diffs.values())) > 1:
            variance = sum(statistics.variance(s.values()) / len(s) for s in diffs.values())
            margin = 1.96 * math.sqrt(variance) / len(diffs)
            print(f" 95% [{100*(delta-margin):+.2f}, {100*(delta+margin):+.2f}]", end="")
        print()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dll", required=True, type=Path, help="Reference cdylib built at a0a077c")
    parser.add_argument("--presets", type=Path, default=ROOT / "arena/data/presets.json")
    parser.add_argument("--seeds", type=int, default=96)
    parser.add_argument("--jobs", type=int, choices=(1, 2), default=2)
    parser.add_argument("--csv", type=Path, help="Optional fresh path for raw games")
    args = parser.parse_args()
    if not 1 <= args.seeds <= 96:
        parser.error("--seeds must be in 1..96")
    if args.csv and args.csv.exists():
        parser.error("--csv requires a new file")
    try:
        old, mixed = prepare(Engine(args.dll), args.presets)
    except (ValueError, KeyError, OSError) as exc:
        parser.error(f"{exc} Check the mixed presets and use the a0a077c library.")
    tasks = [(args.dll, [old[i], old[j]], [mixed[i], mixed[j]], args.seeds, i*1009+j*41)
             for i, j in combinations(range(35), 2)
             if old[i]["id"] in SWAPS or old[j]["id"] in SWAPS]
    with ProcessPoolExecutor(max_workers=args.jobs) as pool:
        rows = [row for batch in pool.map(matchup, tasks) for row in batch]
    if len(rows) != 160 * args.seeds * 4:
        raise ValueError("Unexpected game count.")
    if args.csv:
        with args.csv.open("x", newline="", encoding="utf-8") as handle:
            writer = csv.DictWriter(handle, fieldnames=FIELDS)
            writer.writeheader()
            writer.writerows(rows)
    summary(rows)


if __name__ == "__main__":
    main()
