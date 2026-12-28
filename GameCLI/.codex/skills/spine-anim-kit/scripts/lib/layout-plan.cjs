const assert=require('node:assert/strict');
const {fitRects}=require('./layout-pack.cjs');

// 几何均值兼顾细长附件。额外放大只用于小件，回装按逆倍率还原。
function detailSize(w,h) { return Math.min(Math.sqrt(w*h),3*Math.min(w,h)); }

function fit(items,canvas,gap,minDetail) {
  const [W,H]=canvas,pad=Math.ceil(gap/2);
  let lo=0,hi=Math.min(...items.map(({box:[,,w,h]})=>Math.min(W/w,H/h))),best;
  for(let count=0;count<17;count++){
    const scale=(lo+hi)/2;
    const entries=items.map(({id,box:[,,w,h]})=>{
      const k=Math.max(scale,Math.min(scale*3,minDetail/detailSize(w,h)));
      return [id,{width:Math.ceil(w*k),height:Math.ceil(h*k),k}];
    });
    const packed=fitRects(entries,W,H,pad);
    if(!packed) { hi=scale; continue; }
    lo=scale;
    best={scale,placements:entries.map(([id,{k}])=>({id,target:packed.boxes[id],scale:k,restore:1/k}))};
  }
  if(!best) return null;
  let area=0,detail=Infinity,shortSide=Infinity;
  for(const [i,{target:[x,y,w,h]}] of best.placements.entries()){
    assert(x>=pad && y>=pad && x+w<=W-pad && y+h<=H-pad,'排版越界');
    for(const {target:[u,v,a,b]} of best.placements.slice(0,i)){
      assert(x+w+gap<=u||u+a+gap<=x||y+h+gap<=v||v+b+gap<=y,'安全间隔不足');
    }
    area+=w*h;
    detail=Math.min(detail,detailSize(w,h));
    shortSide=Math.min(shortSide,w,h);
  }
  best.placements.sort((a,b)=>a.target[1]-b.target[1]||a.target[0]-b.target[0]);
  return {...best,canvas,utilization:area/(W*H),detail,shortSide};
}

function planSheets(items,{canvases,gap,minDetail,minScale}) {
  assert(items.length,'无待排零件');
  const candidates=[];
  function evaluate(groups) {
    const sheets=groups.map(group=>canvases.map(c=>fit(group,c,gap,minDetail)).filter(Boolean)
      .sort((a,b)=>b.scale-a.scale||b.utilization-a.utilization)[0]);
    if(sheets.some(s=>!s))return;
    const scale=Math.min(...sheets.map(s=>s.scale));
    const detail=Math.min(...sheets.map(s=>s.detail));
    const score=Math.min(scale/minScale,detail/minDetail);
    candidates.push({sheets,scale,detail,score});
  }
  for(const canvas of canvases){
    const single=fit(items,canvas,gap,minDetail);
    if(single) candidates.push({sheets:[single],scale:single.scale,detail:single.detail,
      score:Math.min(single.scale/minScale,single.detail/minDetail)});
  }
  if(items.length>1){
    const area=p=>p.box[2]*p.box[3];
    const sorted=items.slice().sort((a,b)=>area(b)-area(a));
    const groups=[[],[]],load=[0,0];
    for(const p of sorted){
      const i=load[0]<=load[1]?0:1;
      groups[i].push(p); load[i]+=area(p);
    }
    evaluate(groups);
    evaluate([sorted.slice(0,1),sorted.slice(1)]);
  }
  assert(candidates.length,'无法容纳零件，请调整画布或间距');
  candidates.sort((a,b)=>{
    const validA=a.score>=1,validB=b.score>=1;
    if(validA!==validB)return validA?-1:1;
    if(!validA && a.score!==b.score)return b.score-a.score;
    return a.sheets.length-b.sheets.length||b.scale-a.scale;
  });
  const best=candidates[0];
  return {meetsTarget:best.score>=1,sheets:best.sheets,
    alternatives:candidates.map(c=>({canvases:c.sheets.map(s=>s.canvas),scale:c.scale,detail:c.detail,meetsTarget:c.score>=1}))};
}
module.exports={planSheets};
