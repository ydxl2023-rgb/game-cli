# MW-068 数值历史证据索引（供 MW-070 独立验收选用）

2026-12-13；实现者只读定位，不重跑、不签验收、不改旧证据。旧 B 归档产品根为 `D:/sv_client/miniwow-parallel-battle-20261211/GameCLI/examples/unitys/miniwow`。下列相对路径均相对该根，不是当前产品根。

**686 是字段行数，不是运行用例数**：206 技能 +267 效果 +213 Buff。`tools/battle-system/acceptance/runtime-source-review/original-to-formal-numerical-fields.json` SHA256 `96f1aed6792d9a309cdbb9acd0f1dd8de24e0287717cb69df524a7346fea78df`。它证明原字段投影对应，不能替代消费者运行。

## 独立纯规则观察器

|文件|SHA256 / 范围|
|---|---|
|`tools/battle-system/acceptance/run_semantic_review.py`|`7d474a3c6fb326b4964259a00bea36e1596d08944347b82a087cfdf933148140`|
|`tools/battle-system/acceptance/RuleSemanticReview.cs`|`1cd114316f4897b475638ac9939def261e55b67127a26c2309c9a684340edf6b`；与 R23 冻结副本相同|
|`client/Library/GameCLI/BattleSystem/acceptance/rules-semantic-r23-execute-reject/compile-run-R.json`|`a343072734036e1cd9822efe666a28966f06aa2e85659b1ab4f8264f9873cc12`；27/27，源码运行中无变化|
|同目录 `independent-results-R.json`|`274bb387fee8ad36bc82b628f8adb26e97fe87c4f508caa5053696b565064ae0`；含输入、输出和每项准则|

runner复制实际 `FightReport/FightResolver/FightResolver.Legacy/FightRuleSnapshot/FightResolver.Mechanics/FightSkillEffectType` 六文件不可变副本。其输入适配为 `tools/battle-system/rules/check/DiagnosticConfig.cs`、`Environment.cs` 及首字母大写 JSON，不复制开发 `Program` 断言；原 `tbheroskill`、`tbheroskilleffect` 另复制为 OriginalHeroSkills/OriginalHeroSkillEffects。使用 .NET10 和 `ResolverCheck.csproj` HintPath 指向的 Newtonsoft。旧实际引用 DLL SHA256 `7292d3eb508652d14726749dd27094f2d481aeccf2db6427b62f68a71460897e`。

R23 的27项准则覆盖：有序 HP 守恒；139 充能重检查；153 四次施加与 hit 时点；盾吸收与灼烧/吸血/HP 条件；127 反击与全局生命账；133 阈值结束；161 三个不同友军及 .3/.6/.9 配对；141 治疗后加攻；147 同次暴击触发；138 次数概率；周期伤害隔离主动/普攻修正；160 死亡替换；145 多来源盾结束依赖；150 多来源生命到期依赖与全体含自身；外部三条 Execute25 在 cast/raw 入口明确拒绝。最后六项外部拒绝不是本次57英雄闭包的新必需效果。

27项不是全部效果/触发/条件类型逐项运行，更不是57人×24星、原生播放或自然玩法证据。旧 runner 缺本次 converter、新配置字段与新依赖，不能直接对070编译后宣称完整兼容。独立验收者应独立投影输入合同和生产文件，分别核 `OrderVersion=0` 历史规则与 `OrderVersion=5` 新授权排序；旧 Baseline 完整 JSON 断言还需保留冻结旧元数据，不能用当前属性元数据替换后宣称旧报相同。

## 逐类型原字段与后续修复

|证据|SHA256 / 边界|
|---|---|
|`tools/battle-system/acceptance/runtime-source-review/buff-block2/SOURCE-REVIEW.md`|`f27429ae0994af63b2721eb9a2bc2e1ceff00b92892ba8d1bcb981fcc107d534`；原24 Buff类、触发/条件/结束/叠加字段、原代表与消费者；包含初始失败，须合并后续记录|
|同目录 `FINISH9-FIX-ADDENDUM.md`|`9da5ed2c3d86d4b41ad2e1d824d090beaa81dcfd4d608bbe78ad59de3dee20c6`；多来源依赖最后一个实例消失的修复解释|
|`tools/battle-system/acceptance/revive-independent-r02/VERDICT.json`|`093e9560e0f33d958839d3817ff9c6aa056a39c6032959feb42d147ef9e75ca3`；独立19项完整 Resolve 复活/零值控制，不是开发142项|
|`tools/battle-system/acceptance/source-reuse-a8928-r01/REUSE-REPORT.md`|`992088ac8f415890f31f667a577e287ee720ea786e45a3391eb4ae18d997938d`；列明R23→最终源码变化和仅数值准则复用范围|
|同目录 `CRITERION-REUSE.json`、`ACTUAL-SOURCE-REUSE.json`|逐项证据路径/哈希及源码差异；后者SHA256 `611fd44cf40b03b4dd807d3ab6cf33958699e99c45680a967e87b5bdbdf2efb1`|

原 MW-068 明确批准的固定阵营/格位速度差异已由本次用户新授权取代，仅新 `OrderVersion=5` 战斗生效；不能把旧 Speed_Bonus 数值存储证据当作新排序运行通过。当前 [机制矩阵](MECHANISM-TYPES.md) 和 [57人全星级类型清单](TYPE-INVENTORY.md) 仍逐行保留消费者、既有证据与待代表运行缺口，不把此索引或枚举存在当作070验收。

## 早期 raw v2 与先前 Capture 的冻结报告

本轮独立B07观察到早期 `actual-legacy3-report.json`（rule2/format3）经现 `Capture()` 会补 `defId/gold/level/equipmentIds/members` 等声明的缺省字段。只读归属核查：

|Git基线|`FightReport.cs` SHA256|既有声明及入口行号|
|---|---|---|
|MW068 `b115e9a5dc74ea0eefe38055a089841a7d6cf814`|`03c8aaff139d444193df3e293a8e50d03c93455d7c374465cabf82b6b73f87cb`|defId L37、members=new List L156、equipmentIds=Array.Empty L227、gold L233、level L239；Capture L91–93|
|MW069 `e767aea157237cba913131d93eba795a33472fbb`及规划基线`5c5f169683c589ac7d577e80be03ddfeaff31ad4`（相同源字节）|`56aa0b0c085b39f4d602755ab59a0923a2358a9a78bbc00b9b74d4130b254dbe`|defId L37、members=new List L156、equipmentIds=Array.Empty L237、gold L243、level L249；Capture L91–93|

两代上述字段没有IgnoreDefault/Null标签，Capture均为 `JsonConvert.DeserializeObject<FightReport>(JsonConvert.SerializeObject(this))`。早期raw缺字段先反序列化再Capture会显式写回这些旧默认值，不能将其直接归为070新缺陷；也不能把已先Capture的069冻结报告当作原raw逐字段完全相同的证据。本研究没有找到能证明“这个早期原raw在069 Capture不补字段”的实际运行证据，保持未知而非补造旧测试结论。

本次新增 `orderVersion/speed` 则是可空+IgnoreNull，缺省不得补；Config新字段另由快照边界converter处理。独立验收应分别保存raw归一化差异、旧已冻结报告往返及本次新增字段边界，不能用浮点同值或旧默认值的解释代替070实际运行核查。
