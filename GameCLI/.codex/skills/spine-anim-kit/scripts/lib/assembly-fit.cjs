const assert=require('node:assert/strict');
const pair=(v)=>Array.isArray(v)&&v.length===2&&v.every(Number.isFinite)
const insideBox=(v,[w,h])=>pair(v)&&v[0]>=0&&v[1]>=0&&v[0]<=w&&v[1]<=h
function project([cx,cy,k,angle],[w,h],[u,v]){
  const rad=angle*Math.PI/180,x=(u-w/2)*k,y=(v-h/2)*k
  return [cx+x*Math.cos(rad)-y*Math.sin(rad),cy+y*Math.cos(rad)+x*Math.sin(rad)]
}
// PNG 左上坐标系，向右、向下为正。旋转与等比缩放不包含镜像。
function solve(points,size,single,pivot){
  const n=points.length
  assert(n,'缺少定位点')
  const [u,v,x,y]=pivot??points.reduce((m,a)=>m.map((t,i)=>t+a[i]/n),[0,0,0,0])
  let dot=0,cross=0,den=0
  for(const [a,b,c,d] of points){
    dot+=(a-u)*(c-x)+(b-v)*(d-y)
    cross+=(a-u)*(d-y)-(b-v)*(c-x)
    den+=(a-u)**2+(b-v)**2
  }
  const translateOnly=n===1&&!pivot
  if(translateOnly)assert(pair(single),'单点必须提供倍率和顺时针角度')
  const k=translateOnly?single[0]:Math.hypot(dot,cross)/den
  const angle=translateOnly?single[1]:Math.atan2(cross,dot)*180/Math.PI
  assert(Number.isFinite(k)&&k>0&&Number.isFinite(angle),'退化的定位点或无效倍率')
  const [dx,dy]=project([0,0,k,angle],size,[u,v])
  return [x-dx,y-dy,k,angle]
}

// 固定关节代替质心，令其余点绕同一转心求解正等比倍率和角度。
function pinned(points,size,[u,v],[x,y]){
  assert(points.some(([a,b])=>Math.hypot(a-u,b-v)>1),'固定关节以外至少需要一个有效定位点');
  return solve(points,size,null,[u,v,x,y]);
}
module.exports={project,solve,insideBox,pinned};
