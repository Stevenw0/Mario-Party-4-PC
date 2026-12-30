"""Windows smoke test of the native save buffers. Does not mount a card or start the game."""
import ctypes as c
import os
import subprocess
import sys
import tempfile
from pathlib import Path


def check(folder, slot, turn, write):
    with os.add_dll_directory(str(folder)):
        dll = c.CDLL(str(folder / 'dol.dll'))
    buf = (c.c_ubyte * 16384).in_dll(dll, 'saveBuf')
    stats = (c.c_ubyte * 272).in_dll(dll, 'GWGameStat')
    system = (c.c_ubyte * 8).in_dll(dll, 'GWSystem')
    if write:
        system[4], system[5] = turn, 20
        stats[0x10e] = 0x40  # party_continue on PC
        stats[0x20] = turn + 50
        before = bytes(stats)
        enabled = int(os.environ['PB_UNLOCK_ALL'])
        assert dll.partyboard_settings_unlock_bowsers_gnarly_party() == enabled
        assert all(dll.GWMGAvailGet(i) == enabled for i in range(401, 465))
        assert bytes(stats) == before
        dll.SLSaveBoard()
        dll.SLCommonSet()
        dll.SLCheckSumSet()
        slot.write_bytes(bytes(buf))
    else:
        buf[:] = slot.read_bytes()
        assert dll.SLCheckSumCheck()
        assert bytes(buf[-160:]).split(b'\0', 1)[0] == b'PBSEED1:' + os.environ['PB_MODE'].encode()
        dll.SLLoadGameStat()
        dll.SLLoadBoard()
        assert stats[0x10e] & 0x40 and stats[0x20] == turn + 50
        assert system[4:6] == [turn, 20]
        buf[500] ^= 1
        assert not dll.SLCheckSumCheck()


if __name__ == '__main__':
    folder = Path(sys.argv[1]).resolve()
    if len(sys.argv) > 2:
        check(folder, Path(sys.argv[2]), int(sys.argv[3]), sys.argv[4] == 'write')
    else:
        with tempfile.TemporaryDirectory() as tmp:
            for action in ('write', 'read'):
                for turn in (3, 17):
                    mode = 'UFFFFFF164' + f'{turn:04X}' + '1F000111' + '01'*14 + '200' + '01'*7 + '201320532010A010A0AFFF00000FFF3FF3BFF1FFF3' + '0'*16 + '0644731'
                    env = dict(os.environ, PB_SHARED_ULTIMATE='1', PB_MODE=mode,
                               PB_UNLOCK_ALL=str(int(turn == 3)), PB_ONLINE_PIPE='isolated')
                    subprocess.run([sys.executable, __file__, folder, Path(tmp)/str(turn), str(turn), action],
                                   check=True, env=env)
                    print('PASS', action, 'seed and turn', turn)
