"""Compare completed sessions on one board, after two warmup turns."""
import argparse
import csv
from pathlib import Path
from statistics import median


def measure(path, board):
    with path.open(encoding="utf-8-sig") as src:
        rows = list(csv.DictReader(src, delimiter=";"))
    if not rows or rows[-1]["Etat"] != "fin":
        raise ValueError(f"{path.name} · session incomplète")
    groups = {}
    for row in rows:
        turn = int(row["Tour"])
        if int(row["Scene"]) == board and turn > 2 and row["Etat"] == "mesure":
            groups.setdefault(turn, []).append(int(row["Prive_Mio"]))
    if len(groups) < 3 or sorted(groups) != list(range(3, int(rows[-1]["Tour"])+1)):
        raise ValueError(f"{path.name} · au moins trois tours consécutifs après échauffement requis")
    values = [median(groups[t]) for t in sorted(groups)]
    steps = [b-a for a,b in zip(values, values[1:])]
    return values, max(int(row["Pic_Mio"]) for row in rows), steps


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("board", type=int)
    parser.add_argument("logs", nargs="+", type=Path)
    parser.add_argument("--baseline", nargs="+", type=Path)
    args = parser.parse_args()
    base = [measure(path,args.board) for path in args.baseline or []]
    if base:
        if len(base)<2:
            parser.error("Deux références ou plus sont nécessaires")
        if len({len(v) for v,_,_ in base}) != 1:
            parser.error("Les références doivent couvrir le même nombre de tours")
        peak = max(p for _,p,_ in base)
        slope = max(median(s) for _,_,s in base)
        print(f"Référence · pic {peak} Mio · pente médiane maximale {slope} Mio/tour")
    warnings = 0
    for i,path in enumerate(args.logs):
        values,p,steps = measure(path,args.board)
        if base and len(values) != len(base[0][0]):
            parser.error("Les durées des essais et des références diffèrent")
        trend = "hausse continue" if min(steps)>0 else "variable ou stable"
        flag = ""
        if base and (p>peak or median(steps)>slope):
            flag = " · hors référence"
            warnings += 1
        print(f"{i+1} · T3+ {values} · pic {p} · {median(steps)} Mio/tour · {trend}{flag}")
    return int(warnings>0)


if __name__ == "__main__":
    raise SystemExit(main())
