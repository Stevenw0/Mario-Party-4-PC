"""Verify the SDL virtual-pad trace produced by a two-PC Windows trial.

Test build only: apply virtual-rumble.patch in extern/aurora, rebuild and
compile the trial launcher. Set PB_VIRTUAL_RUMBLE=1, run qa/trial.py
with two peers, game 407, one seat each, then pass the trial directory.
"""
from pathlib import Path
import re
import sys

def verify(folder):
    log = (folder/"test.log").read_bytes()
    ends = re.findall(rb"END PC[01] (\d+)", log)
    assert len(ends) == 2 and ends[0] == ends[1] and b"Exception" not in log
    for player in range(2):
        pc = folder/str(player)
        assert "assigned 0 capability 1" in (pc/"qa-device.txt").read_text()
        events = [tuple(map(int, row.split())) for row in (pc/"rumble-qa.txt").read_text().splitlines()]
        durations = []
        start = None
        for stamp, low, high in events:
            if low or high:
                if start is None:
                    start = stamp
            elif start is not None:
                durations.append(stamp-start)
                start = None
        assert durations and max(durations)>0 and start is None
        print(folder.name, "player", player+1, "pulses", len(durations), "first ms", durations[0])

if __name__=="__main__":
    for directory in sys.argv[1:]:
        verify(Path(directory))
