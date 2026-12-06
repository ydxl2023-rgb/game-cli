# 第二章首抽自动上阵：R独立专项验收

2026-12-05。**AD01–AD07：7/7通过，失败0、未完成0。功能、UI和代码规范分别通过。** R未参与产品实现；只创建外部验收观察器、复用runner并维护验收报告。没有修改产品、配置、Assets、数据库done或Git历史。本结论仅签收本次首抽自动上阵修复，不重签完整第二章、第三章或战斗公式。

候选：`client/Library/GameCLI/RecruitAutoDeploy/candidate-01/manifest.json`，SHA256 `8968d1a4b213fbc8a43b510a94cc9d69d67957c6151fb6e0269eca174a34ad4d`。6172项最终无漂移；与此前候选03只有 `HomeVillageEntity.cs` 的13行变化，6171项未变。冻结工具的历史章三scope文字不扩大本专项范围。

自然输入：`tools/chapter-two/acceptance/candidate04/fresh-final-01/first-call-unpaid-preferences.json`，SHA256 `52f1093fbd323096d222ebf5514e621dac7badeacc7505a12a04b395a73ad267`。保留的真实二章首抽前检查点，章2/60219 Active、常规次数0、81001哨4、owned125/129/133、deployment null。原字节加载，不设置随机种子、不注入归属、余额、任务、到达或动画完成。

下表中的N是 `client/Library/GameCLI/MultiPartyBattle/acceptance/20261205-193230-party-recruit-auto-deploy-independent`；D是同目录 `20261205-193742-party-recruit-auto-deploy-independent-detached-only`。原始JSON、CLI逐调用日志、截图、媒体均保留在Library，汇总索引为 `client/Library/GameCLI/RecruitAutoDeploy/acceptance/summary.json`。

|用例|结论与实际证据|
|---|---|
|AD01 真实首抽即时事务|通过。N/`AD01-before-first-call.json`、`AD01-first-call-before-result-ack.json`、`AD01-first-call-ledger.json`：真实导航、原对话/招募页射线点击DrawClick后，哨4→3、常规0→1、139新归属、唯一receipt及pending，与4人deployment在同一持久提交。结果尚未关闭即看到原125/129/133各lane1/2/3 slot0保持，新增139 lane1/slot1。存档JSON与Entity快照一致；不是确认结果后补写。|
|AD02 pending完整恢复与真实阵容|通过。N/`AD02-pending-full-stop-play.json`：自然动画结束、原Play Console0后未ack即完整Stop/Play；结果自动恢复，经济、归属、receipt、pending和4人部署逐字段保持。真实ResultCloseClick仅清展示。`AD02-actual-four-member-roster.json`、`AD02-actual-ready-gathering.json`：实际打开阵容、选择首关、点击Gather，4人自然到达；139模型ID139、actor实例/源Spine存在，冻结身份和HP对应同一成员。实际Back回城，未出发/未伪造战斗胜利。|
|AD03 重复与拒绝|通过。N/`AD03-live-duplicate-and-pending-refusal.json`：通过真实System重发同receipt，pending中拒绝且经济/归属/部署不变。D/`AD03-06-declared-detached-actual-aggregate-transactions.json`：余额0、前置Active未领、首抽保证英雄已拥有三组明确夹具均拒绝，完整before==after，包括随机流；全部7组重复receipt都拒绝。拒绝的直接意图不冒称真实指针点击。|
|AD04 满员|通过，明确规则夹具。D中的full组：声明已拥有127及合法4人阵容，首抽139仍正常扣1哨并拥有/pending/count1，原4人部署完整不变；不挤人、不超容量、不因自动部署失败回滚合法招募。|
|AD05 资格不足|通过，明确规则夹具。D中的ineligible组声明新139健康覆盖0；真实招募事务成功，资格检查拒绝自动部署，原deployment null保持，归属/费用/结果完整。此组不当作自然获得伤员的流程证据。|
|AD06 后续招募与玩家意图|通过。N/`AD06-actual-manual-remove139-pointer.json`、`AD06-manual139-down.json`、`AD06-manual-removal-after-full-stop-play.json`：真实下阵139，完整重启、重开招募及真实第二抽仍保持3人，无自动补回；第二抽为真实随机新143、费用/receipt正确。D repeat组首抽后手动执行原下阵事务，后续实际规则抽到重复139及新127，均不改变移除后的部署；重复碎片保持原数量，结果ack不补阵。未选择随机种子。|
|AD07 代码、生命周期与恢复|通过。正式policy12检查151手写文件、0error、7项旧review逐源SHA相同并保留人工结论；架构passed。实际候选程序集成功加载，首抽、恢复、阵容、集结、撤回、下阵、第二抽和detached真实事务均执行。自然首抽/恢复/第二抽动画自然结束后立即在原Play采Console0，集结取消、detached完成及最终Stop Console0。最终候选6172项无漂移，最新用户原档typed与完整native7值精确恢复，见下文。|

