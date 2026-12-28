"""Package a local unified engine. Only static resources come from the classic archive."""
import hashlib, zipfile, sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from builds import fingerprint

engine = Path('partyboard/build/chaos')
if len(sys.argv) != 4:
    raise SystemExit('Usage: package.py OUTPUT LEGACY_ZIP EXPECTED_SHA256')
target = Path(sys.argv[1])
src = Path(sys.argv[2])
if hashlib.sha256(src.read_bytes()).hexdigest() != sys.argv[3].lower():
    raise SystemExit('Legacy package checksum mismatch')
build = fingerprint(engine, False)
assert f'Windows5="{build}"' in Path('launcher/Room.cs').read_text('utf8')
launcher = Path('launcher/bin/Online.dll').read_bytes()
assert 'GMPE01-00/online5/modes1/frame52/turn2/rumble1/'.encode('utf-16le') in launcher
assert 'MP_QA_SEED'.encode('utf-16le') not in launcher
prefix = 'Online5-USA-Rev0/'
name = 'Modes1-Rumble-USA-Rev0/'
manifest = []
native = {x.name for x in engine.glob('*.dll')} | {'partyboard.exe'}
with zipfile.ZipFile(src) as old, zipfile.ZipFile(target,'x',zipfile.ZIP_DEFLATED,compresslevel=5) as new:
    for info in old.infolist():
        assert info.filename.startswith(prefix)
        rel = info.filename[len(prefix):]
        if rel == 'SHA256.txt' or info.is_dir():
            continue
        if rel.startswith('Jeu/') and rel.lower().endswith(('.dll','.exe')):
            binary = rel[4:]
            native.remove(binary)
            data = (engine/binary).read_bytes()
            assert all(x not in data for x in (b'PB_CPU_TEST',b'PB_TURNS_TEST',b'PB_BOARD_TEST',b'PB_VIRTUAL_RUMBLE',b'PB_DICE_ONLY',b'controls-qa.txt',b'qa-events.txt',b'qa-device.txt'))
        elif rel in ('Online.dll','Online.exe','Online.runtimeconfig.json'):
            if rel == 'Online.exe':
                rel = 'MP4.exe'
            data = (Path('launcher/bin')/rel).read_bytes()
        else:
            data = old.read(info)
        if rel == 'DEMARRER-ICI.txt':
            data = ("""MARIO PARTY 4 PC · CLASSIQUE + CHAOS · Windows x64 · USA Rev. 0
Correctif vibrations · Utiliser cette version sur tous les PC du salon.
Extraire dans un nouveau dossier. Ouvrir MP4.exe avec .NET Desktop 10.

LOCAL
Choisir Local puis Classique, Chaos ou Personnalisé. Dans Personnaliser,
cocher les règles Chaos et laisser les autres en Classique. Cliquer sur
Appliquer puis Jouer en local. Les règles sont fixes pendant la partie.
Autre accès local via Jeu/partyboard.exe. Le bouton Classic, Chaos ou
Custom change de mode. Settings > Rules permet de régler les 24 options.
Chez Grand Boo, en mode Chaos, un vol coûte 15 ou 150 pièces.

RÉSEAU
Les deux PC Windows doivent utiliser cette version. Les anciennes invitations
ne fonctionnent plus. Les invités confirment les règles envoyées par l’hôte.
Le crossplay Linux reste à valider.

SAUVEGARDES
Les tours réseau se trouvent dans Jeu/profile/Tours pour Classique,
Tours-Chaos1 pour Chaos et Tours-Perso pour Personnalisé. Le mode de la
sauvegarde est repris automatiquement. Pour conserver les anciens tours,
copier les dossiers Tours et Tours-Chaos1 sans écraser d’autres fichiers.
Les cartes mémoire locales sont séparées par mode et par configuration.
La carte classique reste MemoryCardA.USA.raw. Une ancienne carte Chaos 1
peut être copiée sous le nom MemoryCardA.USA-Chaos1.raw dans Jeu/profile.
Conserver les originaux. Ne jamais écraser une carte déjà utilisée.

""" + data.decode('utf-8-sig').replace('Online.exe', 'MP4.exe')).encode()
        manifest.append(hashlib.sha256(data).hexdigest()+'  '+rel+'\n')
        new.writestr(name+rel,data)
    assert not native, native
    new.writestr(name+'SHA256.txt',''.join(manifest))
with zipfile.ZipFile(target) as z:
    assert z.testzip() is None
print(target,hashlib.sha256(target.read_bytes()).hexdigest())
