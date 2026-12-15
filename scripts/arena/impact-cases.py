"""Generate independent Unity QA clips with meme_duel_core.dll.

Run python scripts/arena/impact-cases.py after building the release DLL.
--check replays every saved packet without replacing cases.json. This never
edits the public showcase. Revision zero is itself the result of both deals.
"""

import argparse
import json
from typing import NamedTuple
from pathlib import Path

from showcase import DATA, DEFAULT_DLL, PENDING, ROOT, SEALS, SEAL_FINISH, Duel, encode, pending_view

OUTPUT = ROOT / "arena" / "out" / "guide" / "cases.json"
ANIMATED = set(json.loads((DATA / "portraits.json").read_bytes()))


class Case(NamedTuple):
    label: str
    home: str
    away: str
    seed: int
    first: int
    step: int
    end: int


CASES = {
    "hit-heavy": Case("Đòn trực tiếp 3.200 công", "dau-do", "reels", 560, 1, 11, 12),
    "hit-final": Case("Mèo Chonky chốt ván", "vocaloid", "meo", 1002404, 1, 70, 71),
    "heal": Case("Còn 300 LP, hồi thêm 1.400", "mixi", "dau-do", 19597, 0, 16, 17),
    "lp-run": Case("Ba đòn từ 8.000 LP về 0", "ai-hoi", "dau-do", 8659, 1, 15, 18),
    "p0-deal": Case("Bạn đủ sáu ngay lúc chia", "phong-an", "meo", 1042028, 0, 0, 0),
    "p1-deal": Case("Máy đủ sáu ngay lúc chia", "meo", "phong-an", 11173124, 1, 0, 0),
    "p0-all-hand": Case("Rút mảnh thứ sáu đầu lượt", "phong-an", "f1", 1042028, 1, 4, 5),
    "p0-face5": Case("Năm mảnh ngửa, một mảnh trên tay", "phong-an", "dau-do", 64375, 1, 55, 56),
    "p0-return": Case("Press F lấy lại mảnh từ mộ", "phong-an", "500bro", 24445, 0, 25, 26),
    "p1-face2": Case("Máy gọi mảnh thứ hai trên sân", "naruto", "phong-an", 72614, 0, 8, 9),
    "p1-parry": Case("Máy chặn đòn và hồi sinh mảnh cuối", "hoi-ae", "phong-an", 37043, 1, 47, 48),
    "seal-vs-lp": Case("Đủ sáu mảnh nhưng LP về 0", "phong-an", "hoi-ae", 1771613837, 1, 25, 26),
}

# Deliberate, legal inputs at the listed seat-0 revisions. In the conflict
# case, protect X4 from destruction, then draw X6 in response to the attack.
# The shield keeps X4 on the board, but cannot protect LP.
LOCAL_MOVES = {
    "hit-heavy": {7: ("end",)},
    # Bring seat 0 to 3,200 LP before Chonky Cat attacks with 3,850 ATK.
    "hit-final": {44: ("end",), 68: ("end",)},
    "heal": {0: ("end",), 16: ("cast", "MX10")},
    "lp-run": {10: ("end",)},
    "seal-vs-lp": {
        6: ("end",), 16: ("summon", "X4", 2), 17: ("cast", "TG-16"),
        18: ("cast", "TG-17", 2), 19: ("set", "RP5", 2), 20: ("end",), 25: ("trigger", "RP5"),
    },
}

# Each entry is (source, attack value, LP remaining for local seat 0).
# Check both printed damage and actual HP loss. Overkill is capped at current LP.
STRIKES = {
    "hit-heavy": (8000, [("RL-E4", 3200, 4800)]),
    "hit-final": (3200, [("CE1-MM-E1", 3850, 0)]),
    "lp-run": (8000, [("DD8", 3400, 4600), ("DD-E5", 3200, 1400), ("DD9", 1500, 0)]),
}


def check(condition, key, detail):
    if not condition:
        raise ValueError(f"{key} · {detail}")


def record(game, key, case):
    game.packet = game.request("start", home=case.home, away=case.away, seed=case.seed, first=case.first)
    packets = [game.packet]
    for rev in range(case.end):
        # The other moves use the real hint at seat 0 and the level-1 CPU at 1.
        action = LOCAL_MOVES.get(key, {}).get(rev, ())
        check(game.advance(*action), key, f"Missing legal move at revision {rev}")
        packets.append(game.packet)
    tape = game.request("save")
    return {"key": key, "label": case.label, "tape": tape, "step": case.step}, packets


