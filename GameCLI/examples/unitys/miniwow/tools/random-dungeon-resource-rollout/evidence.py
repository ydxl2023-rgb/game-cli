"""Produce a redacted local evidence index and searchable inventory after sessions close."""
from pathlib import Path
import csv,json,hashlib
here=Path(__file__).resolve().parent
base=here.parents[1]/'client/Library/GameCLI'
def read(p):return json.loads(p.read_bytes())
def write(name,rows):
    with (here/name).open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,fieldnames=rows[0].keys())
        w.writeheader()
        w.writerows(rows)
def digest(p):
    with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
clips=[]
pts=[]
runs=[]
battles={}
for run in sorted((base/'Continuous').glob('MW073*/*')):
    if not (run/'restoration.json').is_file():continue
    key=run.parent.name
    restoration=read(run/'restoration.json')
    editor=read(run/'final-editor.json')
    assert restoration['exactTyped'] and restoration['exactNamespace'] and not restoration['backupActive']
    assert not restoration['recordingPids'] and not restoration['errors']
    assert not any(editor[k] for k in ['isPlaying','isPaused','isPlayingOrWillChangePlaymode'])
    runs.append(dict(session=key,path=run.relative_to(base).as_posix(),inputSHA256=read(run/'source.json')['sha256'],
        seconds=read(run/'duration.json')['seconds'],completed=(run/'completed.json').exists(),
        typed=True,namespace=True,backup=False,recorders=0,playing=False,paused=False,
        errors=read(run/'final-console.json')['totalCount'],restorationSHA256=digest(run/'restoration.json')))
    for index in run.glob('recordings-*/video-index.json'):
        video=read(index)
        for clip in video['clips']:
            p=Path(clip['video'])
            assert digest(p)==clip['sha256'] and digest(p.with_name('video-timestamps.tsv'))==clip['ptsSha256']
            assert (p.parents[1]/'sealed.json').is_file()
            clips.append(dict(session=key,clip=clip['clip'],path=p.relative_to(base).as_posix(),
                size=clip['size'],logical=clip['logical'],frames=clip['frames'],seconds=clip['lastPts'],
                sha256=clip['sha256'],ptsSha256=clip['ptsSha256'],indexSHA256=digest(index)))
        for event in video['events']:
            for i in event['intervals']:
                pts.append(dict(session=key,event=event['label'],clip=i['clip'],first=i['startFrame'],last=i['endFrame'],
                    start=i['startPts'],end=i['endPts'],gaps=len(event['gaps'])))
    for p in run.glob('*-03-settled.json'):
        state=read(p)
        report=state['lastFight']
        assert state['fightReceipts'].count(report['attemptId'])==1
        battles[str(report['stageId'])]=key+(' 胜' if report['won'] else ' 负')
write('sessions.csv',runs)
write('clips.csv',clips)
write('pts.csv',pts)
sample=read(base/'MW073/sample.json')
assert sample['ok']
animations=[]
for path,clips in sample['result']['skeletons'].items():
    for name,info in clips.items():
        animations.append(dict(skeleton=path,clip=name,duration=info['duration'],events=json.dumps(info['events']),steps=60))
write('animations.csv',animations)
rows=list(csv.DictReader((here/'events.csv').open(encoding='utf-8-sig')))
for row in rows:
    row['runtime']=battles.get(row['battleID'],'仅装配')
html="""<!doctype html><html lang="zh-CN"><meta charset="utf-8"><title>MW-073 随机副本清单</title>
<style>body{margin:3vw;font:15px/1.6 system-ui;color:#172f3b;background:#f7f9f8}h1{margin-bottom:0}p{color:#45616b}input,select{background:white;border:1px solid #afc7cb;border-radius:5px;padding:9px;margin:4px}table{width:100%;border-collapse:collapse;background:white;margin-top:1rem}td,th{padding:10px;text-align:left;border-bottom:1px solid #dce7ea}th{position:sticky;top:0;background:#194b50;color:white}summary{cursor:pointer;color:#145e65}small{display:block;max-width:460px;overflow-wrap:anywhere}b{color:#13655e}</style>
<h1>随机副本资源清单</h1><p>MW-073　20 地区 · 23 张地图 · 126 种模型　｜　实战栏只列本次有结算记录的场次，预检单列。点击怪物编号展开依赖。</p>
<div id="filters"><input id="query" placeholder="事件、战斗、怪物或模型"></div><b id="count"></b>
<table><thead><tr><th>事件</th><th>地区</th><th>品质</th><th>战斗</th><th>地图</th><th>怪物及依赖</th><th>资源</th><th>实战</th></tr></thead><tbody id="body"></tbody></table>
<script>const rows=DATA;
const filters=document.querySelector('#filters'),query=document.querySelector('#query');
for(const [field,title] of Object.entries({areaID:'地区',quality:'品质',scene:'地图',ConsumerAvailable:'启用',runtime:'实战'})){
 const s=document.createElement('select');s.name=field;s.add(new Option(title,''));
 for(const value of [...new Set(rows.map(r=>r[field]))].sort((a,b)=>a.localeCompare(b,'zh',{numeric:true})))s.add(new Option(title+' '+value,value));
 filters.append(s)}
function render(){const target=document.querySelector('tbody');target.replaceChildren();
 for(const row of rows){if([...filters.querySelectorAll('select')].some(s=>s.value&&s.value!==row[s.name]))continue;
 if(![row.eventID,row.battleID,row.monsterIDs,row.modelsOrdered].join(' ').includes(query.value.trim()))continue;
 const tr=target.insertRow();for(const field of ['eventID','areaID','quality','battleID','scene'])tr.insertCell().textContent=row[field];
 const detail=document.createElement('details');tr.insertCell().append(detail);
 const title=document.createElement('summary');title.textContent=row.monsterIDs.split('|').join(' · ');detail.append(title);
 for(const field of ['modelsOrdered','groups','attackPlayIDs','cost','reward','dropID','roomPath','roomGUID']){const line=document.createElement('small');line.textContent=field+'　'+row[field];detail.append(line)}
 tr.insertCell().textContent=row.ConsumerAvailable==='True'?'已启用':'待接入';tr.insertCell().textContent=row.runtime}
 document.querySelector('#count').textContent=target.rows.length+' / '+rows.length+' 个事件'}
filters.oninput=render;render()</script></html>"""
(here/'index.html').write_text(html.replace('=DATA;','='+json.dumps(rows,ensure_ascii=False).replace('</','<\\/')+';'),encoding='utf8')
print(len(runs),len(pts),len(animations),battles)
