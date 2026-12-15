"""Find short legal replay clips for Unity with the release Rust rules engine.

Build with cargo build --locked --release -p meme-duel-core, then run
python scripts/arena/showcase.py. Use --check to replay the saved clips only.
"""

import argparse
import ctypes
import json
import os
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DATA = ROOT / "arena" / "data"
OUTPUT = DATA / "showcase.json"
LIBRARY = {"win32": "meme_duel_core.dll", "darwin": "libmeme_duel_core.dylib"}.get(sys.platform, "libmeme_duel_core.so")
DEFAULT_DLL = ROOT / os.getenv("CARGO_TARGET_DIR", "target") / "release" / LIBRARY

# Stock decks and audited seeds. A changed deck or bot must not silently
# substitute another hand on the public shelf. The Xyz line plays second.
OPENINGS = {
    # deck, seed, bot actions before playback, setup, final action
    "fusion": ("brainrot", 80, 0, [("summon", "BR-10", 1), ("special", "BR-06", 3),
                                   ("special", "US5", 4)], ("fuse", "BR-E4", 2)),
    "synchro": ("meo", 1488, 0, [("summon", "MM-01", 1)], ("fuse", "MM-E1", 2)),
    "xyz": ("sinh-vien", 4046, 4, [("special", "PT26", 1), ("summon", "PT20", 3)], ("fuse", "CE1-SV-E1", 2)),
    "ritual": ("pokemon", 75, 0, [("summon", "PK4", 1)], ("ritual", "PK5", 2)),
    "link": ("ai-hoi", 5, 0, [("summon", "AH-04", 1)], ("fuse", "AH-E2", 5)),
}
LABELS = {
    "fusion": "Italian Brainrot",
    "synchro": "Hoàng Thượng",
    "xyz": "Đồ Án Nhóm Một Người Gánh",
    "ritual": "Magikarp Hóa Gyarados",
    "link": "Boy and Girl Texting",
    "pendulum": "Hai thang 1 và 8",
    "chain": "Chuỗi phản công",
    "reflect": "Lật kèo từ tay",
    "seal": "Vũ Công Người Brazil",
    "giant": "Mèo To Đùng",
    "black": "The Cat King",
    "boss": "Chonky Cat",
    "duel": "Phá quái ở ô chung",
    "direct": "3.050 công vào điểm gốc",
    "final": "Chốt ván với 3.200 công",
    "thumbs": "Ổn mà :)",
    "duo": "Swole Doge và Cheems",
    "trophy": "Buông Xuôi",
    "silverback": "Bombardiro Crocodilo",
}
SEALS = {f"X{i}" for i in range(1, 7)}
SEAL_FINISH = "Đủ 6 mảnh Phong Ấn"
PENDING = {code for code, meta in json.loads((DATA / "illustrations.json").read_bytes()).items()
           if meta["mode"] == "pending"}
FEATURED = {code for code, row in json.loads((DATA / "meme-review.json").read_bytes()).items()
            if row["status"] == "confirmed" and row["art"] == "match"} - PENDING


def encode(data):
    return json.dumps(data, ensure_ascii=False, separators=(",", ":")).encode("utf-8")


class Duel:
    """Drive the same UTF-8 interface as the game. Never construct or edit moves."""

    def __init__(self, path):
        self.dll = ctypes.CDLL(str(path.resolve()))
        self.dll.md_request.argtypes = [ctypes.c_char_p]
        # Keep the owned pointer, not a Python copy that cannot be freed.
        self.dll.md_request.restype = ctypes.c_void_p
        self.dll.md_release.argtypes = [ctypes.c_void_p]
        self.dll.md_release.restype = None
        catalog = self.request("library")
        self.cards = catalog["cards"]
        self.decks = {d["id"]: d for d in catalog["decks"]}
        expected = json.loads((DATA / "presets.json").read_text(encoding="utf-8"))["decks"]
        if catalog["decks"] != expected:
            raise ValueError("The DLL uses different presets. Rebuild meme-duel-core.")

    def request(self, op, **fields):
        ptr = self.dll.md_request(encode({"op": op, **fields}))
        if not ptr:
            raise MemoryError("md_request returned null")
        try:
            data = json.loads(ctypes.string_at(ptr))
        finally:
            self.dll.md_release(ptr)
        if "error" in data:
            raise RuntimeError(f"{op} failed: {data['error']}")
        return data

    def code(self, idx):
        return self.cards[idx]["original"]["code"] if idx >= 0 else None

    @property
    def state(self):
        return self.packet["state"]

    def start(self, home, seed, away="meo", first=0):
        self.packet = self.request("start", home=home, away=away, seed=seed, first=first)

    def advance(self, verb=None, code=None, dest=None):
        """Pick a legal move by its visible source, or use the engine's suggestion."""
        state = self.state
        if state["winner"] != -2:
            return False
        if state["actor"] == 1:
            if verb:
                return False
            self.packet = self.request("bot", rev=state["rev"], level=1)
            return True
        index = self.packet["hint"]
        if verb:
            index = next((
                i for i, action in enumerate(state["actions"])
                if action["verb"] == verb and not action["guard"]
                and (code is None or self.code(self.packet["source"][i]) == code)
                and (dest is None or action["to"] == dest)
            ), -1)
        if index < 0:
            return False
        self.packet = self.request("play", rev=state["rev"], index=index)
        return True

    def capture(self, key, step=0):
        return {"key": key, "label": LABELS[key], "step": step, "tape": self.request("save")}


