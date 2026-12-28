"""Validate a completed local Goomba test. No save data leaves the test folder."""
from pathlib import Path
import hashlib,sys,struct,re,csv
root=Path(sys.argv[1])
s=(root/'test.log').read_bytes().decode('cp850','replace')
assert s.count('Session terminée')==2 and 'Exception' not in s
ends=re.findall(r'END PC[01] (\d+)',s)
assert len(ends)==2 and len(set(ends))==1
states=[]
for j in range(2):
    bank={}
    profile=root/str(j)/'profile'
    for f in (profile/'Tours').glob('*.mp4turn'):
        raw=f.read_bytes()
        assert len(raw) in (476,564) and hashlib.sha256(raw[32:]).digest()==raw[:32]
        ver,board,t,turns,seats=struct.unpack_from('<5I',raw,32)
        assert (ver,board,turns,seats)==(2,1,20,2) and t not in bank
        if len(raw)==564: assert raw[476:480]==b'MP4S' and raw[544:551].rstrip()==b'C'
        bank[t]=raw[32:476]
    states.append(bank)
    f,=(profile/'Diagnostics').glob('*.csv')
    with f.open(encoding='utf-8-sig') as file:
        data=list(csv.DictReader(file,delimiter=';'))
    scenes=[int(row['Scene']) for row in data if row['Tour']=='20' and row['Etat']=='mesure']
    assert 78 in scenes and scenes[-1]==74 and data[-1]['Etat']=='fin'
assert states[0]==states[1] and set(states[0])==set(range(1,21))
print('PASS: 20/20 equal saves, results, menu and clean exit on both instances, frames',ends)
