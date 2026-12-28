"""Validate a packaged Windows build against the upstream schema (pip install jsonschema)."""
import argparse
import hashlib
import json
import re
from pathlib import Path
from zipfile import ZipFile

import jsonschema


def check(archive, schema, public=False):
    source = Path(__file__).resolve().parents[1] / 'recomplauncher.json'
    with ZipFile(archive) as package:
        names = package.namelist()
        sums = package.read('SHA256.txt').decode().splitlines()
        expected = {path: digest for digest, path in (line.split('  ', 1) for line in sums)}
        if sorted(names) != sorted([*expected, 'SHA256.txt']):
            raise ValueError('Missing, duplicate or untracked ZIP entries')
        flagged = []
        for path, digest in expected.items():
            if path.lower().endswith(('.raw', '.iso', '.ciso', '.mp4turn', '.log')) or 'profile' in path.lower().split('/'):
                raise ValueError('Private file: ' + path)
            data = package.read(path)
            if public:
                pattern = rb'(?i)[a-z]:[\\/](?:users[\\/]|codex[\\/]|[^\x00\r\n]{1,512}\.pdb\x00)'
                if any(re.search(pattern, chunk) for chunk in (data, data[::2], data[1::2])):
                    flagged.append(path)
            if hashlib.sha256(data).hexdigest() != digest:
                raise ValueError('Checksum mismatch: ' + path)
        raw = package.read('recomplauncher.json')
        if raw != source.read_bytes():
            raise ValueError('Stale manifest')
        manifest = json.loads(raw)
        jsonschema.validate(manifest, json.loads(schema.read_bytes()))
        for name in [*manifest['start']['program'], 'Online.dll', 'Online.runtimeconfig.json',
                     'Jeu/partyboard.exe', 'Jeu/portable.flag', 'LICENSE', 'THIRD_PARTY_NOTICES.md']:
            package.getinfo(name)
        required_runtime = {'Jeu/' + name for name in
                            (source.parent / 'windows/runtime-files.txt').read_text().splitlines()}
        required_runtime.add('Jeu/portable.flag')
        actual_runtime = {name for name in names if name.startswith('Jeu/')}
        if actual_runtime != required_runtime:
            raise ValueError(f'Unmatched runtime entries: {actual_runtime ^ required_runtime}')
        if package.read('Jeu/res/icon.png') != (source.parent / 'launcher/public-icon.png').read_bytes():
            raise ValueError('Unexpected native icon')
        for notice in (source.parent / 'licences').iterdir():
            if notice.is_file() and package.read('licences/' + notice.name) != notice.read_bytes():
                raise ValueError('Stale notice: ' + notice.name)
        print(f'PASS schema, executable paths and {len(expected)} packaged files')
        if flagged:
            raise ValueError(f'Check build paths in {len(flagged)} files: {flagged}')


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('archive', type=Path)
    parser.add_argument('schema', type=Path)
    parser.add_argument('--public', action='store_true', help='Flag embedded Windows build paths for review')
    args = parser.parse_args()
    check(args.archive, args.schema, args.public)
