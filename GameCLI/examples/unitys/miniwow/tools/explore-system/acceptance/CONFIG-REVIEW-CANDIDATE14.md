# Candidate14 配置静态子签精确复用

2026-12-10，`/root/config_acceptance13` 独立配置验收辅助。核验时刻 2026-12-10T13:02:52.156998+00:00。

**结论：候选13已经独立完成的配置子签，可精确复用到候选14。** 本次没有重跑重复全表，没有泛称重读原表或新做完整配置审查；只重新核候选差分、全部已消费依赖、资源身份和活文件SHA，并增量读两份显示代码及新增显式原来源。无Unity、导表、产品/Excel/公共执行源修改或任务状态写入。

## 候选与复用依据

- 最终候选14：8096项，manifest SHA256 `ade623e8da11cb2ea7668a0c89889398341329a5273ad2f3f4711e3484e601a5`。本次独立核8096项当前live SHA，零差异。
- 保留13正式报告 `CONFIG-REVIEW-CANDIDATE13.md`，SHA256 `fb64201375059fa9d8ba061a981194d1a3f4016983a2cc14fc2e8366e10230eb`。13原始独立audit SHA256 `09390b17846e2f92daec564afede0b4bdde5f7bcc8addbf4c92e35af77f1b0e2`，两者原字节未变。
- 13 audit记录的**485个已消费依赖**当前SHA全部保持；之前外部阅读依赖的当前源与已保原字节副本也逐SHA一致。全部**212项资源**内容SHA、meta及GUID保持。原全表结论由这些字节身份复用，而非由开发校验器再跑结果代签。
- 全组交叉核：正式Excel/导出/生成Config共233项、Native资源/材质/Metadata等6702项、VM源114项均相对13零SHA差；这些集合有重叠，不能相加当独立总数。34份候选内政策快照按logicalSource对比文本SHA一致；物理路径因candidate13→14迁移，不当作产品增改。

## 精确增量

相对13按不可变政策快照的logicalSource归一后，恰8项：新增3项原来源、修改5项；无移除。与 `candidate14/source-and-check-audit.json` 的差分列表一致。

|类别|路径|配置影响|
|---|---|---|
|显示源修改|ExploreBigMapAreaView.cs|缓存原泡anchoredPosition；FitHint恢复原位、测实际子Rect包围框并只做水平纠偏；不改地区状态、门槛、选择、任务、经济或收据|
|显示源修改|ExploreBigMapView.cs|原UpdateMounts投影后调用FitHint(overlay)，其余源逐差分保持|
|说明修改|tools/explore-system/MECHANISMS.md、world-ui/MECHANISMS.md|说明提示泡边界适配、未签动态范围及原yield只作来源澄清；无配置写入|
|冻结工具修改|tools/explore-system/freeze_candidate.py|显式纳入以下三份现有原来源；本次未执行或修改冻结工具|
|新增显式原来源|UIArrowsBubble.cs、UIExploreBigMapAreaCom.cs、tbadventureyield.json|原内容不改，只进入候选冻结集合|

本次从13逐manifest SHA保存的产品源码副本生成两份实际unified diff，并实际读当前AreaView、MapView.UpdateMounts以及原UIArrowsBubble.RefreshPosition、UIExploreBigMapAreaCom.SetData/ShowTipsBubble。原TipsBubble只切controller，没有自己的Fit；原ArrowsBubble有视口Clamp和独立箭头定位。本次只据此确认增量属于显示边界适配，不把原ArrowsBubble整个机制声称为已复制，也不提供提示泡可见性或字形动态签字。

两份新显式冻结原C#的SHA同时匹配既有反编译code-index（外部只读研究索引）；yield匹配13外部原字节副本。三份实际值如下：