def opening(game, key):
    home, seed, step, setup, last = OPENINGS[key]
    game.start(home, seed, "ai-hoi" if home == "meo" else "meo", first=int(step > 0))
    for _ in range(step):
        if game.state["actor"] != 1 or not game.advance():
            raise ValueError(f"{key} opening changed before replay")
    for action in [*setup, last]:
        if not game.advance(*action):
            raise ValueError(f"Missing action {action} for {key}")
    return game.capture(key, step)


def pendulum(game):
    for seed in range(2048):
        game.start("dau-do", seed)
        if pending_view(game, game.state):
            continue
        if (game.advance("scale", "DD3", 0) and game.advance("scale", "DD4", 4)
                and game.advance("pendulum", dest=1) and game.advance("pendulum", dest=3)):
            return game.capture("pendulum")
    raise ValueError("No opening with two successful Pendulum summons")


def chain(game):
    # The fourth response resolves the full stack on the same revision.
    game.start("brainrot", 2178, "ai-hoi")
    if not game.advance("set", "BR-17", 2) or not game.advance("end"):
        raise ValueError("Cannot set up the chain")
    for _ in range(13):
        if not game.advance():
            raise ValueError("Chain interrupted before the counter")
    if not (game.advance("summon", "BR-01", 2) and game.advance()
            and game.advance("trigger", "BR-17") and game.advance()):
        raise ValueError("Missing response in the four-link chain")
    return game.capture("chain", 15)


def exposed_codes(game, state):
    """Faces, materials and action sources. Face-down extra lists are opt-in."""
    exposed = set()
    for event in state["chain"] + state["cues"]:
        ids = [event["id"]] + [p["id"] for p in event.get("paid", [])]
        exposed.update(game.code(i) for i in ids if i >= 0)
    for side in state["sides"]:
        visible = [u["id"] for u in side["units"] + side["supports"] if not u["hidden"] or u.get("exposed")]
        materials = [idx for u in side["units"] for idx in u["overlay"]]
        ids = side["hand"] + visible + materials + [side["ground"]] + side["grave"] + side["out"] + side["high"]
        exposed.update(game.code(i) for i in ids if i >= 0)
    return exposed


def pending_view(game, state):
    """Training scenarios require a picture. Showcase verification also checks its identity."""
    return not PENDING.isdisjoint(exposed_codes(game, state))


def reflect(game):
    for seed in range(512):
        game.start("lat-keo", seed)
        if "LK-02" not in map(game.code, game.state["sides"][0]["hand"]):
            continue
        game.advance("end")
        while game.state["actor"] == 1 and game.advance():
            pass
        if pending_view(game, game.state):
            continue
        start = game.state["rev"] - 1
        if game.advance("hand", "LK-02") and any(
            e["kind"] == "damage" and e["n"] == 1200 for e in game.state["cues"]
        ):
            return game.capture("reflect", start)
    raise ValueError("No direct hit reflected from hand")


def seal(game):
    for seed in range(20000):
        game.start("phong-an", seed)
        hand = list(map(game.code, game.state["sides"][0]["hand"]))
        pieces = [c for c in hand if c in SEALS]
        if len(pieces) < 4:
            continue
        game.advance("summon", pieces.pop(), 1)
        if game.state["winner"] != 0:
            if not (game.advance("cast", "TG-16") or game.advance("cast", "SV-14")):
                continue
            game.advance("summon", pieces.pop(), 3)
        if game.state["winner"] == 0 and game.state["reason"] == SEAL_FINISH:
            return game.capture("seal")
    raise ValueError("No six-seal finish")