def visible_art(game, state):
    if pending_view(game, state):
        return False
    ids = []
    for item in state["cues"] + state["chain"]:
        ids.append(item["id"])
        ids.extend(u["id"] for u in item.get("paid", []))
    for side in state["sides"]:
        ids.extend(side["grave"] + side["out"] + side["high"])
        for unit in side["units"]:
            ids.extend(unit["overlay"])
        ids.extend(u["id"] for u in side["supports"] if u["exposed"])
    return PENDING.isdisjoint(map(game.code, ids))


def lp(state):
    return state["sides"][0]["lp"]


def check_strikes(game, key, frames):
    start, sequence = STRIKES[key]
    check(len(frames) == 1 + len(sequence) and lp(frames[0]) == start, key, "Initial LP")
    check(any(code in ANIMATED for code, _, _ in sequence), key, "Animated attacker missing")
    for before, after, (code, power, left) in zip(frames, frames[1:], sequence):
        cue = after["cues"]
        expected = ["attack", "damage"] + ([] if left else ["finish"])
        check([e["kind"] for e in cue] == expected, key, "Expected a direct hit without a reaction")
        strike, damage = cue[:2]
        # The action targets side 0. The public attack cue identifies its actor.
        check(before["actor"] == strike["side"] == 1 and strike["target"] == -1
              and strike["dest"] == 0 and game.code(strike["id"]) == code and strike["n"] == power
              and before["turn"] == after["turn"] == frames[0]["turn"], key, "Unexpected attack")
        check(damage["side"] == 0 and damage["n"] == min(power, lp(before))
              and lp(before) - damage["n"] == lp(after) == left, key, "Actual loss differs from cue")
        check(after["winner"] == (-2 if left else 1), key, "Unexpected winner")
        if not left:
            check(after["reason"] == "LP về 0" and cue[-1]["side"] == 1, key, "Wrong finish")
    return " → ".join(str(lp(frame)) for frame in frames) + " LP"


def check_heal(game, key, states):
    before, last = states[-2:]
    # The last 100 points of a lethal hit belong to overkill. Here a real
    # three-hit turn instead leaves a sliver of LP, followed by a legal heal.
    losses = [(lp(a), lp(b)) for a, b in zip(states, states[1:]) if lp(a) > lp(b)]
    check(losses == [(8000, 4900), (4900, 1800), (1800, 300)]
          and lp(before) == 300 and lp(last) == 1700 and before["actor"] == 0,
          key, "Damage before recovery")
    check([(e["kind"], e["side"], game.code(e["id"]), e["n"]) for e in last["cues"]] ==
          [("spell", 0, "MX10", 0), ("heal", 0, None, 1400)] and last["winner"] == -2,
          key, "Actual recovery")
    return "300 → 1700 LP"


def check_conflict(game, key, frames):
    before, after = frames
    a, b = (s["sides"][0] for s in frames)
    check(before["actor"] == 0 and before["chain"][-1]["verb"] == "attack"
          and a["lp"] == 2200 and b["lp"] == 0, key, "Expected a response to a lethal hit")
    for p in (a, b):
        unit = p["units"][2]
        check(not unit["hidden"] and game.code(unit["id"]) == "X4", key, "X4 must survive")
    check(a["units"][2]["shield"] and not b["units"][2]["shield"]
          and SEALS.intersection(map(game.code, a["hand"])) == SEALS - {"X4", "X6"}
          and SEALS.intersection(map(game.code, b["hand"])) == SEALS - {"X4"},
          key, "Expected five in hand plus the protected piece on the board")
    check([(e["kind"], e["side"], game.code(e["id"]), e["n"]) for e in after["cues"]] == [
        ("trap", 0, "RP5", 0), ("draw", 0, None, 0), ("attack", 1, "AE-E1", 2750),
        ("damage", 0, None, 2200), ("shield", 0, "X4", 0), ("finish", 1, None, 0),
    ] and after["winner"] == 1 and after["reason"] == "LP về 0", key, "LP loss outranks seals")
    return "6/6 · 2200 → 0 LP · seat 1 wins"


