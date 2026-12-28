const fs=require('node:fs')

const {PNG}=require('pngjs')
const {hash}=require('./library.cjs')

async function decode(bytes){
  if(bytes.subarray(0,8).equals(Buffer.from('89504e470d0a1a0a','hex'))){
    for(let i=8;i+8<=bytes.length;i+=12+bytes.readUInt32BE(i)){
      const type=bytes.toString('ascii',i+4,i+8)
      if(type==='acTL')throw Error('请提供单张静态原画')
      if(type==='IDAT')break
    }
    return {...PNG.sync.read(bytes),format:'png'}
  }
  const jpeg=bytes[0]===255&&bytes[1]===216&&bytes[2]===255
  const webp=bytes.toString('ascii',0,4)==='RIFF'&&bytes.toString('ascii',8,12)==='WEBP'
  if(!jpeg&&!webp)throw Error('原画须为静态 PNG、JPEG 或 WebP')
  if(webp&&bytes.toString('ascii',12,16)==='VP8X'&&(bytes[20]&2))throw Error('请提供单张静态原画')
  const {loadImage,createCanvas}=require('@napi-rs/canvas')
  const image=await loadImage(bytes)
  const {width,height}=image
  const g=createCanvas(width,height).getContext('2d')
  g.drawImage(image,0,0)
  return {width,height,data:g.getImageData(0,0,width,height).data,format:jpeg?'jpg':'webp'}
}

const alphaTolerance=1
function measure({width,height,data}){
  const empty=()=>({左:width,上:height,右:width,下:height})
  const raw=empty(),visible=empty()
  let clear=0,partial=0
  function include(m,x,y){
    m.左=Math.min(m.左,x);m.右=Math.min(m.右,width-1-x)
    m.上=Math.min(m.上,y);m.下=Math.min(m.下,height-1-y)
  }
  for(let i=0;i<width*height;i++){
    const alpha=data[i*4+3]
    if(!alpha){clear++;continue}
    if(alpha<255)partial++
    const x=i%width,y=Math.floor(i/width)
    include(raw,x,y)
    if(alpha>alphaTolerance)include(visible,x,y)
  }
  if(raw.左===width)throw Error('整张原画完全透明，请检查源文件')
  if(visible.左===width)throw Error('画面没有超过透明度容差的可见像素')
  const notes=[]
  if(!clear&&!partial)notes.push('图像完全不透明，无法用透明度判断主体边界')
  else if(Object.values(visible).includes(0))notes.push('可见像素触边，查看发梢、衣摆和装备有无截断')
  return {全透明像素:clear,半透明像素:partial,透明边距:clear?raw:null,
    可见边距:visible,透明度容差:alphaTolerance,提示:notes}
}

async function inspect(file){
  if(!file)throw Error('请指定 --image 原画路径')
  const bytes=fs.readFileSync(file)
  const image=await decode(bytes)
  const info={格式:image.format,像素宽:image.width,像素高:image.height,SHA256:hash(bytes),...measure(image)}
  return {bytes,info,image}
}

module.exports={inspect,measure,alphaTolerance}
