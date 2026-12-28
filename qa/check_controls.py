"""Check both local clients after applying controls.patch and virtual-rumble.patch."""
import sys
from pathlib import Path
from verify_rumble import verify


def check(folder):
    verify(folder)
    for i in range(2):
        pc = folder / str(i)
        lines = (pc / "controls-qa.txt").read_text().splitlines()
        assert lines == ["160 0.35 0.60 25 70 70 1", "restart 1"], lines
        pads = list((pc / "profile").glob("pad_*_port1.controller"))
        assert len(pads) == 1 and pads[0].stat().st_size > 0
    print("PASS masks, icon overrides, keyboard, profiles, mix and output restart")


if __name__ == "__main__":
    if not __debug__ or len(sys.argv) < 2:
        sys.exit("python qa/check_controls.py tests/online-<name>")
    for arg in sys.argv[1:]:
        check(Path(arg))
