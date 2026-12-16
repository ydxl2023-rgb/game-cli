"""Read installed data, static native room references, and task targets. No Unity or save access."""
import csv
import hashlib
import json
from pathlib import Path
import sys

root=Path(__file__).resolve().parents[3]
sys.path.insert(0,str(root/'tools/random-dungeon-system'))
from verify_area2 import guid, read, keys, lines
client=root/'client'
work=client/'Library/GameCLI/TowerSystem/mine'
def source(name):
    return json.loads((root/'research/config-study/tables'/('tb'+name+'.json')).read_bytes())
def table(name):
    return json.loads((client/'Assets/Data/Jsons/Excels'/(name+'Config.bytes')).read_bytes())['data']
def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()
def data(name):
    return json.loads((work/(name+'.json')).read_bytes())
def check_timeline(prefab):
    # AdvanceCastTimeline resolves full resource names independently from integer play IDs.
    effects=keys(prefab,'sourceEffectKeys')
    plays=table('FightPlay')
    counts={}
    for field,targets,refs in [('CastParticleKeys','sourceParticleKeys','sourceParticlePrefabs'),
            ('SoundKeys','soundKeys','soundClips')]:
        names=[line.removeprefix('  - ') for line in lines(prefab,targets)]
        assets=lines(prefab,refs)
        assert len(names)==len(set(names))==len(assets)
        required={k for i in effects for k in plays.get(str(i),{}).get(field,[]) if k}
        counts[targets]=len(required)
        for key in sorted(required):
            assert key in names,key
            ref=assets[names.index(key)]
            assert 'guid: ' in ref and 'fileID: 0' not in ref,(key,ref)
            if field=='CastParticleKeys':
                filename=Path(key).name+'.prefab'
                assert any((client/folder/filename).is_file() and guid(client/folder/filename) in ref
                    for folder in ('Assets/Data/Widgets/Battle/RecoveredSkills',
                                   'Assets/Data/Scenes/FirstBattle/Effects')),(key,ref)
    return counts

def check_room():
    room=data('room-source')
    bindings=data('bindings')
    target=client/room['rooms'][0]['destination']
    prefab=read(target)
    sizes=check_timeline(prefab)
    for key,arrays in [
        ('monsterIds',['monsterModels']),
        ('textModelIds',['textPoints','buffPoints','footPoints','upPoints']),
        ('nativeModelIds',['nativeMeshPositions','nativeMeshRotations','nativeMeshScales']),
        ('sourceEffectKeys',['sourceCastEffects','sourceHitEffects','sourceProjectileEffects'])]:
        ids=keys(prefab,key)
        sizes[key]=len(ids)
        for array in arrays:
            values=lines(prefab,array)
            assert len(ids)==len(values),(array,len(ids),len(values))
        for row in bindings['plays' if key=='sourceEffectKeys' else 'models']:
            idx=ids.index(row['id'])
            if key=='monsterIds':
                skeleton=client/'Assets/Data/Scenes/FirstBattle'/row['model']/'Skeleton.asset'
                assert guid(skeleton) in values[idx]
            if key=='sourceEffectKeys':
                for field,name in zip(arrays,['cast','hit','bullet']):
                    value=lines(prefab,field)[idx]
                    path=Path(row[name]).name+'.prefab'
                    ref=guid(client/'Assets/Data/Widgets/Battle/RecoveredSkills'/path) if row[name] else 'fileID: 0'
                    assert ref in value,(row['id'],field,value)
    hud=read(client/'Assets/Data/Widgets/Battle/UIFight.prefab')
    idx=lines(hud,'roomPaths').index('  - '+target.relative_to(client).as_posix())
    assert guid(target) in lines(hud,'stageRooms')[idx]
    for row in bindings['imports']:
        assert digest(client/row['destination'])==row['sha256']
    for row in room['meshes']+room['materials']:
        assert guid(client/row['destination']) in prefab
    for play in {m['AttackPlayID'] for m in table('FightModel').values() if m['ID'] in range(30106,30113)}:
        assert play in keys(prefab,'sourceEffectKeys'),play
    audit=data('shader-audit')
    assert not audit['unresolved'] and audit['selectedPrograms']==[1,24,110]
    return dict(room=room['rooms'][0]['sourceIdentity'],guid=guid(target),sizes=sizes,
        roomBundles=[dict(name=Path(r['path']).name,sha256=r['sha256']) for r in room['bundles']],
        effectBundles=[dict(name=Path(r['path']).name,sha256=r['sha256']) for r in data('effects-imports')['bundles']],
        models=bindings['models'],plays=bindings['plays'],shaderPrograms=audit['selectedPrograms'],
        imports=[dict(path=r['destination'],sha256=r['sha256']) for r in bindings['imports']])

def check_tasks():
    chapter=table('TaskChapter')['15']
    assert chapter['NextChapterID']==16 and chapter['TaskIDs']==[61501,61502,61506,61507,61505]
    task=table('Task')
    assert '61505' in task
    feature=table('HomeFeature')['1040']
    assert feature['RequiredTaskID']==61506 and (client/feature['IconPath']).is_file()
    assert table('Language')[table('CommonText')[str(feature['NameTextID'])]['Context']]=='符文之塔'
    assert task['61506']['Param1']==102001 and task['61506']['GuideID']==1004049
    assert task['61506']['Rewards']==[dict(Id=70001,Num=2000)]
    assert task['61507']['Param1']==10001 and task['61507']['GuideID']==1035001
    assert task['61507']['Rewards']==[dict(Id=610102,Num=1)]
    assert (client/table('TaskRewardDisplay')['610102']['IconPath']).is_file()
    original={r['TaskID']:r for r in source('task')}
    guides={r['ID']:r for r in source('guidetask')}
    published=table('TaskGuide')
    output=[]
    for c in source('chaptertask'):
        for pos,i in enumerate(c['TaskId'],1):
            row=original[i]
            kind=row['FinishConditionType']['name']
            if i!=61506 and kind not in ('ClearDesignatedDungeonChapter','SweepDungeon'):
                continue
            t=task[str(i)]
            assert t['Param1']==row['FinishConditionValues'].get('Param1',0)
            node=t['GuideID']
            path=[]
            while node>0:
                g=guides[node]
                current=published[str(node)]
                assert current['NextID']==g['NextID']
                if g['Action']=='GuideFinger':
                    assert current['ActionExpression']=='GuideFinger("'+g['ActionParam'][0]+'")'
                path.append(str(node)+' '+current['ActionExpression'])
                node=g['NextID']
            output.append([c['ID'],pos,i,kind,t['Param1'],t['FinishValue'],' -> '.join(path)])
    assert sum(r[3]=='ClearDesignatedDungeonChapter' for r in output)==22
    assert sum(r[3]=='SweepDungeon' for r in output)==1
    with Path(__file__).with_name('tasks.csv').open('w',encoding='utf-8-sig',newline='') as f:
        writer=csv.writer(f,lineterminator='\n')
        writer.writerow(['Chapter','Position','Task','Condition','Param1','FinishValue','Original nodes and installed actions'])
        writer.writerows(output)
    return len(output)

if __name__=='__main__':
    result=check_room()
    result['positions']=check_tasks()
    result['scope']='Static serialized references, source identity and task projection only'
    Path(__file__).with_name('references.json').write_text(json.dumps(result,indent=2)+'\n',encoding='utf8')
    print(result['sizes'],result['positions'])
