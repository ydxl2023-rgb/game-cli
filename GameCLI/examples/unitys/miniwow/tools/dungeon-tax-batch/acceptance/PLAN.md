# 材料副本与税金批次：独立验收计划

2026-12-06，R。已接M明确移交的candidate04 Unity独占并执行独立自然新档；尚未签收完整能力或工单，未变更工单状态。用户已明确批准新五项本地规则；旧报告中“C 未批准”只记录历史候选边界，不作为本轮阻塞或重复询问依据。原准备阶段的not-run矩阵保留为判据，实际结果以本批REPORT/RUN-INDEX为准。

## 基线与职责

- 基线 HEAD：`4eee5f46c3b1438ba9f0938dac67cf5c868e773e`。候选05清单 `client/Library/GameCLI/MultiPartyBattle/next-capability-candidate-05/manifest.json` SHA256 `88cf811791cf0d308dedf3128b9e79ed94f515ff0ec810df18a150f4cbd7c197`。本轮 R 只读复核6225项 changed/missing均空，见 `baseline05-integrity.json`。此结果只对应准备时点，不覆盖随后合法实施变更。
- 最新定义与状态由 M 查询数据库；R不按本地种子、旧报告或子能力通过更改工单。061/028/029与031分别按完整定义判定。
- M单写公共存档/事件、Excel/生成物、正式资产并统一操作Unity；A/B给最小patch；R只查交付、准备工具和独立执行，不修产品缺陷。
- 等 M 给出最终候选、源表/导出/资源哈希、源方法依据、已知限制及新捕获保护目录，并明确移交独占后，R才操作目标 `D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow/client`。

## 判据与证据要求

每行当前状态均为 `incomplete / not-run`。正常链使用真实来源；边界夹具逐份保留origin、源状态和SHA，不证明自然章节或随机命中保证。至少两组不同事件/队伍/波次与税取整参数。真实运行依赖和物料不足记录实际缺口，不调seed、不重置挑成功、不加保底、不赠资源。

