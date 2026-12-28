const assert=require('node:assert/strict');
const {createCanvas}=require('@napi-rs/canvas');
const {fitRects}=require('./layout-pack.cjs');

// 袖口多边形内部在掌根之后，外部在前。沿实色分界保留两像素搭接，防止线性采样露缝。
function split(img,polygon){
  const {width:w,height:h}=img;
  const mask=createCanvas(w,h).getContext('2d');
  mask.beginPath();
  polygon.forEach(([x,y],i)=>i?mask.lineTo(x,y):mask.moveTo(x,y));
  mask.closePath();mask.fill();
  const inside=mask.getImageData(0,0,w,h).data;
  mask.lineWidth=5;mask.stroke();
  const bleed=mask.getImageData(0,0,w,h).data;
  return [true,false].map(back=>{
    const c=createCanvas(w,h),g=c.getContext('2d');
    g.drawImage(img,0,0);
    const pixels=g.getImageData(0,0,w,h),d=pixels.data;
    for(let i=3;i<d.length;i+=4){
      if(back){
        if(!inside[i]&&!(bleed[i]&&d[i]>=250))d[i]=0;
      }else d[i]*=1-inside[i]/255;
    }
    g.putImageData(pixels,0,0);
    return c;
  });
}

function pack(tiles,size=4096){
  const pages=[];
  let entries=[];
  function flush(){
    const {width,height,boxes}=fitRects(entries,size,size,3);
    const c=createCanvas(width,height),g=c.getContext('2d');
    const name='character'+(pages.length?'-'+(pages.length+1):'')+'.png';
    let text=name+'\nsize: '+width+','+height+'\nfilter: Linear,Linear\npma: false\n';
    for(const [id,img] of entries){
      g.drawImage(img,...boxes[id]);
      text+=id+'\n  bounds: '+boxes[id].join(',')+'\n';
    }
    pages.push({name,text,png:c.toBuffer('image/png')});
    entries=[];
  }
  for(const entry of tiles){
    assert(fitRects([entry],size,size,3),'单件超出图集尺寸 '+entry[0]);
    if(!fitRects([...entries,entry],size,size,3))flush();
    entries.push(entry);
  }
  if(entries.length)flush();
  return {pages,atlas:pages.map(p=>p.text).join('\n')};
}

function compile({model,trial,images}){
  const {axes,frames}=trial;
  const axis=new Map(axes.map(a=>[a.id,a]));
  const parts=new Map(model.parts.map(p=>[p.id,p]));
  const base=axes.find(a=>!a.parent);
  const support=axes.filter(a=>/脚|足|靴|裙|foot|boot|skirt/i.test(a.id+' '+a.end));
  const ground=support.length?Math.max(...support.map(a=>model.joints[a.end][1])):base.start[1];
  const origin=[base.start[0],ground],tiles=new Map();
  const rig=structuredClone(trial.skeleton),motion=rig.animations.trial;
  rig.animations={bind_check:motion};
  rig.skeleton.images='./images/';
  const names=new Map(axes.map(a=>[a.name,a.id==='root'?'segment_root':a.id]));
  assert(new Set(names.values()).size===axes.length,'骨名冲突');
  for(const b of rig.bones.slice(1)){
    b.name=names.get(b.name);
    if(b.parent==='root'){b.x-=origin[0];b.y+=origin[1];}
    else b.parent=names.get(b.parent);
  }
  motion.bones=Object.fromEntries(Object.entries(motion.bones).map(([name,t])=>[names.get(name),t]));
  motion.slots=Object.create(null);
  const attachments=Object.create(null);
  rig.skins=[{name:'default',attachments}];rig.slots=[];
  const rows=[];
  function slot(id,side){
    const host=parts.get(id);
    const a=axes.find(q=>q.driver===id)??axis.get(host.segments[0]);
    const name=id+side;
    assert(!attachments[name],'槽名冲突 '+name);
    const table=attachments[name]=Object.create(null);
    rig.slots.push({name,bone:names.get(a.name),attachment:name});
    for(const p of model.parts.filter(p=>p.host===id)){
      const key=p.id+side;
      assert(/^[\p{L}\d_.-]+$/u.test(key)&&!tiles.has(key)&&!Object.hasOwn(Object.prototype,key),'无效或重复附件名 '+key);
      let tile=images.get(p.id);
      if(side){
        assert(!p.variant||p.opening,'开口替换件缺少独立分界 '+p.id);
        tile=split(tile,p.opening.polygon)[side==='_back'?0:1];
      }
      tiles.set(key,tile);
      const [x,y,k,d]=p.pose,t=a.theta*Math.PI/180,dx=x-a.start[0],dy=y-a.start[1];
      table[key]={type:'region',x:dx*Math.cos(t)+dy*Math.sin(t),y:dx*Math.sin(t)-dy*Math.cos(t),
        rotation:a.theta-d,scaleX:k,scaleY:k,width:tile.width,height:tile.height};
    }
    const index=model.order.indexOf(id),keys=[];
    for(let n=0;n<=frames.length;n++){
      const image=frames[n%frames.length].parts[index].image+side;
      if(image!==keys.at(-1)?.name)keys.push({time:n/trial.fps,name:image});
    }
    if(keys.length>1)motion.slots[name]={attachment:keys};
    rows.push({index,side});
  }
  for(let i=0;i<model.order.length;i++){
    const id=model.order[i],p=parts.get(id),next=parts.get(model.order[i+1]);
    if(next?.opening){
      assert(!p.opening&&next.opening.under===id,'无法转换嵌套开口 '+id);
      slot(next.id,'_back');
    }
    slot(id,p.opening?'_front':'');
  }
  return {rig,tiles,origin,rows,names,groundEstimated:!support.length};
}
function reorder(binding,slots,design){
  if(slots===undefined)return;
  const {rig,rows}=binding;
  const index=new Map(rig.slots.map((s,i)=>[s.name,i]));
  assert(Array.isArray(slots)&&slots.length===index.size&&new Set(slots).size===slots.length&&
    slots.every(k=>index.has(k)),'layers.slots 需从后到前包含全部正式插槽且不重复');
  const pos=k=>slots.indexOf(k);
  for(const p of design.parts){
    if(p.grip&&p.contact){
      const {back,front}=p.contact;
      assert(pos(back)>=0&&pos(back)<pos(p.id)&&pos(p.id)<pos(front),'持物应位于掌心和前指之间 '+p.id);
    }
    if(p.opening)assert(pos(p.id+'_back')<pos(p.opening.under)&&pos(p.opening.under)<pos(p.id+'_front'),'开口层序错误 '+p.id);
  }
  rig.slots=slots.map(k=>rig.slots[index.get(k)]);
  binding.rows=slots.map(k=>rows[index.get(k)]);
}
module.exports={compile,pack,reorder};
