"""Capture PAL instruction pages on Windows with capture, board-view and pages patches."""
import argparse
import ctypes as c
from ctypes import wintypes as w
import json
import os
from pathlib import Path
import shutil
import subprocess
import time

user = c.windll.user32


def capture(src, output, disc, game, language, layout, personal):
    dest = output / f"{game}-{language}-{layout}"
    (dest/"profile").mkdir(parents=True)
    for f in src.iterdir():
        if f.suffix.lower() in (".exe", ".dll"):
            shutil.copy2(f, dest)
    shutil.copytree(src/"res", dest/"res")
    (dest/"portable.flag").touch()
    cfg = {
        "backend.isoPath": str(disc), "backend.skipPreLaunchUI": True,
        "backend.skipBootSequence": True, "backend.wasPresetChosen": True,
        "video.windowPreset": 3, "game.language": language,
        "game.promptLayout": 1 if personal else layout,
        "input.port1.layout": layout if personal else -1, "video.wideMode": 0,
        "game.allowBackgroundInput": True, "game.pauseOnFocusLost": False,
        "video.enableVsync": False, "game.internalResolutionScale": 1, "audio.masterVolume": 0,
    }
    (dest/"profile/config.json").write_text(json.dumps(cfg))
    env = {k:v for k,v in os.environ.items() if not k.startswith("PB_")}
    env.update(PB_MATCH=str(game), PB_LOCAL_PADS="01", PB_CAPTURE="1", PB_PAGE_TEST="1",
               PB_ARCADE="1", PB_SEATS="1", PB_CAST="7351", PB_LEVEL="1",
               SDL_AUDIO_DRIVER="dummy", SDL_WINDOW_ACTIVATE_WHEN_SHOWN="0")
    if personal:
        env["PB_PAGE_PORT"] = "1"
    with (dest/"play.txt").open("wb") as stream:
        process = subprocess.Popen([dest/"partyboard.exe"], cwd=dest, env=env,
                                   stdout=stream, stderr=stream)

        @c.WINFUNCTYPE(w.BOOL, w.HWND, w.LPARAM)
        def close(hwnd, unused):
            pid = w.DWORD()
            user.GetWindowThreadProcessId(hwnd, c.byref(pid))
            if pid.value == process.pid and user.IsWindowVisible(hwnd):
                user.PostMessageW(hwnd, 0x10, 0, 0)
            return True

        try:
            until = time.monotonic()+70
            while process.poll() is None and time.monotonic() < until:
                if (dest/"scene-3-00810.rgb565").exists():
                    user.EnumWindows(close, 0)
                time.sleep(.15)
        finally:
            if process.poll() is None:
                process.terminate()
            process.wait()
    files = [p for p in dest.glob("scene-3-*.rgb565") if p.stat().st_size==640*480*2]
    if process.returncode or len(files)<18 or "Unknown key" in (dest/"play.txt").read_text(errors="replace"):
        raise RuntimeError(f"Check {dest} (exit {process.returncode}, {len(files)} captures)")
    print(dest.name, len(files), "captures", flush=True)


def check_domination(folders, personal):
    # GX RGB565 is stored as 4x4 tiles. Sample the body, excluding the moving portrait.
    for frame, expected in ((270, 1), (405, 3 if personal else 1), (585, 3 if personal else 1)):
        bodies = set()
        for folder in folders:
            raw = (folder/f"scene-3-{frame:05d}.rgb565").read_bytes()
            bodies.add(b"".join(raw[(row*160+40)*32:(row*160+146)*32] for row in range(78,98)))
        if len(bodies) != expected:
            raise ValueError(f"Unexpected layout variation on frame {frame} in {folders}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("engine", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--game", type=int, default=407)
    parser.add_argument("--languages", nargs="+", type=int, choices=range(5), default=range(5))
    parser.add_argument("--personal", action="store_true", help="Target player 1 in the QA instruction window")
    args = parser.parse_args()
    disc = Path(os.environ["MP4_DISC"]).resolve(strict=True)
    if b"PB_PAGE_PORT" not in (args.engine/"instDll.dll").read_bytes() or b"PB_CAPTURE" not in (args.engine/"dol.dll").read_bytes():
        parser.error("Use an isolated QA build")
    for lang in args.languages:
        for mode in (1, 2, 3):
            capture(args.engine, args.output.resolve(), disc, args.game, lang, mode, args.personal)
        if args.game == 407:
            check_domination([args.output/f"407-{lang}-{mode}" for mode in (1,2,3)], args.personal)
