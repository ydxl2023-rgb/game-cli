# 09 建立正式骨骼与附件

沿用同一项目的 07 拼装与 08 连续试绑。先核对上游遗留问题，单独判断转换有没有引入新偏差。从项目根目录运行。

```powershell
$cli = '.codex/skills/spine-anim-kit/scripts/cli.cjs'
$id = 'astral-mage'
node $cli bind --project $id
node $cli compare 09 --project $id
```

- bind/character.json 为 Spine 4.2 骨架，含 root、原视觉骨段、插槽、默认皮肤、region 附件和 bind_check 验证轨。character.atlas 和 character.png 配套，超过 4096 则自动分页。导入编辑器时需将图集解包到 images/。正式交付前移除验证轨。
- 原点横坐标取主段起点，纵坐标按足、靴或裙摆末端估计，无对应段时回退主段起点。核对控制台 origin，当前不验证锁脚。每件随主驱动段，合绘段暂不做内部形变。替换件沿用宿主槽与独立姿势。开口转换为后壁、插入件、前沿的实际绘制顺序。
- compare 09 复核输入、磁盘骨架和纹理版本，Spine 4.2 运行时加载，独立检查设置姿势及全部 60 帧的轴、附件四角、层序、替换状态和渲染差异。maxAxis、maxCorner 为原画像素，达到 0.01 px 阻止通过。review 提醒轮廓 IoU 低于 99.5% 或预乘 RGBA 通道均差超过 2 的帧，−1 代表设置姿势。
- 实际查看 bind/compare.png 的导出前后、颜色均差最大帧、局部放大及换件，重点检查掌根、袖口、前指、持物和眼睛。对照 08 播放器，复查风险帧。报告新增偏差与上游原有问题。未验证的网格、权重和约束留到 10，完整绑定验收在 11。

### 正式层序

默认沿用 08。已完成试绑后如需校正，在 project.json 的可选 `layers` 对象配置 `slots` 与 `reference`。slots 按从后到前完整列出正式槽名，含拆出的 _back、_front，保持袖口三层和掌心、持物、前指关系。reference 是正式槽名到主参考槽名的对应表。多个槽可对应同一个合绘槽，无对应可填 null。未配置的槽仅在主驱动骨明确且唯一对应时推断。修改 slots 后重建 09–14，沿用经复核的动作参数，重新验收。只改 reference 时复跑 13 对照及 14。

动作专用的道具可放到项目 equipment/ 下，用 project.json 顶层 equipment 数组登记。每项含 slot、name、pivot，使用同名 PNG，pivot 是素材像素坐标的轴心，angle 为可选局部旋转角。默认加入现有槽作为替换件。可选 child 为相对宿主骨的 [x,y]，创建与附件同名的默认隐藏子骨和槽。换图或变更绑定后重跑 09–14，保留已精修参数并重新验证。

## 公共资源

为共用件确定宿主骨、锚点和插入层。已有授权参考附件用 13 的 shared 统一挂入动画副本，避免和 equipment 重复登记。
