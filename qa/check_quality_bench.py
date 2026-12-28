"""Validate and summarize a complete local quality run. No game files required."""
import csv
from pathlib import Path
import sys
import statistics
from quality_bench import PROFILES, SCENES


def validate(folder):
    with (folder/"results.csv").open(newline="") as src:
        rows = list(csv.DictReader(src))
    expected = {(str(game), quality, gpu) for game in SCENES for quality in PROFILES
                for gpu in ("discrete", "integrated")}
    seen = set()
    devices = {}
    groups = {}
    for row in rows:
        key = (row["game"], row["profile"], row["preference"])
        game, profile, gpu = key
        if key not in expected or key in seen:
            raise ValueError(f"Unexpected or duplicate measurement {key}")
        seen.add(key)
        device = row["device"]
        if devices.setdefault(gpu, device) != device or gpu+"gpu" not in device.lower():
            raise ValueError(f"Adapter mismatch for {key}: {device}")
        scale = PROFILES[profile][0]
        if (row["api"] != "D3D12" or int(row["height"]) != scale*480
                or abs(int(row["width"])-scale*480*16/9) > 1):
            raise ValueError(f"Unexpected resolution or API for {key}")
        path = folder / f"{gpu}-{game}-{profile}.csv"
        header, *data = path.read_text().splitlines()
        if header != f"1280,720,{row['width']},{row['height']}" or len(data) != 960:
            raise ValueError(f"Incomplete measurement {key}")
        ms = [int(x)/1e6 for x in data[240:]]
        if min(ms) <= 0:
            raise ValueError(f"Invalid frame time {key}")
        p95 = statistics.quantiles(ms, n=100)[94]
        over = sum(v > 1000/60 for v in ms)
        actual = (round(1000/statistics.mean(ms),1), round(statistics.median(ms),2),
                  round(p95,2), over, len(ms))
        if actual != tuple(float(row[k]) for k in ("fps","median_ms","p95_ms","over_16_67ms","samples")):
            raise ValueError(f"Summary mismatch {key}")
        groups.setdefault((gpu,profile), []).append((p95, over))
    if seen != expected:
        raise ValueError(f"Missing measurements {expected-seen}")
    for (gpu, profile), results in groups.items():
        worst = max(v for v, _ in results)
        late = sum(n for _, n in results)
        print(f"{gpu:10} {profile:6} worst p95 {worst:.2f} ms, over budget {late}/{720*len(results)}")


if __name__ == "__main__":
    validate(Path(sys.argv[1]))
