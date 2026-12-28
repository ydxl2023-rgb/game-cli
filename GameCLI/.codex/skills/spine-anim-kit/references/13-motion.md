# 13 整套制作

由 Agent 自主设计姿势、节奏与跟随。可写项目级 build.cjs 生成 animation/poses.json，技能不会自动执行项目代码。用 `node $cli action build --project ID` 一次编译和回读全部动作。实际文件用 JSON，以下仅示意。

```json
{"mapping":{"躯干":"bone","头":"bone12"},"shared":[{"slot":"shaodw","before":"back"}],"actions":{"idle":{"loop":true,"bones":{"躯干":{"rotate":[[0,0,"smooth"],[0.5,3,"smooth"],[1,0]]}},"slots":{},"order":[]}}}
```

- actions 键严格匹配目标，loop 必填。每个动作可覆盖 mapping，phases 可填 [{time,label}]。mapping 从视觉骨段 id 到参考骨名，确认躯干、头、双手、武器两轴。只用于分析和对照。Agent 决定姿势、节奏、接触时机、遮挡和跟随。先做大姿势，核对绝对幅度和握点，再加头发、披风、裙摆跟随。
- bones 用视觉骨段 id、root 或隐藏件子骨。rotate 为 [秒,相对设置角度,可选曲线]，translate、scale、shear 为 [秒,x,y,可选曲线]。位移用父空间增量，缩放用倍率。按秒递增，末键到参考时长，曲线可省略、smooth（两头停顿）、flow（单调三次插值）、stepped 或每通道四个绝对控制值。连续摆动用连续切线，击打保留锐利节拍。跨动作大位移考虑 root 和后续混合。两手抓握先固定道具世界姿势再求手，关键接触期间加密复核，防止袖口翻面。分段动作共用同一姿势表和衔接帧。
- slots 用 {槽名:[[秒,附件名或null]]}。colors 用 {槽名:[[秒,"ffffffff"],[秒,"800000ff"]]} 叠加 RGBA，受击后恢复白色。order 用 [[秒,{槽名:相对设置层偏移}]]，空对象复位。默认保持 order 为空。build 根据参考实际层序变化自动编排持物肢体、武器握点组和公共件，保留肩根覆盖与手掌握持，连续相同的层序只写一次。查看 build 返回的 layers，各动作 conflicts 表示无法唯一决定的交叉，需要目检。显式非空 order 会接管该动作的完整层序，只有自动结果确实不合适时再写，先确认加入公共槽后的顺序。检查法杖与脸前后、表情换眼、工具与手的遮挡。旧装备与复用件不得同时显示。握持换层先调整必要的手指或手掌，前臂确需越层时单独处理。上臂根部保留衣物覆盖，检查举手、放下和切换时肩根、肘、袖口、腕部的连接。
- shared 只选项目提供且允许使用的资源。每项 {slot,anchor,bone,angle,scale,offset,before}，仅 slot 必填。把主参考实际槽按参考 anchor 骨的局部坐标挂到目标 bone 骨，两骨默认 root，自动计入两套锚点的设置缩放，按设置身高比缩放，再用 angle 度、scale 倍、offset 目标局部像素微调。before 指目标槽名前，默认最前。产物槽名 shared_ 加原名。支持默认皮肤单附件普通混合，保留换件时机、颜色透明和原始键加 60 Hz 的变形采样，纹理自动去重。root 原点有偏移时按地面或落点补偿。地面件注意跳起不要跟角色飘，用躯干移动或稳定挂点。表情以头部局部校正，工具用实际握手骨，关联鱼线与竿用同一变换。核实钓线落点与水波。
- 动作可加 trackPoints 数组，每项 {name,slot,index,target,to}。比较全程活动附件两侧的实际顶点，index 可以填从零开始的顶点编号或加权点列表，target 默认为 shared_ 加原槽，to 默认同 index。对镐头、竿尖、线端、水波等选择有物理意义的顶点。间歇出现的件通过显隐和画面复核。

## 项目脚本可用函数

以下模块均位于本技能 scripts/lib。项目脚本可用 `const lib = process.argv[2]` 接收该目录的绝对路径。运行目录与 CLI 一致。按需选用，不需要新增命令或配置。

```js
const {open} = require(lib + '/suite.cjs')
const {align, localKeys, worldAngle, worldPoint} = require(lib + '/reach.cjs')
const {key} = require(lib + '/motion-keys.cjs')
const {anchor} = require(lib + '/shared.cjs')
const {scan} = require(lib + '/action-data.cjs')

async function sample(project, action, slot, point) {
  const {data, bases:[src,dst], heights} = await open(project)
  const i = data.animations.findIndex(a => a.name === action)
  if (i < 0) throw Error('参考缺少动作')
  const {frames, poses} = scan(data, i)
  return frames.map(({time}, j) => {
    const p = anchor(poses[j], slot, point)
    return [time, p && align(p, src.bones[0], dst.bones[0], heights)]
  })
}
```

- `anchor(sk,slot,point)` 读取当前变形后的世界坐标。point 用顶点编号或 `[[0,1],[1,3]]` 这样的编号与权重对，权重自动归一。未挂载返回 null。需要核实接触时机，透明度为零仍可能挂载。14 的 trackPoints.index 和 to 共用此格式。
- `align(p,from,to,heights)` 以两侧设置骨为锚点，按身高比换算位移。地面、肩膀和手部可分别选锚点。`worldPoint(b,[x,y])` 和 `worldAngle(b)` 取世界点和轴角。更新父级矩阵后用 `localKeys(b,世界点,世界角)` 得到相对设置姿势的 translate、rotate，限正常继承。角度单位为度。
- `armSetup(上臂,前臂,手)` 用设置姿势的三个相邻关节量出 shoulder、upper、lower、root 和 joint。在上臂父空间调用 `solveArm({...setup,target,bend:1,limits:[-30,70],stretch:[0.9,1.1]})`，bend 可选 ±1，也可用 elbow 指定肘角。返回 root、joint 为段方向和相对弯角，常规刚性两段链减去设置值后写键。scale 写在上臂，handScale 在手上抵消，error 为目标剩余距离。两手分别求解，限幅、伸缩、接触和松手由 Agent 选择。
- `key(bones,id,'rotate',t,angle)` 将采样角展开到最近的连续角度，其他轨道传 t,x,y。整圈旋转用显式角度数组。整套编译仅精简线性骨轨，保留首尾、曲线与所有附件轨道。对原始键、60 Hz 补点及相邻中点回读比较。超差先退到仅压缩恒定段，再退到原键。返回 reduction 统计，poses.json 保留完整创作数据。

步行和跑动用脚相对骨盆的水平轨迹、离地高度和左右换重时刻设计，避免固定髋距后只复制转角。可用 reach.cjs 的 chainSetup(大腿,小腿,脚骨或小腿局部端点数组) 量设置链，省略末端则用小腿骨尖。通过 align 换算世界目标，支撑期先按地面和踝底差校正世界高度，再用 toLocal 转到当前大腿父空间。solveLeg({setup,hip,target,bend,limits,stretch}) 的 hip 和 target 均为该空间 [x,y]，hip 默认设置起点。仅当父空间水平时可用 ground 指定支撑期目标纵坐标。bend 为 ±1，knee 可指定弯角。常规刚性两段链用 thigh、shin 写相对设置转角，scale 在大腿均匀缩放，endScale 在脚骨抵消，检查 error 和实际落地。solveChain({origin,target,upper,lower,bend,angle,limits,stretch}) 可用于其他两段链。避免与运行时 IK 重复驱动。
