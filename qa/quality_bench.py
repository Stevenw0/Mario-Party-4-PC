"""Run with the isolated Windows QA build from quality-bench.patch."""
from pathlib import Path
import argparse
import csv
import json
import os
import re
import shutil
import statistics
import subprocess

PROFILES = {
    "low": (1, 1, 50, False, False, False),
    "medium": (2, 4, 75, True, True, False),
    "high": (3, 8, 100, True, True, False),
    "ultra": (4, 16, 100, True, False, True),
}
SCENES = {402: 10, 428: 36, 456: 62}


def trial(folder, disc, game, profile, gpu):
    scale, af, density, smooth, fx, ms = PROFILES[profile]
    cfg = {
        "backend.isoPath": str(disc), "backend.graphicsBackend": "auto",
        "backend.skipPreLaunchUI": True, "backend.skipBootSequence": True,
        "backend.wasPresetChosen": True, "video.enableVsync": False,
        "video.windowPreset": 3, "video.wideMode": 0, "video.lockAspectRatio": True,
        "game.allowBackgroundInput": True, "game.pauseOnFocusLost": False,
        "video.fxaa": fx, "video.msaa4x": ms, "video.smoothShadows": smooth,
        "video.effectDensity": density, "video.anisotropy": af,
        "game.internalResolutionScale": scale, "audio.masterVolume": 0,
    }
    (folder / "profile/config.json").write_text(json.dumps(cfg))
    env = {k: v for k, v in os.environ.items() if not k.startswith("PB_")}
    env.update(PB_MATCH=str(game), PB_BENCH=str(SCENES[game]), PB_ORDER="0123",
               PB_SERIES="1", PB_HUMAN_MASK="0", PB_ARCADE="1", PB_CAST="7351",
               PB_LEVEL="1", PB_SEATS="1", SDL_AUDIO_DRIVER="dummy",
               SDL_WINDOW_ACTIVATE_WHEN_SHOWN="0")
    if gpu == "integrated":
        env["PB_BENCH_LOW"] = "1"
    prefix = f"{gpu}-{game}-{profile}"
    log = folder / (prefix + ".txt")
    with log.open("wb") as stream:
        subprocess.run([folder/"partyboard.exe"], cwd=folder, env=env, stdout=stream,
                       stderr=subprocess.STDOUT, timeout=150, check=True)
    text = log.read_text(errors="replace")
    device = re.search(r"^  Device: (.+)$", text, re.M)[1].strip()
    api = re.search(r"^  API: (.+)$", text, re.M)[1].strip()
    if api != "D3D12" or "CPU" in device:
        raise RuntimeError(f"Unexpected renderer {api} {device}")
    path = (folder/"frames.csv").rename(folder/(prefix+".csv"))
    dimensions, *data = path.read_text().splitlines()
    w, h, rw, rh = map(int, dimensions.split(","))
    if (w, h) != (1280, 720) or rh != scale*480 or len(data) != 960:
        raise RuntimeError((prefix, dimensions, len(data)))
    ms = [int(x)/1e6 for x in data[240:]]
    return [game, profile, gpu, device, api, rw, rh, round(1000/statistics.mean(ms), 1),
            round(statistics.median(ms), 2), round(statistics.quantiles(ms, n=100)[94], 2),
            sum(x > 1000/60 for x in ms), len(ms)]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("engine", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--gpu", nargs="+", default=["discrete", "integrated"], choices=["discrete","integrated"])
    parser.add_argument("--games", nargs="+", type=int, default=list(SCENES), choices=SCENES)
    parser.add_argument("--profiles", nargs="+", default=list(PROFILES), choices=PROFILES)
    args = parser.parse_args()
    disc = Path(os.environ["MP4_DISC"]).resolve(strict=True)
    engine, folder = args.engine, args.output.resolve()
    if b"PB_BENCH" not in (engine/"dol.dll").read_bytes():
        parser.error("Use a separate instrumented engine")
    (folder/"profile").mkdir(parents=True)
    for f in engine.iterdir():
        if f.suffix.lower() in (".dll", ".exe"):
            shutil.copy2(f, folder)
    shutil.copytree(engine/"res", folder/"res")
    (folder/"portable.flag").touch()
    with (folder/"results.csv").open("w", newline="") as out:
        writer = csv.writer(out, lineterminator="\n")
        writer.writerow("game profile preference device api width height fps median_ms p95_ms over_16_67ms samples".split())
        for game in args.games:
            for gpu in args.gpu:
                for profile in args.profiles:
                    row = trial(folder, disc, game, profile, gpu)
                    print(row, flush=True)
                    writer.writerow(row)
                    out.flush()


if __name__ == "__main__":
    main()
