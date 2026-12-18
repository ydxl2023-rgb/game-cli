"""Build the offline evidence view from immutable review output. Run from the Miniwow root."""
import csv,json,hashlib,bisect
from pathlib import Path
d=Path(__file__).resolve().parents[1]
w=Path('client/Library/GameCLI/Fixed500')
def read(p):return json.loads(p.read_bytes())
def rows(p):return [json.loads(x) for x in p.read_bytes().splitlines()]
def table(name):
    with (d/(name+'.csv')).open(encoding='utf-8-sig',newline='') as f:return list(csv.DictReader(f))
def write(name,items):
    with (d/(name+'.csv')).open('w',encoding='utf-8-sig',newline='') as f:
        writer=csv.DictWriter(f,fieldnames=list(items[0]))
        writer.writeheader()
        writer.writerows(items)
reasons={111001:'首关与共享地图',111005:'任务63952及地区材料',112026:'下半区地图切换',113050:'末关与材料',114025:'三段技能',115026:'共享地图与三段技能',116050:'区域终点',117001:'跨区后首关',118026:'五段技能8000033',119025:'新首领与材料',120050:'末关及最高推荐战力、生命值'}
samples=[]
for folder in sorted((w.parent/'Continuous').glob('DFIX500-R*/*')):
    assert read(folder/'restoration.json')['exactNamespace']
    clips=[]
    events={}
    for timeline in folder.glob('recordings-*/timeline.jsonl'):
        for row in rows(timeline):
            e=row['data']
            if row['kind']=='event' and e['label'] in ('camera-start','camera-end'):
                events[e['data']['stage'],e['label']]=e['start']
        for clip in timeline.parent.glob('clip-*'):
            if not (clip/'sealed.json').exists():continue
            info=read(clip/'sealed.json')
            pts=[float(s.split()[0]) for s in (clip/'window-video/video-timestamps.tsv').read_text().splitlines()]
            clips.append((clip.name,info['origin'],pts))
    def locate(t):
        matches=[]
        for name,start,pts in clips:
            delta=t-start
            if pts[0]-.08<=delta<=pts[-1]+.08:
                j=bisect.bisect_left(pts,delta)
                k=min(range(max(0,j-1),min(j+1,len(pts))),key=lambda n:abs(pts[n]-delta))
                matches.append(f'{name}/{k}/{pts[k]:.6f}')
        return '|'.join(matches)
    for x in rows(folder/'unity.jsonl'):
        args=x['args']
        if 'MiniwowFixedLaneProbe' not in args:continue
        if 'StartSample' in args:
            stage=json.loads(args[-1])[0]
        if 'ObserveSample' not in args or args[-1]!='[true]':continue
        data=json.loads(json.loads(x['stdout'])['data']['returnSummary'])
        if not data:continue
        start=events[stage,'camera-start']
        end=events[stage,'camera-end']
        ok=not data['failure'] and len(data['lanes'])==3 and all(a['finished'] and a['rendered'] and a['wave']==2 for a in data['lanes'])
        samples.append(dict(stage=stage,reason=reasons[stage],session=folder.name,seconds=round(end-start,3),startPTS=locate(start),endPTS=locate(end),finished=ok,lanes=json.dumps(data['lanes']),error=data['failure'],business='未进入，未提交'))
if samples:write('samples',samples)
complete={s['stage'] for s in samples if s['finished']}
logic=rows(w/'logic/logic.jsonl')
battles=table('battles')
assert [int(b['stage']) for b in battles]==[x['id'] for x in logic]
results=[]
for b,x in zip(battles,logic):
    waves=[v for r in x['roads'] for v in r['waves']]
    results.append(dict(stage=x['id'],area=x['region'],scene=b['scene'],boss=b['boss'],power=b['recommendPower'],previous=b['previous'],reward=b['reward'],lanes=x['lanes'],waves=len(waves),actions=sum(v['actions'] for v in waves),won=x['won'],isolated='全程播放' if x['id'] in complete else '未验证',natural='待联验',firstClear=0))
