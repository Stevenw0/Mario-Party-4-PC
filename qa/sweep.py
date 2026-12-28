from pathlib import Path
import sys,os,subprocess,shutil,json,time,re
base=Path(__file__).resolve().parent
root=base.parent
n=int(sys.argv[1])
folder=root/'tests'/('online-v5'+sys.argv[2])
folder.mkdir(parents=True)
keys=[int(k) for k in sys.argv[3:]] or [i for i in range(401,464) if i not in (444,452,454)]
disc=Path(os.environ['MP4_DISC']).resolve(strict=True)
src=root/os.getenv('MP_QA_BUILD','partyboard/build/install')
runner=root/os.getenv('MP_QA_RUNNER','launcher/bin')
if 'MP_TEST_TURN'.encode('utf-16le') not in (runner/'Online.dll').read_bytes():
 raise RuntimeError('Compiler le lanceur de test sans -Production')
language=os.getenv("MP_QA_LANGUAGE")
if language is not None and language not in ("0","1","2","3","4"):
 raise ValueError("MP_QA_LANGUAGE attend un entier de 0 à 4")
for i in range(n):
 d=folder/str(i)
 (d/'profile').mkdir(parents=True)
 for f in src.iterdir():
  if f.suffix in ('.exe','.dll'):shutil.copy2(f,d)
 shutil.copytree(src/'res',d/'res')
 (d/'portable.flag').touch()
 (d/'profile/config.json').write_text(json.dumps({'backend.isoPath':str(disc),**({'game.language':int(language)} if language is not None else {}),'backend.skipPreLaunchUI':True,'backend.skipBootSequence':True,'backend.wasPresetChosen':True,'video.enableVsync':False,'video.windowPreset':1,'game.allowBackgroundInput':True}))
 if sys.argv[2].startswith('final'):
  for key in keys:
   name=f'm{key}Dll.dll'
   shutil.copy2(root/os.getenv('MP_QA_MODULES','windows/Online5-USA-Rev0/Jeu')/name,d/name)
for f in ['Online.dll','Online.runtimeconfig.json']:shutil.copy2(runner/f,folder)
port=int(os.getenv("MP_PORT",53200+n))
q=''.join(map(str,keys))
(folder/'0.queue').write_text(q)
with (folder/'0.log').open('wb') as out:
 result=subprocess.run(['dotnet',str(folder/'Online.dll'),str(folder),str(n),str(port),'407','1'],env=dict(os.environ,PB_QUEUE=q),stdout=out,stderr=out,creationflags=subprocess.CREATE_NO_WINDOW)
for i in range(n):
 path=folder/str(i)/'rounds.csv'
 if path.exists():path.rename(folder/f'0-{i}.csv')
sys.exit(result.returncode)
