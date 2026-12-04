# MW-062 缺陷与环境/工具记录

R独立审查。候选02 `9e4ebfefe998f04f82e0cb298c98825a2bceac528c399e5f4396f10d5c9710cb` 已签收；当前无open产品缺陷。下列候选01发现过程保留，原失败报告另存`DEFECTS-062-candidate-01.md`。

## D062-UI01 — 装备等级缺失原ItemTier结构与可读标签（P2，verified fixed）

候选02关闭依据：独立核8项差异及两个源补丁的原hash重建；`20261204-130835-062-ui` 六组几何与四组真实full/safe点击，125/129均完整10级、3字形、精确shop_title_1 GUID、原69×42/69×37/.75和22号粗体/棕字金描边；实际交易/129更换后刷新与`131235-062-lifecycle`清理/重开均通过。32项来源/GUID复审匹配，业务/Stop0错误。以下为候选01缺陷事实与修复要求的历史记录。

实际已装备两英雄的买家页面 `acceptance/20261204-125552-062-lifecycle/lifecycle-actual-equipped-buyers.png` 中，125的等级近似读为“0”，129可见裸小黑“10”，文字直接压在装备左上边缘。实际Text快照均为10，所以不是装备属性或数值计算为0。

原作 `research/code-study/managed/decompiled/HotUpdate/Zombie/UICommonEquipment.cs:45` 明确调用 `tierLabel.title = UIUtils.Language("Common_Lv", cfgHeroEquip.Tier * 10)`。`Common_Lv` 为 `{0}级`；`original-forge-controls.json` 的 Common/ItemTier `oyj41geiuwn` 是69×42的独立组件，包含原图 `shop_title_1`/`zp4obk34j2` 底图和69×37的居中/中部文本：22号、粗体、色(114,70,22)、描边(255,210,89)/2。CommonEquipment 的 tierLabel 子组件在(-2,-1)，不是普通裸Text。

目标 `tools/multi-party-battle/b/prepare_equipment_ui.py` 只有 `text("EquipmentTier",438,87.75,51.75,31.5,18)`，没有原底图或嵌套文本格式；`UIBlacksmith.RefreshHeroes` 输出裸 `(recipe.Level*10).ToString()`。当前五首级配方的Level1恰好等于原Tier1，实际10数值没有错误，但字段语义不能被描述为已读取原Tier。

要求开发按已核实原对象、嵌套、源布局与原格式恢复标签，通过现有本地化机制输出完整可读的“10级”；继续只支持五首级武器即可，不要求新增装备Tier业务能力。需补资源item→源包/PathID→目标GUID映射、更新候选清单与hash。R复验实际已装备两位买家、1920/2400及安全区读数/几何、真实交易后刷新/关闭重开和影响范围。R不修改产品代码。

## 保留的非产品判定记录

|记录|证据|处置|
|---|---|---|
|H062-01 外部验收开启边界遗漏SystemActive|`20261204-124802-062-economy` 首开超时，未执行任何交易|R只修外部observer，复用现有SystemActive10008+BlacksmithOpenRequested；原档恢复、冻结不变。随后有效economy通过|
|ENV062-02 原生previous-domain消息|`20261204-125221-062-ui/console.json` 四条无栈GC-handle消息，UI各尺寸操作成功但该轮Console断言失败|保留原始日志，不推断根因。复查`125552-062-lifecycle`与`125651-062-ui`均记录新Play0、换档重启后/首开前Setup4；完整保留后仅将精确该原生消息作开跑基线清理，业务与Stop均0。最终I06仍须联合候选独立验证|
|观察：139战力为空|2400页面139真实拥有者/钱包19/模型头像正确，但Power文字空；目标来自现有FightModel查不到时空字符串|原HeroData.CombatPower来自服务器meta，不编造公式。交M在最终060模型覆盖和支持范围说明中核对；当前未把未知原服公式另列阻塞缺陷|

所有证据目录位于 `client/Library/GameCLI/MultiPartyBattle/acceptance/`。每轮原始CLI保留，原档恢复SHA=`4da8d0d36b789cd7faca4b27b40f45179880845c7113bce8d9e42f5245af2096`，当前冻结5641文件无变化。
