# 旅店配置交付输入与检查

2026-12-08。M已完成最小源表修改、正式e2cs导出和原生资源制作，final01冻结6710文件，manifest SHA256 `1671865a09f472511caaeb8da4b060af0fca8811767179689b19fc8833b10f91`。R独占Unity，已通过200级/1050Goods/150批准修正/150零秒的纯配置审计；完整业务、UI动态和代码规范仍由R最终签收。本文不把纯配置通过写成MW-064完成。

- `propHomeBuilding.xlsx`保留已有402级/2100Goods和成长新增内容；仅修150条旅店六档首项恢复−1→5，追加HomeInnSetting的AutoTargetCount=10、AutoBatchSeconds=3、FlightSeconds=0.5。原MaterialCount/OutputCount=1、InitialEnergyPercent=0、CraftSeconds=3不变。
- `propBlacksmith.xlsx`的既有BlacksmithHero追加BodyIconPath，当前7名可拥有英雄使用对应原BodyIcon和正式已有图片。其余50人的该资源尚未配置，不冒充其资源已导入。
- `propCommonText.xlsx`添加16条旅店文案，稳定NumID30515..30530，实际占位参数见contract；正式语言表由导表生成。
- M执行176项修改，每项均保留CLI dry-run/write，352份原始调用均exit0/ok=true。没有为修复重复执行176项。

首轮正式原始索引为[RAW-CLI-INDEX](RAW-CLI-INDEX.json)，记录该轮源表备份/哈希、逐笔原始CLI、schema追加、空字符串修复、当轮源表及正式导出文件SHA。后续MapId展示追加是独立的30项合并，不能将首轮SHA冒称追加后的最终候选。首轮原始证据在`client/Library/GameCLI/InnSystem/configuration/20261208-110918`，保留在本机忽略目录，不冒称已随Git交付。

首轮严格保护检查正确发现HomeBuildingItem/83008和83003的SmallIconPath从精确空字符串变成None；原因由原备份在内存openpyxl往返复现，是schema保存归一。M执行`restore_empty_cells.py`仅恢复备份的G33/G35两个c节点，其他worksheet XML原字节保持；之后B对本次baseline再独立只读核三表全部已有字段值，非目标值精确保留，原字段仅150项批准恢复变化。见[后验](post-repair-source-validation.json)及原始修复收据。没有放宽保护判据掩盖初次失败。

[首轮export-validation](export-validation.json)逐条核200旅店级、1050旅店Goods、全部成本/条件、150批准修正、150个零秒组合、8列Setting、7人Body和16语言解析（包含新增末条）；当轮正式安装的9张相关表与e2cs输出字节完全一致。最初10张高档图标缺失已明确记为pending；A/M正式导入ApItem_2..6和ApMaterial_2..6后，M重跑同一验证器全部通过，B追加核10图及meta存在并计算SHA。首轮原始索引已更新为dataStatus/resourceStatus均passed，没有把缺图前的检查倒签为通过。

[首轮语言保留](language-preservation.json)核原/当轮语言列均为ID、NumID、Desc、CN、EN、CNTC、JP、KR。开工时配置源文件无工作区改动，使用HEAD原文件作为该项原始依据：原1705行、当轮1721行；EN/CNTC/JP/KR原有非空单元为0，当轮仍0，没有丢失既有外语译文。新增16条CommonText全部解析到正确中文，不将此称为已完成外语翻译。后续MapId新增15句及语言行数由其追加批次另验，不覆盖首轮记录。

旧旅店重建输入`tools/inn-ui/configuration.py`已同步批准映射、Setting和16文案的单一维护；本次没有执行旧collect/build全表重建。旧来源的150个responseIndex=-1保留并标明本地已解决，不抹去原算法索引事实。医院150条仍未解析，旧医院验证器继续强制−1；未来医院不能借本次旅店例外签收。机制、差异及未来配置边界见[MECHANISMS](MECHANISMS.md)。

早期R实跑归还后，M已完成[地区条件展示契约](../condition-description/PLAN.md)的30项最小合并及正式导表：HomeBuildingCondition追加DescriptionTextID，仅旅店15条MapId映射原地区6..20完整“到达{地区名}”语言句，NumID30531..30545，UI显式读取该字段，不再将区域ID索引taskConfig。此字段仅展示，BuildingEntity仍要求未来Explore唯一解锁输入；缺源保持locked，不授予地区或绕过升级条件。旧旅店长期重建输入已同步该字段与15文本，按新contract核原地区名，并给医院/其他旧条件补默认0而保持原五字段；没有执行旧全表重建。追加批次30 dry-run+30 apply原始调用均成功、原字段值严格保持，见最终索引；完整高等级UI仍须正式R验收，不从语言解析倒签可见流程。

批准恢复规则已接入同一行动力接口：主英雄唯一energyPercent按恢复百分比相加并截到100；非主唯一dispatch.stamina增加`CeilToInt(capacity*percent/100f)`并截到原容量，cap5时5%与15%均为1，50%为3。按截断后的真实增加量反馈，不使用玩家代付、不重建dispatch、不补满。主英雄低档恢复不足一个原探索单位时，按现Explore换算继续走真实用餐链；取整是本地明确批准，不能宣称原服务器算法。

[FINAL01-CONFIGURATION-INDEX](FINAL01-CONFIGURATION-INDEX.json)列出最终17份Excel、51份生成C#、49份正式bytes的manifest关联SHA，117文件与当前只读值一致，另关联R纯配置审计、首轮352份CLI和MapId追加60份CLI。首轮语言1721行及当轮SHA作为历史证据保留，不覆盖成final01结果。后续可配置范围是旅店1～200级、全部原1～6档、原价格/减时/容量、手动1:1、批准自动目标/节拍、逐英雄单位/服务归属和地区条件展示；未来地区合法食材、解锁真值及新英雄资源依其正式系统/内容来源补齐。

[FINAL01-SUPPLEMENTAL-INPUTS](FINAL01-SUPPLEMENTAL-INPUTS.json)单列未被6710清单冻结的布局原审计和医院验证清单的当前只读SHA、用途及边界；未执行这些传递输入，也未冒称新增通过。final01冻结器与正式输入完全未改，R当前有效链继续；若产品修复产生新候选，再由M纳入这两份传递依据。历史两cell精确恢复工具沿首轮原始索引保留。

正式源码的运行时加载仍沿GamePlugin的cfgBundle→IConfigData→生成Excel静态字段，不手写生成代码/bytes。后续可以配置原旅店1～200级、1～6档食物、原加价/减时/容量及既定自动参数；未来地区材料的合法取得、MapId解锁消费者和未安装英雄资源须随其系统/内容继续交付，不能由本次高等级声明输入推成自然可达。

当前配置工具通过不代表真实到店/本人付费/容量/恢复再探索、原UI动态、完整重启/卸载、用户原档精确恢复或MW-022/MW-064完成。这些由R在冻结候选上分别签收。Git提交、推送和发布均未执行。
