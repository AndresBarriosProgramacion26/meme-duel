"""Play the eight fixed H + Enter lines against the same DLL as the desktop game.

Each player move has to be both legal and explained using previously accessible
cards. The opponent is always called live. Comparing an independently reviewed
prefix catches divergence as soon as it happens, including changes to public VFX.
"""

import argparse
import json
import re
import unicodedata
from pathlib import Path

from showcase import DATA, DEFAULT_DLL, FEATURED, ROOT, Duel, exposed_codes

CAMPAIGN = ROOT / "unity/MemeDuel/Assets/Resources/Season.json"
CARD_CODE = re.compile(r"(?<![\w-])(?=[A-Z0-9-]*\d)[A-Z]+[A-Z0-9-]+(?![\w-])")


def check(ok, where, detail):
    if not ok:
        raise ValueError(f"{where} · {detail}")


def visible(state, history):
    """Prints shown on the main screen. Hidden information must never be used to check a clue."""
    shown = [item["id"] for item in (*state["chain"], *state["cues"])]
    for seat, p in enumerate(state["sides"]):
        shown += p["hand"] + p["grave"][-1:] + p["high"][-1:] + [p["ground"]]
        history.update(p["grave"] + p["out"] + p["high"])
        if seat == 0:
            history.update(p["extra"])
        for u in p["units"]:
            if not u["hidden"]:
                shown.append(u["id"])
            if seat == 0:
                history.add(u["id"])
            history.update(u["overlay"])
        for b in p["supports"]:
            if not b["hidden"] or b["exposed"]:
                shown.append(b["id"])
            if seat == 0:
                history.add(b["id"])
    history.update(shown)


def verify_line(game, nth, scene, line, unique, exposed):
    key = f"chapter{nth}"
    tape = line["tape"]
    moves = tape["moves"]
    level = 0 if nth < 3 else 1
    check(line["key"] == key and scene["title"] == line["label"] and line["step"] == 0, key, "wrong scene")
    check(len(scene["echo"]) == 2 and all(scene["echo"]) and scene["a"] != scene["b"], key, "missing choice")
    check(level == line["level"] and len(line["hints"]) == len(moves), key, "bad lesson setup")
    game.start("meo", scene["seed"], scene["away"])
    check(game.request("save") == {**tape, "moves": []}, key, "initial deck, version, seed or player changed")
    history = set()
    clues = 0
    for rev in range(len(moves) + 1):
        where = f"{key} / {rev}"
        state = game.state
        check(state["rev"] == rev, where, "wrong revision")
        check(game.request("review", tape=tape, step=rev) == game.packet, where, "live and replay diverge")
        enemy = state["sides"][1]
        check(all(c == -1 for c in enemy["hand"]), where, "opponent hand visible")
        check(all(not u["hidden"] or u["id"] < 0 for u in enemy["units"]), where, "face-down unit visible")
        check(all(not b["hidden"] or b["exposed"] or b["id"] < 0 for b in enemy["supports"]),
              where, "concealed support visible")
        visible(state, history)
        # The lesson must be able to play from start to finish using only
        # matched meme art. Include paid materials and briefly visible cues.
        faces = exposed_codes(game, state)
        if missing := faces - FEATURED:
            raise ValueError(f"{where} · unverified illustration {sorted(missing)}")
        exposed.update(faces)
        if rev == len(moves):
            break
        check(state["winner"] == -2, where, "premature result")
        clue = line["hints"][rev]
        if state["actor"] == 1:
            check(clue == "", where, "clue during AI action")
            game.packet = game.request("bot", level=level, rev=rev)
        else:
            check(clue and clue == clue.strip() and len(clue) <= 128 and clue not in unique and
                  clue == unicodedata.normalize("NFC", clue), where, "duplicate or poorly sized clue")
            unique.add(clue)
            clues += 1
            check(moves[rev] in state["actions"], where, "player action unavailable")
            index = state["actions"].index(moves[rev])
            history.update([game.packet["source"][index], game.packet["via"][index]])
            codes = {game.code(i) for i in history if i >= 0}
            names = [game.cards[i]["original"]["name"] for i in history if i >= 0]
            unknown = [s for s in CARD_CODE.findall(clue) if s not in codes and
                       not any(s in name and name in clue for name in names)]
            check(not unknown, where, f"clue names unknown cards {unknown}")
            game.packet = game.request("play", index=index, rev=rev)
        if rev == len(moves) // 2:
            partial = game.request("save")
            check(game.request("resume", tape=partial) == game.packet, where, "changed on resume")
    check(game.state["winner"] == 0 and game.request("save") == tape, key, "did not reproduce victory")
    print(f"{key} seed {scene['seed']:4}  player {clues:2}  bot {len(moves)-clues:2}  turns {state['turn']}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dll", type=Path, default=DEFAULT_DLL)
    args = parser.parse_args()
    game = Duel(args.dll)
    lines = json.loads((DATA / "tutorials.json").read_bytes())["clips"]
    scenes = json.loads(CAMPAIGN.read_bytes())["episodes"]
    check(len(lines) == len(scenes) == 8, "campaign", "expected eight episodes")
    unique, exposed = set(), set()
    for n, (scene, line) in enumerate(zip(scenes, lines), 1):
        verify_line(game, n, scene, line, unique, exposed)
    total = sum(len(line["tape"]["moves"]) for line in lines)
    print(f"{len(lines)} wins, {len(unique)} clues, {total-len(unique)} live bot moves, {total+len(lines)} snapshots, {len(exposed)} verified card faces")


if __name__ == "__main__":
    main()
