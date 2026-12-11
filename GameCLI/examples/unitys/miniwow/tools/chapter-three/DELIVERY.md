# MW-058 / MW-027 第三章交付

2026-12-05。M集成，A隔离开发，R独立验收；共享Unity开发/验收串行。验收结束时未执行Git操作，后续用户已授权将本批交付提交到本地Git；推送、发布不在本次授权范围。

## 版本与验收

最终候选03：`client/Library/GameCLI/ChapterThree/candidate-03/manifest.json`，6172文件，SHA256 `abd9d661c7c78bec63a0b0bc522aa2d6596fc1400dfdc14596bfe0eb2aca4c7b`。候选02→03精确16项文件增改，均为原条件文案/配置、生成物及制作验证输入；战斗、经济、事件、资源和预制不变。

独立验收初始14项，另加S01战报JSON契约回归，唯一检查 **15/15 passed，failed0/incomplete0**。MW-058 **8/8**、MW-027 **11/11**，共用4项；功能、UI、代码规范分别通过。见[R正式报告](acceptance/REPORT.md)、[逐项矩阵](acceptance/MATRIX.json)、[058签收](acceptance/SUMMARY-058.json)及[027签收](acceptance/SUMMARY-027.json)。最终12段scan聚合图/索引全部阅读，晋升/奖励两区间inspect无新缺陷；D01–D03全部独立关闭。

仅在R完整签收并由M只读复核原档后，分别将MW-058、MW-027由review写回done；未批量修改历史工单。最终数据库63项定义检查missing/changed/dangling均为空，原始写入前后/最终回读保留`client/Library/GameCLI/ChapterThree/database/`及database-final-*文件。

|工单|实际结果与支持边界|
|---|---|
|MW-058|自然1→2，60220已领且金币≥1100才成功；只扣一次1100，保存2级，绝对等级任务观察和部署容量4→6。原成功页显示新等级与上一等级预告；关闭/重开/加载中退出清理。3级以明确规则夹具验证PassedBoss101003及2999/3000边界、真实扣3000、容量7和重启；不声称自然取得3级、通关101003或第五章|
|MW-027|R在最终03同一候选、同一自然60321存档，连续3037对话/60321手领→1升2/60325手领→再成功常规招募2次达到累计3/60327手领→真实101002首胜/60329手领→章4派发、HUD60432→完整Stop/Play。铁匠完成未领锁定、已领可达当前合法修复页；未修复/补材料，未执行第四章业务|

## 自然链与账本

输入为首两章自然检查点 `tools/chapter-two/acceptance/candidate04/fresh-final-01/third-chapter-boundary-preferences.json`，原字节SHA256 `636ce654f95e19e3d3ee5ac0c0f942cdfbbc80bf45fcb6e6fec76f92e73a6ba1`。实际加载后等级1、金币21200、81001为3、常规累计1、仅101001已通；不以当前用户已跳序进度拼章。

|实际操作|70001金币变化|70008晶钻变化|81001变化|83008变化|
|---|---:|---:|---:|---:|
|60321手领|+10|0|0|0|
|真实1→2|-1100|0|0|0|
|60325手领|0|+300|+1|0|
|两次成功常规招募|0|0|-2|0|
|60327手领|+100|0|0|0|
|101002真实首通|0|+100|+3|0|
|60329手领|+800|0|0|+3|
|本轮最终余额|21010|400|5|3|

