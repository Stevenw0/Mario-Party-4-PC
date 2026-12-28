"""Join the native memory trace with private process memory for completed QA runs."""
import argparse
import csv
from pathlib import Path
from statistics import median


def summarize(path, board, turns):
    for seat in range(2):
        folder = path / str(seat)
        log, = (folder/"profile"/"Diagnostics").glob("*.csv")
        with log.open(encoding="utf-8-sig") as src:
            diagnostics = list(csv.DictReader(src, delimiter=";"))
        if not diagnostics or diagnostics[-1]["Etat"] != "fin" or int(diagnostics[-1]["Tour"]) != turns:
            raise ValueError(f"{folder}: incomplete run")
        private = {int(r["Image"]): r for r in diagnostics if r["Etat"]=="mesure"}
        values = {t: [] for t in range(1, turns+1)}
        with (folder/"memory.csv").open() as src:
            for row in csv.reader(src, delimiter=";"):
                frame, scene, turn, used, blocks, created, queued, textures, copies = map(int,row)
                if scene != 89 + board or not turn:
                    continue
                diag = private.get(frame)
                if not diag or int(diag["Scene"])!=scene or int(diag["Tour"])!=turn:
                    continue
                values[turn].append((int(diag["Prive_Mio"]), used/2**20, blocks, created, queued,
                                     textures/2**20, copies/2**20))
        for turn, samples in values.items():
            if not samples:
                raise ValueError(f"{folder}: no matching sample at turn {turn}")
            yield [path.name,seat,turn,len(samples),*(round(median(v),2) for v in zip(*samples))]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("board",type=int,choices=range(6))
    parser.add_argument("turns",type=int,choices=range(5,51))
    parser.add_argument("output",type=Path)
    parser.add_argument("runs",type=Path,nargs="+")
    args = parser.parse_args()
    rows = [r for p in args.runs for r in summarize(p,args.board,args.turns)]
    with args.output.open("x",encoding="utf-8-sig",newline="") as out:
        writer = csv.writer(out,delimiter=";")
        writer.writerow(["Partie","Instance","Tour","Mesures","Privé Mio","Tas du jeu Mio","Blocs",
                         "Pipelines créés","En attente","Textures Mio","Copies Mio"])
        writer.writerows(rows)


if __name__=="__main__":
    main()
