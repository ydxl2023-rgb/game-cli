"""Independent original-contract comparisons of saved observations; no Unity calls."""
from pathlib import Path
from collections import defaultdict,Counter
import json,math,hashlib,zipfile
BASE=Path(__file__).resolve().parent
ROOT=BASE.parents[4]
def load(path):return json.loads(path.read_text(encoding='utf8'))
def write(path,data):path.write_text(json.dumps(data,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
frozen=zipfile.ZipFile(BASE/'frozen-reviewed-sources.zip')
source=json.loads(frozen.read('tools/first-battle/fidelity/battle-skill-text-source/source.json'))
components={x['name']:x for x in source['components']}
def easing(p,kind):
    if kind==5:return p*(2-p)
    if kind==26:return 1+2.70158*(p-1)**3+1.70158*(p-1)**2
    raise ValueError(kind)
def evaluate(item,t):
    if 'duration' not in item:return item['value']
    p=min(1,max(0,(t-item['time'])/item['duration']));q=easing(p,item['ease'])
    a,b=item['from'],item['to']
    if isinstance(a,list):return [a[i]+(b[i]-a[i])*q for i in range(len(a))]
    if isinstance(a,dict):return {k:a[k]+(b[k]-a[k])*q for k in ['x','y']}
    return a+(b-a)*q
assets=load(BASE/'strong/independent-native-assets.json')
channel=[]
for asset in assets:
    definition=components[asset['name']];child=next(c for c in definition['children'] if c['name']=='title')
    tr=definition['transitions'][0]
    errors={'xy':0,'scale':0,'alpha':0}
    for sample in asset['samples']:
        t=sample['time'];xy=[child['x']*1.5,-child['y']*1.5];scale=child.get('scale',[1,1]);alpha=child['alpha']
        for track in tr['items']:
            if track['time']>t:continue
            v=evaluate(track,t)
            if track['kind']==4:alpha=v
            if track['kind']==2:scale=v
            if track['kind']==0:
                if track['from']['xEnabled']:xy[0]=v['x']*1.5
                if track['from']['yEnabled']:xy[1]=-v['y']*1.5
        errors['xy']=max(errors['xy'],*(abs(a-b) for a,b in zip(xy,sample['xy'])))
        errors['scale']=max(errors['scale'],*(abs(a-b) for a,b in zip(scale,sample['scale'])))
        errors['alpha']=max(errors['alpha'],abs(alpha-sample['alpha']))
    assert max(errors.values())<.0001,errors
    assert asset['duration']==(.75 if asset['name']=='SkillName' else 1.25)
    channel.append({'name':asset['name'],'samples':len(asset['samples']),'maximumErrors':errors,'bindings':asset['bindings']})
write(BASE/'independent-channel-comparison.json',channel)

def compare_mesh(row):
    value=row['value'];name='SkillName' if value.startswith('<') else 'BattleText_Buff';child=next(c for c in components[name]['children'] if c['name']=='title');fmt=child['textFormat']
    assert row['requestedSize']==math.floor(fmt['size']*1.5*row['rasterScale'])
    expected_color=fmt['color'] if name=='SkillName' else child['colorGear']['values']['2']['color']
    x0,y0,width,height=row['rect'];scale=row['rasterScale'];rasterfactor=1.5*scale
    expected_size=[round(sum(g['advance'] for g in row['glyphs'])/rasterfactor+4)*1.5,round(round(row['requestedSize']*1.25)/rasterfactor+4)*1.5]
    assert [width,height]==expected_size,(value,[width,height],expected_size)
    assert row['directions']==[[-1,0],[1,0],[0,-1],[0,1]]
    expected=[]
    for dx,dy,color in [(a[0]*fmt['outline'][1]*1.5,a[1]*fmt['outline'][1]*1.5,fmt['outline'][0]) for a in row['directions']]+[(0,0,expected_color)]:
        x=x0+3+dx;baseline=y0+height-3-row['requestedSize']/scale+dy
        for glyph in row['glyphs']:
            l,b,r,t=glyph['bounds'];coords=[[x+l/scale,baseline+b/scale],[x+l/scale,baseline+t/scale],[x+r/scale,baseline+t/scale],[x+r/scale,baseline+b/scale]]
            for p,uv in zip(coords,glyph['uv']):expected.append(p+uv+color)
            x+=glyph['advance']/scale
    assert len(expected)==len(row['mesh'])
    error=max(abs(a-b) for arow,brow in zip(expected,row['mesh']) for a,b in zip(arow,brow))
    assert error<.0001,(value,error)
    return {'value':value,'frame':row['frame'],'vertices':len(expected),'maximumError':error,'requestedSize':row['requestedSize'],'size':[width,height],'rebuilds':row['rebuilds'],'screenshot':Path(row['path']).name}

all_results={}
for name in ['strong','boundary','boss-window','strong-attempt1','strong-attempt2']:
    case=BASE/name
    if not (case/'independent-skill-frames.json').exists():continue
    frames=load(case/'independent-skill-frames.json');hits=load(case/'independent-hit-frames.json')
    meshs=[compare_mesh(r) for r in load(case/'independent-skill-meshes.json')]
    write(case/'independent-mesh-comparison.json',meshs)
    checkouts={}
    actions=[];prev={}
    for frame in frames:
        for lane in frame['lanes']:
            key=(lane['id'],lane['cursor'])
            if lane['caster'] and key not in prev:
                actions.append({'frame':frame['frame'],'uiTime':frame['uiTime'],'speed':frame['speed'],**lane});prev[key]=True
        now={(r['id'],r['born']):r for r in frame['items']}
        for key,item in now.items():
            if item['active'] and key not in checkouts:
                checkouts[key]={'first':frame['uiTime'],'born':item['born'],'firstFrame':frame['frame'],'firstSpeed':frame['speed'],'id':item['id'],'value':item['value'],'style':item['style'],'initialWorld':item['world'],'rows':[]}
            if key in checkouts:
                entry=checkouts[key]
                if item['active']:
                    entry['last']=frame['uiTime'];entry['lastSpeed']=frame['speed'];entry['rows'].append(item)
                elif 'inactive' not in entry:
                    entry['inactive']=frame['uiTime'];entry['lifetime']=frame['uiTime']-entry['born']
    lifetimes=[];static=[]
    for entry in checkouts.values():
        rows=entry.pop('rows')
        if entry['style']=='SkillName':
            errors={key:max(max(abs(a-b) for a,b in zip(row[key],rows[0][key])) for row in rows) for key in ['xy','scale','contentXY']}
            background=[r['background'] for r in rows if r.get('background')]
            assert max(errors.values())==0,(entry,errors)
            assert background and all(r['colorAlpha']==1 and r['inheritedAlpha']==1 for r in background)
            assert all(r['size']==[253.5,48] and max(abs(a-b) for a,b in zip(r['uv'],[1/256,223/256,169/256,32/256]))<.000001 for r in background)
            static.append({'id':entry['id'],'born':entry['born'],'value':entry['value'],'samples':len(rows),'maximumErrors':errors,'backgroundIndependent':True})
        if entry['style']=='BattleText_Buff':assert all(row['xy'][0]==22.5 for row in rows)
        nominal={'SkillName':.75,'BattleText_Buff':1.25}.get(entry['style'])
        if nominal:
            entry['nominalSeconds']=nominal
            entry['censored']=('lifetime' not in entry or entry['lifetime']<nominal-.00001)
            entry['lastActiveAge']=entry['last']-entry['born']
            if entry['censored']:entry['reason']='explicit page close/result cleanup; exclude from natural lifetime timing'
        lifetimes.append(entry)
    write(case/'independent-lifetimes.json',lifetimes);write(case/'independent-static-title.json',static);write(case/'independent-actions.json',actions)
    original_names=json.loads(frozen.read('tools/first-battle/fidelity/battle-skill-text-source/native-names.json'))
    titles={r['PlayId']:'<'+r['Name']+'>' for r in original_names['tables']['tbheroskill']['data'] if r.get('PlayId') in [2002501,2002901,2003301]}
    titles[8000001]='<怒火连斩>'
    timing=[]
    for entry in lifetimes:
        if entry['style'] not in ['SkillName','BattleText_Buff']:continue
        candidates=[]
        for action in actions:
            if action['frame']>entry['firstFrame']:continue
            if entry['style']=='SkillName' and titles.get(action['playId'])!=entry['value']:continue
            if entry['style']=='BattleText_Buff' and action['playId']!=2002901:continue
            actor=next(a for a in action['actors'] if a['instanceId']==action['caster'])
            expected=actor['skillScreen' if entry['style']=='SkillName' else 'buffScreen']
            distance=max(abs(a-b) for a,b in zip(expected,entry['initialWorld']))
            if distance<.002:candidates.append((action,distance))
        if not candidates:raise AssertionError(('unmatched actual title projection',entry))
        action,distance=max(candidates,key=lambda a:a[0]['uiTime'])
        timing.append({'value':entry['value'],'style':entry['style'],'id':entry['id'],'actionFrame':action['frame'],'bornFrame':entry['firstFrame'],
            'actionUI':action['uiTime'],'bornUI':entry['born'],'observedActionToBorn':entry['born']-action['uiTime'],'actionInitialTime':action['actionTime'],
            'castDelayBattleSeconds':action['castDelay'],'speed':action['speed'],'initialScreenError':distance})
    write(case/'independent-title-action-projection.json',timing)
    boss={}
    for frame in hits:
        for actor in frame['actors']:
            if actor['modelId']!=50001 or actor['track']!='death':continue
            entry=boss.setdefault(actor['id'],{'id':actor['id'],'lane':actor['lane'],'firstDeath':frame['uiTime'],'firstDeathFrame':frame['frame'],'speed':frame['runtimeSpeed'],'position':actor['position'],'visible':0,'nexts':set()})
            entry['nexts'].add(actor['next'])
            if actor['renderer']:entry['visible']+=1
            elif 'hidden' not in entry:entry.update(hidden=frame['uiTime'],hiddenFrame=frame['frame'],hiddenTrackTime=actor['trackTime'])
        for effect in frame['effects']:
            if not effect['deathCloneNameMatches']:continue
            for entry in boss.values():
                pos=entry['position']
                if effect['lane']==entry['lane'] and max(abs(a-b) for a,b in zip(effect['position'],[pos[0]+1,pos[1],pos[2]]))<.00001 and 'hiddenFrame' in entry and abs(frame['frame']-entry['hiddenFrame'])<=1:
                    entry.setdefault('effect',{'id':effect['id'],'frame':frame['frame'],'position':effect['position']})
    for entry in boss.values():
        entry['nexts']=list(entry['nexts'])
        if 'hidden' in entry:entry['observedVisibleDeathToHideUISeconds']=entry['hidden']-entry['firstDeath']
    write(case/'independent-boss-death.json',list(boss.values()))
    all_results[name]={'skillFrames':len(frames),'hitFrames':len(hits),'meshComparisons':meshs,'bossDeath':list(boss.values()),'checkouts':len(lifetimes),'actualStrings':sorted(set(r['value'] for r in static)),'console':load(case/(name.split('-attempt')[0]+'-console.json')) if (case/(name.split('-attempt')[0]+'-console.json')).exists() else None}
write(BASE/'offline-summary.json',all_results)
print(json.dumps({k:{'frames':v['skillFrames'],'meshes':len(v['meshComparisons']),'bosses':len(v['bossDeath']),'checkouts':v['checkouts']} for k,v in all_results.items()},indent=2))
