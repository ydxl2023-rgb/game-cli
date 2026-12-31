# Mini Legion Warband HP

购买模型源工程为 `G:/Cq/egg/My project`。从 Assets/Mini Legion Warband HP/Prefabs 选取 Standard 版本和依赖，保留 GUID。客户端统一使用 `client/Assets/Data/Monsters/<角色名>/`，主模型、战斗 Prefab、OverrideController 放在角色根目录，原动画放 `Animations/Default`，原始 Standard 外观预制放 `Prefabs`。共用材质和贴图保留一份，放 `Monsters/Shared/Materials` 和 `Monsters/Shared/Texture`。没有复制演示场景、压缩包或额外染色版本。

## 角色登记

旧工程 design/config/propCharacter.xls、programmer/config/client/prop_character.lua 和 define_character.lua 的 28001 到 28012 为怪物。沿用 Type 128，属性按现有同职业怪物取 Attr + 等级和 AttrFactor。每行 AI 使用同号独立配置。模型自带外观，Equips 留空，沿用 XAvatarSystem.LoadAsync 的整模分支。名称用 propLegacyLanguage 的 61001 到 61008，客户端通过 CommonText.GetLegacy 解析。

|角色 ID|模型|名称|初始职业模板|普通攻击|目标身高|
|---|---|---|---|---|---|
|28013|Bandwagon|兽人战车|21001|11001|2.10|
|28014|Berserker|狂战士|24001|13001|1.85|
|28015|Drake|幼龙|22001|14001|1.90|
|28016|Grunt|兽人步兵|21001|11001|1.70|
|28017|HeadHunter|猎头者|25001|12001|1.65|
|28018|HogRider|野猪骑士|21001|11001|2.05|
|28019|Minion|兽人苦工|21001|11001|1.45|
|28020|Warlock|兽人术士|22001|14001|1.70|

## 装配与验证

tools/warband/WarbandImport.cs 临时导入 Assets/Editor，编辑模式创建 Library/WarbandImport.request。工具生成各角色根目录下的独立预制和 ACHero 动画覆盖控制器，模型子节点按 1.7 高度归一化，外层由角色表 Scale 调整。Attack1 取 Attack01，猎头者取 Attack01_routine，苦工暂用 Work_Routine。SkillTimelines/catalog.json 使用实测片长，首版按 45% 时间设置逻辑命中点，未逐动作校准。数值和技能仅作首版映射，定时入侵使用 propWorldSpawn 第 2 组。

2026-12-29 目录整理：8 个角色、107 个资源通过 AssetDatabase 迁移，文件 GUID、子资源标识和资源文件内容不变。propCharacter 源 Excel 中的 22 处路径重新导出，时间轴引用和制作工具同步更新，旧单数目录已删除。报告见 `runs/20261229-monsters-layout`。历史 runs 保留当时路径，不作为当前资源地址。

tools/warband/WarbandProbe.cs 在 App 场景通过 Library/WarbandProbe.request 的 setup 和播放后的 verify 验证。ActorShapeFactory.LoadAsync 加载后调用 WorldEventConfiguration.BuildCombatant，检查材质、身高、攻击顶点变化与死亡状态。结果在 runs/20261214-warband/result.txt。未做 Player 构建。

## Home 定时入侵

propWorldEvent 的 8 个 SpawnGroup 事件统一调用第 2 组，从 28013 至 28020 随机选 3 个。第 1 组保留给首次出征及旧怪物存档恢复。解锁铁匠铺、存活敌人数小于 6 的条件与每 3 游戏小时一次的时刻表保持不变。

tools/warband/WaveProbe.cs 在独立存档预置铁匠铺解锁。Unity Play Mode 实测 06:30 自然刷新 28018、28019、28013，核对显示模型 ID，重登恢复同一波后触发攻击命中帧。见 runs/20261214-warband-wave/result.txt。
