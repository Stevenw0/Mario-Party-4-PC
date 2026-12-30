"""Replay the documented patch order using a temporary checkout, leaving worktrees alone."""
import argparse
import os
from pathlib import Path
import subprocess
import tempfile

root = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser()
parser.add_argument('source', type=Path, help='PartyBoard checkout with initialized submodules')
args = parser.parse_args()
source = args.source.resolve()
lines = (root / 'docs/Compilation.md').read_text(encoding='utf-8-sig').splitlines()
base = next(line.split()[-1] for line in lines if line.startswith('git -C partyboard checkout '))
seen = set()
with tempfile.TemporaryDirectory() as tmp:
    indexes = {}
    work = Path(tmp) / 'source'
    for sub in map(Path, ['.', 'extern/aurora', 'extern/musyx']):
        repo = source / sub
        dest = work / sub
        dest.mkdir(parents=True, exist_ok=True)
        rev = base if repo == source else subprocess.check_output(
            ['git', '-C', source, 'rev-parse', base + ':' + sub.as_posix()], text=True).strip()
        indexes[sub] = dict(os.environ, GIT_INDEX_FILE=str(Path(tmp) / str(len(indexes))))
        subprocess.run(['git', '-C', repo, 'read-tree', rev], env=indexes[sub], check=True)
        subprocess.run(['git', '-C', repo, 'checkout-index', '--all', '--prefix=' + dest.as_posix() + '/'],
                       env=indexes[sub], check=True)
    for line in lines:
        if not line.startswith('git -C partyboard') or ' apply ' not in line:
            continue
        _, _, folder, _, *flags, name = line.split()
        sub = Path(folder).relative_to('partyboard')
        repo = source / sub
        patch = root / 'patches' / Path(name).name
        if not set(flags) <= {'--ignore-space-change'} or patch in seen:
            raise ValueError(line)
        if sub not in indexes:
            raise ValueError(folder)
        subprocess.run(['git', 'apply', '--whitespace=nowarn', *flags, patch], cwd=work/sub, check=True)
        seen.add(patch)
    subprocess.run(['git', 'apply', '--check', '--ignore-space-change', root/'qa/auto-view.patch', root/'qa/restore-view.patch'],
                   cwd=work, check=True)
if not seen or seen != set((root / 'patches').glob('*.patch')):
    raise ValueError('Patch list differs from docs/Compilation.md')
print(f'PASS {len(seen)} patches across {len(indexes)} repositories')
