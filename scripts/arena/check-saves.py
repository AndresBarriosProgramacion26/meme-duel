"""Check older public replays in place, using the exact branch's Rust DLL."""
import argparse
import json
from pathlib import Path
import re
import subprocess

from showcase import ROOT, Duel, DEFAULT_DLL


def replay(game, clip):
    tape = clip["tape"]
    for step in range(len(tape["moves"]) + 1):
        current = {**tape, "moves": tape["moves"][:step]}
        live = game.request("resume", tape=current)
        watched = game.request("review", tape=tape, step=step)
        if (live != watched or live["state"]["rev"] != step or
                game.request("save") != current):
            raise ValueError(f"{clip['key']} failed at move {step}")
    return len(tape["moves"]) + 1


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("rev", nargs="*", default=["dcb8a3a", "a0a077c", "38efc41", "e3fe643", "8334bc3"])
    parser.add_argument("--dll", type=Path, default=DEFAULT_DLL)
    args = parser.parse_args()
    game = Duel(args.dll)
    total = 0
    for rev in args.rev:
        if not re.fullmatch(r"[0-9a-f]{7,40}", rev):
            parser.error("Use a commit hash from the local checkout.")
        for kind in ("tutorials", "practice", "showcase"):
            target = f"{rev}:arena/data/{kind}.json"
            content = subprocess.check_output(["git", "show", target], cwd=ROOT)
            clips = json.loads(content)["clips"]
            states = sum(replay(game, clip) for clip in clips)
            print(f"{rev} {kind} · {len(clips)} tapes · {states} positions")
            total += states
    print(f"Verified {total} positions through resume, review and save")
    data = ROOT / "arena" / "data"
    old = json.loads((data / "practice-archive.json").read_bytes())["clips"]
    current = json.loads((data / "practice.json").read_bytes())["clips"]
    seeds = {(c["key"], c["tape"]["seed"]) for c in current}
    for clip in old:
        key, tape = clip["key"], clip["tape"]
        draw = (key, tape["seed"])
        if (draw in seeds or tape["decks"][0]["id"] != key or len(clip["hints"]) != len(tape["moves"])
                or not all(clip["hints"])):
            raise ValueError(f"Invalid historic opening {draw}")
        seeds.add(draw)
    print(f"Archived guidance · {len(old)} lessons · {sum(replay(game, c) for c in old)} positions")


if __name__ == "__main__":
    main()
