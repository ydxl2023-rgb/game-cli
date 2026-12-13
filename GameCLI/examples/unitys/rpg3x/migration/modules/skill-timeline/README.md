# 剑盾技能逻辑时间线与原特效

范围：当前主角10001、Boy01/SwordShield，数字键1–8的8个技能。其他职业按自己的控制器迁移，不套用本目录。

## 运行链路

SkillTimelineExporter读取角色SkillList、SkillConfig与实际AnimatorOverrideController，使用对应原FBX.meta事件归一化位置乘以Unity实际Clip.length，导出Assets/Data/SkillTimelines/catalog.json。菜单：Rpg3x/Skills/Export Legacy SwordShield Timelines。源事件参数、Hit/Warning对象与缺失引用完整记录在all-skills-source-events.json。

XActor.Update(f64)驱动逻辑事件。HomeVirtualWorld将Hit留在逻辑层，声音/特效/Warning转为表现命令；ActorShape按executionId绑定技能定义，避免不同技能中同名dataId串用资源。运行时动画克隆移除旧AnimationEvent，原动画资产不修改。

正常结束退出仍在播放的本次技能动作（包括没有退出Transition的循环Charge），有限尾效继续结束；中断取消剩余事件并销毁该次资源；退出世界释放全部表现。

## 技能覆盖

|技能|动画|总时长（秒）|逻辑打击时间|特效时间|声音数|
|---|---|---:|---|---|---:|
|英勇攻击|Attack1|0.500000|0.183333|0.183333|1|
|横扫|Attack2|0.500000|0.216667|0.250000|1|
|刺杀术|Attack3|0.566667|0.283333|0.183333|1|
|割喉|Attack4|0.833333|0.550000|0.150000, 0.483333|0|
|斩杀|Attack5|1.333333|0.350000|0.183333|0|
|轻盈一击|Attack6|0.666667|0.350000|0.216667|0|
|反击|Attack7|1.333333|无原事件|0.183333|0|
|冲锋|Charge|0.666667|无原事件|0.000000|1|

## 原资源与缺失项

本轮新增44项原资源及meta，保留Assets/Data下Resources、Art原相对结构与GUID。43项内容与原文件哈希一致；AddAlways.shader只将ForwardBase改为SRPDefaultUnlit以兼容URP，保留原数学、贴图、材质参数与混合方式。此前AlphaBlend同类适配继续保留。9个技能特效预制均无Missing Script，使用原Center挂点、Both跟随和预制局部缩放。

- Attack4声音引用GUID在旧工程缺失，明确审计并跳过，不使用其他技能音效代替。
- Attack4/5/6保留原AttackStart时间，但原对象参数为空，不能据此宣称具备完整伤害配置。
- Attack7原动画只有特效，没有Hit；Charge只有起始特效和声音，不添加虚构Hit或循环派发。
- 原AttackEnd仅用于编辑器绘制结束，审计保留，不冒充伤害窗口结束。
- effect_hit和命中音效依赖已迁入，但无目标空放不制造命中特效。

## 验证与边界

Unity真实登录、通过原RPC学习8技能，现有Home技能槽逐个施放；对比每个技能事件顺序/数量、原特效实例和逻辑Hit数。额外检查禁用Animator后两段事件照常触发、中断取消后续事件、冲锋动作退出、有限粒子尾效清理、退出世界无遗留。源码/架构检查与运行截图见runs/20261209-skill-timelines。

只包含帧时间和表现迁移；伤害结算、攻击预警图形、冲锋实际位移仍未接入，其他武器/英雄事件未在本轮迁移。未进行Player构建。
