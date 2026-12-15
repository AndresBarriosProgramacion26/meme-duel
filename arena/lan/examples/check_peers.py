"""Launch two separate lan_peer processes on loopback, one pair at a time."""
import argparse
from concurrent.futures import ThreadPoolExecutor
import json
import math
from pathlib import Path
import statistics
import subprocess
from tempfile import TemporaryDirectory
import time


def launch(executable, *args):
    return subprocess.Popen(
        [str(executable), *args],
        stdin=subprocess.PIPE,
        stdout=subprocess.PIPE,
        stderr=subprocess.PIPE,
        creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0),
    )


def collect(child, data=None):
    output, _ = child.communicate(input=data, timeout=70)
    if child.returncode:
        raise RuntimeError(f"peer exited with status {child.returncode}")
    records = [json.loads(line) for line in output.splitlines() if line]
    if not records or records[-1]["kind"] != "complete":
        raise RuntimeError("no final observation")
    return [r for r in records if r["kind"] == "step"], records[-1]


def duel(executable, first, second, interrupt, directory):
    host = guest = None
    try:
        path = directory / "invite.txt"
        host = launch(executable, "host", "127.0.0.1", "0", first, str(path),
                      *(["9"] if interrupt else []))
        deadline = time.monotonic() + 8
        while not path.exists() or not path.read_bytes().endswith(b"\n"):
            if time.monotonic() >= deadline or host.poll() is not None:
                raise RuntimeError("no invitation")
            time.sleep(0.01)
        guest = launch(executable, "join", second, *(["1"] if interrupt else []))
        with ThreadPoolExecutor(max_workers=2) as threads:
            h = threads.submit(collect, host)
            g = threads.submit(collect, guest, path.read_bytes())
            left, a = h.result()
            right, b = g.result()
        if path.exists():
            raise RuntimeError("invitation still exists after joining")
        if any(a[k] != b[k] for k in ("moves", "trace", "winner", "reconnects")):
            raise RuntimeError("final public results differ")
        for seat, steps in enumerate((left, right)):
            if any(row["seat"] != seat for row in steps):
                raise RuntimeError("unexpected seat")
            if [r["rev"] for r in steps if not r["resumed"]] != list(range(a["moves"] + 1)):
                raise RuntimeError("revision gap")
        def trace(steps):
            return [(r["rev"], r["resumed"], r["hash"]) for r in steps]
        if trace(left) != trace(right):
            raise RuntimeError("public step hashes differ")
        return a["moves"], a["reconnects"], len(left), [
            row["ackMs"] for row in right if row["ackMs"] is not None
        ]
    finally:
        for child in (host, guest):
            if child and child.poll() is None:
                child.terminate()
                child.wait(timeout=5)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("executable", type=Path, help="trusted local lan_peer executable")
    parser.add_argument("--limit", type=int, help="first N matches only")
    args = parser.parse_args()
    peer = args.executable.resolve(strict=True)
    source = Path(__file__).resolve().parents[2] / "data" / "presets.json"
    decks = [d["id"] for d in json.loads(source.read_text("utf-8"))["decks"]]
    if args.limit is not None and not 1 <= args.limit <= len(decks):
        parser.error("limit outside preset count")
    moves = reconnects = states = 0
    samples = []
    for i, first in enumerate(decks[:args.limit]):
        with TemporaryDirectory(prefix="meme-lan-") as directory:
            n, joins, rows, ms = duel(peer, first, decks[(i + 7) % len(decks)],
                                      i % 4 == 0, Path(directory))
        moves += n
        reconnects += joins
        states += rows
        samples.extend(ms)
    samples.sort()
    print(json.dumps({
        "games": args.limit or len(decks), "moves": moves, "reconnects": reconnects,
        "matchingStepsPerSeat": states, "guestMoves": len(samples),
        "guestMedianMs": round(statistics.median(samples), 3),
        "guestP95Ms": round(samples[math.ceil(len(samples) * 0.95) - 1], 3),
        "guestMaxMs": round(samples[-1], 3),
    }, indent=2))


if __name__ == "__main__":
    main()