# Reproducible moments from real games. Keep every earlier input in the replay
# even though the archive opens directly on the advertised move.
MOMENTS = {
    # key: (seed, revision before action, optional alternative monster and slot)
    "giant": (367, 2, "MM-E4", 0),
    "black": (656, 2, "MM-E2", 0),
    "boss": (88, 47, "CE1-MM-E1", 0),
    "duel": (88, 21, None, 0),
    "direct": (5351, 32, None, 0),
    "final": (1549, 37, None, 0),
}


def moment(game, key):
    seed, step, host, dest = MOMENTS[key]
    game.start("meo", seed, "ai-hoi")
    for _ in range(step):
        if not game.advance():
            raise ValueError(f"Game ended before {key}")
    if not (game.advance("fuse", host, dest) if host else game.advance()):
        raise ValueError(f"No {key} at {step}")
    return game.capture(key, step)


# An ordinary summon and a special arrival keep both faces in the same shot.
PORTRAITS = {
    "thumbs": ("toang", 53, [("summon", "TG-08", 1), ("fuse", "TG-E3", 2)]),
    "duo": ("hoi-ae", 155, [("summon", "Q15", 1), ("special", "Q16", 3)]),
    "trophy": ("dau-do", 18, [("scale", "DD9", 0), ("scale", "DD2", 4), ("pendulum", "DD23", 2)]),
    "silverback": ("brainrot", 3902, [("summon", "BR-03", 1), ("special", "BR-06", 3), ("summon", "BR-02", 2)]),
}


def portrait(game, key):
    deck, seed, moves = PORTRAITS[key]
    game.start(deck, seed)
    for move in moves:
        if not game.advance(*move):
            raise ValueError(f"Missing action {move} for {key}")
    return game.capture(key)


