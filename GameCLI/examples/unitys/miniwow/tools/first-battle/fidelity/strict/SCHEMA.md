FightModel 增加 SkillRounds 和 InitialSkillRound，用于本地战报技能冷却。UnityCLI excel 当前支持行/单元格数据编辑，不能新增字段，因此仅源表表头结构用 openpyxl 扩展。技能配置数据经 UnityCLI dry-run 后写入，再按既有 e2cs 导出。129 的 CD=3、InitCD=0 来自 tbheroskill[1290101]。

后续补充字段如下。

- FightModel 的 TradeType、SkillSelf 保存原英雄职业和自身状态技能的目标类型。
- FightPlay 的 NameTextID 引用公共语言表的技能名。
- FightWave 的 MiddleMonsters、LowerMonsters 区分三路的原怪物组合。
- FightLane 的 ActionGap 保存本地逐路播放间隔，用于在沿用 v2 伤害结果时对齐视频错峰节奏。

全部数值、技能行、怪物行及语言文本写入经过 UnityCLI excel dry-run，再正式写入。结构新增继续受当前 CLI 不支持增列的技术限制。源表通过现有 e2cs 导出，运行时读取生成字段，不手改生成 bytes/C#。

本轮追加：
- BattleEntry.AreaTitleTextID 使用区域名，TitleTextID 继续使用 BossName。
- BattleEntry.PreviewItemIDs 保存原 tbbattlearea[1].RewardPreview 的 77001/77011/76001，图标复用已有建筑材料与锻造材料目录。
- FightLane.BossActionGap 只校准 Boss 交战间隔；不改普通阶段预警顺序、原技能命中点或 v2 伤害。
- FightModel.DisplayHeight 将视频中各类体型的呈现高度保存到源表，并冻结进参战快照；旧战报缺该字段时沿用原显示高度。
结构新增继续仅使用 openpyxl，数据均 UnityCLI dry-run 后写入。List<int> 按目标导表器的 {a,b,c} 语法，并回读 bytes 验证。

第四轮复验后追加 BattleEntry.DescriptionSourceTextID，来自原 AreaDescNPC。实际署名309127经CLI写入并导出。推荐战力标签和数值拆为VM字段，仍复用原语言模板和本关RecommendPower。
