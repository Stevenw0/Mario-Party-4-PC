"""Run or re-check Windows board trials with two peers. Requires the board QA build."""
import argparse
import csv
import os
from pathlib import Path
import re
import struct
import subprocess
import sys
from statistics import median

from memory import measure

ROOT = Path(__file__).resolve().parents[1]
BOARDS = ["Toad", "Goomba", "Maskass", "Boo", "Koopa", "Bowser"]


def verify(folder, turns, board):
    result = subprocess.run([sys.executable, "qa/check_party.py", str(folder), "C",
                             str(turns), str(board)], cwd=ROOT, capture_output=True)
    if result.returncode:
        raise ValueError(result.stderr.decode(errors="replace").strip()[-320:])
    data = []
    for seat in range(2):
        report, = (folder / str(seat) / "profile/Diagnostics").glob("*.csv")
        values, peak, steps = measure(report, 89 + board)
        data += [peak, values[0], values[-1], median(steps)]
    return data


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("label")
    parser.add_argument("--turns", type=int, nargs="+", default=[10, 20, 30, 50])
    parser.add_argument("--boards", type=int, choices=range(6), nargs="+", default=list(range(6)))
    parser.add_argument("--port", type=int, default=54126)
    parser.add_argument("--seed", type=int, default=451432)
    action = parser.add_mutually_exclusive_group()
    action.add_argument("--report-only", action="store_true")
    action.add_argument("--resume", action="store_true", help="Keep verified runs. Retry incomplete games from turn one in new folders.")
    args = parser.parse_args()
    if not re.fullmatch(r"[a-zA-Z0-9_-]+", args.label) or any(t < 5 or t > 50 for t in args.turns):
        parser.error("Invalid label or duration")
    if not __debug__ or os.getenv("PYTHONOPTIMIZE"):
        parser.error("Run tests with assertions enabled")
    if not args.report_only:
        build = ROOT / os.environ.get("MP_QA_BUILD", "partyboard/build/install")
        module = (build / "mentDll.dll").read_bytes()
        if not all(key in module for key in (b"PB_BOARD_TEST", b"PB_TURNS_TEST", b"PB_CPU_TEST")):
            parser.error("Missing board QA hooks in mentDll.dll")
    dest = ROOT / "tests" / (args.label + "-boards.csv")
    if not args.report_only and not args.resume and dest.exists():
        parser.error("Use a new label, --resume or --report-only")
    if args.resume or args.report_only:
        dest = dest.with_name(args.label + ("-resume" if args.resume else "-report") + "-boards.csv")
    failures = 0
    with dest.open("w", newline="", encoding="utf-8-sig") as file:
        writer = csv.writer(file, delimiter=";")
        writer.writerow(["Plateau", "Tours", "Résultat", "Dossier"] +
                        [field + " " + str(i) for i in range(2)
                         for field in ("Pic Mio", "T3 Mio", "Fin plateau Mio", "Variation médiane Mio/tour")])
        for turns in args.turns:
            for board in args.boards:
                tag = f"{args.label}-t{turns}-b{board}"
                folder = ROOT / "tests" / ("online-" + tag)
                previous = None
                if args.resume or args.report_only:
                    base = tag
                    attempt = 0
                    while folder.exists():
                        try:
                            previous = verify(folder, turns, board)
                            break
                        except (ValueError, OSError):
                            attempt += 1
                            next_tag = base + ("-retry" if attempt == 1 else f"-retry{attempt}")
                            candidate = ROOT / "tests" / ("online-" + next_tag)
                            if args.report_only and not candidate.exists():
                                break
                            tag, folder = next_tag, candidate
                if not args.report_only and not folder.exists():
                    print("START", tag, flush=True)
                    env = dict(os.environ, MP_TEST_MODE="C", MP_COMPARE="1", MP_TEST_CPU="1",
                               MP_TURNS=str(turns), MP_TEST_BOARD=str(board), MP_QA_SEED=str(args.seed))
                    for key in ["PB_QUEUE", "PB_TICKET", "MP_TEST_TURN", "MP_QA_RESUME", "MP_SCRIPT", "PB_BOTS"]:
                        env.pop(key, None)
                    run = subprocess.run([sys.executable, "qa/trial.py", tag, "2", str(args.port), "0", "1"],
                                         env=env, cwd=ROOT)
                    if run.returncode:
                        print("Trial exit", run.returncode, flush=True)
                try:
                    first = next(folder.glob("0/profile/Tours/*-T01.mp4turn"), None)
                    if first and struct.unpack_from("<3I", first.read_bytes(), 36) != (board, 1, turns):
                        raise ValueError(f"{tag}: wrong board or duration in first checkpoint")
                    data = previous if previous is not None else verify(folder, turns, board)
                    status = "OK"
                except (ValueError, OSError, struct.error) as exc:
                    failures += 1
                    status = "À vérifier" if folder.exists() else "Non testé"
                    print(tag, str(exc), flush=True)
                    data = []
                writer.writerow([BOARDS[board], turns, status, folder.name, *data])
                file.flush()
                print(status, tag, data, flush=True)
    return int(failures > 0)


if __name__ == "__main__":
    sys.exit(main())
