const assert=require('node:assert/strict')
const {createCanvas,ImageData}=require('@napi-rs/canvas')

const {PNG}=require('pngjs')

function scan({width:w,height:h,data},threshold){
  assert(Number.isInteger(threshold)&&threshold>=0&&threshold<255)
  const ids=new Int32Array(w*h),stack=new Int32Array(w*h),regions=[]
  for(let seed=0;seed<w*h;seed++){
    if(ids[seed]||data[seed*4+3]<=threshold)continue
    const number=regions.length+1
    let l=w,t=h,r=-1,b=-1,n=0
    stack[n++]=seed;ids[seed]=number
    for(let k=0;k<n;k++){
      const p=stack[k],x=p%w,y=Math.floor(p/w)
      l=Math.min(l,x);t=Math.min(t,y);r=Math.max(r,x);b=Math.max(b,y)
      for(const q of [x?p-1:-1,x<w-1?p+1:-1,p-w,p+w]){
        if(q<0||q>=w*h||ids[q]||data[q*4+3]<=threshold)continue
        stack[n++]=q;ids[q]=number
      }
    }
    regions.push({number,box:[l,t,r-l+1,b-t+1],pixels:n})
  }
  return {ids,regions,stack}
}

function calibrate(input,image,{threshold=42,border=3}={}){
  const {width:w,height:h,data}=image
  assert(input.width===w&&input.height===h,'实际尺寸不符')
  assert(Number.isInteger(threshold)&&threshold>=0&&threshold<255&&Number.isInteger(border)&&border>=0)
  const plan=structuredClone(input),parts=plan.parts
  const owner=new Int32Array(w*h),{ids,regions,stack}=scan(image,threshold)
  const bounds=parts.map(()=>[w,h,-1,-1]),issues=[],review=new Set()
  parts.forEach(({box},i)=>{
    parts[i].components=[]
    const [x,y,a,b]=box
    assert(box.every(Number.isInteger)&&x>=0&&y>=0&&a>0&&b>0&&x+a<=w&&y+b<=h)
    for(let r=y;r<y+b;r++)owner.fill(i+1,r*w+x,r*w+x+a)
  })
  const counts=regions.map(()=>new Map())
  for(let k=0;k<ids.length;k++){
    if(!ids[k]||!owner[k])continue
    const hits=counts[ids[k]-1],i=owner[k]-1
    hits.set(i,(hits.get(i)||0)+1)
  }
  for(const c of regions){
    const {number,box:[x,y,a,b],pixels}=c,hits=counts[number-1]
    const best=[...hits].sort((a,b)=>b[1]-a[1])[0]
    c.part=best?.[0]
    if(best&&best[1]<pixels*.65&&pixels>=4)for(const i of hits.keys())review.add(parts[i].name)
    if(pixels>=4)continue
    let distance=Infinity
    for(let j=Math.max(0,y-3);j<Math.min(h,y+b+3);j++)
      for(let i=Math.max(0,x-3);i<Math.min(w,x+a+3);i++){
        const target=regions[ids[j*w+i]-1],d=(i-x)**2+(j-y)**2
        if(target?.pixels>=4&&d<distance){distance=d;c.neighbor=target.number}
      }
  }
  for(const c of regions){
    const {number,box:[x,y,a,b],pixels}=c
    if(c.neighbor)c.part=regions[c.neighbor-1].part??c.part
    if(c.part==null){if(pixels>=4)issues.push({unassigned:c.box,number});continue}
    const bound=bounds[c.part]
    bound[0]=Math.min(bound[0],x);bound[1]=Math.min(bound[1],y)
    bound[2]=Math.max(bound[2],x+a-1);bound[3]=Math.max(bound[3],y+b-1)
  }
  for(const [i,p] of parts.entries()){
    if(bounds[i][2]>=0)continue
    const [x,y,a,b]=p.box
    const j=parts.findIndex(({box:[u,v,c,d]})=>x===u&&a===c&&b===d&&v>=y+b&&v<y+1.5*b)
    if(j<0)continue
    const [l,t,r,bottom]=bounds[j]
    if(bottom-t<b)continue
    let last=t,gap=2*border+1,cut
    for(let row=t;row<=bottom;row++){
      let col=l
      while(col<=r&&data[(row*w+col)*4+3]<=threshold)col++
      if(col>r)continue
      if(row-last-1>gap&&last-t>b*.15&&bottom-row>b*.15){
        gap=row-last-1;cut=[last,row]
      }
      last=row
    }
    if(!cut)continue
    for(const c of regions)if(c.part===j&&c.box[1]<=cut[0])c.part=i
    for(const [id,top,end] of [[i,t,cut[0]],[j,cut[1],bottom]]){
      let left=r,right=l
      for(let row=top;row<=end;row++)for(let col=l;col<=r;col++)
        if(data[(row*w+col)*4+3]>threshold){left=Math.min(left,col);right=Math.max(right,col)}
      bounds[id]=[left,top,right,end]
      review.add(parts[id].name)
    }
  }
  for(const c of regions){
    const p=parts[c.part]
    if(p)p.components.push(c.number)
    c.part=p?.name
  }
  plan.calibration={threshold,border}
  parts.forEach((p,i)=>{
    const [l,t,r,b]=bounds[i]
    if(r<0){issues.push({empty:p.name});review.add(p.name);return}
    const x=Math.max(0,l-border),y=Math.max(0,t-border)
    p.box=[x,y,Math.min(w,r+border+1)-x,Math.min(h,b+border+1)-y]
    if(!l||!t||r===w-1||b===h-1)review.add(p.name)
  })
  for(const [i,p] of parts.entries()){
    const [x,y,a,b]=p.box
    for(const q of parts.slice(i+1)){
      const [u,v,c,d]=q.box
      if(x+a<u||u+c<x||y+b<v||v+d<y)continue
      issues.push({overlap:[p.name,q.name]});review.add(p.name);review.add(q.name)
    }
  }
  plan.margin=0
  const canvas=createCanvas(w,h),ctx=canvas.getContext('2d')
  ctx.putImageData(new ImageData(new Uint8ClampedArray(data),w,h),0,0)
  ctx.globalCompositeOperation='destination-over'
  ctx.fillStyle='#8994a2';ctx.fillRect(0,0,w,h)
  ctx.globalCompositeOperation='source-over';ctx.font='bold 15px sans-serif'
  for(const {part,number,box:[x,y,a,b],pixels} of regions){
    if(pixels<4)continue
    const name=number+' '+(part||'?')
    ctx.strokeStyle=(!part||review.has(part))?'#ff4826':'#98ffdc'
    ctx.lineWidth=2;ctx.strokeRect(x+1,y+1,a-2,b-2)
    ctx.fillStyle='#132237';ctx.fillRect(x+2,y+2,ctx.measureText(name).width+6,20)
    ctx.fillStyle='white';ctx.fillText(name,x+4,y+17)
  }
  return {ids,stack,plan,preview:canvas.toBuffer('image/png'),report:{threshold,border,regions,issues,review:[...review]}}
}
function cutComponents({plan,ids,stack,report:{regions}},image){
  const {width:w,height:h,data}=image,{border}=plan.calibration
  assert(Number.isInteger(border)&&border>=0,'留边无效')

  const parts=Object.create(null),boxes=Object.create(null),touching=[],empty=[],used=new Set()
  let head=0,end=0
  for(let p=0;p<ids.length;p++)if(ids[p]&&(p%w===0||p%w===w-1||!ids[p-1]||!ids[p+1]||!ids[p-w]||!ids[p+w]))stack[end++]=p
  for(let depth=0;depth<border&&head<end;depth++){
    const stop=end
    while(head<stop){
      const p=stack[head++],x=p%w
      for(const q of [x?p-1:-1,x<w-1?p+1:-1,p-w,p+w]){
        if(q<0||q>=ids.length||ids[q]||!data[q*4+3])continue
        ids[q]=ids[p];stack[end++]=q
      }
    }
  }
  for(const {name,components} of plan.parts){

    assert(Array.isArray(components),'缺少色块列表 '+name)
    if(!components.length){

      empty.push(name);continue
    }
    const selected=new Set(components)
    let l=w,t=h,r=0,b=0
    for(const id of components){
      assert(Number.isInteger(id)&&regions[id-1]&&!used.has(id),'色块编号未知或重复 '+id)
      used.add(id)
      const [x,y,a,d]=regions[id-1].box
      l=Math.min(l,x);t=Math.min(t,y);r=Math.max(r,x+a);b=Math.max(b,y+d)
    }
    if(!l||!t||r===w||b===h)touching.push(name)
    l=Math.max(0,l-border);t=Math.max(0,t-border)
    r=Math.min(w,r+border);b=Math.min(h,b+border)
    const img=parts[name]=new PNG({width:r-l,height:b-t,fill:true})
    boxes[name]=[l,t,img.width,img.height]
    for(let y=t;y<b;y++)for(let x=l;x<r;x++){
      const p=y*w+x
      if(selected.has(ids[p]))img.data.writeUInt32LE(data.readUInt32LE(p*4),4*((y-t)*img.width+x-l))
    }
  }
  const unassigned=regions.filter(c=>!used.has(c.number))
  return {parts,boxes,touching,empty,outside:unassigned.reduce((sum,c)=>sum+c.pixels,0),
    unassigned:unassigned.map(c=>c.number)}
}
module.exports={calibrate,cutComponents};
