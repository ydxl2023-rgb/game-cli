# 战斗外 HeroEntity

状态：accepted，范围为数据实体及 Editor 运行验收，不是完整英雄养成 UI 或 Player 发布。

## 实现

代码位于 client/Assets/Scripts/Systems/Hero/。HeroEntity 继承现有 Oathx.Entity.XEntity，按实例创建，不标记 Initialize，不自动为账号创建或解锁英雄。构造参数为业务分配的持久 heroId、角色配置 ID、等级。需要先完成现有 Config.Excel 加载。

- 从 Character/Attr/Skill/SkillAttr/Item/Talent/TalentAttr 初始化等级模板、默认技能、默认装备和零级天赋。
- 稀疏天赋字典与 Lua 1 基数组均支持。
- Unlock、SetLevel、AddExperience、SetSkillLevel、SetTalentLevel、SetEquipment、RemoveEquipment 管理数据变更。技能/天赋/装备应用接口供已授权的业务事务调用，不扣费、不发奖励、不代替背包转移或天赋前置条件检查。
- Capture 返回深拷贝 HeroData；Restore 完整校验后替换，非法输入不污染原状态。类型、身份、版本、等级、技能可用范围、天赋槽、装备部位/职业/互斥槽均检查。
- GetBaseAttributes 返回独立 Config.Attr 等级模板。它不含旧属性回调的派生值，也不含装备与天赋加成，不能直接视为最终战斗属性。
- HeroStore.Save/Load 使用版本化 JSON、临时文件 flush 与原子替换、上一份备份。主存档损坏或缺失可恢复备份，out recovered 明确报告。配置错误或数据错误不生成默认档案；无备份时向调用方报错。调用方必须提供按账号及英雄隔离的路径，并串行保存，不能让多写入者共用文件。

装备快照用独立 JObject 保留旧异构 schema：普通词条、技能效果、镶嵌、备用属性及未知附加字段都不丢失。本轮只检查装备身份/槽位，不解释这些效果内容；后续装备实体/战斗转换必须校验及执行相应效果。数值 token 按 decimal 读取，避免普通 JSON double 中转丢失小数精度。

## 使用

```csharp
var hero = new HeroEntity(persistentHeroId, characterConfigId);
hero.Unlock();
hero.AddExperience(earnedExperience);
HeroStore.Save(accountHeroPath, hero);
var restored = HeroStore.Load(accountHeroPath, out var recovered);
```

Capture 可交给未来 HeroEntity → Actor 转换层，不能共享其中可变技能/装备状态。实体不持有 IActor、IFightRuntime、Shape、Input 或行为树，没有战斗冷却、Buff、当前位置等临时状态。存档只是英雄快照，非完整账号或背包事务存档。

## 来源和产品差异

- 旧 XMasterEntity.AddHero、XHeroEntity.Init/SyncData → 保留角色身份、配置、等级、技能、装备与天赋的数据关系；移除 RPC 和战斗 Shape 耦合。
- 旧 XUnitEntity.Init/InitSkills/InitEquips/InitTalents → 默认配置初始化；GetBaseAttr 的 Character.Attr + level 以及技能/天赋的 Attr * 100 + level 索引保持。
- 旧 XHeroEntity.AddExp → 新实现按逐级阈值精确扣除，包含相等阈值、多级、负值与溢出校验。最高等级由该角色连续属性配置确定，满级经验归零，额外经验不再累计。
- 旧 XItemEntity.GetSchema 与 XItemFactory.Wrap 存在 skillIds/skillAttrs 不一致、遗漏 backAttrs；本轮不复制这些丢字段行为，原始装备字段全部保留。
- 参考 development Entity/System 职责及目标 XEntity(int uid) 身份机制；未复制 reference Character/Fight 的未完成养成逻辑。源码漂移检查 current（559 files）。

## 验证与后续

证据：../../../runs/20261203-hero-entity/（从项目根为 runs/20261203-hero-entity/）。独立 .NET 验收编译实际 HeroEntity、HeroStore 与真实生成配置；仅 XEntity 是隔离 stub。Unity 编辑模式及 Play Mode 使用真实 XEntity、部署配置完成五个英雄的初始化、经验、文件保存重载与销毁验证。临时验证脚本已归档移出 Assets。

下一步是英雄集合/账号持久化接入以及 HeroEntity → Actor 转换。完整装备/天赋效果、消耗与前置条件、派生战斗属性和 UI 尚未迁移。现有 GamePlugin 的 Player 配置打包尚未就绪，本轮不声称 Player/IL2CPP 验收完成。