|新增显式原来源|SHA256|独立相等依据|
|---|---|---|
|UIArrowsBubble.cs|`5602d4345f9845b1f6bb803cddb6bb68c021d27415fb139c678ce0735f4ce613`|既有反编译code-index同SHA|
|UIExploreBigMapAreaCom.cs|`19a62092336553e725577b695415bf6406964b0c280c70a176fbba811b65fa36`|既有反编译code-index同SHA|
|tbadventureyield.json|`1b02381e5860943ba703daf7fcf26070677aef51159ae41ea1676c037c146a0b`|13外部副本同SHA|

历史code-index只用作未改原来源的交叉证据，不冒称已由14冻结：当前SHA `bc8812c320cf657f2ca3e1d9fd719c8fa7f2a440a8823427c934683046de01c7`，原字节副本保存在本次 `external-code-index.json`。

## 继续有效的配置子签范围

|13已实际全核范围|14复用结论|
|---|---|
|4 stage、20 area、19条原关卡门槛说明|原表、Excel、正式bytes及消费依赖同SHA；双门槛、原Boss集合、平行文案引用与地区资源不变|
|193独立等级与80固定事件|当前成本/下一行奖励、五品质权重及真实80→91链、四类原duration不变；采集各1与区域6～20重复第6档材料不变|
|223发现、20怪物/20攻击播放|五品质20/34/48/61/60条保持；仅def1/2支持、其余221 Unsupported；原狩猎无新增币/经验/掉落，未新增ExploreProgress领奖|
|圣所1～10级与号角|原cost/condition/capacity10～19、10秒免费100%最大HP/81玩家金币70001加速保持；号角100钻/每天10/上限20/3600秒恢复1保持|
|静态caption92130303与旧文案|旧906 CommonText、1857 Language按稳定ID全部列/值保持的原证明继续有效；当前907/1858，仍只新增“复活耗时（秒）”|
|212资源身份|原194必需集合以及额外18个既有物品资源的文件/meta/GUID/SHA保持；额外18项具体路径见保留13报告，未改集合口径|

上述全表审查实际发生于13：六本源Excel/19表、2505业务记录、19295字段。14没有重新解析并逐行跑一遍；这里按每份源、输出和消费依赖字节一致性复用。CommonText旧“935行”是旧表实际末行号（当前936），不能当成935条业务记录。旧四份保护原字节（两本Excel/两份正式bytes）及所有当前源/输出SHA均与13 audit保持，所以旧906/1857逐ID全列保持、当前907/1858与外语列空的已核结论不变。

yield从13外部副本变为14显式冻结输入，SHA仍为`1b02381e5860943ba703daf7fcf26070677aef51159ae41ea1676c037c146a0b`。原21行的111/166/218仍未解释成单次掉落，不新增消费者/奖励；本产品批准采集各1的边界完全保持。其他13未冻结原方法阅读依赖仍按原报告明示，仅保当前SHA与原副本一致，不擅称全部已纳14。

## 本次原始证据及不签范围

证据目录 `client/Library/GameCLI/ExploreSystem/acceptance/config-review-candidate14-r01/`：`exact-reuse-audit.json`保存8096 live结论、485逐源SHA、212逐资源GUID/SHA、全组零差清单、三原来源和历史外部副本；两份 `ExploreBigMap*.cs.diff` 是13冻结源码副本→14实际源的增量；`C13-formal-report-preserved.md`保留13报告原字节。

首轮本次工具试跑直接比较候选内政策快照物理路径，误把candidate目录迁移当新增；在访问反编译索引时因此KeyError。仅本次Library脚本改为logicalSource键比较，34份政策SHA全同后精确得到8项差分。该工具失败说明保留，不是产品配置缺陷；未改公共执行源。

**未签与13相同：** 自然101012通关、自然20区通过/解锁、高级服务自然建造、实际运行UI/提示泡字形与动态流程、真实支付/恢复/移动/防重/持久化、Unity编译或程序集身份、最终合法完整链及原用户档恢复。本次子签不借M/R录像推定这些结果，不完成MW-066/MW-041或任何任务状态。最终动态由独立R按14实际输入单独判断。

**静态配置复用通过仅适用于上述候选14与明示外部证据。**
