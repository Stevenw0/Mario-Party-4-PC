"""Rejouer les neuf cas avec les modules de la livraison Online 5."""
from recheck import root,check,rows
import datetime,subprocess,sys,os
base=root/'qa'
stamp=datetime.datetime.now().strftime('%Y%m%d-%H%M%S')
for i,(n,script,keys) in enumerate([
 (2,'jigsaw',[451,457]),(3,'jigsaw',[451,457,440]),(4,'jigsaw',[451,457]),
 (3,'dungeon3',[432]),(4,'dungeon4',[432])]):
 tag=f'final-{stamp}-{i}'
 env=os.environ.copy()
 for key in ['PB_BOTS','MP_SHIFT','PB_SKIP_NINE','MP_TEST_CPU','MP_TEST_TURN','MP_COMPARE']:
  env.pop(key,None)
 env.update(MP_PORT=str(int(env.get('MP_PORT','38480'))+i),MP_QA_SEED='451432',
            MP_SCRIPT=str(base/'inputs'/(script+'.csv')))
 subprocess.run([sys.executable,str(base/'sweep.py'),str(n),tag,*map(str,keys)],cwd=root,env=env,check=True)
 check(tag,n,keys)
 print('OK',tag,flush=True)
assert len(rows)==10
import csv
with (root/'tests'/f'controles-{stamp}.csv').open('w',encoding='utf-8-sig',newline='') as f:
 csv.writer(f,delimiter=';').writerows(rows)
