"""Verify the first post-minigame checkpoint, including deliberately shortened trials."""
import csv
import hashlib
import struct
import sys
from pathlib import Path


def transition(profile):
    log, = (profile / "Diagnostics").glob("*.csv")
    with log.open(encoding="utf-8-sig") as stream:
        rows = list(csv.DictReader(stream, delimiter=";"))
    result = next(i for i, row in enumerate(rows) if row["Scene"] == "84")
    turn = int(rows[result]["Tour"])
    target = str(turn + 1)
    end = next((i for i in range(result+1, len(rows)) if rows[i]["Tour"] == target), None)
    if end is None:
        raise ValueError(f"{log}: no turn {target} after results ({rows[-1]['Etat']})")
    board = int(rows[end]["Scene"]) - 89
    assert 0 <= board < 6
    path, = profile.glob(f"Tours*/*-P{board+1}-T{turn+1:02}.mp4turn")
    raw = path.read_bytes()
    assert hashlib.sha256(raw[32:]).digest() == raw[:32]
    assert struct.unpack_from("<3I", raw, 32) == (3, board, turn+1)
    assert raw[512:516] == b"MP4S"
    trace = [(r["Image"], r["Scene"], r["Tour"]) for r in rows[result:end+1]]
    return trace, raw[32:512]


for folder in map(Path, sys.argv[1:]):
    host = transition(folder / "0/profile")
    guest = transition(folder / "1/profile")
    assert host == guest, f"{folder}: transition or checkpoint differs"
    print("PASS", folder.name, host[0][-1], hashlib.sha256(host[1]).hexdigest()[:12])
