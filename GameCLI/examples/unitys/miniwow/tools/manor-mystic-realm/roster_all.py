"""Compose the existing original hero resource workflow for all 57 identities."""
from pathlib import Path
import json
import subprocess
import sys

from roster_recover import ROOT, WORK, ids, heroes, native
from prepare_playback_config import exported
import prepare_consumer_bindings as portraits

ALL=range(125,182)
MANIFEST=WORK/'representative-resources.json'
PLAN=WORK/'roster-plan.json'
MEDIA=WORK/'media.json'
ART=json.loads((ROOT/'tools/hero-system/ui/hero-assets.json').read_bytes())
IMAGES='Assets/Data/Widgets/Hero/Images/'


def save(path,value):
    path.write_text(json.dumps(value,ensure_ascii=False,indent=2)+'\n',encoding='utf8')


def model_path(k):
    name=heroes[k]['FightModel'][0].split('/')[0]
    assert heroes[k]['Model'][0].split('/')[0]==name
    for base in ['Scenes/FirstBattle','Scenes/Town/Spine','Widgets/Explore/Models']:
        path=f'Assets/Data/{base}/{name}/Skeleton.asset'
        if (ROOT/'client'/path).is_file():
            return path
    raise ValueError(k)


def deployment(k):
    h=heroes[k]
    q=h['HeroQuality']['value']
    row=dict(heroId=k,body=IMAGES+h['BodyIcon'].split('/')[-1]+'.png',
             half=IMAGES+h['HalfIcon'].split('/')[-1]+'.png',frame=IMAGES+ART['cards'][q]+'.png',
             ribbon=IMAGES+ART['ribbons'][q]+'.png')
    for field in ['body','half','frame','ribbon']:
        assert (ROOT/'client'/row[field]).is_file(),row
    return row


def configuration():
    world,dispatch,ready,portraits=[],[],[],[]
    old=exported('RecruitHero')
    eligible=set(ALL)
    for name in ['HeroResource','RecruitHero','FightModel','FightModelSkill','BlacksmithHero']:
        assert eligible<=exported(name).keys(),name
    for index,k in enumerate(ids):
        actor=index+20
        assert old[k]['ActorID'] in [0,actor]
        name=heroes[k]['Model'][0].split('/')[0]
        q=heroes[k]['HeroQuality']['value']
        icon=heroes[k]['HeadIcon'].split('/')[-1]
        base='Assets/Data/Widgets/Common/Icons/'
        # Distinct authored positions along the same walkable town lane as actors 13..19.
        x,y,z=round(-27.7+1.15*(index%8),2),35.3,round(-5.33+[-.45,.45,-.9,.9,-.45,.45][index//8],2)
        if index>=32:
            x=round(x+.45,2) if index%8!=7 else round(x-.45,2)
        world.append(dict(ID=k,ActorID=actor,Model=name,SkeletonPath=model_path(k),
                          StartX=x,StartY=y,StartZ=z,EndX=x,EndY=y,EndZ=z))
        dispatch.append(dict(ID=k,ActorID=actor,ReturnX=x,ReturnY=y,ReturnZ=z))
        ready.append(dict(ID=k,WorldReady=True,BattleReady=True))
        portraits.append(dict(ID=k,HeadIconPath=base+icon+'_raw.png',HeadFramePath=base+f'hero_head_quality_{q}_native.png'))
    assert len({r['ActorID'] for r in world} | {r['ActorID'] for i,r in old.items() if i not in ids and r['ActorID']})==56
    sheets=[dict(file=f'prop{book}.xlsx',sheet=sheet,fields=[],rows=rows) for book,sheet,rows in [
        ('Recruit','RecruitHero',world),('ExploreDispatch','ExploreDispatchHero',dispatch),
        ('Hero','HeroResource',ready),('Blacksmith','BlacksmithHero',portraits)]]
    save(PLAN,dict(sheets=sheets))
    if '--verify' in sys.argv:
        for entry in sheets:
            actual=exported(entry['sheet'])
            for row in entry['rows']:
                for key,expected in row.items():
                    assert actual[row['ID']][key]==expected,(entry['sheet'],row,key)
        assert all(r['WorldReady'] and r['BattleReady'] for r in exported('HeroResource').values())
        assert len(exported('ExploreDispatchHero'))==57
        print('Verified roster 57/57')
    return sheets


def stage():
    source=WORK/'recovery'
    report=dict(arenaRoom='Assets/Data/Widgets/Arena/ArenaBattleScene.prefab',models=[],deployment=[deployment(k) for k in ids],businessRepresentatives=ids,
                recruitEffectImports=dict(assets=[]))
    save(WORK/'recruit-source.json',[])
    report['recruitEffectSource']=str(WORK/'recruit-source.json')
    report['recruitEffectSourceSha256']=native.digest(WORK/'recruit-source.json')
    for k in ALL:
        path=model_path(k)
        name=Path(path).parent.name
        bundle,=(source/'research/downloaded-bundles').glob('assets_data_spines_'+name+'_*.bundle')
        row=native.native(bundle,'assets/data/spines/'+heroes[k]['FightModel'][0]+'.prefab')
        files=source/'extracted-resources/assets/data/spines'/name
        scale=files/(name+'_skeletondata.asset.json')
        row.update(name=name,heroId=k,column=heroes[k]['Column'],imports=[],nativePath=path,
                   skeletonScale=json.loads(scale.read_bytes())['scale'],skeletonSourceSha256=native.digest(scale))
        for suffix in ['.skel.bytes','.atlas.txt']:
            actual=ROOT/'client'/Path(path).parent/(name+suffix)
            if suffix=='.atlas.txt':
                assert actual.read_text(encoding='utf8')==(files/actual.name).read_text(encoding='utf8'),actual
            else:
                assert actual.read_bytes()==(files/actual.name).read_bytes(),actual
        assert {'Text','hit_2','hit_1','hit_3'}<={node['name'] for node in row['nodes']},k
        assert len([n for n in row['nodes'] if any(c['type']=='MeshRenderer' for c in n['components'])])==1,k
        report['models'].append(row)
    save(MANIFEST,report)
    portraits.HERE=WORK
    portraits.WORK=WORK/'portraits'
    portraits.main()
    report=json.loads(MANIFEST.read_bytes())
    imports=[]
    for item in report['consumerImports']:
        dest=ROOT/'client'/item['destination']
        if dest.exists():
            assert native.digest(dest)==item['sha256'],dest
        else:
            imports.append(item)
    report['consumerImports']=imports
    if MEDIA.exists():
        media=json.loads(MEDIA.read_bytes())
        assert not set(media)&set(report)
        report.update(media)
    save(MANIFEST,report)
    print('Native bindings',len(report['models']),'new actors',len(ids),'new portraits',len(imports),'media',MEDIA.exists())



def main():
    WORK.mkdir(parents=True,exist_ok=True)
    editor=(ROOT/'client/Assets/Editor/MiniwowHeroResourcesSetup.cs').read_text(encoding='utf8')
    assert all(key in editor for key in ['preview-roster','apply-roster','nativePath','arenaRoom'])
    sheets=configuration()
    print('Source delta rows',[(s['sheet'],len(s['rows'])) for s in sheets])
    if '--stage' in sys.argv or '--apply' in sys.argv:
        stage()
    if '--apply' in sys.argv or '--dry' in sys.argv:
        assert MEDIA.exists() or '--apply' not in sys.argv
        subprocess.run([sys.executable,str(ROOT/'tools/hero-system/completion/apply_source_plan.py'),str(PLAN),
                        *(['--apply'] if '--apply' in sys.argv else [])],check=True)

