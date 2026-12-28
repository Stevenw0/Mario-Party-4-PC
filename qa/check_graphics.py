"""Check paired local graphics trials. Manual rendering review is still required."""
from pathlib import Path
import re
import sys


def require(condition, message):
    if not condition:
        raise ValueError(message)


def verify(path, ticket=False):
    log = (path / "test.log").read_bytes()
    ends = re.findall(rb"END PC(\d+) (\d+) (\d+) +([^\r\n]*)", log)
    require(len(ends) == 2 and {e[0] for e in ends} == {b"0", b"1"}, "Missing client")
    require(ends[0][1] == ends[1][1] and ends[0][3] == ends[1][3], "Frame or scene mismatch")
    clients = [path / str(i) for i in range(2)]
    if ticket:
        masks = [list(map(int, (client / "scratch.log").read_text().splitlines())) for client in clients]
        require(masks[0] == masks[1], "Different ticket masks")
        mask = masks[0]
        require(len(set(mask)) > 2 and mask[-1] == 0 and all(a >= b for a,b in zip(mask, mask[1:])),
                "Ticket did not clear progressively")
        samples = []
        for frame in (3900, 4030, 4200, 4800):
            name = f"scene-89-{frame:05}.rgb565"
            images = [(client / name).read_bytes() for client in clients]
            require(len(images[0]) == 640*480*2 and images[0] == images[1], name)
            samples.append(images[0])
        require(len(set(samples)) == 4, "Repeated ticket frames")
    else:
        results = []
        for client in clients:
            rows = (client / "rounds.csv").read_text().splitlines()
            results.append([tuple(map(int, row.split(";")[:3])) for row in rows])
        require(results[0] == results[1], "Round mismatch")
        require(sorted((game, scene) for _,game,scene in results[0]) == [(402,10),(404,12),(427,35)],
                "Incomplete run")
    print(path.name, int(ends[0][1]), "frames, peak MiB", max(int(e[2]) for e in ends)//1048576)


if __name__ == "__main__":
    if len(sys.argv) != 4:
        sys.exit("check_graphics.py TRACE_J3 TRACE_J2 TICKET")
    for i, folder in enumerate(sys.argv[1:]):
        verify(Path(folder), i == 2)
