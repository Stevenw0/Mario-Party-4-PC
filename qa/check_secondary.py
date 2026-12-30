"""Audit secondary menu traces without including local captures in the repository."""
import csv
import json
from itertools import groupby
from pathlib import Path
import argparse

ROUTES = {
    0: ("story-board-win",80,0), 1: ("story-board-loss",80,1),
    2: ("story-mg-loss",80,2), 3: ("story-mg-win",80,2),
    10: ("bowser-board-win",77,1), 11: ("bowser-board-loss",77,2),
    12: ("bowser-mg-loss",77,3), 13: ("bowser-mg-win",77,3),
    20: ("board-awards",78,0), 21: ("board-details",78,1),
    22: ("extra-entry",70,5), 23: ("story-board-select",70,10),
}


def inspect(folder, route, expected, variant):
    window, factor = {"A":("1280x720",4/3), "B":("1280x800",1.2), "C":("640x480",1)}[variant]
    cfg = json.loads((folder/"profile/config.json").read_text())
    eu = "(Europe" in cfg["backend.isoPath"]
    if eu != (variant=="B") or (eu and cfg["game.language"] != 2):
        raise ValueError(f"{folder} incorrect region or language")
    frames = [line.split() for line in (folder/"view.log").read_text().splitlines()]
    groups = [(key,list(rows)) for key,rows in groupby(frames,lambda row:(int(row[0]),int(row[-1])))]
    if [g[0] for g in groups] != expected:
        raise ValueError(f"{folder} incorrect navigation")
    for (scene,phase),rows in groups:
        captures = set()
        for row in rows:
            if abs(float(row[2])-factor)>1e-6 or row[8] != "0":
                raise ValueError(f"{folder} unexpected framing {row}")
            path = folder / f"scene-{scene}-{int(row[1]):05}.rgb565"
            if path.exists() and path.stat().st_size==640*480*2:
                captures.add(path)
        # Re-entering the same overlay reuses its frame numbers in the capture harness.
        if not captures:
            raise ValueError(f"{folder} missing captures")
        ref = sorted(captures)[len(captures)//2]
        yield ["Europe" if eu else "USA","French" if eu else "English",window,
               "4:3" if variant=="C" else "Auto","n/a",route,scene,round(factor,6),
               len(captures),"geometry-checked",phase,int(ref.stem.split("-")[-1]),
               folder.name+"/"+ref.name,"sampled"]


def check(root):
    for v in "ABC":
        for key,(route,scene,phase) in ROUTES.items():
            name = "stage" if key==21 else "theatre"
            yield from inspect(root/f"{name}{v}{key}",route,[(scene,phase)],v)
        pause = root/f"pause3{v}"
        if int((pause/"resumed.txt").read_text()) <= int((pause/"paused.txt").read_text()):
            raise ValueError(f"{pause} no resume")
        yield from inspect(pause,"pause-resume",[(89,0)],v)
        practice = root/f"practice{v}"
        if not int((practice/"practice.txt").read_text().split()[1]):
            raise ValueError(f"{practice} no practice flag")
        yield from inspect(practice,"practice-return",[(3,0),(15,0),(3,1)],v)


if __name__=="__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("root",type=Path)
    folder = cli.parse_args().root
    rows = list(check(folder))
    with (folder/"secondary.csv").open("w",newline="") as stream:
        csv.writer(stream,lineterminator="\n").writerows(rows)
    print("PASS",len(rows),"phases across 42 runs")
