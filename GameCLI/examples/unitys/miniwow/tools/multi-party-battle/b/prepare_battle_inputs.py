"""Prepare exact original battle model, head, reward and playback bindings; M alone imports them."""
from pathlib import Path
import hashlib,json,sys
from PIL import Image,ImageChops
HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[2]
OUT=HERE/'battle-input'
sys.path.insert(0,str(ROOT/'research/python-libs'))
import UnityPy

def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 OUT.mkdir(exist_ok=True)
 models=json.loads((HERE/'native-model-layout.json').read_text(encoding='utf-8'))['models']
 req=json.loads((HERE/'source-table-request-060.json').read_text(encoding='utf-8'))
 modelcfg={r['ID']:r for r in req['sheets'][1]['mergeRows']}
 imports=[];source_models=[]
 for model in models:
  mid=model['modelId'];row=dict(id=mid,model=model['model'],mesh=model['originalPartMesh'],aliasFromModelId=model.get('aliasFromModelId'))
  row['text']=next(n['position'] for n in model['nodes'] if n['name']=='Text')
  row['center']=next(n['position'] for n in model['nodes'] if n['name']=='hit_2')
  row['foot']=next(n['position'] for n in model['nodes'] if n['name']=='hit_1')
  row.update(column=modelcfg[mid]['Column'],isElite=modelcfg[mid]['IsElite'],isBoss=modelcfg[mid]['IsBoss'])
  if 'bundle' in model:
   environment=UnityPy.load(str(ROOT/model['bundle']));entries={}
   for bundle in environment.objects:
    if bundle.type.name!='AssetBundle':continue
    for location,entry in bundle.read_typetree()['m_Container']:
     asset=bundle.assets_file.objects[entry['asset']['m_PathID']]
     if asset.type.name in ['TextAsset','Texture2D']:entries[location]=(bundle.assets_file.name,asset)
   for suffix in ['.atlas.txt','.skel.bytes','.png']:
    name=model['model']+suffix;location='assets/data/spines/'+model['model']+'/'+name
    cab,asset=entries[location]
    extracted=ROOT/'extracted-resources'/location
    recovery=ROOT/'client/Library/GameCLI/MultiPartyBattle/recovery/extracted-resources'/location
    source=recovery if mid in [30009,30014] else extracted
    if not source.exists():raise FileNotFoundError(source)
    imports.append(dict(source=str(source.relative_to(ROOT)),sourceBundle=model['bundle'],sourceBundleSha256=model['bundleSha256'],cab=cab,pathId=str(asset.path_id),type=asset.type.name,sha256=sha(source),destination='Assets/Data/Scenes/FirstBattle/'+model['model']+'/'+name))
  source_models.append(row)
 def native(relative,name,destination):
  source=ROOT/'extracted-resources/fairygui'/relative
  metadata=json.loads(source.with_suffix('.json').read_text(encoding='utf-8'))
  image=Image.new('RGBA',tuple(metadata['sprite']['original_size']))
  image.alpha_composite(Image.open(source).convert('RGBA'),tuple(metadata['sprite']['offset']))
  output=OUT/(name+'.png');image.save(output)
  imports.append(dict(source=str(source.relative_to(ROOT)),sourceAssetID=metadata['id'],packageId=metadata['package_id'],itemId=metadata['metadata']['id'],sourceSha256=sha(source),output=str(output.relative_to(ROOT)),sha256=sha(output),destination=destination))
  return image,imports[-1]
 native('Common/images/common_bg_4_1.png','hero_head_epic_frame_native','Assets/Data/Widgets/BattleEntry/Images/hero_head_epic_frame_native.png')
 heroes=[]
 for mid in [125,127,129,133,139,143]:
  model=20000+mid-100
  headpath='Assets/Data/Widgets/BattleEntry/Images/hero_head_'+str(model)+'_native.png'
  bodypath='Assets/Data/Widgets/BattleEntry/Images/hero_'+str(model)+'_body.png'
  if mid in [127,139,143]:
   head,record=native('CharacterIcon/HeroHead/hero_head_'+str(model)+'.png','head_source_'+str(model),headpath)
   maskpath=ROOT/'extracted-resources/fairygui/Common/images/hero_head_01.png';meta=json.loads(maskpath.with_suffix('.json').read_text(encoding='utf-8'))
   mask=Image.new('RGBA',tuple(meta['sprite']['original_size']));mask.alpha_composite(Image.open(maskpath).convert('RGBA'),tuple(meta['sprite']['offset']))
   head.putalpha(ImageChops.multiply(head.getchannel('A'),mask.getchannel('A')))
   icon=Image.new('RGBA',(160,160));icon.alpha_composite(head,(-33,-34));output=OUT/('hero_head_'+str(model)+'_native.png');icon.save(output)
   record.update(output=str(output.relative_to(ROOT)),sha256=sha(output),maskSource=str(maskpath.relative_to(ROOT)),maskItemId=meta['metadata']['id'],maskSourceSha256=sha(maskpath),nativeLoaderOffset=[-33,-34],nativeLoaderSize=[160,160])
   body,record=native('CharacterIcon/Hero/hero_'+str(model)+'.png','hero_'+str(model)+'_body',bodypath)
   size=list(body.size)
  else:
   meta=json.loads((ROOT/f'extracted-resources/fairygui/CharacterIcon/Hero/hero_{model}.json').read_text(encoding='utf-8'));size=meta['sprite']['original_size']
  heroes.append(dict(id=mid,head=headpath,frame='Assets/Data/Widgets/BattleEntry/Images/'+('hero_head_epic_frame_native.png' if mid in [127,139,143] else 'hero_head_frame_native.png'),body=bodypath,bodySize=size,model='hero_'+str(model),gatheringPartScale=next((m['mesh']['scale']['x'] for m in source_models if m['id']==mid),1.053 if mid==125 else 1)))
 rewards=[]
 for iid,name in [(81001,'big_whistle'),(70008,'big_zuanshi')]:
  path='Assets/Data/Widgets/BattleEntry/Images/reward_'+name+'_native.png';_,record=native('CommonIcon/'+name+'.png','reward_'+name+'_native',path);rewards.append(dict(id=iid,icon=path))
 playids={r['ID'] for r in req['sheets'][-1]['mergeRows']}
 sourceplay=json.loads((ROOT/'research/config-study/tables/tbskillplay.json').read_text(encoding='utf-8'))
 plays=[]
 for row in sourceplay:
  if row['ID'] not in playids:continue
  bullet=row['BulletParam'];hit=row['HitParticle'];cast=row['Particles'][0] if row['Particles'] else None
  plays.append(dict(id=row['ID'],cast=cast['Name'] if cast else None,hit=hit['Name'] if hit else None,bullet=bullet['Particle'] if bullet else None,source=row))
 existing=json.loads((ROOT/'tools/first-battle/fidelity/actor-layout-source/source-layout.json').read_text(encoding='utf-8'))['models']
 mounts=[dict(id=m['modelId'],foot=next(n['position'] for n in m['nodes'] if n['name']=='hit_1')) for m in existing]
 mounts += [dict(id=m['id'],foot=m['foot']) for m in source_models]
 binding=dict(mounts=mounts,models=source_models,heroes=heroes,rewards=rewards,plays=plays,uiSource='tools/first-battle/fidelity/exact/source-ui.json',uiSha256=sha(ROOT/'tools/first-battle/fidelity/exact/source-ui.json'),rewardListSource='tools/first-battle/fidelity/exact/result-native-source.json',rewardListSha256=sha(ROOT/'tools/first-battle/fidelity/exact/result-native-source.json'))
 (OUT/'bindings.json').write_text(json.dumps(binding,ensure_ascii=False,indent=2),encoding='utf-8')
 (OUT/'imports.json').write_text(json.dumps(imports,ensure_ascii=False,indent=2),encoding='utf-8')
 print(json.dumps(dict(models=len(source_models),heroes=len(heroes),imports=len(imports),plays=len(plays))))
if __name__=='__main__':main()