最终村庄2级、招募累计3、101001/101002通关、四任务收据及合法阵容重启保持。任务奖励与首通分账，重复意图不再发奖；英雄个人钱包独立。每次手领等队列/实例0、奖励根子项回到基线2，再于原Play立即采Console。最终自然运行：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261205-181753-party-chapter3-natural/`。原始CLI、账本、分段Game View录制、聚合图/索引保留本地忽略目录；R按analyze-video scan后inspect疑点，不以视频代替业务数据。

## 依据、差异与实现

详见[实际方法/来源/工具机制](MECHANISMS.md)、[集中缺陷及关闭依据](DEFECTS.md)。原PlayerProxy条件/成功ack、UIGuildMainView、UIGuildUpgradeView与原FGUI组件逐项核对；目标复用HomeVillage Snapshot→Commit、passedStages、绝对进度、TaskCollection全Claimed/恢复派章及UISystem loadingMap/Unref/Destroy。仅源TaskChapter!D6由0→4，TaskCollection/TaskSystem运行时代码不变。

原晋升成功页以独立素材正式UGUI制作，10/10 Metadata绑定；原入场与独立旋转采用原生Animator，120Hz加原边界的确定性曲线近似，非FGUI字节相同声明。1080×1920、MatchWidth0，1920/2400及安全区真实交互，2160/2340快速几何；不逐像素精修。

新增RequiredBossConditionTextID仅恢复原条件名称，39行映射/37原句；3级为“霍尔山3.碎石坡通关”，成功3级后下一条件为“霍尔山4.林间岔路通关”。结构扩列复用已签schema-only helper并保留旧cell不变/备份/哈希，所有业务值经UnityCLI dry-run/write；导表与原数据/语言解析39/37校验通过。

保留已批准本地v3战斗、三候选招募/重复碎片和未知随机掉落裁剪，不改随机种子，不伪造自然链的归属、计数、余额、通关、到达或动画完成。不实施随机副本、税收、高级建筑、新卡池或完整第四章；39级配置存在不等于39级能力全部实现。

独立验收发现并退回D01构造参数名破坏JSON契约、D02迟到Sprite回调访问已销毁Image、D03条件仍显示raw ID，均集中修复后冻结新候选。候选01/02失败与工具失败原始记录不删除；最终C08使用候选03完整连续流程。

## 检查与存档保护

正式全项目代码检查policy `oathx-code/12`，规则SHA `b10a561f263ea04626872d863e123a62b394218ac9812cbd0c1803405dff6902`，151手写文件0error；7review由R人工分类，生成/第三方/包代码排除及静态局限保留。架构检查通过；Unity最终编译成功、原Play及停止Console错误0，以R最终证据为准。原始报告在`client/Library/GameCLI/ChapterThree/`的code-final-03、architecture-final-03、compile-final-03、console-final-03等文件。

源码漂移仍stale（559索引文件、196变化），未刷新基线。仅更新本批相关过期结论，非全源码审计。历史规范机械修正19文件有token/成员差异复核；D01证明名字也是序列化契约，已新增明确映射与真实程序集S01回归，不将token等价当成全部兼容性证明。

唯一用户原档保护：`client/Library/GameCLI/ChapterThree/20261205-164941-current-user-protection/protection.json`，双备份SHA256 `d4124b2ee1e19042762e967f25a19c1e400d325cdc50efd7725ea03028feac05`。开工Play实际状态、typed、完整native namespace、安全返登后typed及Stop后双备份均保留；完整namespace原始及最终实际SHA均为 `6ede5a08c8ae91cd074b812650d17ec0ce4b2904e3df4dba0845791da6bfbf46`。严格恢复该本批最新档，未使用12月4日或12月5日早期历史档。

R通过受保护Login-only Play的正式PlayerPrefs.SetString/GetString/Save恢复两个Unity保留session键，再以既有Restore/Fingerprint恢复业务缓存并Stop；未进入Home或执行其他业务，未仅从外部写registry。全部7项原生值与双备份精确一致，三业务键d412验证通过、typed缓存一致、无active backup、最终停止Console0。证据：`client/Library/GameCLI/ChapterThree/acceptance/final-user-namespace-restoration/summary.json`及运行`20261205-183215-party-final-session-cache-restore`。此后不再Play。

测试自然最终存档与用户原档分别保留；不以测试金币/招募进度覆盖用户进度。下一批从真实60432起点另行规划，不在本批执行第四章业务。