依据及差异：已读原 `HeroProxy.OnHeroUpdateNotice` / `OnHeroListUpdateNotice`（收到 `deployUpdateMeta.deployedList` 和metas才更新部署、发DeployHero）和 `RequestDeployHero` / `GetMaxDeployCount`，以及原 `tbglobal.AutoDeployedHeroes=6`。客户端静态证据没有原服务端自动选择算法，因此不能把6宣称为已证明的“前6个英雄自动上阵”规则。本修复只在成功首抽0→1且新英雄时尝试加入现部署。已核对目标 `RecruitEntity.Call`、`HomeVillageEntity.ExecuteRecruitCall/Snapshot/Commit`、`HeroCollectionEntity`构造/Restore/Destroy、`BattleDeploymentEntity.Capture/Execute/Validate/IsEligible`和实际目标 `XEntity.Destroy`；临时候选集合用finally成对Destroy，权威活集合在Commit后Restore。`RecruitSystem.OnCall`仍发既有HomeVillageChanged；结果确认仅清pending展示。原/目标哈希见 `client/Library/GameCLI/RecruitAutoDeploy/source-hashes.json`。

源码漂移仍stale（559索引、196变化），未刷新基线；没有把索引当全源码审查。继承既有费用、资格、容量、第一空槽及聚合事务机制，不复制阵容或增加并行状态。非法旧阵容不挤人也不修复，沿原拒绝结果保留；该支持边界经过源码核对，未新增专项夹具宣称运行覆盖。

规则夹具边界：D外部观察器从上述自然输入复制对象，显式更改声明的条件，并对独立 `HomeVillageEntity` 使用临时独立存储键执行真正事务。它不修改产品对象、配置或live数据；所有fixture各自Destroy并删除临时键。D最终 `livePreferenceUnchanged=true`、`liveEntityUnchanged=true`、`temporaryKeyAbsent=true`。全部accepted组的实际持久JSON文本与Entity重序列化文本严格相等；不使用epsilon或token摘要代替业务账本。外部观察器不在Assets，编译DLL SHA256 `af539ed4d98889b4c385f942dee41697d8ed165bcb382b7b7686017f45089d9a`。

UI与录像：沿用1080×1920、MatchWidth0。本补丁无UI/素材/动画/布局改动，既有端点/安全区适配证据按6171项精确不变复用，不重跑整套尺寸。三段真实录屏在 `client/Library/GameCLI/RecruitAutoDeploy/acceptance/media/`，逐段用analyze-video quick/ui-motion scan并阅读聚合图和txt索引；AD02的2.4–8.9秒另inspect，核对4人阵容、自然集结、Back和下阵。可见原抽卡轮转/结果恢复、139模型及真实输入正常；UI异步图片短暂加载后正常显示，不把首次未就绪帧当作最终展示。没有提取完整帧或逐像素精修。压缩聚合图用于过程判断，精确身份/HP/持久时点另由业务/射线记录佐证。

编译证据范围：Main正式CLI `compile --wait`于11:21:32.8522023Z返回ok、waited:true、isCompiling:false；11:21:49.9648295Z编译后Console错误0，原始响应保留在Main会话工具记录，没有专项磁盘文件。R未为补路径重复编译或再次Play；在冻结候选真实程序集完成上述全部运行并独立核对Console0。代码磁盘报告是 `client/Library/GameCLI/Verify/b04ebec5-f9a1-49b8-a7a7-c8a5bf505b7f/report.json`；架构及7项旧review精确SHA复用记录分别为 `client/Library/GameCLI/RecruitAutoDeploy/architecture.json` 和 `code-review-reuse.json`。

工具失败保留且不算产品缺陷：首轮192925在pending重启后误做世界导航，而产品已自动恢复结果页并正确锁世界输入，工具断言失败，原Play Console0；第二轮193230完整自然链已执行，但detached持久比对错误混用了 `JToken.FromObject` 的CLR数值表示与JSON Parse的数值表示，造成accepted组false阴性。改为相同JSON文本严格比较后，仅重跑独立detached组193742，7组通过；未改产品、判据、输入自然路径或候选，不重跑整章。193230自然路径证据和193742规则证据属于同一个冻结产品候选。两轮均已安全恢复最新原档，原始失败未删除。

本轮唯一保护：`client/Library/GameCLI/RecruitAutoDeploy/20261205-191902-current-user-protection/protection.json`。主档/镜像SHA256 `e8557aeb0be3425641d88467862e942d2428d8d8926904d2e3ff0ec636a28a25`。用户当时真实章2/60220 Completed、regular1、deployment null；**结束仍完整保持这个最新用户档，没有替用户补上阵或迁移旧状态**。每轮通过原Backup/Restore/Fingerprint校验typed业务；最终Login中用正式PlayerPrefs恢复原两个引擎session字符串、Save，再原Restore/Stop。最新完整namespace目标是同保护目录 `full-native-namespace-stopped.json`，文件SHA256 `71bbc5ada6bcfde8b8039e506d4f73b0f3cc529f365aa99c7ac7b1978055d444`。最终7值逐值完全相等，canonical JSON SHA256 `7a28b67e3b9e49c1ebcad551bb4ac348391957315a3be0f35fb7572d0a3d62c0`。最终只读再验见 `client/Library/GameCLI/RecruitAutoDeploy/acceptance/final-offline-integrity.json`；Unity保持Stop、无活动测试backup，之后不再Play。

支持范围止于第二章首抽。后续抽卡不自动补员，主动下阵不恢复；不迁移旧regular≥1存档，因为不能区分历史遗漏和玩家选择。没有自然101002/101003、完整章节、原服前6自动策略或Player构建的新验收结论。未改数据库done，未执行Git提交/推送/发布。
