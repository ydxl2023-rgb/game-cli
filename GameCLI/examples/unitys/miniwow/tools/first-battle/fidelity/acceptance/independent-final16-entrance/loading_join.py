from pathlib import Path
import json
BASE=Path(__file__).resolve().parent
all_summary={}
for case in ['birth-boundary','boundary','birth-boundary-attempt1']:
    folder=BASE/case
    entrance=json.loads((folder/'independent-entrance-frames.json').read_text(encoding='utf8'))
    loading={f['frame']:f for f in json.loads((folder/'independent-loading-frames.json').read_text(encoding='utf8'))}
    initial={};rows=[];groups={}
    for frame in entrance:
        if frame['frame']not in loading:continue
        faders={p['id']:p for p in loading[frame['frame']]['passages']}
        passages={p['id']:p for p in frame['passages']}
        for lane in frame['lanes']:
            initial.setdefault(lane['id'],lane['wave'])
            if lane['wave']!=initial[lane['id']]:continue
            hero=next((a for a in lane['actors']if a['hero']),None)
            if not hero:continue
            for pid in passages.keys()&faders.keys():
                fade=faders[pid]
                row={'frame':frame['frame'],'uiTime':frame['uiTime'],'runtimeSpeed':frame['speed'],'laneId':lane['id'],'index':lane['index'],'wave':lane['wave'],
                    'enterTime':lane['enterTime'],'hold':lane['hold'],'heroId':hero['id'],'heroLocalPosition':hero['localPosition'],'heroTrack':hero['track'],
                    'fade':fade}
                rows.append(row)
                group=groups.setdefault(lane['id'],{'lane':lane['id'],'initial':row})
                if fade['activeInHierarchy']and 0<fade['alpha']<1 and 'firstTranslucent'not in group:group['firstTranslucent']=row
                if not fade['activeInHierarchy']and 'fadeInactive'not in group:group['fadeInactive']=row
                if lane['enterTime']==0 and 'walkEnded'not in group:group['walkEnded']=row
    (folder/'independent-loading-entrance-joined.json').write_text(json.dumps(rows,indent=2)+'\n',encoding='utf8')
    (folder/'independent-loading-entrance-edges.json').write_text(json.dumps(list(groups.values()),indent=2)+'\n',encoding='utf8')
    all_summary[case]=[{'lane':g['lane'],'initialAlpha':g['initial']['fade']['alpha'],'initialFadeActive':g['initial']['fade']['activeInHierarchy'],
        'fadeInactiveAfterUI':g.get('fadeInactive',g['initial'])['uiTime']-g['initial']['uiTime'],'walkRemainingAtFadeInactive':g.get('fadeInactive',g['initial'])['enterTime'],
        'heroXAtFadeInactive':g.get('fadeInactive',g['initial'])['heroLocalPosition'][0],
        'walkEndedAfterUI':g.get('walkEnded',g['initial'])['uiTime']-g['initial']['uiTime']}for g in groups.values()]
(BASE/'loading-association-summary.json').write_text(json.dumps(all_summary,indent=2)+'\n',encoding='utf8')
print(json.dumps(all_summary,indent=2))