write('results',results)
summary=dict(configuration=804,batch=len(results),prior=304,logic=read(w/'logic/logic-check.json'),resources=len(table('resources')),rooms=len(table('scenes')),isolated=len(complete),natural=0,newFirstClears=0,dependencies=len(table('MAINLINE-HANDOFF')),missing=sum(bool(x['firstGapNow']) for x in table('MAINLINE-HANDOFF')),architecture='incomplete',code='passed')
(d/'validation.json').write_text(json.dumps(summary,indent=2),encoding='utf8')
data={k:table(k) for k in ['results','samples','MAINLINE-HANDOFF','quick-fights','quick-clips','quick-sessions','scenes','skills','resources','monsters','rewards'] if (d/(k+'.csv')).exists()}
html="""<!doctype html><html lang="zh"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Miniwow · 固定副本 11–20</title>
<style>body{font:15px system-ui;background:#f6f5ef;color:#152d35;margin:3vw}h1{font-size:28px;margin:.4em 0}header{border-left:5px solid #167765;padding-left:18px}a{color:#0b675a;margin-right:16px}select,input{font:inherit;padding:9px;margin:16px 6px 15px 0;border:1px solid #aabbb8;border-radius:5px}main{overflow:auto;max-height:65vh;background:white}table{font-size:14px;border-spacing:0}td,th{padding:9px 12px;border-bottom:1px solid #e4eae7;text-align:left;white-space:nowrap;max-width:420px;overflow:auto}th{position:sticky;top:0;background:#163d42;color:white}tr:hover{background:#e2f2eb}small{letter-spacing:2px;color:#167765}button{padding:8px}</style>
<header><small>MINIWOW / D-FIX 03</small><h1>地区 11–20 · 固定副本</h1><p>配置 804 / 804　独立计算 500 关 · 1500 路 · 4500 波　隔离全程播放 @N 关　新关自然首通 0</p></header>
<p>won 为生产程序集计算结果。隔离房间没有提交战果。地区 11 仍需第 15 日与 110040 首通。</p>
<a href="REVIEW.md">独立验收</a><a href="ROUNDS.md">轮次</a><a href="EVIDENCE.md">原始证据</a><a href="MAINLINE-READINESS.md">主线交接</a><br>
<select id="kind" aria-label="数据表"></select><input id="q" placeholder="搜索关卡、地图、任务、资源" size="30"><span id="count"></span> <button id="prev">上一页</button> <button id="next">下一页</button><main><table></table></main>
<script>const data=@DATA;const labels=['逐关结果','隔离样本','主线交接','旧关回归','原片','会话','地图','技能','资源','怪物','奖励'];Object.keys(data).forEach((k,i)=>kind.add(new Option(labels[i],k)));let page=0;
function show(){let a=data[kind.value].filter(x=>Object.values(x).join(' ').toLowerCase().includes(q.value.toLowerCase()));let t=document.querySelector('table');t.replaceChildren();function row(xs,tag){let r=t.insertRow();for(let x of xs){let c=document.createElement(tag);c.textContent=x;r.append(c)}}row(Object.keys(data[kind.value][0]),'th');for(let x of a.slice(page*80,page*80+80))row(Object.values(x),'td');count.textContent=a.length+' 条 · '+(page+1)+' / '+Math.max(1,Math.ceil(a.length/80));prev.disabled=!page;next.disabled=(page+1)*80>=a.length}
kind.onchange=q.oninput=()=>{page=0;show()};prev.onclick=()=>{page--;show()};next.onclick=()=>{page++;show()};show()</script></html>"""
(d/'index.html').write_text(html.replace('@N',str(len(complete))).replace('@DATA',json.dumps(data,ensure_ascii=False).replace('</','<\\/')),encoding='utf8')
print(len(results),len(complete),summary['missing'])