def check_seal(game, key, frames):
    winner = int(key[1])
    first, last = frames[0], frames[-1]
    finish = last["cues"][-1]
    check(last["winner"] == winner and last["reason"] == SEAL_FINISH
          and finish["kind"] == "finish" and finish["side"] == winner, key, "No seal finish")
    check(all(s["lp"] > 0 for s in last["sides"]), key, "LP finish instead of seals")

    def face(s):
        return {game.code(u["id"]) for u in s["sides"][winner]["units"] if not u["hidden"]} & SEALS

    def hand(s):
        return SEALS.intersection(map(game.code, s["sides"][0]["hand"]))

    if winner == 0:
        check(hand(last) | face(last) == SEALS, key, "Missing a visible seal")
        if len(frames) > 1:
            check(len(hand(first) | face(first)) == 5, key, "Expected five pieces before victory")

    cues = [(e["kind"], e["side"], game.code(e["id"])) for e in last["cues"]]
    if key.endswith("-deal"):
        # No command, synthetic end turn or fabricated cue. For the CPU, rely
        # on the public ruling, six masked cards and an empty field.
        check(len(frames) == 1 and last["rev"] == 0 and last["turn"] == 1
              and last["active"] == winner and not last["actions"]
              and len(last["sides"][winner]["hand"]) == 6 and not face(last)
              and [e["kind"] for e in last["cues"]] == ["turn", "draw", "standby", "phase", "finish"],
              key, "Expected the opening draw before any command")
    elif key == "p0-all-hand":
        check(len(hand(last)) == 6 and not face(last) and ("draw", 0, None) in cues, key, "Six in hand")
    elif key == "p0-face5":
        check(len(face(last)) == 5 and hand(last) == {"X1"} and ("summon", 0, "X3") in cues,
              key, "Expected five face-up seals and the last piece drawn")
    elif key == "p0-return":
        check("X1" in map(game.code, first["sides"][0]["grave"]) and "X1" in hand(last)
              and cues[:2] == [("spell", 0, "Q13"), ("return", 0, "X1")], key, "Recover from grave")
    elif key == "p1-face2":
        check(face(first) == {"X1"} and face(last) == {"X1", "X6"}
              and cues[:2] == [("summon", 1, "X6"), ("draw", 1, None)], key, "Second CPU seal")
    elif key == "p1-parry":
        check(first["chain"] and first["chain"][-1]["verb"] == "attack"
              and game.code(first["chain"][-1]["id"]) == "AE-E1"
              and "X1" in map(game.code, first["sides"][1]["grave"])
              and face(last) == face(first) | {"X1"} and "X1" not in face(first)
              and cues[:3] == [("trap", 1, "TG-18"), ("summon", 1, "X1"), ("cancel", 0, "AE-E1")],
              key, "Expected a winning CPU trap against the local attack")
    return f"seat {winner} · {SEAL_FINISH}"


def verify(game, key, case, clip, live=None):
    tape = clip["tape"]
    check(clip["key"] == key and clip["label"] == case.label and clip["step"] == case.step
          and (tape["seed"], tape["first"], len(tape["moves"])) == (case.seed, case.first, case.end)
          and tape["decks"] == [game.decks[case.home], game.decks[case.away]], key, "Unexpected setup")
    states = []
    for rev in range(case.end + 1):
        packet = game.request("review", tape=tape, step=rev)
        check(live is None or packet == live[rev], key, f"Live and review differ at {rev}")
        state = packet["state"]
        hidden = state["sides"][1]
        check(all(i == -1 for i in hidden["hand"] + hidden["extra"]), key, f"Hidden cards at {rev}")
        check(visible_art(game, state), key, f"Pending art at {rev}")
        check(state["rev"] == rev and (rev == case.end or state["winner"] == -2), key, f"Early finish at {rev}")
        states.append(state)
    check(not states[-1]["chain"], key, "Unresolved chain")
    if key in STRIKES:
        detail = check_strikes(game, key, states[case.step:])
    elif key == "heal":
        detail = check_heal(game, key, states)
    elif key == "seal-vs-lp":
        detail = check_conflict(game, key, states[case.step:])
    else:
        detail = check_seal(game, key, states[case.step:])
    print(f"{key:12} seed {case.seed:8}  rev {case.step:2}..{case.end:2}  {detail}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dll", type=Path, default=DEFAULT_DLL)
    parser.add_argument("--check", action="store_true", help="Only verify existing QA tapes")
    args = parser.parse_args()
    game = Duel(args.dll)
    clips = []
    if args.check:
        clips = json.loads(OUTPUT.read_bytes())["clips"]
        check([clip["key"] for clip in clips] == list(CASES), "cases", "Unexpected order or keys")
    for index, (key, case) in enumerate(CASES.items()):
        if args.check:
            verify(game, key, case, clips[index])
        else:
            clip, packets = record(game, key, case)
            verify(game, key, case, clip, packets)
            clips.append(clip)
    if not args.check:
        OUTPUT.parent.mkdir(exist_ok=True, parents=True)
        OUTPUT.write_bytes(encode({"clips": clips}) + b"\n")


if __name__ == "__main__":
    main()
