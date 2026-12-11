# 远程技能与弹道

来源：旧 programmer/code/Scripts/Game/Common/XBattleEffect.lua 的 Bullet，以及 programmer/code/Sources/Core/XEffect/XBulletComponent.cs / XBulletManager.cs。不是当前 Avatar 包中同名新版类。

## 结构

逻辑时间线 Hit 事件执行 FrameEffects.Bullet。BattleEffectRuntime 使用 f64 推进直线、追踪和重力抛物线；发射、移动、命中、回收通过 BattleVisualCommand 交给 DisplayWorld。原动画事件和旧弹道组件不参与逻辑。碰撞采用每固定帧的线段扫掠，按最早接触及 actorId 排序，只命中一次；命中命令包含实际受击者与接触位置。

原预制 speed/gravity/trace/lifetime 导出到 catalog.battlePresentation.projectiles；height 是原最低高度，不作为弧顶。骨骼偏移只用于表现。箭 speed16/gravity0；法球 speed10/gravity10。抛物线高度按 gravity*T*T/8，T 是初始射程除以速度。

现有 Bullet 参数不变，可在尾部追加对象，例如：

```json
["Bullet","prefabs/bullets/ArrowFire01",43,[0,0,0],3,{"trajectory":"Straight","track":false,"distance":6,"speed":16,"radius":0.5,"lifetime":10}]
```

抛物线设置 trajectory=Parabolic、gravity=10；track 可独立开关。配置显式参数优先于预制元数据。prefabs/ 路径别名在解析时归一化。

## Home 验证入口

Q/E 切换武器预览，1..0 按对应角色 SkillList 顺序施放。弓对应配置角色10005，法杖10002；仅开放其默认 Skills 的临时1级预览。原装备仍使用真实英雄已学习等级。不会授予跨职业技能或写入 Hero/SQL。控制器和逻辑时间线同时切换。

## 有意适配与边界

用户已取消目标限制，因此无目标按逻辑朝向射出6单位。保持配置速度和重力，不再复制旧无目标分支强制speed6/gravity0；飞行中可以命中途经敌人，空射结束不产生虚假伤害。有目标也允许前方敌人拦截，属于新确定性碰撞规则，不是旧锁定目标命中的完全等价迁移。

当前碰撞覆盖角色，不包含地形/建筑遮挡、穿透、弹射。抛物线每tick使用弦段近似；固定帧推进，未承诺任意变步长等价。仅基础攻防伤害，未新增暴击/元素等完整结算。没有进行网络联机或Player构建验收。

测试证据：runs/20261209-projectiles、runs/20261209-projectile-options。

43号WeaponMount按旧XActorComponent规则解析：41号右武器槽的首个装备下查找WeaponMount，缺失则回退角色根。没有改旧资源或共享Avatar包。所有新时间线引用资源路径已检查存在。

## 验证结果

核心48项通过；293行真实SkillAttr的45个Bullet全部绑定成功，7参数覆盖通过。Unity Play Mode PASS ALL：弓直线、法球弧线、目标ID0空射、实际敌方扣血、命中特效位置、禁用Animator仍由逻辑Hit发射、帧前不提前发射、全武器切换、退出释放、Hero.Capture不变。截图Bow.png/MagicWand.png；unity-result.txt与归档SkillTimelineProbe.cs可复现。规范检查0 error，Unity控制台0 error。独立审查复核了命中命令和旧行为差异。
