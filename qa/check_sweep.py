"""Verify every queued round and both end-of-session markers on all Windows clients."""
import csv
import re
import sys
from pathlib import Path


def check(folder):
    queue = (folder / "0.queue").read_text().strip()
    if not re.fullmatch(r"(?:4[0-9]{2})+", queue):
        raise ValueError("Invalid queue")
    ids = list(map(int, re.findall(r"...", queue)))
    # Native overlay list skips two aliases of m450, unlike the metadata table.
    expected = dict(zip((i for i in range(401, 464) if i not in (452, 454)), range(9, 70)))
    clients = sorted(p for p in folder.iterdir() if p.is_dir() and p.name.isdigit())
    ends = re.findall(rb"END PC(\d+) (\d+) ", (folder / "0.log").read_bytes())
    if not 2 <= len(clients) <= 4 or len(ends) != len(clients):
        raise ValueError("Missing client or incomplete run")
    frames = {int(i): int(n) for i, n in ends}
    reference = None
    peak = 0
    for i, client in enumerate(clients):
        if client.name != str(i):
            raise ValueError("Missing client directory")
        with (folder / f"0-{i}.csv").open() as stream:
            rounds = [tuple(map(int, r[:3])) for r in csv.reader(stream, delimiter=";")]
        if [(i, key) for i, key, scene in rounds] != list(enumerate(ids)):
            raise ValueError(f"{client.name}: incomplete queue")
        with (client / "pace.csv").open() as stream:
            scenes = [int(line.split(";", 1)[0]) for line in stream]
        report, = (client / "profile/Diagnostics").glob("*.csv")
        with report.open(encoding="utf-8-sig") as stream:
            last = list(csv.DictReader(stream, delimiter=";"))[-1]
        if (len(scenes) != frames[i] or scenes[-1] != 1 or last["Etat"] != "fin"
                or int(last["Image"]) != frames[i] or int(last["Scene"]) != 1):
            raise ValueError(f"{i}: missing normal exit")
        peak = max(peak, int(last["Pic_Mio"]))
        if reference is not None and reference != scenes:
            raise ValueError(f"{i}: frame or scene mismatch")
        reference = scenes
        end = 0
        result = []
        for _, game, scene in rounds:
            if scene != expected.get(game):
                raise ValueError(f"{i}: unexpected scene {scene} for {game}")
            start = scenes.index(scene, end)
            end = scenes.index(1, start)
            result.append((game, scene, start, end))
    return result, peak


if __name__ == "__main__":
    for arg in sys.argv[1:]:
        data, peak = check(Path(arg))
        print("PASS", arg, [r[0] for r in data], "peak MiB", peak)
