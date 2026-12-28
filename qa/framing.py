"""Check F4 exports from the Windows framing tests (internal scale 1x)."""
from pathlib import Path
import re
import sys

# preset, wideMode, local game, surface, content, overlay
cases = {
    "ultra-auto": (12, 0, 433, "1680x720", "853x480", 41),
    "ultra-force": (12, 2, 433, "1680x720", "1120x480", 41),
    "ultra-limit-411": (12, 2, 411, "1680x720", "853x480", 19),
    "ultra-limit-414": (12, 2, 414, "1680x720", "853x480", 22),
    "ultra-limit-439": (12, 2, 439, "1680x720", "853x480", 47),
    "ultra-limit-455": (12, 2, 455, "1680x720", "853x480", 61),
    "ultra-limit-456": (12, 2, 456, "1680x720", "853x480", 62),
    "ultra-43": (12, 1, 433, "1680x720", "640x480", 41),
    "normal": (3, 0, 433, "1280x720", "853x480", 41),
    "tall": (9, 0, 433, "1440x900", "768x480", 41),
    "instructions": (12, 0, 407, "1680x720", "640x480", 3),
    "second-tall": (6, 0, 442, "1280x800", "768x480", 50),
}

def verify(name, report):
    _, _, _, window, content, scene = cases[name]
    if not re.search(rf"\b{window}\s+Scene {scene}\b", report) or f"Render {content}" not in report.splitlines():
        raise ValueError(f"{name} expected {window} / {content} in scene {scene}, got {report}")
    print("PASS", name, window, content)

import ctypes as c,subprocess as sp,os,shutil,json,time
from ctypes import wintypes as w
import tempfile
u=c.windll.user32
src=Path(sys.argv[1] if len(sys.argv)>1 else 'partyboard/build/local')
Path('tests').mkdir(exist_ok=True)
d=Path(tempfile.mkdtemp(prefix='framing-',dir='tests')).resolve()
print(d,flush=True)
(d/'profile').mkdir(parents=True,exist_ok=True)
for f in src.iterdir():
 if f.suffix in ('.exe','.dll'):shutil.copy2(f,d)
shutil.copytree(src/'res',d/'res',dirs_exist_ok=True)
(d/'portable.flag').touch()
for name,(preset,wide,game,_,_,_) in cases.items():
 mode='auto'
 cfg={'backend.isoPath':os.environ['MP4_DISC'],'backend.graphicsBackend':mode,'backend.skipPreLaunchUI':True,'backend.skipBootSequence':True,'backend.wasPresetChosen':True,'video.windowPreset':preset,'video.wideMode':wide,'video.lockAspectRatio':True,'game.allowBackgroundInput':True,'game.pauseOnFocusLost':False}
 cfg.update({'video.fxaa':True,'video.anisotropy':4,'game.internalResolutionScale':1,'audio.masterVolume':0})
 (d/'profile/config.json').write_text(json.dumps(cfg))
 export=d/'profile/Selector/Diagnostics/performance.txt'
 old=export.stat().st_mtime_ns if export.exists() else 0
 with (d/(name+'.txt')).open('wb') as log:
  cpu = dict(PB_SERIES="1", PB_ORDER="0123", PB_HUMAN_MASK="0") if name.startswith("ultra-limit-") else {}
  p=sp.Popen([str(d/'partyboard.exe')],cwd=d,stdout=log,stderr=log,env=dict(os.environ,PB_MATCH=str(game),PB_ARCADE='1',PB_SEATS='1',PB_CAST='7351',PB_LEVEL='1',SDL_AUDIO_DRIVER='dummy',SDL_WINDOW_ACTIVATE_WHEN_SHOWN='0',**cpu))
  @c.WINFUNCTYPE(w.BOOL,w.HWND,w.LPARAM)
  def cb(h,_):
   pid=w.DWORD()
   u.GetWindowThreadProcessId(h,c.byref(pid))
   if pid.value==p.pid:
    buf=c.create_unicode_buffer(256)
    u.GetWindowTextW(h,buf,256)
    if u.IsWindowVisible(h) and buf.value.startswith("PartyBoard "):
     if closing or i>140:u.PostMessageW(h,0x10,0,0)
     elif i%10==0 and i>=30:
      u.PostMessageW(h,256,115,0x3e0001)
      u.PostMessageW(h,257,115,0xc03e0001)
   return True
  closing=False
  matched=False
  try:
   for i in range(160):
    if p.poll() is not None:break
    u.EnumWindows(cb,0)
    if export.exists() and export.stat().st_mtime_ns>old:
     report=export.read_text()
     # On an overlay change the first F4 report can still show the previous framebuffer.
     if report:
      old=export.stat().st_mtime_ns
      current=re.search(rf"\bScene {cases[name][-1]}\b",report) and "Render " in report
      closing=bool(current and (not name.startswith("ultra-limit-") or matched))
      matched=bool(current)
    time.sleep(.15)
  finally:
   if p.poll() is None:p.terminate()
   code=p.wait()
  if code or not closing:raise RuntimeError(f'{name} failed, exit {code}')
  verify(name,report)
