<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Miniwow · 英雄资源核查</title>
<style>
*{box-sizing:border-box}body{margin:0;background:#f5f6f3;color:#142d33;font:15px/1.6 system-ui,"Microsoft YaHei",sans-serif}main{max-width:1520px;margin:auto;padding:4vw}header{border-top:4px solid #146559;padding-top:20px}small{color:#356d66;letter-spacing:.12em}h1{font-size:clamp(25px,4vw,42px);margin:10px 0}a{color:#116358;margin-right:16px}section,nav{display:flex;gap:12px;flex-wrap:wrap;margin:20px 0}section div{background:#153d40;color:#d6eae4;padding:14px 20px;flex:1;min-width:140px;border-radius:8px}b{display:block;font-size:29px;color:white}input,select,button{font:inherit;border:1px solid #b8cbc7;border-radius:5px;padding:7px;background:white;color:inherit;max-width:220px}button{cursor:pointer}button:hover{background:#def0eb}article{max-height:65vh;overflow:auto;border:1px solid #d5dfdc;border-radius:8px}table{border-collapse:collapse;background:white;width:100%;text-align:left;white-space:nowrap}td,th{padding:11px 16px;border-bottom:1px solid #e4eae7}th{position:sticky;top:0;background:#e2ede9;z-index:1}tr:hover{background:#f0f8f4}img{width:50px;height:50px;object-fit:contain;vertical-align:middle;background:#e5edea;border-radius:5px;margin-right:8px}dialog{width:min(800px,94vw);border:none;border-radius:12px;padding:28px}dialog::backdrop{background:#0b2427a0}dl{display:grid;grid-template-columns:135px 1fr;gap:8px}dt{color:#38685d}dd{margin:0;overflow-wrap:anywhere}strong{color:#9c4919}
</style><main><header><small>MINIWOW　 /　 MW-071</small><h1>英雄资源核查</h1>
<a href="FOLLOWUP.md">声音补接</a><a href="158-mining.gif">158 自制采矿预览</a><a href="heroes.csv">英雄矩阵</a><a href="models.csv">模型</a><a href="animations.csv">动作</a><a href="skills.csv">技能</a><a href="resources.csv">资源</a><a href="media.csv">录像索引</a><a href="REVIEW.md">独立验收</a></header>
<section id="totals"></section><p>统计按当前筛选更新。参战人数只计 106016 战报，详情实载包含未拥有英雄预览。点击姓名可看资源路径和 GUID。</p>
<nav id="controls"><input id="search" placeholder="英雄 ID 或姓名" aria-label="英雄 ID 或姓名"></nav><article><table><thead><tr><th>英雄</th><th>品质 / 职业</th><th>模型</th><th>详情</th><th>战斗</th><th>动作</th><th>技能表现</th><th>缺口</th></tr></thead><tbody id="list"></tbody></table></article>
<dialog id="card"><button style="float:right" onclick="card.close()">关闭</button><h2 id="title"></h2><dl id="fields"></dl></dialog></main>
<script>
const data=@@DATA@@;
const filters={quality:'品质',profession:'职业',display:'展示资源',fight:'战斗资源',arena:'竞技场',draw:'招募',skills:'技能表现',consumers:'消费者',isolated:'隔离检查',verdict:'整体验收',gap:'缺口类型'};
const byId=id=>document.getElementById(id);
const el=(tag,parent,content)=>{let n=document.createElement(tag);parent.append(n);if(content!=null)n.textContent=content;return n};
for(const [key,label] of Object.entries(filters)){
 let s=el('select',byId('controls'));s.dataset.key=key;s.title=label;s.setAttribute('aria-label',label);s.add(new Option(label,''));
 for(const v of new Set(data.flatMap(d=>d[key].split('|'))))s.add(new Option(v,v))
}
el('button',byId('controls'),'重置').onclick=()=>{document.querySelectorAll('input,select').forEach(n=>n.value='');draw()};
function openCard(d){byId('title').textContent=d.heroId+' · '+d.name;byId('fields').replaceChildren();for(const [k,v] of Object.entries(d)){el('dt',byId('fields'),filters[k]||k);el('dd',byId('fields'),v===''?'—':v)}byId('card').showModal()}
function draw(){
 const matched=data.filter(d=>(d.heroId+d.name).includes(byId('search').value.trim())&&[...document.querySelectorAll('select')].every(s=>!s.value||d[s.dataset.key].split('|').includes(s.value)));
 const t=byId('totals');t.replaceChildren();
 for(const [label,fn] of Object.entries({'英雄':()=>true,'主城绑定':d=>d.homeGuid,'详情实载':d=>d.detailRuns,'隔离加载':d=>d.isolated.includes('通过'),'战报参战':d=>d.fight.includes('参战'),'完整通过':d=>d.verdict==='通过'}))el('b',el('div',t,label),matched.filter(fn).length);
 byId('list').replaceChildren();
 for(const d of matched){let tr=el('tr',byId('list')),td=el('td',tr),im=el('img',td);im.src='../../client/'+d.headPath;im.alt='';el('button',td,d.heroId+' '+d.name).onclick=()=>openCard(d);
 for(const v of [d.quality+' / '+d.profession,d.model.split('/')[0],d.display,d.fight,d.clips,d.skills])el('td',tr,v);
 el('strong',el('td',tr),d.gap.replaceAll('|',' · '))}
}
byId('controls').oninput=draw;draw()
</script></html>
