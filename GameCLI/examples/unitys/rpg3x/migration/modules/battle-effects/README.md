# 战斗效果器迁移（2026-12-09）

## 结构与调用

旧工程 XBattleEffect 命令结构保留，业务由 `BattleEffect.Execute(runtime, target, caster, sourceId, skillId, definitions, apply)` 静态入口执行。技能、天赋、BUFF 共用同一入口。`BattleEffectRuntime` 是每个逻辑世界拥有的执行状态，不是全局单例；随机数、定时器、效果来源、状态叠层和弹道都归世界所有。撤销使用相同 caster/sourceId，并传 apply=false。

配置保持 SkillAttr.Momentarys / FrameEffects / Effects、Buff.Effects、TalentAttr.Effects 的原命令数组。`BattleEffectConfiguration` 在产品装配层解析 JSON，生成纯类型定义，并把原属性表达式转换给 Oathx.Expression 的定点求值器。Battle 不引用 Unity、JSON 或配置表生成类。解析结果每次独立，防止不同世界绑定弹道参数时相互污染。

支持命令：Heal、Path、Play、AddStatus、RemoveStatus、Sfx、PlaySfx、Skin、HealChain、UVChain、Bullet、Teleport、Sound、Cond、Attr、Timer、AddBuff、RemoveBuff、AOE、Summon、Hostility、UseSkill，以及天赋 AddSkill。

逻辑时间线在施放时执行 Momentarys，Hit 帧执行 FrameEffects；效果命中回调完成基础伤害/治疗后执行 Effects。持续效果由 Runtime.Update(f64) 推进；中断按来源撤销。逻辑仅下发 BattleVisualCommand，DisplayWorld 执行表现，不由动画、粒子或弹道 MonoBehaviour 判定命中。

## 资源

保留原目录、GUID 和预制参数，迁入 Data。新增资源清单与 SHA256 在 runs/20261209-battle-effects/imported-assets.json。catalog.json 保存声音、皮肤、链条、弹道、速度和寿命映射。3 个旧 Shader 仅修改 URP Pass 标记，记录在 shader-adaptations.json。

现有 Avatar 包已注册原弹道组件 GUID，因此实例在 inactive 父节点下创建，复制序列化表现参数到适配组件，禁用旧玩法控制脚本后再激活。原预制不改；Collider 不参与逻辑命中。时间线特效也使用相同准备流程。

## 验证与边界

自动化与 Unity 证据位于 runs/20261209-battle-effects。涵盖配置解析、表达式、属性与来源撤销、BUFF 合并和过期、状态、定时器跨帧、同种子逐帧结果、弹道命中/寿命、实际 VirtualWorld 帧内召唤与下一帧更新。

Home 的效果命中暂用定点基础攻防伤害/治疗，不包含完整暴击、闪避、格挡、元素和死亡结算。普通攻击目标选择/完整结算另属战斗切片。召唤支持已注册工厂，Home 尚未装配各召唤配置对应的角色工厂和表现资源，不能把库级召唤测试视为所有产品召唤已完成。天赋可调用统一入口，但本次不新增天赋学习界面或完整战斗外天赋应用流程。未进行 Player 构建或联网帧同步验收。

确定性验收限定相同固定步长、相同输入与种子；未承诺任意变步长分割的等价结果。Home 眩晕会停止已有路径及效果位移；导航目标实际接受后才进入效果移动状态。

真实导航回归发现恢复速度时重建 agent 会吸附格心；本地 pathfinder 增加 SetAgentSpeed，效果开始/结束仅调整速度，保留连续位置和导航状态。弹道表现额外按逻辑进度插值骨骼挂点偏移，避免直接用逻辑地面坐标造成贴地飞行。

来源：旧 Game/Common/XBattleEffect.lua、Game/Entity/XUnitEntity.lua 与 XSkillEntity.lua；原 Resources 下效果/声音/弹道及其依赖。独立只读审查确认逻辑/表现边界，并提出眩晕与移动返回值问题，已落实修正。

最终验收：Unity Play Mode PASS ALL，核心37项、实际世界召唤8项、325行配置/457定义、293条技能Value全部通过；最终代码规范0 error、架构0 error，探针删除后编译完成，Console 0 error。测试使用独立本地服务器存储目录，没有改动用户角色存档。
