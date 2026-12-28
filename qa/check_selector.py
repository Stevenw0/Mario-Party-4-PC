"""Check USA Rev. 0 selector metadata against local sources and previous QA."""
import ast
import csv
from pathlib import Path
import re

root = Path(__file__).resolve().parents[1]
def read(path):
    return (root / path).read_text(encoding="utf-8-sig")

source = read("launcher/Mini.cs")
catalog = {int(key): (name, int(kind), int(slots)) for key, name, kind, slots in
           re.findall(r'new\((\d+),"([^"]+)",(\d),(\d)\)', source)}
assert set(catalog) == set(range(401, 464)) - {444, 452, 454}
table = re.findall(r'DLL_m(\d+)dll, // ovl\s+(\d+), // type',
                   read("partyboard/src/game/objsub.c"))
matrix = list(csv.reader(read("docs/Online5-mini-jeux.csv").splitlines(), delimiter=";"))[1:]
assert len(matrix) == len(catalog)
for key, label, *results in matrix:
    index = int(key)
    name, kind, slots = catalog[index]
    assert name == label and table[index-401] == (key, str(kind)), key
    assert slots in (1, 2, 4)
    if index <= 443:
        assert slots == 4 and len(results) == 3 and all(r.startswith("OK") for r in results), key
linux = ast.parse(read("linux/Launcher.py"))
legacy = next(ast.literal_eval(n.value) for n in linux.body if isinstance(n, ast.Assign)
              and getattr(n.targets[0], "id", None) == "GAMES")
assert legacy == {"Menus et plateaux": 0, **{catalog[i][0]: i for i in range(401, 444)}}
print("PASS 60 games, native types, 43 network games, Linux fallback")
