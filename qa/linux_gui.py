"""Run with python3 qa/linux_gui.py /path/to/Online or ... dotnet /path/to/Online.dll."""
import json
from pathlib import Path
import sys
import tempfile
import time

sys.path.insert(0,str(Path(__file__).resolve().parents[1]/"linux"))
import Launcher as ui


def wait(condition):
    until=time.monotonic()+12
    while not condition():
        root.update()
        if time.monotonic()>until:
            raise TimeoutError(app.status.get())
        time.sleep(0.03)


with tempfile.TemporaryDirectory() as work:
    import shutil
    ui.ROOT=Path(work)
    if len(sys.argv)==3:
        for ext in (".dll",".runtimeconfig.json"):
            shutil.copy(Path(sys.argv[2]).with_suffix(ext),ui.ROOT/("Online"+ext))
        ui.ENGINE=[sys.argv[1],str(ui.ROOT/"Online.dll")]
    else:
        source=Path(sys.argv[1]).resolve()
        for f in source.parent.iterdir():
            if f.is_file() and (f.name.startswith("Online") or f.suffix in (".so",".dll")):
                shutil.copy(f,ui.ROOT/f.name)
        ui.ENGINE=[str(ui.ROOT/"Online")]
    ui.PROFILE=ui.ROOT/"Jeu/profile"
    ui.PROFILE.mkdir(parents=True)
    file=ui.PROFILE/"config.json"
    initial={"game.internalResolutionScale":3,"video.enableVsync":False,"user.key":"preserved"}
    file.write_text(json.dumps(initial))
    disc=ui.ROOT/"test header.iso"
    disc.write_bytes(b"GMPE01\0\0")
    for f in ("partyboard","partyboard.exe"):
        (ui.ROOT/"Jeu"/f).write_bytes(b"hash input only")
    root=ui.tk.Tk()
    root.withdraw()
    app=ui.Launcher(root)
    root.update()
    assert app.run.cget("state")!="disabled",app.status.get()
    for mode in ("local","join","host"):
        app.mode.set(mode)
        app.mode_changed()
        root.update()
        assert app.tabs.winfo_reqwidth()<740 and app.tabs.winfo_reqheight()<520
    assert app.selection()=="C" and len(app.labels)==24
    app.preset_mode.current(1)
    assert app.bits(app.selection())==0xffffff
    app.preset_mode.current(2)
    app.custom="P800405"
    assert app.request("host")["Rules"]=="P800405"
    for index in (1,2):
        app.preset(index)
        app.volume.set(36)
        app.start("save")
        wait(lambda:app.proc is None)
        cfg=json.loads(file.read_text())
        assert cfg["video.windowPreset"]==index and cfg["game.enableFpsOverlay"] and cfg["audio.masterVolume"]==36
    for mode in range(4):
        app.aspect.current(mode)
        app.size.current(6 + mode % 3)
        app.flags["video.msaa4x"].set(True)
        app.start("save")
        wait(lambda:app.proc is None)
        cfg=json.loads(file.read_text())
        assert cfg["video.lockAspectRatio"] == (mode != 3)
        assert cfg["video.wideMode"] == (1 if mode == 3 else mode)
        assert cfg["video.windowPreset"] == 6 + mode % 3 and cfg["video.msaa4x"]
        app.reload()
        assert app.aspect.current() == mode
    app.restore()
    assert json.loads(file.read_text())==dict(initial,**{"audio.masterVolume":36})
    print("PASS layout, two presets, restoration, audio and custom setting")
    app.disc.set(str(disc))
    app.ip.insert(0,"127.0.0.1")
    app.port.delete(0,"end")
    app.port.insert(0,"51948")
    app.start()
    wait(lambda:app.code.get("1.0","end-1c") or app.proc is None)
    assert app.code.get("1.0","end-1c").startswith("mp4-online5-room8|D|127.0.0.1|51948|"),app.status.get()
    assert app.code.get("1.0","end-1c").endswith("|P800405")
    app.cancel()
    wait(lambda:app.proc is None)
    assert not app.code.get("1.0","end-1c")
    assert "mp4-online5" not in file.read_text()
    print("PASS QUIC room, private invitation, cancellation")
    app.mode.set("join")
    app.mode_changed()
    app.code.insert("1.0","invalid")
    app.start()
    wait(lambda:app.proc is None)
    assert "Invitation invalide" in app.status.get(),app.status.get()
    print("PASS invalid invitation rejected")
    root.destroy()