def verify(game, clip):
    """Ask Rust to replay every displayed revision and check the actual final cue."""
    key, tape, step = clip["key"], clip["tape"], clip["step"]
    end = len(tape["moves"])
    if not 0 <= step < end or len(tape["decks"]) != 2:
        raise ValueError(f"Bad clip range or decks for {key}")
    if any(game.decks.get(d["id"]) != d for d in tape["decks"]):
        raise ValueError(f"Non-stock deck in {key}")
    # Audit earlier setup too, even when playback starts at a later revision.
    all_frames = [game.request("review", tape=tape, step=k)["state"] for k in range(end + 1)]
    frames = all_frames[step:]
    seen = set()
    if clip["label"] != LABELS[key]:
        raise ValueError(f"{key} title out of sync")
    for rev, frame in enumerate(all_frames):
        seen.update(exposed_codes(game, frame))
        if missing := seen - FEATURED:
            raise ValueError(f"{key} rev {rev} shows unverified memes or illustrations {sorted(missing)}")
    last = frames[-1]
    cues = last["cues"]
    kinds = {e["kind"] for e in cues}
    home = last["sides"][0]
    if key in OPENINGS:
        deck, seed, expected, setup, (verb, code, dest) = OPENINGS[key]
        if (tape["decks"][0]["id"] != deck or tape["seed"] != seed or step != expected
                or len(frames) != len(setup) + 2):
            raise ValueError(f"Changed {key} opener")
        kind = "summon" if key == "ritual" else "extra"
        unit = home["units"][dest]
        ok = (tape["moves"][-1]["verb"] == verb and game.code(unit["id"]) == code
              and game.cards[unit["id"]]["style"] == key
              and any(e["kind"] == kind and e["id"] == unit["id"] for e in cues))
        if key == "fusion":
            ok = ok and any(e["kind"] == kind and len(e.get("paid", [])) == 4 for e in cues)
        if key == "synchro":
            ok = ok and any(game.code(p["id"]) == "MM-03" for e in cues for p in e.get("paid", []))
        if key == "xyz":
            ok = ok and set(map(game.code, unit["overlay"])) == {"PT26", "PT20"}
        if key == "ritual":
            ok = ok and any(e["kind"] == "spell" and game.code(e["id"]) == "PK13" for e in cues)
            ok = ok and any(e.get("entry") == verb and
                            [(game.code(p["id"]), p["slot"]) for p in e["paid"]] == [("PK4", 1)]
                            for e in cues)
    elif key in PORTRAITS:
        deck, seed, actions = PORTRAITS[key]
        verb, code, dest = actions[-1]
        ident = home["units"][dest]["id"]
        ok = (tape["decks"][0]["id"] == deck and tape["seed"] == seed and game.code(ident) == code
              and any(e.get("entry") == verb and e["id"] == ident and e["slot"] == dest
                      and len(e.get("paid", [])) == (0 if verb in ("pendulum", "special") else 2) for e in cues))
        if key == "duo":
            ok = ok and game.code(home["units"][1]["id"]) == "Q15" and len(frames) == 3
    elif key in MOMENTS:
        _, _, host, dest = MOMENTS[key]
        if host:
            ok = ("extra" in kinds and game.code(home["units"][dest]["id"]) == host and
                  PENDING.isdisjoint(map(game.code, frames[0]["sides"][0]["hand"])))
        else:
            strike = next(e for e in cues if e["kind"] == "attack")
            hero = {"duel": "MM-03", "direct": "CE1-MM-E1", "final": "LC1"}[key]
            ok = strike["side"] == 0 and game.code(strike["id"]) == hero and "damage" in kinds
            if key == "duel":
                ok = ok and strike["target"] >= 5 and "break" in kinds
            elif key == "direct":
                ok = ok and strike["target"] < 0 and strike["n"] == 3050 and last["winner"] == -2
            else:
                ok = ok and strike["target"] < 0 and strike["n"] == 3200 and "finish" in kinds and last["winner"] == 0
    elif key == "pendulum":
        scales = [e["n"] for f in frames for e in f["cues"] if e["kind"] == "scale"]
        ok = (scales == [1, 8] and "summon" in kinds and
              [a["verb"] for a in tape["moves"][-2:]] == ["pendulum", "pendulum"])
    elif key == "chain":
        ok = ([len(f["chain"]) for f in frames] == [0, 1, 2, 3, 0] and "cancel" in kinds
              and [game.code(e["id"]) for e in frames[-2]["chain"]] == ["BR-01", "TN15", "BR-17"]
              and any(e["kind"] == "trap" and game.code(e["id"]) == "CP20" for e in cues)
              and any(e["kind"] == "cancel" and game.code(e["id"]) == "BR-17" for e in cues)
              and [e["n"] for e in cues if e["kind"] == "damage" and e["side"] == 0] == [300, 600])
    elif key == "reflect":
        ok = (tape["moves"][-1]["verb"] == "hand" and "cancel" in kinds
              and any(e["kind"] == "trap" and game.code(e["id"]) == "LK-02" for e in cues)
              and any(e["kind"] == "damage" and e["side"] == 1 and e["n"] == 1200 for e in cues))
    else:
        shown = home["hand"] + [u["id"] for u in home["units"] if not u["hidden"]]
        # Six pieces in the final frame alone cannot prove the cause of victory.
        ok = (last["winner"] == 0 and last["reason"] == SEAL_FINISH
              and any(e["kind"] == "finish" and e["side"] == 0 for e in cues)
              and SEALS.issubset(map(game.code, shown)))
    if not ok or last["chain"] or last["rev"] != end:
        raise ValueError(f"{key} did not resolve as advertised")
    print(f"{key:10} seed {tape['seed']:5}  rev {step:2}..{end:2}  {', '.join(e['kind'] for e in cues)}")
    return seen, len(all_frames), len(frames)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dll", type=Path, default=DEFAULT_DLL)
    parser.add_argument("--check", action="store_true", help="Verify the committed clips without editing")
    args = parser.parse_args()
    game = Duel(args.dll)
    if args.check:
        bundle = json.loads(OUTPUT.read_bytes())
    else:
        clips = [opening(game, key) for key in OPENINGS]
        clips.extend([pendulum(game), chain(game), reflect(game), seal(game)])
        clips.extend(moment(game, key) for key in MOMENTS)
        clips.extend(portrait(game, key) for key in PORTRAITS)
        bundle = {"clips": clips}
    if [clip["key"] for clip in bundle["clips"]] != list(LABELS):
        raise ValueError("Unexpected showcase keys or order")
    seen = set()
    scanned = displayed = 0
    for clip in bundle["clips"]:
        faces, total, visible = verify(game, clip)
        seen.update(faces)
        scanned += total
        displayed += visible
    print(f"Verified {len(seen)} distinct prints in {scanned} positions ({displayed} from scene entry points).")
    if not args.check:
        OUTPUT.write_bytes(encode(bundle) + b"\n")


if __name__ == "__main__":
    main()
