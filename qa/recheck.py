from pathlib import Path
import re,csv,sys,os
root=Path(__file__).resolve().parents[1]
src=root/os.getenv('MP_QA_MODULES','windows/Online5-USA-Rev0/Jeu')
doc=root/'tests'
names={451:'Jigsaw Jitters',440:"Bowser’s Bigger Blast",457:'Bowser Wrestling',432:'Dungeon Duos',450:'The Final Battle!'}
scenes={451:59,457:63,440:48,432:40}
rows=[['ID','Jeu','Instances','Commandes','Image de retour','Résultat']]
def check(tag,n,ids):
 d=root/'tests'/('online-v5'+tag)
 log=(d/'0.log').read_bytes().decode('cp850','replace')
 assert log.count('Session termin')==n and 'Exception' not in log and len(re.findall(r'END PC\d+ ',log))==n,tag
 from check_sweep import check as verify
 verify(d)
 assert len(set(re.findall(r'END PC. (\d+)',log)))==1
 times=[]
 for j in range(n):
  assert [int(r.split(';')[1]) for r in (d/f'0-{j}.csv').read_text().splitlines()]==ids
  stream=[int(l.split(';')[0]) for l in (d/str(j)/'pace.csv').read_text().splitlines()]
  seq=[]
  end=0
  for key in ids:
   module=f'm{key}Dll.dll'
   assert (d/str(j)/module).read_bytes()==(src/module).read_bytes()
   start=stream.index(scenes[key],end)
   end=stream.index(1,start)
   seq.append(end)
  times.append(seq)
 assert all(r==times[0] for r in times)
 print(tag,ids,times[0])
 for key,t in zip(ids,times[0]):
  mode='Rejeu' if key in (451,432) else 'Gâchettes'
  rows.append([key,names[key],n,mode,t,'OK'])
