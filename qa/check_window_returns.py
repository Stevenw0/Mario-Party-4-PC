"""Check SDL window traces and continuous RGB565 coverage around board event returns."""
import argparse
import csv
from pathlib import Path


def check_window(folder, target):
    with (folder / "resize.csv").open() as stream:
        samples = [tuple(map(float, row)) for row in csv.reader(stream)]
    if [row[0] for row in samples] != [30, *range(630, 1061, 5)]:
        raise ValueError(f"{folder} incomplete resize sequence")
    by_step = {r[0]:r for r in samples}
    if (folder / "min.txt").read_text().strip() != "1":
        raise ValueError(f"{folder} did not minimize")
    if by_step[800][4] != 1 or by_step[855][4] or by_step[895][5]:
        raise ValueError(f"{folder} fullscreen or restore failed")
    if by_step[940][2] == by_step[855][2] or by_step[995][2] != by_step[855][2]:
        raise ValueError(f"{folder} did not switch monitors and return")
    if len({r[6] for r in samples}) < 12 or samples[-1][6:8] != (1280,720):
        raise ValueError(f"{folder} missing size changes")
    for step, _, _, _, _, _, w, h, x, y, aw, ah, factor in samples:
        ratio = target or max(4/3, min(w/h, 16/9))
        if (abs(aw-min(w,h*ratio)) > .51 or abs(ah-min(h,w/ratio)) > .51
                or abs(factor-ratio*.75) > 1e-5 or abs(2*x+aw-w) > 1 or abs(2*y+ah-h) > 1):
            raise ValueError(f"{folder} incorrect rectangle at frame {step}")
    print(folder.name, len(samples), "samples, display scales", sorted({r[3] for r in samples}))


def check_return(folder, kind):
    event, _, start = map(int,(folder/"event.txt").read_text().split())
    end = int((folder/"returned.txt").read_text())
    if event != kind or end <= start:
        raise ValueError(f"{folder} unexpected event or timing")
    with (folder/"pixels.csv").open() as stream:
        samples = [tuple(map(int, row)) for row in csv.reader(stream)]
    pixels = dict(samples)
    if len(pixels) != len(samples):
        raise ValueError(f"{folder} duplicate readback")
    # Require both 120 preceding frames and 120 following frames, plus the return itself.
    for frame in range(end-120,end+121):
        if frame not in pixels or not 308 <= pixels[frame] <= 640*480:
            raise ValueError(f"{folder} missing or near-black image at {frame}")
    print(folder.name, "start", start, "return", end, "241 consecutive frames OK")


def check_boot(folder, rect, factor, back):
    with (folder/'steps.csv').open() as stream:
        timeline = list(csv.reader(stream))
    with (folder/'pixels.csv').open() as stream:
        samples = [tuple(map(int, row)) for row in csv.reader(stream)]
    expected = list(range(500, 1851 if back else 1561))
    if [int(row[0]) for row in timeline] != expected:
        raise ValueError(f"{folder} incomplete frame trace")
    if [frame for frame, _ in samples] != expected[:-8]:
        raise ValueError(f"{folder} missing readback")
    black = [(f,timeline[f-500][3]) for f,n in samples if n < 308]
    # The original 4:3 return fades to black for three blank frames and the first fade-in frame.
    expected_black = [(1230,"3"),(1231,"3"),(1232,"3"),(1233,"1")] if back else []
    if black != expected_black or any(n > 640*480 for _,n in samples):
        raise ValueError(f"{folder} unexpected black frames {black}")
    sequence = []
    for row in timeline:
        scene = int(row[1])
        if not sequence or sequence[-1] != scene:
            sequence.append(scene)
        if tuple(map(int,row[7:11])) != rect or abs(float(row[6])-factor) > .00001:
            raise ValueError(f"{folder} framing changed at {row[0]}")
    if sequence != ([1,-1,74,-1,1] if back else [1,-1,74]):
        raise ValueError(f"{folder} unexpected sequence {sequence}")
    print(folder.name,len(samples),"readbacks",sequence)
    return [row[:6] for row in timeline]


def check_intro_matrix(root):
    reference = None
    for name, rect, factor in [
        ("bootDense0",(0,0,1280,720),4/3), ("bootDense1",(160,0,960,720),1),
        ("bootDense2",(0,0,1280,720),4/3), ("bootDense3",(0,0,1280,720),1),
        ("bootDenseEU",(0,0,1280,800),1.2)]:
        trace = check_boot(root/name,rect,factor,False)
        if reference is None:
            reference = trace
        else:
            if [r[:3] for r in trace] != [r[:3] for r in reference]:
                raise ValueError(f"{name} scene timing differs")
            drift = [r[0] for r,ref in zip(trace,reference) if r[3:] != ref[3:]]
            if drift:
                print(name,"wipe state differs on frames",drift)
    for name, rect, factor in [
        ("back9",(0,0,1920,1080),4/3), ("back10",(0,0,1920,1200),1.2),
        ("back43",(0,0,1280,960),1)]:
        check_boot(root/name,rect,factor,True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    root = parser.parse_args().root
    for suffix, target in zip("ABC", [None, 16/9, 1.6]):
        check_window(root / ("resize"+suffix), target)
    for mode in range(4):
        for kind in (2,4):
            check_return(root / f"dense{mode}{kind}", kind)
    check_intro_matrix(root)
