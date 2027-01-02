from pathlib import Path
import shutil,json,os,sys,subprocess
root=Path(__file__).resolve().parents[1]
disc=Path(os.environ['MP4_DISC']).resolve(strict=True)
src=root/os.getenv('MP_QA_BUILD','partyboard/build/install')
runner=root/os.getenv('MP_QA_RUNNER','launcher/bin')
if 'MP_TEST_TURN'.encode('utf-16le') not in (runner/'Online.dll').read_bytes():
 raise RuntimeError('Compiler le lanceur de test sans -Production')
dest=root/'tests'/('online-'+sys.argv[1])
presets = [1] * int(sys.argv[2])
if 'MP_QA_WINDOWS' in os.environ:
 presets = [int(x) for x in os.environ['MP_QA_WINDOWS'].split(',')]
 if len(presets) != int(sys.argv[2]) or any(x not in range(9) for x in presets):
  raise ValueError('MP_QA_WINDOWS attend un indice de fenêtre de 0 à 8 par client')
dest.mkdir(parents=True)
for i in range(int(sys.argv[2])):
 d=dest/str(i)
 (d/'profile').mkdir(parents=True)
 for f in src.iterdir():
  if f.suffix in ('.dll','.exe'):shutil.copy2(f,d)
 shutil.copytree(src/'res',d/'res')
 (d/'portable.flag').touch()
 # Reproduce asymmetric native save settings without opening the real card in-game.
 card=os.getenv('MP_QA_CARD_'+str(i))
 if card:
  source=Path(card).resolve(strict=True)
  if source.name not in ('MemoryCardA.EUR-Ultimate.raw','MemoryCardA.USA-Ultimate.raw'):
   raise ValueError('Expected an Ultimate Chaos test card')
  shutil.copyfile(source,d/'profile'/source.name)
 if i==0 and os.getenv('MP_QA_RESUME'):
  source=Path(os.environ['MP_QA_RESUME']).resolve(strict=True)
  if source.suffix!='.mp4turn' or source.parent.name not in ('Tours','Tours-Chaos1','Tours-Perso'):
   raise ValueError('Expected a turn checkpoint in its original bank')
  bank=d/'profile'/source.parent.name
  bank.mkdir()
  shutil.copy2(source,bank/source.name)
 language=os.getenv('MP_QA_LANGUAGE')
 if language is not None and language not in ('0','1','2','3','4'):
  raise ValueError('MP_QA_LANGUAGE attend un entier de 0 à 4')
 video = {'video.lockAspectRatio':True,'video.wideMode':0,'game.internalResolutionScale':1} if os.getenv('MP_QA_AUTO_VIEW')=='1' else {}
 (d/'profile/config.json').write_text(json.dumps({**video,**({'game.language':int(language)} if language is not None else {}),'backend.isoPath':str(disc),'backend.skipPreLaunchUI':True,'backend.skipBootSequence':True,'backend.wasPresetChosen':True,'video.enableVsync':False,'video.windowPreset':presets[i],'game.allowBackgroundInput':True}))
for f in ['Online.dll','Online.runtimeconfig.json']:shutil.copy2(runner/f,dest)
with (dest/'test.log').open('wb') as log:
 r=subprocess.run(['dotnet',str(dest/'Online.dll'),str(dest),*sys.argv[2:]],stdout=log,stderr=log,creationflags=subprocess.CREATE_NO_WINDOW)
print(dest.name,r.returncode)
sys.exit(r.returncode)
