"""Offline chapter and task browser. Read the delivered CSVs without a local web server."""
import csv,json
from pathlib import Path
here=Path(__file__).resolve().parent
def rows(name):
    with (here/(name+'.csv')).open(encoding='utf-8-sig') as f:
        return list(csv.DictReader(f))
tasks=rows('tasks-418')
assert len(tasks)==418
body="""<!doctype html><html lang="zh-CN"><meta charset=utf-8><meta name=viewport content="width=device-width,initial-scale=1">
<title>MW-052 · 主线任务核验</title>
<style>body{margin:0;color:#183135;background:#f2f5f2;font:15px/1.6 system-ui,sans-serif}
header{background:#113b40;color:white;padding:24px 5vw}h1{margin:0;font-size:26px}header a{color:#b8eee1;margin-right:18px}
main{margin:20px 5vw}section{position:sticky;top:0;background:#f2f5f2;padding:12px 0}
input,select,button{font:inherit;padding:7px;border:1px solid #afc7c3;border-radius:6px;margin:4px;background:white}
article{background:white;border-radius:8px;margin:8px 0;padding:12px 18px}summary{cursor:pointer}b{color:#116c63;margin-right:16px}
dl{display:grid;grid-template-columns:minmax(80px,20%) 1fr;overflow-wrap:anywhere}dt,dd{padding:5px;margin:0;border-top:1px solid #e1eeea}
dt{color:#44726c}small{color:#467771;display:block}</style>
<header><h1>MW-052　主线任务核验</h1><p>第 41～113 章 · 418 个新增位置 · 747 个可达位置 · 114 章未开放</p>
<a href="DELIVERY.md">交付说明</a><a href="REVIEW.md">独立验收</a><a href="ROUNDS.md">轮次</a><a href="BLOCKERS.md">证据缺口</a><a href="runs.json">实测索引</a><a href="evidence-reuse.csv">历史样本</a><a href="tasks-418.csv">完整 CSV</a></header>
<main>下表展示静态配置与业务依据。点击展开查看字段。实际运行范围以独立验收记录为准。
<section><select id="ch" aria-label="章节"><option value="">全部章节</option></select>
<select id="cond" aria-label="条件"><option value="">全部条件</option></select>
<input id="q" type="search" placeholder="任务 ID、描述、参数或资源"><button id="clear">重置</button> <span id="count"></span></section>
<div id="list"></div></main><script>
const data=__DATA__, el=id=>document.getElementById(id)
for(const [id,key] of [['ch','chapter'],['cond','condition']])
 for(const v of new Set(data.map(r=>r[key]))) el(id).add(new Option(id==='ch'?'第 '+v+' 章':v,v))
function add(p,tag,s){const t=document.createElement(tag);t.textContent=s;p.append(t);return t}
function filter(){
 const all=data.filter(r=>(!el('ch').value||el('ch').value===r.chapter)&&(!el('cond').value||el('cond').value===r.condition)&&Object.values(r).join(' ').toLowerCase().includes(el('q').value.toLowerCase().trim()))
 el('count').textContent=all.length+' / '+data.length
 const l=el('list');l.replaceChildren()
 for(const r of all){
 const d=add(add(l,'article',''),'details',''),h=add(d,'summary','')
 add(h,'b',r.chapter+'-'+r.position+'　'+r.task_id);h.append(r.description)
 add(h,'small',r.condition+'　目标 '+r.target_value+'　奖励 '+r.reward)
 d.ontoggle=()=>{if(!d.open||d.children.length>1)return
 const dl=add(d,'dl','');for(const [k,v] of Object.entries(r)){add(dl,'dt',k);add(dl,'dd',v||'—')}}
 }}
for(const id of ['ch','cond','q'])el(id).oninput=filter
el('clear').onclick=()=>{for(const id of ['ch','cond','q'])el(id).value='';filter()}
filter()
</script></html>"""
(here/'index.html').write_text(body.replace('__DATA__',json.dumps(tasks,ensure_ascii=False).replace('<',r'\u003c')),encoding='utf8')
