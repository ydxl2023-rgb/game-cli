"""Recover explicitly selected original bundles using the game's installed manifest."""
from pathlib import Path
import argparse
import hashlib
import json
import re
import struct
import sys
import urllib.request
import zlib

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'research/python-libs'))
import UnityPy


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--manifest', type=Path, required=True)
    parser.add_argument('--base-url', required=True)
    parser.add_argument('bundles', nargs='+', help='Exact un-hashed bundle names from the manifest')
    args = parser.parse_args()
    manifest = args.manifest.read_bytes()
    output = ROOT / 'research/downloaded-bundles'
    output.mkdir(parents=True, exist_ok=True)
    records = []
    for name in args.bundles:
        needle = name.encode()
        index = manifest.index(struct.pack('<H', len(needle)) + needle) + 2 + len(needle)
        # YooAsset 2.3.1: bundle-name, Unity CRC, file MD5, file CRC, file size.
        unity_crc = struct.unpack_from('<I', manifest, index)[0]
        index += 4
        values = []
        for _ in range(2):
            size = struct.unpack_from('<H', manifest, index)[0]
            index += 2
            values.append(manifest[index:index + size].decode())
            index += size
        md5, crc = values
        assert re.fullmatch('[0-9a-f]{32}', md5)
        size = struct.unpack_from('<q', manifest, index)[0]
        filename = name.removesuffix('.bundle') + '_' + md5 + '.bundle'
        path = output / filename
        url = args.base_url.rstrip('/') + '/StreamingAssets/' + filename
        data = path.read_bytes() if path.exists() else urllib.request.urlopen(url, timeout=30).read()
        assert len(data) == size, (name, len(data), size)
        assert hashlib.md5(data).hexdigest() == md5
        assert struct.pack('<I', zlib.crc32(data)).hex() == crc
        path.write_bytes(data)
        environment = UnityPy.load(str(path))
        containers = {pointer.path_id: key for key, pointer in environment.container.items()}
        assets = []
        for obj in environment.objects:
            if obj.type.name == 'AssetBundle':
                continue
            source_path = containers.get(obj.path_id)
            relative = Path(source_path) if source_path else Path('_subassets') / name / obj.type.name / str(obj.path_id)
            target = ROOT / 'extracted-resources' / relative
            target.parent.mkdir(parents=True, exist_ok=True)
            if obj.type.name in ('Texture2D', 'Sprite'):
                target = target.with_suffix('.png')
                obj.read().image.save(target)
            elif obj.type.name == 'TextAsset':
                script = obj.read().m_Script
                data = script.encode('utf-8', errors='surrogateescape') if isinstance(script, str) else bytes(script)
                target.write_bytes(data)
            else:
                target = Path(str(target) + '.json')
                target.write_text(json.dumps(obj.read_typetree(), ensure_ascii=False, indent=2,
                    default=lambda value: list(value) if isinstance(value, bytes) else str(value)), encoding='utf-8')
            assets.append(dict(path_id=str(obj.path_id), type=obj.type.name, original_path=source_path,
                output=target.relative_to(ROOT).as_posix(), sha256=hashlib.sha256(target.read_bytes()).hexdigest()))
        record = dict(url=url, manifest=args.manifest.name, manifest_sha256=hashlib.sha256(manifest).hexdigest(),
            md5=md5, crc=crc, unity_crc=unity_crc, size=size, assets=assets)
        (output / (filename + '.provenance.json')).write_text(json.dumps(record, ensure_ascii=False, indent=2), encoding='utf-8')
        records.append(dict(bundle=filename, bytes=size, objects=len(assets)))
    print(json.dumps(records, ensure_ascii=False))


if __name__ == '__main__':
    main()
