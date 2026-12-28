// 每放置一件就分割可用矩形，不旋转图片。
function arrange(entries,maxW,maxH,pad,fixed){
  let free=[[0,0,maxW,maxH]],width=0,height=0
  const boxes=Object.create(null)
  function reserve(x,y,r,d){
    const next=[]
    for(const [i,j,a,b] of free){
      if(i>=r||j>=d||i+a<=x||j+b<=y){next.push([i,j,a,b]);continue}
      if(i<x) next.push([i,j,x-i,b])
      if(j<y) next.push([i,j,a,y-j])
      if(i+a>r) next.push([r,j,i+a-r,b])
      if(j+b>d) next.push([i,d,a,j+b-d])
    }
    free=next.filter(([i,j,a,b],k)=>!next.some(([u,v,c,e],l)=>
      u<=i&&v<=j&&u+c>=i+a&&v+e>=j+b&&(c*e>a*b||l<k)))
  }
  for(const [x,y,w,h] of fixed) reserve(x-pad,y-pad,x+w+pad,y+h+pad)
  for(const [name,{width:w,height:h}] of entries){
    const W=w+2*pad,H=h+2*pad
    let best=Infinity,spot
    for(const [x,y,a,b] of free){
      if(a<W||b<H) continue
      const area=Math.max(width,x+W)*Math.max(height,y+H)
      if(area<best){best=area;spot=[x,y]}
    }
    if(!spot) return null
    const [x,y]=spot,r=x+W,d=y+H
    boxes[name]=[x+pad,y+pad,w,h]
    width=Math.max(width,r);height=Math.max(height,d)
    reserve(x,y,r,d)
  }
  return {boxes,width,height}
}

function fitRects(entries,maxW,maxH,pad,fixed=[]){
  let best
  for(const score of [p=>p.width*p.height,p=>p.height,p=>p.width]){
    entries.sort((a,b)=>score(b[1])-score(a[1]))
    const fit=arrange(entries,maxW,maxH,pad,fixed)
    if(fit&&(!best||fit.width*fit.height<best.width*best.height)) best=fit
  }
  return best
}

module.exports={fitRects}
