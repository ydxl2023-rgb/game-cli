const assert=require('node:assert/strict');
const {PNG}=require('pngjs');
function vertices(slot){
  const a=slot.attachment,v=[];
  if(a.triangles)return require('./deform-audit.cjs').geometry(slot);
  a.computeWorldVertices(slot,v,0,2);return v;
}
const color=c=>['r','g','b','a'].map(k=>Math.round(c[k]*255).toString(16).padStart(2,'0')).join('');
// 只收录被指定的图块。使用实际像素尺寸，保留旋转后的 UV，转直通透明。
function pack(regions){
  const tiles=[];let width=0,height=0;
  for(const [r,name] of regions){
    const img=r.page.texture.getImage();
    const x=Math.round(r.u*img.width),y=Math.round(r.v*img.height);
    const w=Math.round(r.u2*img.width)-x,h=Math.round(r.v2*img.height)-y;
    assert(w>0&&h>0&&x>=0&&y>=0&&x+w<=img.width&&y+h<=img.height,'无效纹理 '+name);
    tiles.push({name,img,x,y,w,h,pma:r.page.pma,top:height+2});
    width=Math.max(width,w+4);height+=h+4;
  }
  if(!tiles.length)return {};
  const page=new PNG({width,height});
  let atlas='shared.png\nsize: '+width+','+height+'\nfilter: Linear,Linear\npma: false\n';
  for(const {name,img,x,y,w,h,pma,top} of tiles){
    atlas+=name+'\n  bounds: 2,'+top+','+w+','+h+'\n';
    for(let j=-1;j<=h;j++)for(let i=-1;i<=w;i++){
      const k=4*((y+Math.min(h-1,Math.max(0,j)))*img.width+x+Math.min(w-1,Math.max(0,i)));
      const dest=4*((top+j)*width+2+i),a=page.data[dest+3]=img.data[k+3];
      for(let l=0;l<3;l++)page.data[dest+l]=Math.min(255,Math.round(img.data[k+l]*(pma&&a?255/a:1)));
    }
  }
  return {atlas,png:PNG.sync.write(page)};
}
// 在锚点局部空间采样，合并蒙皮、约束与 deform，不带入原角色骨架。
function mount(rig,bindings,data,ratio,bases){
  const regions=new Map(),items=[];
  for(const spec of bindings){
    const {slot,bone='root',anchor='root',scale=1,offset=[0,0],angle=0,before}=spec;
    const name='shared_'+slot,src=data.findSlot(slot);
    assert(src&&data.findBone(anchor)&&rig.bones.some(b=>b.name===bone)&&!rig.slots.some(s=>s.name===name),'检查复用槽或骨 '+slot);
    assert([scale,angle,...offset].every(Number.isFinite)&&scale>0&&offset.length===2,'复用变换无效 '+slot);
    const table=Object.entries(data.defaultSkin.attachments[src.index]??{});
    assert(table.length===1&&table[0][1].region&&!src.blendMode,'仅支持默认皮肤单附件、正常混合 '+slot);
    const [[key,a]]=table,r=a.region;
    if(!regions.has(r))regions.set(r,'shared_'+regions.size);
    const index=before?rig.slots.findIndex(s=>s.name===before):rig.slots.length;
    assert(index>=0,'未找到层序锚点 '+before);
    rig.slots.splice(index,0,{name,bone,...src.attachmentName===key?{attachment:name}:{}});
    const mesh={type:'mesh',path:regions.get(r),color:color(a.color),triangles:Array.from(a.triangles??[0,1,2,2,3,0]),
      uvs:Array.from(a.uvs,(v,i)=>i%2?(v-r.v)/(r.v2-r.v):(v-r.u)/(r.u2-r.u)),hull:a.hullLength?a.hullLength/2:4};
    rig.skins[0].attachments[name]={[name]:mesh};
    const [srcBase,dstBase]=[bases[0].findBone(anchor),bases[1].findBone(bone)];
    const sx=ratio*scale*Math.hypot(srcBase.a,srcBase.c)/Math.hypot(dstBase.a,dstBase.c);
    const sy=ratio*scale*Math.hypot(srcBase.b,srcBase.d)/Math.hypot(dstBase.b,dstBase.d);
    const rad=angle*Math.PI/180,c=Math.cos(rad),s=Math.sin(rad);
    function local(sk){
      const v=vertices(sk.findSlot(slot)),b=sk.findBone(anchor),out=[];
      for(let i=0;i<v.length;i+=2){
        const {x,y}=b.worldToLocal({x:v[i],y:v[i+1]});
        out.push(c*x*sx-s*y*sy+offset[0],s*x*sx+c*y*sy+offset[1]);
      }
      assert(out.every(Number.isFinite),'复用锚点不可逆 '+slot);
      return out;
    }
    items.push({slot,name,mesh,local});
  }
  function apply(animation,poses,times){
    for(const {slot,name,mesh,local} of items){
      const attachment=[],rgba=[],deform=[];
      for(const [i,sk] of poses.entries()){
        const time=times[i],src=sk.findSlot(slot),on=src.bone.active&&src.attachment;
        const value=on?name:null;
        if(attachment.at(-1)?.name!==value)attachment.push({time,name:value});
        rgba.push({time,color:color(src.color)});
        if(!on)continue;
        const v=local(sk);
        mesh.vertices??=v;
        deform.push({time,vertices:v.map((x,k)=>Math.round((x-mesh.vertices[k])*10000)/10000)});
      }
      if(!deform.length&&!rig.slots.find(s=>s.name===name).attachment)continue;
      assert(!animation.slots[name],'复用轨道冲突 '+name);
      animation.slots[name]={attachment};
      if(rgba.some(k=>k.color!=='ffffffff'))animation.slots[name].rgba=rgba;
      if(deform.some(k=>k.vertices.some(Boolean))){
        const table=(animation.attachments??={default:{}}).default;
        table[name]={[name]:{deform}};
      }
    }
  }
  function finish(){
    for(const i of items)assert(i.mesh.vertices,'所选动作未用到 '+i.slot);
    return pack(regions);
  }
  return {apply,finish};
}
function rows(ctx,rig){
  const map=new Map(ctx.binding.rig.slots.map((s,i)=>[s.name,ctx.binding.rows[i]]));
  return {...ctx,binding:{...ctx.binding,rows:rig.slots.map(s=>map.get(s.name))}};
}
// 顶点编号从零开始。权重作用于 Spine 求解后的世界顶点。
function anchor(sk,slot,point){
  const s=sk.findSlot(slot);
  assert(s,'未知槽 '+slot);
  if(!s.bone.active||!s.attachment)return null;
  const v=vertices(s),pairs=Number.isInteger(point)?[[point,1]]:point;
  assert(Array.isArray(pairs)&&pairs.length,'需要顶点或加权顶点列表');
  let x=0,y=0,total=0;
  for(const [i,w] of pairs){
    assert(Number.isInteger(i)&&i>=0&&2*i+1<v.length&&Number.isFinite(w)&&w>=0,'无效顶点或权重 '+slot);
    total+=w;x+=v[2*i]*w;y+=v[2*i+1]*w;
  }
  assert(total>0&&[x,y,total].every(Number.isFinite),'无效锚点 '+slot);
  return [x/total,y/total];
}
module.exports={mount,rows,vertices,anchor};