| ID | 操作/参数 | 必须观察的结果 | 原始证据 |
|---|---|---|---|
| N01 | 未领60432探索；真实领取60432后下一次真实探索完成 | 前者不生成；后者发现恰一201001，独立eventId/defId/status；不靠调计数模拟真实探索 | 手领前后typed、探索旅程/到达/完成、事件集合、地图真实点击、录像 |
| N02 | 同一待处理事件时继续探索；处理后再真实探索 | 未处理不重复生成，无本批自动到期；新实例可与旧同def/battleId分别结算和手领 | 两次发现来源/实例及收据、完整重启 |
| E01 | 原地图事件节点→入口→预览→部署 | 原位置/图标/入口预览90001；map_11/battle-9→rm5，五波无额外Boss；预览不扣号角，不承诺未知Drop | 真实射线、入口/部署截图、依赖GUID、视频与配置 |
| E02 | 两组2人/3人路线，冻结后换位、倍速、回看 | 原怪物池权重与Min/Max，混合波一精英其余普通；同attempt抽取/Gold/税率保持；模型/动作/血条身份一致 | 冻结report、实际Swap/速度前后、HP链、录像 |
| G01 | 足号角成功集结、重复提交 | 成功时仅扣1号角，费用与冻结场次/收据同次提交；集结独立计数，重复无第二费用/计数 | 提交前后完整聚合、费用收据、task观测 |
| G02 | 号角不足、提交前加载故障 | 拒绝且不扣、不集结、不创建权威结果；对象/相机/Runtime清理 | before/after、Console故障原栈、Runtime/房间资源基线 |
| G03 | 提交成功后取消/失败/完整重启 | 已扣号角不退；取消/中断无终局收益；重启不续播、不自动胜利、不重扣 | 同attempt费用/取消、typed和原生持久JSON、重启 |
| F01 | 两路或三路获胜的有效终局 | 总胜需至少两路，完成/任务/事件胜利状态与终局收据同次提交；不把预计算当已提交 | 三路终局、Runtime完成身份、实际持久化变更时点 |
| F02 | 总败但一路获胜；另真实全败 | 仅胜利路已击杀怪Gold分给该路全部冻结参战者，包括终局已倒地成员；总败不抹去该胜利路；失败路不发Gold | 击杀唯一实例重建、逐人gross/net/tax oracle、胜负与收据 |
| F03 | A结束→B→迟到A；重复结果/旧关闭/旧加载 | B的当前结果/Runtime不被A覆盖/关闭；A不重复收益、计数、费用或奖励 | A/B/event/attempt、迟到请求与拒绝、聚合前后 |
| L01 | 两组不同Gold/槽位/税率20/21/22%，包含除法余数 | 路总Gold仅计胜利路实际击杀实例一次；均分、余数按冻结槽位；每英雄税向下取整；gross=net+tax | 原Gold/五波配置、冻结slots/rate、逐人账本及聚合差分 |
| L02 | 冻结后村庄升级或当前配置变化 | 旧场仍按冻结税率/Gold结算；当前税页可显示当前村级税率，不能重算旧账 | 冻结/当前参数、旧场报告和最终收益 |
| T01 | 正常回村，英雄沿实际原TaxPoint1/2移动 | 到达前仅pendingTax；真实有效英雄到点后才转taxBalance，不能再次加net | 轨迹/导航目标/实际位置、pending→submitted账本、录像 |
| T02 | 途中Return/重启/重建显示；医院/旅店/回城竞争 | 不因显示重建/中断清掉待税；恢复后可真实交税；同英雄同税重复到达不重复提交 | before/途中/Return/重启/到点、原场景动作与税收据 |
| T03 | 税点到达与另一场收益/领取竞争 | 只提交当次有效待税，不吞后续待税、不将净收益重发；领取与交税各自原子一致 | 时序日志、逐人pending/submitted、余额/claim收据 |
| T04 | 原税入口→页面→报告→真实点击领取/重复/空态 | 玩家金币仅增加已交可领税，余额清零一次，TaxTime仅实际领取计数；无挂机伪造收入；报告归人/事件可追溯 | 真实射线、页面/报告、玩家与税账、奖励自然清理后同Play Console |
| R01 | 胜利事件独立手领，重复/重启/另一个同def事件 | 每event原20钻500玩家金币仅领一次；不混税余额/英雄钱包；失败不可领 | 事件状态/奖品/收据、玩家钱、税/英雄钱包不变量 |
| C01 | 随机201001与固定101003/4交替 | passedStages/固定首通与随机次数、集结次数、TaxTime独立；固定原首奖不重发 | 同档交替快照、收据、任务条件参数 |
| C02 | 旧v2/v3、format3/4/5真实持久JSON往返 | 原ID/HP/动作/首通/领奖/部署/拥有状态不丢；新增缺失字段按兼容默认恢复；旧报告不按当前波次重算 | 原档SHA、SerializeObject/Parse/Capture逐值比对；不以内存Single/Double误判 |
| C03 | 事件发现/费用后/终局后/交税后/领奖前后完整重启 | 不重复费用/Gold/税/奖励/计数；已提交业务保留；未提交不伪造完成；Runtime最终Stopped | 每一提交边界typed/native/report、Stop/Play、收据与清理 |
| U01 | 1080×1920 MatchWidth0；2400及代表安全区 | 地图、入口、部署、战斗、税页和奖品主要锚点/伸缩有效，关键内容完整，真实点击；2160/2340快速几何 | 实际GameView尺寸、safe area、顶层射线、分段录像 |
| U02 | 加载故障、加载中关闭/Return→新页→旧回调 | 沿UISystem loadingMap取消，旧加载不重建页、不访问销毁实体；新页仍正常，资源/监听/协程清理 | 外部单资源故障/延迟门控、原loader恢复、引用与Console |
| U03 | 每段奖励播放/队列自然结束 | 等queue/追踪实例自然归基线，原Play立即采Console，不靠重启抹除异常 | 逐帧状态/对象基线、同Play Console、视频scan/inspect |
| Q01 | 代码/架构/实际编译/Inspector/人工审查 | 各自独立保留结果，编译不代替业务/架构；静态范围限制和Inspector未见项不能假签 | 当前规则版本/SHA、原输出、差异review和Inspector证据 |
| NAT | 同一最终候选，真正新档连续前六章 | 原数组顺序、合法自然来源、所有手领/扣费、装备/部署/通关/计数互不混用；028/029/031各完整定义才通过 | 单次流程视频/typed/账本/来源链/最终task位置；不拼候选和夹具 |
| SAFE | 本次新捕获保护、双备份、完整恢复 | 结束正常Return→Runtime0/Login→持久化/恢复缓存→typed Restore/Fingerprint→Stop→完整native逐值相等，无active backup | 新时间戳保护及双hash、restoration-summary、Stopped状态 |

## 最小执行顺序

