# 02 选择与分析参考

先读项目的 `project.json`。根据角色特征和目标动作找参考，输出一张能用于原画和结构讨论的综合图及其数据。下列 PowerShell 7 示例从项目根目录执行，沿用第 01 步的项目编号。独立安装时先在技能的 scripts 目录执行 `npm ci`。

## 查询候选

```powershell
$cli = '.codex/skills/spine-anim-kit/scripts/cli.cjs'
node $cli query --class Mage --action skill --tag 武器=法杖
```

从内置 Miniwow 库按职业、动作名、名称片段（`--name`）和[标签字典](tag-schema.json)筛选。职业有 Tank、Captain、Ranger、Mage、Healer。动作名按库中实际名称筛选，如需施法先核实是否叫 skill。可重复传入 `--tag`，各条件需同时满足。返回模型编号、姓名、职业、动作和标签状态。未标注或待复核仍列为候选，先看画面再判断。无合适结果时放宽条件，不能将未知当作不符合。

## 对比候选

```powershell
node $cli preview --ids 20039,20046,20075,20037
```

打开返回的 PNG。默认显示各模型索引中首个场景的 idle 首帧，按需用 `--scene` 和 `--action` 指定共同场景和动作。相同输入复用 `output/spine-anim-kit/.cache/` 中的拼图。场景不一致时分开查看。

选一个主参考，优先看游戏视角、比例、自然站姿、装备接触和动作覆盖。只在有具体缺口时增加一个辅助参考。下例用辅助角色观察晶体，不改变主参考的姿势和服装依据。

## 查看并记录

```powershell
$selection = @('--project','astral-mage','--main','20039','--aux','20046')
node $cli inspect @selection --reason '长袍及单手持杖姿势' --gap '观察悬浮晶体与杖头关系'
```

打开 `overview.png`，按以下顺序核实。

- 整身对照看视角、近远差异、比例、轮廓和上色。未指定时小图仅为 112 px 示意。已知游戏高度可传 `--height 220`，高度按待机附件整体包围框计算，超出缩略格时仅注明尺寸。
- 骨段图查看待机附件的主要驱动骨和父链。独立附件按后到前排列，每格各自缩放，不能据此比较实际尺寸。隐藏件、换层和细部权重留给后续步骤。
- 代表动作最多六项。先按 `animations.required` 顺序展示，再优先考虑 suggested 中的跳跃、闪避、采集、采矿、钓鱼与逃跑，余位按通用顺序补足。idle 已在整身栏展示。按原始键和 30 Hz 补点，取各骨段相对首帧的最大端点位移之和最高的一帧。比较持物、伸展和落地，不能据此断定所有关节极值或整段动作质量。

检查 inspect 返回的每个参考的 shown（已展示）、missing（当前场景缺少的指定动作）和 overflow（有动作但六格放不下）。名称精确匹配，不从 scope 猜测。对照 query 和当前场景的 animations 核实名称，必要时在原画制作前修正项目的 required，再执行 inspect。确实缺失的动作写明参考缺口，超出的动作可用 art reference 指定动作和时刻查看。

看过画面后，用原参数追加观察结论，沿用已渲染图。描述对原画、拆件和动作的影响，说明哪些仍需核实。

```powershell
node $cli inspect @selection --notes '主参考朝画右，长袍遮脚，屈臂握杖。施法需预留杖头向前下方伸展的空间。辅助参考的晶体与杖身分槽。'
```

指定场景用 `--scene`（主）和 `--aux-scene`（辅）。更换编号、场景、尺寸或资源版本会重建综合图和记录，需重新填写对应结论。省略辅助时同时去掉 `--aux` 和 `--gap`。

正式产物仅在项目的 `reference/` 下。将 `overview.png` 用作第 03 步的视觉依据。`reference.json` 保存来源版本、场景、待机骨段世界坐标、附件层序与影响骨、动作时长和采样时刻。选择理由和观察结论在 `review`，未填写表示尚未记录。参考库和实现都在本技能内，查询和渲染不会更新标签。

## 主参考全动作

reference-all 项目使用正常的 inspect --main 选参考。已有项目用 `node .codex/skills/spine-anim-kit/scripts/cli.cjs inspect --project ID --scope reference-all` 按既有场景补齐清单。核对 required 数量与运行时一致，不能以总览六格作为范围。检查附件时间轴、特殊道具、表情、落地和运动方向，记录分阶段动作的衔接。

## 公共资源

新生成的 reference.json 中 inventory 按默认皮肤实际附件列出槽、图块、设置可见性、影响骨和各动作的槽轨。events 仅记录直接作用的时间轴，骨骼驱动和真实显隐在 12 确认。识别哪些工具、表情和环境特效可直接沿用。

在 reference.json 查看主参考 capabilities。weighted 列出实际出现的多骨附件、影响骨和动作。joints 按父子骨世界轴夹角变化量 bend（度）降序排列，minAt、maxAt 为秒，axisScale 为世界轴长度范围。采样含原始键和 30 Hz 补点。结合 bones 的父子关系、各动作极值画面核对躯干、肘、膝、足和装备，区分分段弯曲、整体旋转和继承缩放。勿把辅助骨数量直接当作拆件数。
