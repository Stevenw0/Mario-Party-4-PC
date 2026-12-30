"""Verify live state dumps and framing of the local five-turn Toad resume matrix."""
import csv
import os
from pathlib import Path
import subprocess
import sys


def checkpoint(folder, turn):
    path, = (folder/"0/profile/Tours").glob(f"*T{turn:02}.mp4turn")
    raw = path.read_bytes()
    return raw[32:512 if raw[32] == 3 else 476]


def check(root, prefix="resumeWide", run=False):
    reference = {}
    base = root/("online-"+prefix+"Base")
    for label, turn, factors in [
        ("Base", 1, (4/3, 1.2)),
        ("T2", 2, (4/3, 1.2)),
        ("T3", 3, (1.2, 4/3)),
        ("T4", 4, (1, 4/3)),
        ("T5", 5, (1.2, 1)),
    ]:
        folder = root/("online-"+prefix+label)
        if run:
            env = dict(os.environ, MP_COMPARE="1", MP_TEST_CPU="1", MP_TURNS="5",
                       MP_TEST_BOARD="0", MP_QA_SEED="91234", MP_TEST_MODE="C",
                       MP_QA_AUTO_VIEW="1", MP_QA_WINDOWS=",".join(
                           str({1: 1, 4/3: 3, 1.2: 6}[factor]) for factor in factors))
            env.pop("MP_QA_RESUME", None)
            env.pop("MP_TEST_TURN", None)
            if turn > 1:
                save, = (base/"0/profile/Tours").glob(f"*T{turn:02}.mp4turn")
                env.update(MP_TEST_TURN=str(turn), MP_QA_RESUME=str(save.resolve()))
            subprocess.run([sys.executable, str(Path(__file__).with_name("trial.py")),
                            prefix+label, "2", str(53961+turn), "0", "1"], env=env, check=True)
        subprocess.run([sys.executable, str(Path(__file__).with_name("check_party.py")),
                        str(folder), "C", "5", "0", str(turn)], check=True)
        for pc, factor in enumerate(factors):
            client = folder/str(pc)
            if turn > 1 and (client/"restored.bin").read_bytes() != checkpoint(base, turn)[32:444]:
                raise ValueError(f"{client} player or board state changed on restore")
            with (client/"presentation.csv").open() as stream:
                frames = list(csv.reader(stream, delimiter=";"))
            # Window resize records do not represent scene changes.
            frames = [r for i, r in enumerate(frames) if not i or r[1:3]!=frames[i-1][1:3]]
            results = [r for r in frames if r[1] == "78"]
            if [r[2] for r in results] != ["0","1"] or frames[-1][1] != "74":
                raise ValueError(f"{client} incomplete results sequence")
            for r in frames:
                if r[1] in {"89","78","74"} and (r[3]!="1" or abs(float(r[12])-factor)>1e-6):
                    raise ValueError(f"{client} unexpected viewport {r}")
            boards = [i for i, row in enumerate(frames) if row[1] == "89"]
            if len(boards) != 7-turn:
                raise ValueError(f"{client} unexpected board visits {boards}")
            if turn == 1:
                reference[pc] = frames
            expected = reference[pc]
            start = [i for i, row in enumerate(expected) if row[1] == "89"][turn-1]
            def sequence(rows, first):
                # Rebuilding the board can change the initial fade length.
                anchor = int(rows[first+1][0])
                return [(int(row[0])-anchor, *row[1:3]) for row in rows[first+1:]]
            if sequence(frames, boards[0]) != sequence(expected, start):
                raise ValueError(f"{client} scenes or timing changed after resume")
        for t in range(turn, 6):
            original = checkpoint(base, t)
            resumed = checkpoint(folder, t)
            if original != resumed:
                diff = [i for i, (a, b) in enumerate(zip(original, resumed)) if a != b]
                raise ValueError(f"{folder} turn {t} differs at offsets {diff}")


if __name__ == "__main__":
    if not __debug__:
        raise RuntimeError("Enable assertions for check_party.py")
    if sys.argv[1] == "--run":
        # trial.py creates a new directory per run and refuses to overwrite old tests.
        check(Path(__file__).resolve().parents[1]/"tests", sys.argv[2], run=True)
    else:
        check(Path(sys.argv[1]), *sys.argv[2:])
