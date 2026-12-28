"""Identifiants des moteurs effectivement publiés pour Online 5."""
from pathlib import Path
import hashlib,sys
def fingerprint(folder,linux):
    executable="partyboard" if linux else "partyboard.exe"
    suffix=".so" if linux else ".dll"
    files=sorted([folder/executable,*folder.glob("*"+suffix)],key=lambda p:p.name.upper())
    assert len(files)>5 and all(x.name.isascii() for x in files)
    digest=hashlib.sha256()
    for path in files:
        digest.update(hashlib.sha256(path.read_bytes()).digest())
    return digest.hexdigest().upper()
if __name__=="__main__":
    for d in sys.argv[1:]:
        p=Path(d)
        print("ENGINE",d,fingerprint(p,(p/'partyboard').exists()))
