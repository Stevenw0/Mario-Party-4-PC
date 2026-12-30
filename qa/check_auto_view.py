"""Check the two Auto window presets against the expected overlay policy."""
import csv
import math
from pathlib import Path

from check_views import timeline

# Native overlay table skips the two aliases of m450. The board bonus
# (444) is outside the selector. Competitive views are restricted online.
SELECTOR = set(range(401, 464)) - {444, 452, 454}
LOCAL_ONLY = {404, 406, 429, 439, 450}
WIDE = SELECTOR - LOCAL_ONLY
SCENES = dict(zip((i for i in range(401, 464) if i not in (452, 454)), range(9, 70)))
BOARDS = set(range(89, 95))
MENUS = {1, 3, 72, 74, 75, 82, 83, 84, 87}
PHASES = {70: {0, 1, 3, 4, 5, 10, 11}, 77: {0, 1, 2, 3, 4}, 78: {0, 1}, 80: {0, 1, 2}}


def rows(path):
    with path.open() as stream:
        return list(csv.reader(stream, delimiter=";"))


def check(folder, supported):
    previous = None
    for seat, factor in enumerate((4 / 3, 1.2)):
        client = folder / str(seat)
        scenes = []
        trace = client / "presentation.csv"
        detail = rows(trace) if trace.exists() else None
        views = rows(client / "view.csv")
        if detail is not None and len(detail) != len(views):
            raise ValueError(f"{client} view and presentation counts differ")
        for i, (raw, mode, width) in enumerate(views):
            scene = int(raw)
            wide = scene in supported
            if detail is not None:
                row = detail[i]
                if (row[1], row[13], row[12]) != (raw, mode, width):
                    raise ValueError(f"{client} mismatched view at {i}")
                if scene in PHASES:
                    wide = int(row[2]) in PHASES[scene]
            expected = factor if wide else 1
            if mode != "0" or not math.isclose(float(width), expected, abs_tol=1e-6):
                raise ValueError(f"{client} scene {scene}: {mode=} {width=} {expected=}")
            scenes.append(scene)
        boards = BOARDS.intersection(scenes)
        games = []
        if not boards:
            for index, row in enumerate(rows(client / "rounds.csv")):
                order, game, scene = map(int, row[:3])
                if order != index or SCENES[game] != scene:
                    raise ValueError(f"{client} unexpected round {row[:3]}")
                games.append(game)
            if not games or [s for s in scenes if 9 <= s <= 69] != [SCENES[g] for g in games]:
                raise ValueError(f"{client} missing or unexpected minigame")
            for game in games:
                timeline(folder, SCENES[game])
        for scene in boards | {SCENES[g] for g in games}:
            if not any(client.glob(f"scene-{scene}-*.rgb565")):
                raise ValueError(f"{client} missing capture for {scene}")
        if previous is not None and previous != (scenes, games):
            raise ValueError(f"{folder} scene mismatch")
        previous = scenes, games
    return set(games), boards


if __name__ == "__main__":
    import argparse

    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--local", action="store_true", help="Expect unrestricted local camera captures")
    parser.add_argument("--complete", action="store_true", help="Require all 60 selector games")
    parser.add_argument("folders", nargs="+", type=Path)
    args = parser.parse_args()
    wide = SELECTOR if args.local else WIDE
    supported = BOARDS | MENUS | {SCENES[g] for g in wide}
    games, boards = set(), set()
    for folder in args.folders:
        played, visited = check(folder, supported)
        games.update(played)
        boards.update(visited)
    if args.complete and games != SELECTOR:
        parser.error(f"Missing {sorted(SELECTOR-games)}, unexpected {sorted(games-SELECTOR)}")
    print(f"Auto OK: {len(boards)} boards, {len(games & wide)} wide, {len(games - wide)} fallback")
