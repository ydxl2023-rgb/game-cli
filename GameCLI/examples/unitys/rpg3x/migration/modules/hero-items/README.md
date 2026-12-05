# Hero 子实体（2026-12-04）

状态：self-tested。

后续用户纠正已落实：ItemEntity 改为明确的类型化成员，JSON 读写移至 ItemSchema；详见 ../item-members/README.md。

## 源码依据

- XUnitEntity.InitEquips/InitSkills：按 PartType 存 XItemEntity，按配置 ID 存 XSkillEntity；默认技能一级。
- XItemEntity.Init/Clone/GetSchema：GUID、配置、数量、强化等级、品质，以及 coreAttrs/mainAttrs/viceAttrs/backAttrs/slotAttrs/resolvePrice/skillAttrs。新版本使用深复制，并保留所有未知字段；不复制旧 Clone 的浅复制和 GetSchema 遗漏 skillAttrs 的问题。
- XUnitEntity.InitTalents/ApplyTalentEffect：稀疏显示槽保留，默认等级零，使用 Talent.AttrId*100+rank；旧 XTalentEntity 使用 Attr 字段已过时。旧角色实际持有天赋记录，新版统一成 TalentEntity 是本次的结构改进。
- XSkillEntity.GetSkillAttr/SetLevel：Skill.Attr*100+rank，等级变更后读取对应模板；Value、CastTime 等表达式保持原字符串，不强制转成数字。
- 复用本项目 XEntity/XNumerical，不修改共享包、旧工程或 development。

## 当前结构

HeroEntity 的运行态现在直接持有 Dictionary<int, ItemEntity> equipment、Dictionary<int, SkillEntity> skills、Dictionary<int, TalentEntity> talents。等级、经验、解锁状态由实体标量持有，HeroData 仅作为持久化 DTO；不存在第二份长期维护的 JSON 装备或技能等级字典。

三种子实体继承 XEntity。ItemEntity 的稳定物品身份使用 guid，不把配置 ID 当作物品唯一标识；Hero 按 partType 管理装备，子实体不注册全局 EntityManager。ItemEntity 提供配置/数量/等级/品质/部位/apparel 读取，SetLevel/SetQuality/SetNumber/SetApparel、Copy、返回 ItemData 的 Capture，以及类型化词条/镶嵌槽/技能词条读取。apparel 作为兼容字段保留，实际装备关系以 Hero 的部位字典为准；不把它当作背包所有权。

SkillEntity/TalentEntity 提供 configurationId、level、SetLevel、Copy、GetConfiguration、GetAttributes；Talent rank 0 的 GetAttributes 返回 null。ItemEntity 的配置和词条读取返回独立副本；SkillEntity/TalentEntity 配置只包含不可变标量和字符串，直接返回只读配置行，不经过 JSON 复制。三个实体不持有 JSON 业务状态。三者 override XNumerical.Clone 转发到完整的业务 Copy，不使用数值数组的默认 Clone。

Hero 提供 GetEquipment/GetSkills/GetTalents 和对应 TryGet 方法；返回独立实体副本，修改副本不会修改 Hero。提交装备调用 SetEquipment(partType, ItemEntity)，提交等级使用 Hero.SetSkillLevel/SetTalentLevel；兼容保留 JObject 装备导入重载。所有提交先构造并验证候选实体和角色属性，成功后替换整个图，确保失败不产生部分变更。部位、职业、冲突部位、重复 GUID、数量、默认技能和允许技能集合仍由 Hero 校验。

示例：

```csharp
if (hero.TryGetEquipment(partType, out var item))
{
    item.SetLevel(nextLevel);
    hero.SetEquipment(partType, item);
}

if (hero.TryGetSkill(skillId, out var skill))
{
    var definition = skill.GetAttributes();
}
```

以上等级命令是已授权业务变更入口，本次不新增升级消耗、商店或背包扣除。

## 存档与边界

HeroData 保持 version 1：equipment 仍输出完整 JObject，skills/talents 仍输出配置 ID 到等级。Capture/Restore/HeroStore 在边界转换实体，原有本地存档可直接读取，不清空或重新生成已有装备 GUID。未知嵌套字段、小数、backAttrs 与 skillAttrs 均无损保留。

本次完成实体结构、等级配置查询和事务持有。未执行装备 core/main/vice 属性加成、天赋 Attr/AddSkill 效果、技能冷却/施法/被动事件、物品使用/背包转移、随机掉落或强化消耗。当前 AddSkill 仍只用于已有英雄技能许可校验，不代表天赋学习会自动授予技能。战斗运行状态继续留在 Battle。

## 验证

runs/20261204-hero-items/acceptance 直接链接实际业务与 XNumerical 源码、实际导出配置；XEntity 生命周期与 Unity Debug 是测试宿主替身。37 项旧 Hero、2113 项属性、781 项子实体断言全部通过（2931）。覆盖复制隔离、真实实体字典持有、失败原子性、完整字段往返、等级表、Talent 零级、基类 Clone 分派、旧存档与备份行为。

代码检查无 error，4 个既有 review 保留；架构检查无 issue。Unity 验证结果单独记录于运行目录；未做 Player/手机验收。

Unity Play Mode：旧存档成功创建三种子实体，查询副本不污染实际英雄；完整 Home 回归 PASS ALL（登录、移动、动画、摇杆、退出重进、分区导航）。最终停止运行、移除临时验收脚本后再次编译通过，Console error 0。
