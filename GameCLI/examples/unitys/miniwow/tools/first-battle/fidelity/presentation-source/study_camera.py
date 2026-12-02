"""Resolve original battle scene camera and derive projection geometry without Unity writes."""
from pathlib import Path
import hashlib,json,re
HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[3]
scene=ROOT/'extracted-resources/_unmapped/assets_data_scenes_explorebattle_994223779e39c810b081daa0d8c79635'
sources={}
def read(path):
 path=Path(path)
 sources[path.relative_to(ROOT).as_posix()]=hashlib.sha256(path.read_bytes()).hexdigest()
 return json.loads(path.read_text(encoding='utf8'))
cam_path=next((scene/'Camera').glob('*.json'))
cam=read(cam_path)
assert cam['orthographic'] and cam['orthographic size']==10.5
camera_id=cam['m_GameObject']['m_PathID']
go_path=next(p for p in (scene/'GameObject').glob('*.json') if any(c['component']['m_PathID']==5 for c in json.loads(p.read_text(encoding='utf8'))['m_Component']))
go=read(go_path)
assert go['m_Tag']==5 and go['m_Name']=='Camera'
transform_path=next(p for p in (scene/'Transform').glob('*.json') if json.loads(p.read_text(encoding='utf8'))['m_GameObject']['m_PathID']==camera_id)
transform=read(transform_path)
assert transform['m_LocalPosition']=={'x':-4.5,'y':0.0,'z':-15.0}
for relative in ['research/code-study/managed/decompiled/HotUpdate/Zombie/SceneDefines.cs',
 'research/code-study/managed/decompiled/HotUpdate/Zombie/SceneManager.cs',
 'research/code-study/managed/decompiled/HotUpdate/Zombie/GameMode.cs',
 'research/code-study/managed/decompiled/HotUpdate/Zombie/CameraController.cs',
 'research/code-study/managed/decompiled/HotUpdate/Dungeon/GroupBattleGameMode.cs',
 'research/code-study/managed/decompiled/HotUpdate/Dungeon/UIGroupBattleMainView.cs',
 'research/code-study/managed/decompiled/HotUpdate/Battle/BattleUtility.cs',
 'research/code-study/managed/decompiled/HotUpdate/Zombie/UIUtils.cs',
 'research/code-study/managed/decompiled/HotUpdate/Battle/CharacterTeam.cs']:
 p=ROOT/relative
 sources[relative]=hashlib.sha256(p.read_bytes()).hexdigest()
scene_defines=(ROOT/'research/code-study/managed/decompiled/HotUpdate/Zombie/SceneDefines.cs').read_text(encoding='utf8')
assert re.search(r'"GroupBattle",\s*new ScenePack\("ExploreBattle", \(\) => new GroupBattleGameMode\(\)\)',scene_defines)
width,height=720,1600
base_aspect=720/1560
actual_aspect=width/height
adapted_size=cam['orthographic size']*max(1,base_aspect/actual_aspect)
ppwu=height/(2*adapted_size)
rows=[]
for y in [5.36,0,-5.36]:
 rows.append({'sceneCenterY':y,'referenceCenterFromTop':height/2-y*ppwu,
              'referenceTop':height/2-(y+5.1/2)*ppwu,'referenceHeight':5.1*ppwu,
              'native1080CenterFromTop':(height/2-y*ppwu)*1.5,
              'native1080Height':5.1*ppwu*1.5})
record={'scope':'Offline original serialized camera plus actual source projection; no Unity edits or runtime/video acceptance',
 'sourceChain':['SceneDefines GroupBattle -> ExploreBattle scene','SceneManager loads scene then creates GroupBattleGameMode',
 'GameMode.OnLoadFirstResource -> CameraController.OnInitialize -> Camera.main',
 'GroupBattleGameMode.AdaptCamera narrow-aspect correction','UIGroupBattleMainView.Adapt projects ScenePosY +/- SceneScaleY/2'],
 'sources':sources,'camera':cam,'transform':transform,'referenceRender':[width,height],
 'sourceBaseAspect':base_aspect,'adaptedOrthographicSize':adapted_size,
 'referencePixelsPerWorldUnit':ppwu,'fullCameraWorldWidth':2*adapted_size*actual_aspect,'rows':rows,
 'knownCurrentDifferences':{'laneCenterFromTop':[400,800,1200],'laneHeight':380,'cameraLocalX':0,
  'heroStandingX':-2.1,'bossStandingX':1.93},
 'sourceSingleHeroCandidate':{'teamRootX':-5.2,'singleLocalX':-1.22,'worldX':-6.42,'relativeCameraX':-1.92,
  'yRange':[-1.38,-1.30],'requires':'Preserve original mesh/model transforms and verify external ModelGroup normalization boundary'},
 'sourceSingleBossCandidate':{'teamRootX':-3.2,'teamRotationY':180,'singleLocalX':-1.22,'worldX':-1.98,
  'relativeCameraX':2.52},
 'open':['Original random stream/Y samples are not recovered','External ModelGroup may alter part scale; compare actual reference shapes',
  'Direct full camera versus per-lane RenderTexture raster differences require actual render evidence',
  'Source StageCamera runtime size/GoWrapper engine boundary remains separate; initial serialized UI camera size5 alone is insufficient']}
(HERE/'scene-camera.json').write_text(json.dumps(record,ensure_ascii=False,indent=2),encoding='utf8')
print(json.dumps({'cameraPosition':transform['m_LocalPosition'],'adaptedSize':adapted_size,'rows':rows}))
