from pathlib import Path
from collections import Counter
from PIL import Image
import hashlib,json,zipfile
BASE=Path(__file__).resolve().parent;ROOT=BASE.parents[4]
def load(p):return json.loads(p.read_text(encoding='utf8'))
def save(p,x):p.write_text(json.dumps(x,indent=2)+'\n',encoding='utf8')
summary={};images=[]
for name in ['strong-1x','strong-2x','boundary','birth-boundary','birth-boundary-attempt1']:
    case=BASE/name;frames=load(case/'independent-hit-frames.json');boss={};hero=Counter();effect_births={};ordinary_hidden={}
    for f in frames:
        for actor in f['actors']:
            if actor['hero']and actor['track']=='death'and actor['renderer']:hero[actor['modelId']]+=1
            if not actor['hero']and actor['modelId']!=50001 and not actor['renderer']:ordinary_hidden.setdefault(actor['id'],{'lane':actor['lane'],'position':actor['position'],'frame':f['frame']})
            if actor['modelId']!=50001 or actor['track']!='death':continue
            b=boss.setdefault(actor['id'],{'id':actor['id'],'lane':actor['lane'],'firstDeath':f['uiTime'],'position':actor['position'],'visible':0})
            if actor['renderer']:b['visible']+=1
            elif 'hidden'not in b:b.update(hidden=f['uiTime'],hiddenFrame=f['frame'],hideTrackTime=actor['trackTime'])
            assert actor['next']is None
        for effect in f['effects']:
            if not effect['deathCloneNameMatches']:continue
            effect_births.setdefault(effect['id'],{'lane':effect['lane'],'frame':f['frame'],'position':effect['position']})
            for b in boss.values():
                p=b['position']
                if 'hiddenFrame'in b and effect['lane']==b['lane']and abs(f['frame']-b['hiddenFrame'])<=1 and max(abs(a-c)for a,c in zip(effect['position'],[p[0]+1,p[1],p[2]]))<.00001:
                    b.setdefault('effect',{'id':effect['id'],'position':effect['position'],'frame':f['frame']})
    for b in boss.values():
        assert 'hidden'in b and 'effect'in b,b
        b['observedDeathToHideUI']=b['hidden']-b['firstDeath']
    ordinary_pairs=sum(any(e['lane']==a['lane']and abs(e['frame']-a['frame'])<=1 and e['position']==a['position']for e in effect_births.values())for a in ordinary_hidden.values())
    events=load(case/'independent-entrance-events.json');closed_frames={e['frame']for e in events if e.get('status')=='closed'}
    for row in load(case/'independent-entrance-images.json'):
        path=case/Path(row['path']).name
        record={'case':name,**row,'savedFile':path.name,'exists':path.exists(),'captureRequestedInSynchronousCloseFrame':row['frame']in closed_frames}
        if path.exists():
            image=Image.open(path);assert image.size==(1080,2400)
            out=path.with_name(path.stem+'-derived720.png');image.resize((720,1600),Image.Resampling.BILINEAR).save(out)
            record.update(originalSha256=hashlib.sha256(path.read_bytes()).hexdigest(),derived=out.name,derivation='Pillow bilinear1080x2400->720x1600')
        images.append(record)
    summary[name]={'raw':load(case/'summary.json'),'entranceFrames':len(load(case/'independent-entrance-frames.json')),'actorFrames':len(frames),'heroDeathObservations':dict(hero),
        'bossDeaths':list(boss.values()),'ordinaryFirstHidden':len(ordinary_hidden),'ordinarySamePositionEffectPairs':ordinary_pairs}
save(BASE/'runtime-metrics.json',summary);save(BASE/'image-evidence.json',images)
frozen=zipfile.ZipFile(BASE/'frozen-reviewed-sources.zip')
new=json.loads(frozen.read('tools/first-battle/fidelity/exact/CANDIDATE-native-final16.json'));new={r['path']:r['sha256']for r in new['files']}
old=load(ROOT/'tools/first-battle/fidelity/exact/CANDIDATE-native-final15.json');old={r['path']:r['sha256']for r in old['files']}
selected=[]
for p,s in new.items():
    if any(t in p for t in ['UIFight.prefab','UIBattleEntry.prefab','BattleNumber','BattleBitmapText','BattleDynamicText','BattlePassageView.cs','FightReport.cs','FightRuntime.cs','BattleEntryEntity.cs','TaskEntity.cs','TaskSystem.cs','TaskCollectionEntity.cs','HomeVillageEntity.cs']):
        selected.append({'path':p,'final15':old.get(p),'final16':s,'unchanged':s==old.get(p)})
save(BASE/'carryover-dependencies.json',selected)
print(json.dumps({'cases':summary,'nativeImageReferences':len(images),'missingNativeImageReferences':sum(not i['exists']for i in images),'uniqueNativeFrameFiles':len(set((i['case'],i['savedFile'])for i in images if i['exists'])),
    'changedSelectedDependencies':[x['path']for x in selected if not x['unchanged']]},indent=2))
