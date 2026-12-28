const assert=require('node:assert/strict')
const {sp}=require('./runtime42.cjs')
// 沿用原渲染器的共用像素网格，避免逐三角形裁剪引入透明接缝。
function raster(ctx, camera, pma,coverage){
  const renderer=new sp.SkeletonRenderer(ctx)
  renderer.triangleRendering=true
  const {scale,cx,cy,width=256,height=256}=camera
  const image=coverage?null:ctx.createImageData(width,height), pixels=image?.data
  renderer.drawTriangle=function(img,x0,y0,u0,v0,x1,y1,u1,v1,x2,y2,u2,v2){
    x0=width/2+(x0-cx)*scale; y0=height/2-(y0-cy)*scale
    x1=width/2+(x1-cx)*scale; y1=height/2-(y1-cy)*scale
    x2=width/2+(x2-cx)*scale; y2=height/2-(y2-cy)*scale
    const left=Math.max(0,Math.floor(Math.min(x0,x1,x2))), right=Math.min(width,Math.ceil(Math.max(x0,x1,x2)))
    const top=Math.max(0,Math.floor(Math.min(y0,y1,y2))), bottom=Math.min(height,Math.ceil(Math.max(y0,y1,y2)))
    x1-=x0;y1-=y0;x2-=x0;y2-=y0
    const det=x1*y2-x2*y1, opacity=ctx.globalAlpha
    const {r:red,g:green,b:blue}=renderer.tempColor, tint=[red,green,blue]
    const owner=camera.owners?.[Math.floor((u0+u1+u2)*img.width/3)+img.width*Math.floor((v0+v1+v2)*img.height/3)]
    if(!det)return
    for(let y=top;y<bottom;y++)for(let x=left;x<right;x++){
      const a=((x+.5-x0)*y2-(y+.5-y0)*x2)/det,b=(x1*(y+.5-y0)-y1*(x+.5-x0))/det
      if(a<0||b<0||a+b>1)continue
      const U=(u0+a*(u1-u0)+b*(u2-u0))*img.width,V=(v0+a*(v1-v0)+b*(v2-v0))*img.height
      if(camera.linear&&!coverage&&(!pma||camera.linearPma)){
        // 直通透明图集先按 alpha 加权再插值，避免透明边缘发黑。
        const r=Math.floor(U-.5),s=Math.floor(V-.5),dx=U-.5-r,dy=V-.5-s
        const i=4*(y*width+x),j=4*(s*img.width+r),m=j+4*img.width,D=img.data
        if(r<0||s<0||r+1>=img.width||s+1>=img.height)continue
        const a0=(1-dx)*(1-dy)*D[j+3],a1=dx*(1-dy)*D[j+7],a2=(1-dx)*dy*D[m+3],a3=dx*dy*D[m+7]
        const alpha=(a0+a1+a2+a3)*opacity/255
        if(!alpha)continue
        if(owner&&alpha>=.5){
          if(camera.visible)camera.visible[i/4]=owner
          if(camera.layers)camera.layers[i/4]|=owner
        }
        if(camera.maskOnly)continue
        if(pma){
          for(let k=0;k<3;k++)pixels[i+k]=((D[j+k]*(1-dx)+D[j+4+k]*dx)*(1-dy)+(D[m+k]*(1-dx)+D[m+4+k]*dx)*dy)*opacity*tint[k]+pixels[i+k]*(1-alpha)
        }else for(let k=0;k<3;k++)pixels[i+k]=(D[j+k]*a0+D[j+4+k]*a1+D[m+k]*a2+D[m+4+k]*a3)*opacity*tint[k]/255+pixels[i+k]*(1-alpha)
        pixels[i+3]=255*alpha+pixels[i+3]*(1-alpha)
        continue
      }
      const u=Math.floor(U),v=Math.floor(V)
      if(u<0||v<0||u>=img.width||v>=img.height)continue
      const i=4*(y*width+x),j=4*(v*img.width+u)
      const alpha=img.data[j+3]*opacity/255
      if(coverage){if(alpha>=.5)coverage(i/4);continue}
      if(!alpha)continue
      for(let k=0;k<3;k++)pixels[i+k]=img.data[j+k]*(pma?opacity:alpha)*tint[k]+pixels[i+k]*(1-alpha)
      pixels[i+3]=255*alpha+pixels[i+3]*(1-alpha)
    }
  }
  return sk=>{
    if(coverage)return renderer.draw(sk)
    pixels.fill(0)
    camera.visible?.fill(0)
    camera.layers?.fill(0)
    renderer.draw(sk)
    if(camera.alphaOnly)return pixels
    for(let i=0;i<pixels.length;i+=4){
      const a=pixels[i+3]
      if(a && a<255)for(let k=0;k<3;k++)pixels[i+k]*=255/a
    }
    ctx.putImageData(image,0,0)
    return camera.displayOnly?pixels:Buffer.from(pixels)
  }
}
function pose(data,n,t,skin){
  const sk=new sp.Skeleton(data)
  if(skin){sk.setSkinByName(skin);sk.setSlotsToSetupPose()}
  data.animations[n]?.apply(sk,0,t,false,[],1,sp.MixBlend.setup,sp.MixDirection.mixIn)
  sk.updateWorldTransform(sp.Physics.update)
  return sk
}
function cameraFor(poses){
  let l=Infinity,r=-Infinity,b=Infinity,t=-Infinity
  for(const sk of poses){
    const rect=sk.getBoundsRect()
    if(!Number.isFinite(rect.x) || !(rect.width>0 && rect.height>0)) continue
    l=Math.min(l,rect.x); r=Math.max(r,rect.x+rect.width)
    b=Math.min(b,rect.y); t=Math.max(t,rect.y+rect.height)
  }
  assert(l<r && b<t,'此皮肤无可见几何体')
  return {scale:234/Math.max(r-l,t-b),cx:(l+r)/2,cy:(t+b)/2}
}
module.exports={raster,pose,cameraFor}
