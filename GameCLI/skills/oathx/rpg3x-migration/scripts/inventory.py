"""Read-only source inventory. Skips junctions, caches and credentials."""
import argparse
import hashlib
import json
import os
from pathlib import Path


def scan(root, relative, suffixes):
    base = root / relative
    if not base.is_dir():
        return []
    rows = []
    for directory, dirs, files in os.walk(base, followlinks=False):
        dirs[:] = sorted(d for d in dirs if d not in {
            'Library', 'Temp', 'Logs', 'obj', 'bin', 'node_modules', '.git', '.svn'
        } and not (getattr((Path(directory) / d).lstat(), 'st_file_attributes', 0) & 1024))
        for name in sorted(files):
            path = Path(directory) / name
            if path.suffix.lower() not in suffixes or path.is_symlink():
                continue
            data = path.read_bytes()
            rows.append({'path': path.relative_to(root).as_posix(), 'bytes': len(data),
                         'sha256': hashlib.sha256(data).hexdigest()})
    return rows


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source', required=True)
    parser.add_argument('--output', required=True)
    args = parser.parse_args()
    root, output = Path(args.source).resolve(), Path(args.output).resolve()
    if not (root / 'programmer/code/Scripts/Application.lua').is_file():
        parser.error('Expected rpg3x v0 source tree was not found')
    if output == root or root in output.parents:
        parser.error('Inventory output must be outside the read-only legacy source')
    groups = {
        'lua': scan(root, 'programmer/code/Scripts', {'.lua'}),
        'bridge': scan(root, 'programmer/code/Sources', {'.cs'}),
        'tables': scan(root, 'design/config', {'.xls', '.xlsx'}),
        'widgetPrefabs': scan(root, 'client/client/Assets/Resources/Widgets', {'.prefab'}),
        'artWidgetPrefabs': scan(root, 'client/client/Assets/Art/UI/Widgets', {'.prefab'}),
        'scenes': scan(root, 'client/client/Assets/Scenes', {'.unity'}),
    }
    version = root / 'client/client/ProjectSettings/ProjectVersion.txt'
    result = {'schemaVersion': 1, 'source': str(root),
              'unityVersion': version.read_text(encoding='utf-8').splitlines()[0],
              'scope': 'File inventory only; not a behavioral or runtime audit. No source writes.',
              'counts': {key: len(value) for key, value in groups.items()}, 'groups': groups}
    output.parent.mkdir(parents=True, exist_ok=True)
    with output.open('x', encoding='utf-8') as stream:
        json.dump(result, stream, ensure_ascii=False, indent=2)
        stream.write('\n')
    print(json.dumps(result['counts'], ensure_ascii=False))


if __name__ == '__main__':
    main()
