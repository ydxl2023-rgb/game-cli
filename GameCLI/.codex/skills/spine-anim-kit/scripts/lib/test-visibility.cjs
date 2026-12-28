const {createCanvas}=require('@napi-rs/canvas');
const {raster}=require('./render.cjs');

// 从最前层向后遍历。按来源合并同一袖口的前后片，统计各件实色与最前遮挡者。
function visibility(ctx,samples,box){
  const {model,trial}=ctx.source,{origin,rows}=ctx.binding;
  const [l,t,w,h]=box??trial.box,scale=Math.min(1,640/Math.max(w,h));
  const width=Math.ceil(w*scale),height=Math.ceil(h*scale),size=width*height;
  const g=createCanvas(1,1).getContext('2d');
  const top=new Int32Array(size),seen=new Int32Array(size),ids=model.order;
  const points=new Int32Array(size);
  let count=0,stamp=0;
  const render=raster(g,{width,height,scale,cx:l+w/2-origin[0],cy:origin[1]-t-h/2},false,i=>{
    if(seen[i]!==stamp){seen[i]=stamp;points[count++]=i}
  });
  const held=new Set(ctx.design.parts.filter(p=>p.grip).map(p=>p.id));
  const adjacent=(i,j)=>{
    const a=model.bones[ctx.design.parts[i].segments[0]],b=model.bones[ctx.design.parts[j].segments[0]];
    return a===b||model.bones[a.parent]===b||model.bones[b.parent]===a;
  };
  const history=[];
  for(const [n,sk] of samples.entries()){
    top.fill(-1);
    const parts=ids.map((id,i)=>({id,image:box?'':trial.frames[n].parts[i].image,total:0,visible:0,by:new Map()}));
    for(let k=sk.drawOrder.length-1;k>=0;k--){
      const slot=sk.drawOrder[k];if(!rows[slot.data.index])continue;
      const index=rows[slot.data.index].index,p=parts[index];
      if(box){
        if(!slot.attachment||!slot.bone.active||slot.color.a<=0)continue;
        p.image+=slot.attachment.name+"|";
      }
      count=0;stamp++;
      render({color:sk.color,drawOrder:[sk.drawOrder[k]]});
      for(let j=0;j<count;j++){
        const pixel=points[j],front=top[pixel];
        if(front===index)continue;
        p.total++;
        if(front<0){p.visible++;top[pixel]=index;continue}
        let pair=p.by.get(front);
        if(!pair){pair={count:0,x:0,y:0};p.by.set(front,pair)}
        pair.count++;pair.x+=pixel%width;pair.y+=Math.floor(pixel/width);
      }
    }
    history.push(parts);
  }
  const result=classify(history,held,adjacent,(x,y)=>[l+x/scale,t+y/scale],!!box);
  // 共用主件的五官等只显示最显著的一项，避免同一次遮挡重复占据对照图。
  const owner=id=>model.bones[ctx.design.parts[ids.indexOf(id)].segments[0]].driver;
  const groups=new Set();
  result.review=result.review.filter(r=>{
    const key=JSON.stringify([r.reason,...r.pair.map(owner)]);
    if(groups.has(key))return false;
    groups.add(key);return true;
  });
  return result;
}
function classify(history,held,adjacent,point,dynamic=false){
  const alerts=new Map(),minimum=[];
  for(const [i,base] of history[0].entries()){
    let low=1,frame=0;
    const variants=new Map([[base.image,base]]);
    for(let n=0;n<history.length;n++){
      const p=history[n][i],prev=history[Math.max(0,n-1)][i];
      if(p.total<24||(!dynamic&&p.image!==base.image))continue;
      if(!variants.has(p.image))variants.set(p.image,p);
      const baseline=variants.get(p.image);
      const ratio=p.visible/p.total;
      if(ratio<low){low=ratio;frame=n}
      const drop=prev.image===p.image&&prev.total?prev.visible/prev.total-ratio:0;
      const dominant=[...p.by].sort((a,b)=>b[1].count-a[1].count)[0]?.[0];
      for(const [j,q] of p.by){
        const other=history[n][j];
        if(!dynamic&&other.image!==history[0][j].image)continue;
        const gain=q.count/p.total-(baseline.by.get(j)?.count??0)/Math.max(1,baseline.total);
        const prop=held.has(base.id)||held.has(other.id);
        const reason=drop>=.20&&j===dominant?'可见占比骤降':
          !adjacent(i,j)&&gain>=(prop ? .035 : .15)?(prop?'持物交叉':'非相邻遮挡'):null;
        if(!reason||q.count<12)continue;
        const id=base.id+' / '+other.id,key=id+' '+reason;
        const score=reason==='可见占比骤降'?drop:gain;
        if((alerts.get(key)?.score??0)>=score)continue;
        alerts.set(key,{id,pair:[base.id,other.id],reason,frame:n,score,xy:point(q.x/q.count,q.y/q.count),
          visible:ratio,neighbors:[Math.max(0,n-1),n,Math.min(history.length-1,n+1)]});
      }
    }
    minimum.push({id:base.id,visible:low,frame});
  }
  return {minimum,review:[...alerts.values()].sort((a,b)=>b.score-a.score)};
}
module.exports={visibility,classify};
