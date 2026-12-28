"""Local CPU fixtures for board dialogue framing. Only run with the QA build."""
import argparse
import csv
import json
import os
from pathlib import Path
import shutil
import subprocess
from concurrent.futures import ThreadPoolExecutor

BOARDS = ("Toad", "Goomba", "Maskass", "Boo", "Koopa", "Bowser")
EVENTS = ("shop", "boo", "lottery", "star")


def run(args, case):
    board, kind = case
    folder = args.output / f"{board}-{kind}"
    (folder / "profile").mkdir(parents=True)
    for f in args.engine.iterdir():
        if f.suffix.lower() in (".dll", ".exe"):
            shutil.copy2(f, folder)
    shutil.copytree(args.engine / "res", folder / "res")
    (folder / "portable.flag").touch()
    config = {
        "backend.isoPath": str(args.disc), "game.language": args.language,
        "backend.skipPreLaunchUI": True, "backend.skipBootSequence": True,
        "backend.wasPresetChosen": True, "video.enableVsync": False,
        "video.windowPreset": args.preset, "video.wideMode": 2 if args.preset == 12 else 0,
        "video.lockAspectRatio": True, "game.allowBackgroundInput": True,
        "game.pauseOnFocusLost": False, "game.internalResolutionScale": 1,
        "audio.masterVolume": 0,
    }
    (folder / "profile/config.json").write_text(json.dumps(config))
    env = {k: v for k, v in os.environ.items() if not k.startswith("PB_")}
    env.update(PB_MATCH="407", PB_EVENT=str(board), PB_KIND=str(kind), PB_LOCAL_PADS="01",
               PB_CAPTURE="1", PB_SERIES="1", PB_ORDER="0123", PB_HUMAN_MASK="0",
               PB_ARCADE="1", PB_SEATS="1", PB_CAST="7351", PB_LEVEL="1",
               SDL_AUDIO_DRIVER="dummy", SDL_WINDOW_ACTIVATE_WHEN_SHOWN="0")
    with (folder / "play.txt").open("wb") as log:
        proc = subprocess.run([folder / "partyboard.exe"], env=env, cwd=folder, stdout=log,
                              stderr=subprocess.STDOUT, timeout=120)
    done = folder / "event-end.txt"
    info = folder / "event.txt"
    if proc.returncode or not done.exists() or not info.exists():
        raise RuntimeError(f"Unfinished fixture {folder}, exit {proc.returncode}")
    code, end = map(int, done.read_text().split())
    event, spot, start = map(int, info.read_text().split())
    frames = [int(p.stem.split("-")[-1]) for p in folder.glob(f"scene-{89+board}-*.rgb565")
              if p.stat().st_size == 640*480*2]
    # The scene counter resets after boot. Retain the last event duration plus a transition margin.
    threshold = max(frames, default=0) - (end-start) - 90
    captures = sum(f >= threshold for f in frames)
    if code != 46 or kind != event or end <= start or captures < 3:
        raise RuntimeError(f"Missing event or frames in {folder}")
    print("Captured", folder.name, captures, flush=True)
    return BOARDS[board], EVENTS[kind], args.preset, spot, start, end, len(frames)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("engine", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--preset", type=int, choices=(3, 6, 12), default=3)
    parser.add_argument("--language", type=int, choices=range(5), default=2,
                        help="European disc: 0 English, 1 German, 2 French, 3 Spanish, 4 Italian")
    parser.add_argument("--jobs", type=int, choices=(1, 2, 3), default=1)
    args = parser.parse_args()
    args.disc = Path(os.environ["MP4_DISC"]).resolve(strict=True)
    args.output = args.output.resolve()
    engine = (args.engine / "dol.dll").read_bytes()
    if b"event-end.txt" not in engine or b"PB_CAPTURE" not in engine or b"PB_EVENT" not in (args.engine / "bootDll.dll").read_bytes():
        parser.error("Use a separate capture build with board-view.patch")
    args.output.mkdir(parents=True)
    cases = [(board, kind) for kind in range(4) for board in range(6)]
    with (args.output / "results.csv").open("w", newline="") as out, ThreadPoolExecutor(args.jobs) as pool:
        writer = csv.writer(out, lineterminator="\n")
        writer.writerow(("board", "event", "preset", "space", "start", "end", "frames"))
        for row in pool.map(lambda case: run(args, case), cases):
            writer.writerow(row)
            out.flush()


if __name__ == "__main__":
    main()
