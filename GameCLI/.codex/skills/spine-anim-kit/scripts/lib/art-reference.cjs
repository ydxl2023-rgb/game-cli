const {measure,alphaTolerance} = require('./art-image.cjs');
const fs = require('node:fs');
const { createCanvas } = require('@napi-rs/canvas');
const { PNG } = require('pngjs');
const { hash, inside, save, exists } = require('./library.cjs');
const { catalog, select } = require('./reference.cjs');
const { source } = require('./preview.cjs');
const { cameraFor, pose, raster } = require('./render.cjs');

function number(value, min, max, name) {
  const n = Number(value);
  if (!Number.isInteger(n) || n < min || n > max) throw Error(name+' 应为 '+min+'–'+max+' 的整数');
  return n;
}

function render(hero, ref, action, time, size, padding) {
  const {data,pma} = source(hero,ref.scene);
  const index = data.animations.findIndex(a=>a.name===action);
  if (index < 0) throw Error(ref.id+' 无动作 '+action);
  const duration = data.animations[index].duration;
  if (!Number.isFinite(time) || time<0 || time>duration+1e-6) throw Error('时间超出范围 0–'+duration+' 秒');
  const sk = pose(data,index,Math.min(time,duration));
  sk.drawOrder = sk.drawOrder.filter(s=>!['shadow','shaodw','阴影'].includes(s.data.name.toLowerCase()));
  const camera = cameraFor([sk]);
  const margin = Math.round(size*padding/100);
  camera.scale *= (size-2*margin)/234;
  const ctx = createCanvas(size,size).getContext('2d');
  const pixels = raster(ctx,{...camera,width:size,height:size,linear:true,linearPma:true},pma)(sk);
  const m = measure({width:size,height:size,data:pixels}).可见边距;
  const x0=m.左,y0=m.上,x1=size-1-m.右,y1=size-1-m.下;
  const width=x1-x0+1+2*margin, height=y1-y0+1+2*margin;
  const out = new PNG({width,height});
  out.data.fill(0);
  for (let y=y0;y<=y1;y++) {
    pixels.copy(out.data,4*((y-y0+margin)*width+margin),4*(y*size+x0),4*(y*size+x1+1));
  }
  return PNG.sync.write(out);
}

function reference(report,opt) {
  const role=opt.role ?? 'main';
  const ref=report.references.find(r=>r.role===role);
  if (!ref) throw Error('未选定该正式参考 '+role);
  const hero=select(catalog(),ref.id);
  if (hero.资源版本!==ref.version) throw Error('参考版本变化，请重新执行 inspect');
  const size=number(opt.size ?? 1024,256,4096,'--size');
  const padding=number(opt.padding ?? 4,0,20,'--padding');
  const action=opt.action ?? ref.pose.name;
  const time=Number(opt.time ?? (opt.action ? 0 : ref.pose.time));
  if (!Number.isFinite(time)) throw Error('时间必须为秒数');
  const meta={id:ref.id,version:ref.version,scene:ref.scene,action,time,size,padding};
  const key=hash(JSON.stringify([2,alphaTolerance,meta]));
  const file=inside('.', 'output/spine-anim-kit/.cache/art-'+key+'.png');
  if (!exists(file)) save(file,render(hero,ref,action,time,size,padding));
  const bytes=fs.readFileSync(file);
  return {role,...meta,file,sha256:hash(bytes),width:bytes.readUInt32BE(16),height:bytes.readUInt32BE(20)};
}
module.exports={reference,number};
