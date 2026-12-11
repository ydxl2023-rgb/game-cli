# 实际命中特效

状态：self-tested，2026-12-09。

旧来源为 XUnitShape.OnHit / PlayHitAnimation / PlayEffectConfigObject、剑盾 Attack1.asset 的 react.hitEffects，以及 ArrowFire01.prefab 的 hitEffectPrefab。完整路径与字段说明见 ../../../runs/20261209-hit-effects/legacy-audit.md。

SkillTimelineExporter 导出攻击帧的 hitEffects，ActorShapeFactory 与角色资源一起预载。HomeVirtualWorld 的近战目标检查通过后发 RenderOp.Hit，DisplayWorld 使用攻击者的技能执行快照解析配置，由受击 ActorShape 播放并管理生命周期。原骨点、跟随方式、资源路径不变；粒子自然播放结束，不增加逻辑受击硬直。弓箭保留独立弹道到达命中特效，避免重复。

验收使用归档 HitEffectProbe.cs，通过真实登录按钮进入Home，在隔离本地数据库中自然06:30刷怪；单独开启战士/猎人Attack1，检查真实HP下降、Hit或弹道impact通知、原prefab实例粒子运行及目标位置，拍摄近景；再设HP1检查同帧Hit在Death前且死亡动画继续。退出清理通过。探针已从Assets移除。

证据：../../../runs/20261209-hit-effects/unity-result.txt 为 PASS ALL，console.json 错误0，Hit-21001.png 与 Hit-25001.png 已人工查看。catalog-check.json 确认34条时间线、16条命中配置引用、缺失资源0；正式代码与架构检查通过。首次导出遇到无对象参数事件，已修复空参数读取后重新导出和验证。

本切片未扩展玩家普通直击伤害入口、其他延迟AOE通用受击数据传递、受击硬直与完整闪避/格挡；未执行Player构建，不代表完整战斗系统验收。
