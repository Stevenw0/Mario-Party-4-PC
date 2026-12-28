"""Inspect paired GX test captures. Requires numpy and Pillow."""
from pathlib import Path
import csv
import sys
import numpy as np
from PIL import Image, ImageDraw
from check_sweep import check


def decode(path):
    tiles = np.fromfile(path, dtype=">u2").reshape(120, 160, 4, 4)
    words = tiles.transpose(0, 2, 1, 3).reshape(480, 640)
    channels = [((words >> bit) & mask) * 255 // mask for bit, mask in ((11,31),(5,63),(0,31))]
    return Image.fromarray(np.stack(channels, axis=-1).astype("uint8"))


def samples(folder, scene):
    pairs = []
    for path in sorted((folder/"0").glob(f"scene-{scene}-*.rgb565")):
        frame = int(path.stem.split("-")[-1])
        if frame % 300 or not (folder/"1"/path.name).exists():
            continue
        pairs.append((frame, path, folder/"1"/path.name))
    if not pairs:
        raise ValueError(f"No paired captures for {scene}")
    return pairs


def main(root, label):
    output = root / (label + "-views")
    output.mkdir(exist_ok=True)
    records = {}
    for folder in sorted(root.glob("online-v5" + label + "*")):
        if not (folder/"0-0.csv").exists():
            continue
        try:
            games, _ = check(folder)
        except ValueError as exc:
            print(folder.name, exc)
            continue
        for game, scene, start, end in games:
            pairs = samples(folder, scene)
            records[game] = (scene, folder.name, start, end, pairs)
    with (output/"frames.csv").open("w", newline="", encoding="utf-8-sig") as file:
        data = csv.writer(file, delimiter=";")
        data.writerow(["ID","Scène","Lot","Entrée","Retour","Paires","Images différentes"])
        for game,(scene, tag, start, end, pairs) in sorted(records.items()):
            diff = sum(a.read_bytes()!=b.read_bytes() for _,a,b in pairs)
            data.writerow([game, scene, tag, start, end, len(pairs), diff])
    for i in range(0,len(records),10):
        sheet = Image.new("RGB",(2*448,5*143), "#171923")
        draw = ImageDraw.Draw(sheet)
        for k,game in enumerate(sorted(records)[i:i+10]):
            pairs = records[game][-1]
            frame,a,b = pairs[len(pairs)//2]
            x,y = k%2*448,k//2*143
            draw.text((x+4,y),f"{game}    4:3                         16:9    f{frame}",fill="white")
            sheet.paste(decode(a).resize((160,120)),(x+4,y+17))
            sheet.paste(decode(b).resize((213,120)),(x+173,y+17))
        sheet.save(output/f"sheet-{i//10}.png")
    print(len(records), "games,",sum(len(r[-1]) for r in records.values()),"pairs")
    if set(records)!=set(range(401,464))-{444,452,454}:
        sys.exit("Incomplete coverage")


if __name__ == "__main__":
    main(Path(__file__).resolve().parents[1]/"tests",sys.argv[1])
