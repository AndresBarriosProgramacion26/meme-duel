"""Local C ABI timing. Never prints the invitation, events or private hands."""
import argparse
import ctypes as c
import json
import math
from pathlib import Path
import statistics
import time


def load(path):
    dll = c.CDLL(str(path.resolve(strict=True)))
    for name, result, args in (
        ("open", c.c_uint32, [c.c_char_p]),
        ("poll", c.c_void_p, [c.c_uint32]),
        ("send", c.c_int32, [c.c_uint32, c.c_char_p]),
        ("release", None, [c.c_void_p]),
        ("close", None, [c.c_uint32]),
        ("running", c.c_uint32, []),
    ):
        fn = getattr(dll, "lan_" + name)
        fn.restype = result
        fn.argtypes = args
    return dll


def receive(dll, handle, kind):
    deadline = time.perf_counter() + 6
    while time.perf_counter() < deadline:
        raw = dll.lan_poll(handle)
        if not raw:
            time.sleep(0.001)
            continue
        try:
            event = json.loads(c.string_at(raw))
        finally:
            dll.lan_release(raw)
        if event["kind"] == "ping" and kind != "ping":
            continue
        if event["kind"] != kind:
            raise RuntimeError("unexpected event while waiting for " + kind)
        return event
    raise TimeoutError("waiting for " + kind)


def elapsed_ms(start):
    return (time.perf_counter() - start) * 1000


def run(dll, stats, idle=False):
    host = guest = 0
    try:
        host = dll.lan_open(b'{"op":"host","ip":"127.0.0.1","first":0,"deck":"meo"}')
        invite = receive(dll, host, "hosting")["invite"]
        join = json.dumps({"op": "join", "invite": invite, "deck": "ai-hoi"}).encode()
        start = time.perf_counter()
        guest = dll.lan_open(join)
        receive(dll, host, "state")
        initial = receive(dll, guest, "state")
        if idle:
            heartbeats = [[], []]
            cpu = time.process_time()
            for _ in range(3):
                time.sleep(4.25)
                for index, handle in enumerate((host, guest)):
                    heartbeats[index].append(receive(dll, handle, "ping")["ms"])
            stats["idleCpuMs"] = round(1000 * (time.process_time() - cpu), 3)
            stats["pingMs"] = heartbeats
            return
        stats["join"].append(elapsed_ms(start))
        for n in range(55):
            start = time.perf_counter()
            if dll.lan_send(guest, b'{"op":"sync"}') != 1:
                raise RuntimeError("could not queue sync")
            current = receive(dll, guest, "state")
            ms = elapsed_ms(start)
            if current != initial or current["packet"]["state"]["rev"] != 0:
                raise RuntimeError("unexpected change in the guest view")
            if n >= 5:
                stats["sync"].append(ms)
    finally:
        dll.lan_close(guest)
        dll.lan_close(host)
        deadline = time.perf_counter() + 2
        while dll.lan_running():
            if time.perf_counter() > deadline:
                raise TimeoutError("worker still running")
            time.sleep(0.005)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("before", type=Path, help="trusted local LAN library")
    parser.add_argument("after", type=Path, nargs="?", help="optional comparison build")
    parser.add_argument("--idle", action="store_true", help="sample three heartbeat intervals")
    args = parser.parse_args()
    builds = {"A": load(args.before)}
    if args.after:
        builds["B"] = load(args.after)
    result = {name: {"join": [], "sync": []} for name in builds}
    for name in "ABBABAAB":
        if name in builds:
            run(builds[name], result[name])
    for name, dll in builds.items():
        stats = result[name]
        if args.idle:
            run(dll, stats, idle=True)
        ms = sorted(stats.pop("sync"))
        stats["joinMedianMs"] = round(statistics.median(stats.pop("join")), 3)
        stats["samples"] = len(ms)
        stats["syncMedianMs"] = round(statistics.median(ms), 3)
        for label, q in (("p95Ms", 0.95), ("p99Ms", 0.99), ("maxMs", 1)):
            stats[label] = round(ms[math.ceil(len(ms) * q) - 1], 3)
    print(json.dumps(result, indent=2))


if __name__ == "__main__":
    main()
