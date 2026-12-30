from pathlib import Path
import csv,statistics,struct,hashlib,sys,re
root=Path(__file__).resolve().parents[1]
folder=root/'tests'/next((a[9:] for a in sys.argv if a.startswith('--folder=')), 'online-v5long50')
turns=next((int(a[8:]) for a in sys.argv if a.startswith('--turns=')), 50)
mode=next((a[7:] for a in sys.argv if a.startswith('--mode=')), 'C')
assert re.fullmatch('C|H|P[0-9A-F]{6}',mode)
directory={'C':'Tours','H':'Tours-Chaos1'}.get(mode,'Tours-Perso')
out=root/'tests'
s=(folder/'test.log').read_bytes().decode('cp850','replace')
data=[]
states=[]
for j in range(2):
 d=folder/str(j)/'profile'
 bank={}
 for p in (d/directory).glob('*.mp4turn'):
  raw=p.read_bytes()
  v,b,k,m,n=struct.unpack_from('<5I',raw,32)
  extra=36 if v==3 else 0
  assert v in (2,3) and (b,m,n)==(1,turns,2) and (len(raw)==564+extra or (v==2 and len(raw)==(483 if mode.startswith("P") else 476))) and raw[:32]==hashlib.sha256(raw[32:]).digest()
  if len(raw)==564+extra: assert raw[476+extra:480+extra]==b'MP4S' and raw[544+extra:551+extra].rstrip()==mode.encode()
  elif mode.startswith("P"): assert raw[476:]==mode.encode()
  bank[k]=raw[32:476+extra]
 states.append(bank)
 f,=(d/'Diagnostics').glob('*.csv')
 data.append({int(r[0]):list(map(int,r[1:6])) for r in list(csv.reader(f.read_text('utf-8-sig').splitlines(),delimiter=';'))[1:] if len(r)==7 and r[6]=='mesure'})
rows=[['Tour','Images comparées','Médiane 128 Mio','Médiane 16 Mio','Écart médian Mio','Pic 128 Mio','Pic 16 Mio','Sauvegardes identiques']]
diff=[]
for t in range(1,turns+1):
 pairs=[]
 for i in data[0].keys() & data[1].keys():
  a,b=data[0][i],data[1][i]
  if a[1]!=t:continue
  assert a[:2]==b[:2] and not a[4] and not b[4]
  pairs.append((a[2],b[2],a[2]-b[2]))
 if not pairs:break
 x,y,z=zip(*pairs)
 diff.extend(z)
 rows.append([t,len(z),*[statistics.median(c) for c in (x,y,z)],max(x),max(y),'oui' if t in states[0] and states[0][t]==states[1].get(t) else 'non'])
print(rows[-1],len(diff),statistics.median(diff),[max(r[2] for r in a.values()) for a in data])
if 'save' in sys.argv:
 assert states[0]==states[1] and set(states[0])==set(range(1,turns+1))
 assert len(rows)==turns+1 and data[0].keys()==data[1].keys()
 assert 'Exception' not in s and s.count('Session terminée')==2 and s.count('Cache de textures réduit')==1
 ends=re.findall(r'END PC[01] (\d+)',s)
 assert len(ends)==2 and len(set(ends))==1
 for a in data:
  scenes=[r[0] for r in a.values() if r[1]==turns]
  assert 78 in scenes and scenes[-1]==74
 with (out/f'{mode}-goomba{turns}.csv').open('w',encoding='utf-8-sig',newline='') as f:csv.writer(f,delimiter=';').writerows(rows)
 print('OK',ends)
