"""Check two local clients from qa/trial.py. Usage: python qa/check_party.py tests/online-foo Q052000 5 1"""
from pathlib import Path
import csv, hashlib, re, struct, sys
folder=Path(sys.argv[1])
mode=sys.argv[2]
turns,board=map(int,sys.argv[3:5])
first_turn=int(sys.argv[5]) if len(sys.argv)>5 else 1
assert 5<=turns<=50 and 0<=board<6 and 1<=first_turn<=turns
if mode.startswith('Q'):
    assert re.fullmatch('Q[0-9]{2}[012]000',mode) and int(mode[1:3])==turns
bank={'C':'Tours','H':'Tours-Chaos1'}.get(mode,'Tours-Perso')
copies=[]
traces=[]
for pc in ('0','1'):
    root=folder/pc/'profile'
    saves={}
    for file in (root/bank).glob('*.mp4turn'):
        raw=file.read_bytes()
        version = struct.unpack_from('<I',raw,32)[0]
        assert version in (2,3)
        extra = 36 if version == 3 else 0
        assert len(raw)==(571 if mode.startswith('X') else 564)+extra
        assert raw[:32]==hashlib.sha256(raw[32:]).digest() and raw[476+extra:480+extra]==b'MP4S'
        assert raw[544+extra:-13].rstrip()==mode.encode()
        state=raw[32:476+extra]
        v,b,t,limit,players=struct.unpack_from('<5I',state)
        assert (v,b,limit,players)==(version,board,turns,2) and t not in saves
        assert state[36]==t and state[37]==limit
        # The checkpoint precedes the last-five ceremony on its first turn.
        assert bool(state[32+0x3a+1]&1)==(t>turns-4),(t,state[123-32])
        saves[t]=state
    assert sorted(saves)==list(range(first_turn,turns+1))
    copies.append(saves)
    report,=(root/'Diagnostics').glob('*.csv')
    rows=list(csv.reader(report.read_text('utf-8-sig').splitlines(),delimiter=';'))[1:]
    assert rows[-1][-1]=='fin' and rows[-1][1:3]==['74',str(turns)]
    assert any(r[1:3]==['78',str(turns)] for r in rows)
    traces.append([r[:3] for r in rows])
assert copies[0]==copies[1] and traces[0]==traces[1]
log=(folder/'test.log').read_bytes()
ends=sorted(re.findall(rb'END PC([01]) (\d+)',log))
assert b'Exception' not in log and [p for p,n in ends]==[b'0',b'1']
assert ends[0][1]==ends[1][1]
frames=int(ends[0][1])
assert frames==int(traces[0][-1][0])
# Compare scene and turn, ignoring wall-clock timestamps, even between samples.
with (folder/'0/pace.csv').open('rb') as host, (folder/'1/pace.csv').open('rb') as guest:
    frame=0
    for frame,(left,right) in enumerate(zip(host,guest,strict=True),1):
        state=int(left.split(b';',1)[0])
        assert state==int(right.split(b';',1)[0]),('scene or turn mismatch',frame)
    assert frame==frames and state==(turns<<16 | 74)
print('PASS',mode,board,first_turn,'through',turns,frames,'frames, last-five effect',copies[0][turns][41])
