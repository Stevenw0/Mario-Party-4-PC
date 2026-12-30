"""Check THP presentation logs. Times measure mixer consumption, not speaker latency."""
import csv
from itertools import groupby
from pathlib import Path
import statistics
import sys


def check(root):
    for folder in ("avEN2", "avFR2", "avDE", "avES", "avIT", "filmA", "filmB", "filmC"):
        expected = {
            "filmA": ["endmov_"+i+"0" for i in ("ma", "lu", "pe", "yo")],
            "filmB": ["endmov_"+i+"0" for i in ("wa", "do", "da", "wl")],
            "filmC": ["opmov_s00", "opmov_c00", "stmov_a00"],
        }.get(folder, ["opmov_a00"])
        with (root/folder/"av.csv").open() as stream:
            rows = list(csv.reader(stream))
        seen = []
        for name, group in groupby(rows, lambda row: Path(row[-1]).stem):
            if name not in expected:
                continue
            seen.append(name)
            clip = list(group)
            total = int(clip[0][4])
            frames = [int(row[1]) for row in clip]
            if frames[0] != 0 or frames[-1] != total-1 or frames != sorted(frames):
                raise ValueError(f"{folder} {name} incomplete or out of order")
            # Ignore the fade after the final frame. THP audio is mixed at 32 kHz.
            errors = [int(r[2])/32 - int(r[1])*1000/float(r[3])
                      for r in clip if int(r[1]) < total-1]
            peak = max(map(abs, errors))
            print(folder, name, total, "skipped", total-len(set(frames)),
                  "median/peak/end ms", *(round(x, 1) for x in
                  (statistics.median(errors), peak, errors[-1])))
            if peak > 2000/float(clip[0][3]):
                raise ValueError(f"{folder} {name} exceeds two frames")
        if seen != expected:
            raise ValueError(f"{folder} unexpected film sequence {seen}")


if __name__ == "__main__":
    check(Path(sys.argv[1]))
