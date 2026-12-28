const path = require('node:path')
const {createCanvas} = require('@napi-rs/canvas')
const {load} = require('./runtime42.cjs')
const {raster,pose,cameraFor} = require('./render.cjs')
const {model} = require('./library.cjs')

function source(h,scene) {
  const skel = h.资源.find(a=>a.类型==='骨骼' && (!scene || path.basename(path.dirname(a.路径))===scene))
  if (!skel) throw Error('未找到对应场景骨骼 '+model(h))
  const dir = path.dirname(skel.路径)
  const atlas = h.资源.find(a=>a.类型==='图集描述' && path.dirname(a.路径)===dir)
  if (!atlas) throw Error('缺少同目录图集 '+dir)
  return {...load(skel.路径,atlas.路径),dir}
}
function preview(rows,{action='idle',time,times,scene}={}) {
  if(times && time!=null)throw Error('--time 和 --times 只能选一种')
  const samples=(times??[time??0]).map(Number)
  if(!samples.length || samples.length>6 || samples.some((v,i)=>!Number.isFinite(v)||v<0||(i&&v<=samples[i-1])))
    throw Error('请按时间递增传入最多 6 个非负秒数')
  const cols = times?samples.length:Math.min(4, Math.ceil(Math.sqrt(rows.length)))
  const sheet = createCanvas(cols*272,Math.ceil(rows.length*samples.length/cols)*312)
  const g = sheet.getContext('2d')
  g.fillStyle = '#17293b'
  g.fillRect(0,0,sheet.width,sheet.height)
  const tile = createCanvas(256,256), ctx = tile.getContext('2d')
  const frames = []
  for (const [i,h] of rows.entries()) {
    const {data,pma,dir} = source(h,scene)
    const n = data.animations.findIndex(a=>a.name===action)
    if (n<0) throw Error(model(h)+' 无动作 '+action)
    const duration = data.animations[n].duration
    if (samples.at(-1)>duration+1e-6)
      throw Error(model(h)+' 时间超出范围 0–'+duration+' 秒')
    const poses = samples.map(t=>pose(data,n,Math.min(t,duration)))
    const draw = raster(ctx,cameraFor(poses),pma)
    for (const [j,sk] of poses.entries()) {
      const time=Math.min(samples[j],duration)
      const pixels = draw(sk)
      if (!pixels.some((a,k)=>k%4===3 && a)) throw Error('画面为空 '+model(h))
      const tileIndex=i*samples.length+j
      const x = 8+tileIndex%cols*272, y = 8+Math.floor(tileIndex/cols)*312
      g.fillStyle = '#d9e5ec'
      g.fillRect(x,y,256,256)
      g.drawImage(tile,x,y)
      g.fillStyle = '#eef6ff'
      g.font = 'bold 16px "Microsoft YaHei", sans-serif'
      g.fillText(model(h)+'  '+h.名称,x+3,y+276,252)
      g.fillStyle = '#a9cce2'
      g.font = '13px sans-serif'
      g.fillText(path.basename(dir)+'  /  '+action+'  '+time+'s',x+3,y+295,252)
      frames.push({编号:model(h),场景:path.basename(dir),动作:action,秒数:time,版本:data.version,资源版本:h.资源版本})
    }
  }
  return {png:sheet.toBuffer('image/png'),frames}
}
module.exports={preview,source}
