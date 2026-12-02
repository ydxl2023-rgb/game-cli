"""Validate original navigation and collect original collision components, read-only."""
from pathlib import Path
import json,hashlib
OUT=Path(__file__).resolve().parent
ROOT=OUT.parents[1]
source=ROOT/'extracted-resources/assets/data/scenes/building_sdc/building_sdc/navmesh-mesh.asset.json'
src=json.loads(source.read_text(encoding='utf8'))
readback=json.loads((OUT/'original-nav-asset-readback.json').read_text(encoding='utf8'))['NavMeshData']
assert len(src['m_NavMeshTiles'])==len(readback['m_NavMeshTiles'])==30
tiles=[]
for i,(a,b) in enumerate(zip(src['m_NavMeshTiles'],readback['m_NavMeshTiles'])):
    expected=''.join(f"{a['m_Hash']['bytes['+str(j)+']']:02x}" for j in range(16))
    assert a['m_MeshData']==b['m_MeshData'],i
    assert expected==b['m_Hash']['Hash'],i
    tiles.append({'index':i,'bytes':len(a['m_MeshData']),'sourceHash':expected,'sha256':hashlib.sha256(bytes(a['m_MeshData'])).hexdigest(),'exact':True})
nav=json.loads((OUT/'original-nav-triangulation.json').read_text(encoding='utf8'))
assert len(nav['vertices'])==1973
assert len(nav['indices'])%3==0
assert min(nav['indices'])>=0 and max(nav['indices'])<len(nav['vertices'])
scene=json.loads((ROOT/'tools/main-scene/scene.json').read_text(encoding='utf8'))
go={n['sourceGameObjectId']:n for n in scene['nodes'] if not n['id'].startswith('building-')}
colliders=[]
for kind in ['BoxCollider','MeshCollider','NavMeshObstacle']:
    for p in (ROOT/'research/resource-catalog/exports'/kind).glob('*.json'):
        d=json.loads(p.read_text(encoding='utf8'));gid=str(d.get('m_GameObject',{}).get('m_PathID'))
        if gid in go:
            colliders.append({'nodeId':go[gid]['id'],'nodeName':go[gid]['name'],'type':kind,'source':p.relative_to(ROOT).as_posix(),'sha256':hashlib.sha256(p.read_bytes()).hexdigest(),'data':d})
(OUT/'original-colliders.json').write_text(json.dumps(colliders,ensure_ascii=False,indent=2),encoding='utf8')
report={'navigationSource':source.relative_to(ROOT).as_posix(),'sourceSha256':hashlib.sha256(source.read_bytes()).hexdigest(),'exactTilePayloadAndHashes':True,'tiles':tiles,'nativeVertices':len(nav['vertices']),'nativeTriangles':len(nav['indices'])//3,'agentRadius':src['m_NavMeshBuildSettings']['agentRadius'],'agentHeight':src['m_NavMeshBuildSettings']['agentHeight'],'sceneSourceSha256':hashlib.sha256((ROOT/'tools/main-scene/scene.json').read_bytes()).hexdigest(),'collisionComponents':len(colliders),'note':'Nav exclusion is agent-center clearance, not automatically a building footprint. No rebake.'}
(OUT/'exact-source-validation.json').write_text(json.dumps(report,indent=2),encoding='utf8')
print({k:v for k,v in report.items() if k!='tiles'})
