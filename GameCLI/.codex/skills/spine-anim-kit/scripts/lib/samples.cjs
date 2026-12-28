// 以原始键为准，浮点误差范围内只舍弃规则网格点，不合并两枚原始键。
function samples(anim,fps){
  const keys=new Map()
  for(const t of anim.timelines){
    for(let i=0;i<t.frames.length;i+=t.getFrameEntries()){
      const sec=t.frames[i]
      if(!keys.has(sec))keys.set(sec,new Set())
      keys.get(sec).add(t.constructor.name.replace(/Timeline$/,''))
    }
  }
  const times=new Set([0,anim.duration,...keys.keys()])
  const grid=new Set()
  for(const t of times)if(Math.abs(t-Math.round(t*fps)/fps)<1e-6)grid.add(Math.round(t*fps))
  for(let i=1;i<anim.duration*fps;i++)if(!grid.has(i))times.add(i/fps)
  return [...times].sort((a,b)=>a-b).map(秒=>({秒,帧:Math.round(秒*fps*1e6)/1e6,键:[...keys.get(秒)||[]]}))
}

module.exports={samples}
