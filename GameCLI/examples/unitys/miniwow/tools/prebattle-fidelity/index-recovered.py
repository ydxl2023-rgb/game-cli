"""Build an additive catalog for verified CDN bundles using the existing resource schema."""
from pathlib import Path
import hashlib
import json
import sys
import zlib
import struct

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'research/python-libs'))
import UnityPy


def digest(data):
    return hashlib.sha256(data).hexdigest()


catalog = dict(sources=[], assets=[], exports=[])
for provenance in sorted((ROOT / 'research/downloaded-bundles').glob('*.bundle.provenance.json')):
    record = json.loads(provenance.read_text(encoding='utf-8'))
    bundle = provenance.with_name(provenance.name.removesuffix('.provenance.json'))
    raw = bundle.read_bytes()
    assert len(raw) == record['size'] and hashlib.md5(raw).hexdigest() == record['md5']
    assert struct.pack('<I', zlib.crc32(raw)).hex() == record['crc']
    relative = bundle.relative_to(ROOT).as_posix()
    sha = digest(raw)
    source_id = digest((relative + '|' + sha).encode())
    catalog['sources'].append(dict(id=source_id, path=relative, sha256=sha, size=len(raw),
        status='parsed', integrity='verified', url=record['url'], manifest=record['manifest'],
        manifest_sha256=record['manifest_sha256'], errors=[]))
    objects = {str(obj.path_id): obj for obj in UnityPy.load(str(bundle)).objects}
    for exported in record['assets']:
        obj = objects[exported['path_id']]
        asset_id = digest(f'{source_id}|{obj.assets_file.name}|{obj.path_id}'.encode())
        output = ROOT / exported['output']
        data = output.read_bytes()
        assert digest(data) == exported['sha256']
        original = exported['original_path']
        catalog['assets'].append(dict(id=asset_id, source_id=source_id,
            serialized_file=obj.assets_file.name, path_id=str(obj.path_id), type=obj.type.name,
            name=obj.peek_name() or str(obj.path_id), container_paths=[original] if original else [],
            status='exported', errors=[], system_guess='Original UI' if 'ui_atlas' in relative else 'Home opening',
            purpose_guess='Original FairyGUI package for page/controller/layout comparison' if 'ui_atlas' in relative
                else 'Original conversation portrait' if 'fullbody' in relative
                else 'Original opening effect and dependencies', confidence='source-reference',
            evidence=[provenance.relative_to(ROOT).as_posix(),
                      'UI video audit / FairyGUI package' if 'ui_atlas' in relative
                      else 'GuideStoryController / TbConversation']))
        catalog['exports'].append(dict(id=digest((asset_id + exported['output']).encode()),
            asset_id=asset_id, path=exported['output'], format=output.suffix,
            role='decoded_original', size=len(data), sha256=digest(data),
            original_layout_path=original, original_layout_basis='bundle_container' if original else 'subasset'))

catalog['summary'] = dict(scope='Recovered original opening CDN bundles',
    sources=len(catalog['sources']), assets=len(catalog['assets']), exports=len(catalog['exports']))
path = ROOT / 'research/resource-catalog/recovered-opening.json'
path.write_text(json.dumps(catalog, ensure_ascii=False, indent=2), encoding='utf-8')
print(json.dumps(catalog['summary']))
