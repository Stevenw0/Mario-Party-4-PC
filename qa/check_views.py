"""Compare scene transitions on both clients and across repeated runs."""
import re
import sys
from pathlib import Path


def timeline(path, scene):
    log = (Path(path) / "test.log").read_bytes()
    rows = re.findall(rb"^END PC(\d+) (\d+) (\d+) +([^\r\n]*)", log, re.M)
    if len(rows) != 2 or {r[0] for r in rows} != {b"0", b"1"}:
        raise ValueError(f"{path} · deux résultats attendus")
    results = set()
    for _, frames, peak, trace in rows:
        transitions = tuple((int(f), int(s)) for f, s in re.findall(rb"(\d+)/(\d+)", trace))
        if not transitions or scene not in dict(transitions).values() or transitions[-1][1] != 1:
            raise ValueError(f"{path} · scène {scene} ou retour absent")
        results.add((int(frames), transitions))
    if len(results) != 1:
        raise ValueError(f"{path} · divergence entre clients")
    return results.pop()


if __name__ == "__main__":
    if len(sys.argv) < 4:
        sys.exit("check_views.py SCENE DOSSIER1 DOSSIER2 [DOSSIER...]")
    runs = {timeline(path, int(sys.argv[1])) for path in sys.argv[2:]}
    if len(runs) != 1:
        sys.exit("Les transitions varient entre les essais")
    print("PASS", runs.pop())
