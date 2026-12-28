const assert=require('node:assert/strict');
const {createCanvas,loadImage}=require('@napi-rs/canvas');
const {PNG}=require('pngjs');
const {overlay}=require('./compare.cjs');

async function overview(rows,original){
  const art=await loadImage(original),cols=Math.min(rows.length,4);
  const g=createCanvas(cols*358,Math.ceil(rows.length/cols)*220).getContext('2d');
  g.fillStyle='#122539';g.fillRect(0,0,g.canvas.width,g.canvas.height);
  for(const [i,row] of rows.entries()){
    const x=i%cols*358+6,y=Math.floor(i/cols)*220+5;
    const [u,v,w,h]=row.originalBox;
    const k=Math.min(130/w,168/h);
    g.fillStyle='#e2eaf0';g.fillRect(x,y,138,174);
    g.drawImage(art,u,v,w,h,x+69-w*k/2,y+87-h*k/2,w*k,h*k);
    g.fillStyle='#f6f7f9';g.fillRect(x+141,y,205,174);
    g.fillStyle='#44505f';g.fillRect(x+244,y,102,174);
    if(row.bytes){
      const img=await loadImage(row.bytes),s=Math.min(193/img.width,164/img.height);
      g.drawImage(img,x+244-img.width*s/2,y+87-img.height*s/2,img.width*s,img.height*s);
    }
    g.fillStyle=row.review?'#ffad77':'#edf5fa';g.font='16px "Microsoft YaHei",sans-serif';
    g.fillText((i+1)+'  '+row.id+'  '+row.name+'  '+(row.bytes?row.source:'缺件'),x+4,y+199,338);
  }
  return g.canvas.toBuffer('image/png');
}

// 使用落盘附件的原始字节回贴。相邻透明边也逐像素核对，不用缩略图算差异。
async function restore(image,ids,selected,rows,threshold){
  const {width:w,height:h,data}=image;
  const restored=new PNG({width:w,height:h,fill:true});
  const flags=new Uint8Array(w*h);
  let duplicate=0,missing=0,changed=0,extra=0,excluded=0,faint=0,maxFaintAlpha=0,expected=0;
  for(const row of rows){
    const part=PNG.sync.read(row.bytes),[x,y,bw,bh]=row.box;
    assert(part.width===bw&&part.height===bh&&x>=0&&y>=0&&x+bw<=w&&y+bh<=h,'切件尺寸或位置异常 '+row.id);
    for(let j=0;j<bw*bh;j++){
      if(!part.data[j*4+3])continue;
      const p=(y+Math.floor(j/bw))*w+x+j%bw;
      if(restored.data[p*4+3]){
        if(!flags[p])duplicate++;
        flags[p]=3;
      }
      restored.data.writeUInt32LE(part.data.readUInt32LE(j*4),p*4);
    }
  }
  for(let p=0;p<w*h;p++){
    const a=data[p*4+3],exists=restored.data[p*4+3]>0;
    if(ids[p]&&selected.has(ids[p])){
      expected++;
      if(!exists){missing++;flags[p]=1;}
      else if(data.readUInt32LE(p*4)!==restored.data.readUInt32LE(p*4)){changed++;flags[p]=2;}
    }else{
      if(exists){extra++;flags[p]=2;}
      if(ids[p])excluded++;
      else if(a>0&&a<=threshold){faint++;maxFaintAlpha=Math.max(maxFaintAlpha,a);}
    }
  }
  const g=createCanvas(w,h).getContext('2d');
  g.fillStyle='#e2e9ef';g.fillRect(0,0,w,h);
  const imgs=await Promise.all([image,restored].map(p=>loadImage(PNG.sync.write(p))));
  overlay((i,alpha)=>{g.globalAlpha=alpha;g.drawImage(imgs[i],0,0);});
  const pixels=g.getImageData(0,0,w,h);
  for(let p=0;p<flags.length;p++)if(flags[p]){
    pixels.data.set(flags[p]===1?[255,20,60,255]:flags[p]===2?[255,184,0,255]:[136,0,255,255],p*4);
  }
  g.putImageData(pixels,0,0);
  return {board:g.canvas,expected,missing,changed,extra,duplicate,excluded,faint,maxFaintAlpha,
    restoredRatio:expected?(expected-missing-changed)/expected:null};
}
function stack(boards){
  if(boards.length===1)return boards[0].toBuffer('image/png');
  const g=createCanvas(Math.max(...boards.map(b=>b.width)),boards.reduce((s,b)=>s+b.height,0)).getContext('2d');
  let y=0;
  for(const b of boards){g.drawImage(b,0,y);y+=b.height;}
  return g.canvas.toBuffer('image/png');
}
module.exports={overview,restore,stack};
