"""Read only original bundle provenance and linked hero assets. Keep portable hashes."""
import hashlib
import json
from pathlib import Path
import re
from PIL import Image, ImageChops
from roster_all import ROOT, WORK, ALL, MANIFEST, deployment, heroes, model_path, native, save

assert __debug__
manifest=json.loads(MANIFEST.read_bytes())
models={m['heroId']:m for m in manifest['models']}
assert set(models)==set(ALL)
out=[]
for k in ALL:
    model=models[k]
    name=model['name']
    path=model_path(k)
    assert path==model['nativePath']
    actual=ROOT/'client'/path
    source=WORK/'recovery/extracted-resources/assets/data/spines'/name
    bundle=Path(model['bundle'])
    entry=json.loads(bundle.with_name(bundle.name+'.provenance.json').read_bytes())
    assert hashlib.md5(bundle.read_bytes()).hexdigest()==entry['md5']
    assert native.digest(bundle)==model['bundleSha256']
    assert native.digest(ROOT/'research/chapter-two-original'/entry['manifest'])==entry['manifest_sha256']
    assert model['container']=='assets/data/spines/'+heroes[k]['FightModel'][0]+'.prefab'
    skeleton=actual.parent/(name+'.skel.bytes')
    assert skeleton.read_bytes()==(source/skeleton.name).read_bytes() and b'walk' in skeleton.read_bytes()
    atlas=actual.parent/(name+'.atlas.txt')
    assert atlas.read_text(encoding='utf8')==(source/atlas.name).read_text(encoding='utf8')
    texture=actual.parent/(name+'.png')
    a,b=(Image.open(p).convert('RGBA') for p in [texture,source/texture.name])
    assert a.size==b.size and all(ch.getbbox() is None for ch in ImageChops.difference(a,b).split())
    assert abs(float(re.search(r'  scale: (.*)',actual.read_text())[1])-model['skeletonScale'])<1e-6
    fields=deployment(k)
    out.append(dict(id=k,bundle=bundle.name,bundleSha256=model['bundleSha256'],cab=model['cab'],
                    container=model['container'],pathId=model['gameObjectPathId'],nativePath=path,
                    skeletonSha256=native.digest(skeleton),atlasSha256=native.digest(atlas),
                    rgbaSha256=hashlib.sha256(a.tobytes()).hexdigest(),card=fields))
save(Path(__file__).with_name('hero-sources.json'),dict(manifest=entry['manifest'],
     manifestSha256=entry['manifest_sha256'],heroes=out))
print(len(out),'original hero identities, binary skeletons, text atlases, decoded RGBA and complete cards')
