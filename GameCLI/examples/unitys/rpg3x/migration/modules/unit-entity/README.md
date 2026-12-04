# 战斗外角色基类（2026-12-04）

状态：self-tested。继承关系为 HeroEntity → UnitEntity → Oathx.Entity.XEntity。

## 来源与职责

参考旧 programmer/code/Scripts/Game/Entity/XUnitEntity.lua 的 InitSimpleAttrs、InitComplexAttrs、InitAttrFuncs、GetBaseAttr、SetLevel，以及 XHeroEntity.lua；XCharacterEntity 是界面包装，不是本次基类。属性编号来自 programmer/config/common/define_attr_const.lua，计算系数从当前 Config.Excel.constConfig 读取（原 prop_const.lua）。

UnitEntity 负责 configurationId、等级模板查找、52 个属性编号的初始化、确定顺序的派生计算和属性读取；HeroEntity 保留英雄身份、经验、技能等级、装备与天赋存档。CreateProperties 准备完整候选容器后，HeroEntity 才同时提交进度和属性；构造、Restore、SetLevel、AddExperience 均覆盖。HeroData version 1 和 HeroStore 格式保持不变，属性由配置与进度重建，不作为第二份存档权威数据。HomeWorld 改用 GetPropertyValue(UnitProperty.Speed)。

## 数值适配

直接使用 XEntity 继承的 XNumerical.attrs 和 Entity.Property，不建立第二份属性字典。旧编号稀疏，按最高编号 546 分配 547 个槽，未定义槽与预留值默认零。GetProperty 返回结构值副本，CopyAttrs 沿用 Entity 容器的复制接口。

Entity.Property 的 base/add 是 int，直接读取 Value 会截断小数。数值属性以 100 倍编码 base/add；Level、Experience、MaxExp、Score、PlayerId、Hatred、Murderer、Talent 不缩放；mul 始终是百分数。GetPropertyValue 用 decimal 解码并沿用旧 floor(value*100+0.5)/100。低层 GetAttr/SetAttr/attrs 是 Entity 库现有公开 API，返回或接收的是编码值；业务读取使用 GetPropertyValue，操作低层值必须遵循 GetPropertyScale。未修改共享 Entity 包接口。编码超出 int 范围会明确失败，并保留恢复前状态。

派生值按 Strength→Attack、Agility→Defense、Stamina→MaxHp、Wit→MaxMp、Spirit→HpRecover/MpRecover 明确计算，系数从表读取。初始 HP/MP 为派生后的满值，Damage 为四元素之和。旧 Lua pairs 回调覆盖顺序不稳定，且 WIT 因子分支和 MP clamp 存在错误；本次不复制这些偶然行为。

## 边界

此次是战斗外基础属性初始化，不含装备随机词条、天赋效果、BUFF 或战斗事件；恢复/升级重建基础属性时会清空临时加乘值。未扩展怪物 AttrFactor 变体和 AI 行为树配置（当前 Character.AI 是文本，不可写成数值属性）。尚未将全部属性传入 Battle.Actor；Home 此次只消费移动速度。后续附加层应在基础初始化后显式应用，不依赖 Lua 回调遍历顺序。

## 验证

独立测试 runs/20261204-unit-entity/acceptance：真实 XNumerical 源码与实际导出表，37 项既有回归 + 2113 项新断言通过。覆盖全部英雄/属性、升级、经验、存档、复制隔离、缺常量/溢出失败原子性及小数百分比舍入。测试中的 XEntity 生命周期与 Unity Debug 为宿主替身，Unity 另行编译和 Play Mode 验证。代码检查无 error、架构无 issue，4 个既有 review 保留。

Unity 编译通过，Home Play Mode 回归 PASS ALL（登录进入、移动转向动画、摇杆、退出重进、分区导航）。最终停止运行、移除临时验收脚本后再次编译通过，控制台 error 0。未做 Player/手机验证。
