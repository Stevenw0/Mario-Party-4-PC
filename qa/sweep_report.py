"""Write a coverage table for completed and failed batches. Inputs are sweep output folders."""
import argparse
import csv
from pathlib import Path
import re
from check_sweep import check


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    parser.add_argument("folders", type=Path, nargs="+")
    args = parser.parse_args()
    source = (Path(__file__).resolve().parents[1] / "launcher/Mini.cs").read_text(encoding="utf-8-sig")
    games = {int(i): name for i, name in re.findall(r'new\((\d+),"([^"]+)",\d,\d\)', source)}
    if set(games) != set(range(401, 464)) - {444, 452, 454}:
        raise ValueError("Check catalogue")
    games[444] = "Reversal of Fortune (plateau)"
    passed = {}
    failed = {}
    for folder in args.folders:
        try:
            rows, peak = check(folder)
        except (ValueError, KeyError, OSError, IndexError) as exc:
            print(folder, str(exc))
            for key in re.findall(r"\d{3}", (folder / "0.queue").read_text()):
                failed.setdefault(int(key), []).append(folder.name)
            continue
        for key, scene, start, end in rows:
            passed[key] = (scene, start, end, peak, folder.name)
    with args.output.open("w", newline="", encoding="utf-8-sig") as file:
        writer = csv.writer(file, delimiter=";")
        writer.writerow(["ID", "Nom", "Contrôle des transitions", "Scène", "Entrée", "Retour",
                         "Pic du lot en Mio", "Lot vérifié", "Lots incomplets ou en échec"])
        for key, name in games.items():
            status = "OK" if key in passed else "À vérifier" if key in failed else "Non testé"
            writer.writerow([key, name, status, *passed.get(key, [""] * 5), ", ".join(failed.get(key, []))])
    print("Selector", len(set(passed) - {444}), "/ 60, bonus", 444 in passed)
    return int(bool(set(games) - set(passed) - {444}))


if __name__ == "__main__":
    raise SystemExit(main())
