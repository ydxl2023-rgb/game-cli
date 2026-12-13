# 原作命中特效只读审计

日期：2026-12-09。范围：旧 Lua 与编译资产、当前导出器；未运行 Unity，未修改生产代码。

## 结论

当前 SkillTimelineExporter 的 OnAnimationAttackStart 分支只导出 Hit 事件，没有把原事件 react.hitEffects 导入命中表现配置。当前 Data 中通用命中特效与弓箭命中特效 prefab 均存在，不能归因为资源缺失。

当前导出器：G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x/client/Assets/Editor/SkillTimelineExporter.cs:124（审计时行号，后续修改可能移动）。

## 剑盾 Attack1

- 原动画：D:/Works/rpg3x/master/v0/client/client/Assets/Art/Heros/Boy01/Animations/SwordShield/Boy01@Attack1.fbx.meta:567。
- OnAnimationAttackStart 归一化时间 0.36666667，引用 f8046bb56fdc8f24ab9e2847b839f0fa。
- 原配置：D:/Works/rpg3x/master/v0/client/client/Assets/Art/Heros/Boy01/EventObject/Attack/Attack1.asset，其 react.hitEffects 引用 cafde15df067a944695c867bfd5a4676。
- 对应配置：D:/Works/rpg3x/master/v0/client/client/Assets/Resources/Effects/configs/common/effect_hit.asset。
- 配置资源路径：effects/prefabs/common/effect_hit。
- linkBone=6，即 Center；follow=1，即 Both（位置与旋转跟随）。Hit 骨点是 3，不要混淆。
- 骨点枚举：D:/Works/rpg3x/master/v0/programmer/code/Sources/Core/XAvatar/XAvatarBoneNog.cs:7。
- 跟随枚举：D:/Works/rpg3x/master/v0/programmer/code/Sources/Core/XEffect/XEffectComponent.cs:42。

## 弓 Attack1 与弹道

- 原动画：D:/Works/rpg3x/master/v0/client/client/Assets/Art/Heros/Boy01/Animations/Bow/Boy01@Attack1.fbx.meta:535。
- OnAnimationAttackStart 归一化时间 0.4125，引用 5f489ef3f8289154ab843a49091c585a。
- 对应配置：D:/Works/rpg3x/master/v0/client/client/Assets/Art/Heros/Boy01/EventObject/Attack/boy01_attack1.asset，hitEffects=[]。
- 原弹道：D:/Works/rpg3x/master/v0/client/client/Assets/Resources/Prefabs/Bullets/ArrowFire01.prefab:64。
- hitEffectPrefab 引用 993ffd82b5404e9418951a045483f823，对应 Resources/Effects/Prefabs/Common/bullet_bow_fire_hit.prefab。
- 资源路径：effects/prefabs/common/bullet_bow_fire_hit。
- 弓箭应在弹道真正命中时播放此表现，不能在发射帧额外触发通用命中特效。

## 生命周期与事件语义

原逻辑：D:/Works/rpg3x/master/v0/programmer/code/Scripts/Game/Fight/XUnitShape.lua。

- OnHit:685：已死亡目标直接拒绝；AddDamage 后排除 NoHit、Dodge。伤害技能调用 PlayHitAnimation，然后 PlayDead。没有 damage > 0 的限制，治疗技能不播放这条通用受击表现。
- PlayHitAnimation:819：以 event.checkData 为前提，处理受击音效、受击动作；863 遍历 event.hitEffects.Table。
- 865 的 PlayEffectConfigObject(effectObject, 1) 中，1 是资源索引，不是播放时长。
- PlayEffectConfigObject:947 调用 getRes(index - 1)，传给 PlayEffect 的时间是 time or 0。
- PlayEffect:914 将时间 0 交给 XEffectManager。
- XEffectComponent.cs:94 起 Initialize 将 playTime 设置为传入时间，并令 isOneShot=(time==0)；137 起按粒子结束判定回收；207/225 使用 IsAlive 检查。
- effect_hit.prefab:9704 起的 isOneShot=1、keepLooping=0、playTime=5 中，playTime 会被初始化传入的 0 覆盖；不能把 5 秒或资源索引 1 当成原作实际播放时长。
- 致命攻击先产生命中表现，再进入死亡；迁移时不可让受击动作覆盖死亡动作。

## 当前资源存在性

已检查以下文件存在：

- G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x/client/Assets/Data/Resources/Effects/Prefabs/Common/effect_hit.prefab
- G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x/client/Assets/Data/Resources/Effects/Prefabs/Common/bullet_bow_fire_hit.prefab

此文档记录源码和资产静态证据，不代表 Unity 运行验证结果。