1. M尽早开发自测真实链；R离线准备期间不占Editor。M冻结后给候选manifest、源表/生成/资产hash与完整界面入口，不以M自测当独立通过。
2. R接独占先重新捕获当时用户状态和完整native，双备份hash，再核候选身份、实际帧推进/视口/后台/endpoint/入口/射线。保护输入与测试输入分别存储，历史1321/0857不可用作恢复源。
3. 新随机能力至少两组差异参数正常链；对已能到达的失败/取消/迟到/税点竞争/旧档边界批量执行，保持问题清单。边界夹具不证明来源，任何无关业务无需为小缺陷立即重跑。
4. 全部缺陷交M集中修复，冻结新候选，按影响复验；精确未变证据复用。尽早确认自然新档中有限哨子/实际号角/英雄138资金可达性。
5. 最终优先只安排一条真正新档、同最终候选连续前六章，同时满足028/029/031。第6名127只能真实招募或已有合法来源；第7名60753→30138→138初始钱包0，须真实部署参与副本取得本人net。若无法自然得到必需来源，记录确切阻塞，031不done。
6. 真材实料账本：10010微光10、60432/60437各铜30/微光15；缺铜24仅按原6011商品真实购买扣费。60543仅集结；升级3须真通101003并付3000；60754真实部署7，60540/60755装备6/7。事件奖、玩家金币、英雄钱包、铁匠待收、怪Gold、pendingTax、taxBalance、claim全部分账。
7. 结束自然清理与同Play Console后安全Return/恢复/Stop/逐值native核对，记录无active backup。候选完整性再次核对，归还独占。不会把用户新进度替换成测试续档。

## 历史复用与限制

上批 `tools/next-capability-batch/acceptance/RUN-INDEX.json` 收录33个run、39段scan，含产品失败、工具无效及partial，不能称“33项全通过”。复用以 `REPORT.md` 的A01–A06/B01–B08/D01–D04逐项结果和 `reuse-final-candidate05.json` 精确文件/方法依据为准。

保留：101003/4原首奖、真实升3/容量7、30138→138原初星/三目标/获得恢复、6/7观察、3036/3041、同Play新任务投影、旧报告/取消失败清理。新增差异触及其依赖才定向复验，不机械重做首三章专项、多人数33项或事务全套。NAT是一条新的验收要求，不能拿旧首三章专项拼接。

已有桌面Inspector目视因可信RPC模块目录边界 `incomplete`，未被原生Selection/Repaint/Metadata/GUID检查替代。若本轮环境仍同限制，保留未验证，不更改信任或绕过。

本批保留用户明确要求的“同Play新任务历史进度投影”。现TaskEntity接受绝对进度，随机胜利次数来自event.victories；第五章60437若已被真实历史胜次数投影为Completed，直接实际手领，不能为要求第二场擅加激活基线或任务ID特判，也不强耗自然档号角。两组随机事件/队伍/波次/税取整参数在独立能力专项覆盖，不与章节必需次数混淆。这是沿用本地既有机制的明确差异；原TaskProxy消费服务端TaskMeta，不能由此宣称已恢复原服务端lifetime计数算法。

录制使用已有GameView帧源、真实帧时间戳和原帧SHA；按地图/入口部署、战斗、回村纳税、税/事件领取分段。每片先analyze-video `scan -Depth quick -Mode ui-motion`，同批读timeline_atlases和txt索引，只inspect疑点；不预导全帧。分辨率正确时不重复SetResolution/AddCustomSize；domain更新后重读endpoint，不重试业务意图。工具失败保留，不计产品通过。

## 已核工具风险

- `protect_current_user.py`默认离线，只有`--capture --output <新Library目录>`会正常Return/Stop并捕获。它不会启动Play/载测试/写注册表；M应在任何测试前执行。
- `run_early.EarlyReview.call`拦截旧SetResolution，用`FixedBattleReviewObserver.ViewportEnvironment`验证实际1920并推进后台帧；旧`s2_runner.full_restart`本体仍会调用SetResolution，勿绕过新override裸用旧runner。
- `EarlyReview.restore_latest`从本次`--protection`同目录读`full-native-namespace-stopped.json`，恢复unity.player_session缓存并Save后调用既有finish/typed还原，最后比较整个namespace。新runner必须保持该顺序，不能只比较7个历史键或历史SHA；本次新增键也须逐值核验。
- 旧`build_evidence_index.py`硬编码上批candidate和日期筛选；本批另建索引，不能执行后覆盖上批报告/索引。

源码漂移检查为`stale`，559文件/196 changed；未刷新基线。详见`source-drift.json`与`MECHANISMS.md`。初次从产品目录错用四级相对路径的只读命令失败，随后改为三级路径成功，未进入Unity、未触及产品。
