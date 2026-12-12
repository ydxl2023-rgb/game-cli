## 2026-12-12 MW-068 首轮整体验收结束，集中修复中

当前已用 1/3。候选 5997de1c、执行工具 70ed0943、统一归还 b7bcb466、原始台账 197e9bc2。45 入口中 35 实跑，16 入口断言通过，19 未通过，10 启动前受阻。40 段 MP4 独立核完，原用户085013 全部精确恢复，归还后 A 已独立核对。功能分项 48 可复用、10 未通过、23 证据不足，详见 B tools/battle-system/acceptance/whole-81-readback-r01/MW068-81.md 及 whole-r01/ISSUES.md。统一处理产品结算、表现、必要工具及缺证。未最终签收，后继只复验失败和受影响条款。旧保护只作历史证据。

## 2026-12-12 用户最新直接指令 · MW-068 整体验收第 1 轮准备

“之前的局部验收不算整体验收。按照A的方式继续，所有剩余必验项整体验收、集中修复、整体复验，最多3轮。已通过且未受影响的不要重复验收，禁止逐功能点修复，直接推进。”

本条取代此前按三次局部候选推定额度耗尽的结论。局部历史、缺陷、运行时间和有效证据全保留。完整系统已完成整轮 0，当前第 1 轮准备，上限 3 轮。基线为 A 最终 ad384e07 / 8935 文件，尚无新运行租约。A 唯一合入、保护与冻结，独立 R 获明确整批交接后执行。按 81 条原要求逐项归并，未受影响证据复用。所有可执行项连续验收，普通问题同单收集，安全或证据阻断仅暂停受影响项，统一修复集成后只复验失败及受影响范围。功能、原过程 UI 动态及规范独立签收。原 MP4 直录不变。

---

# B：MW-068

状态：in_progress；配置、源码及首批原生资源已集成，独立真实链首批发现结算 UI 缺陷，正在修复；尚无完整系统三签。

工作区：`D:/sv_client/miniwow-parallel-battle-20261211/GameCLI/examples/unitys/miniwow`。

会话：`01a262dc-e82f-74c2-8ee4-08726fc0f560`；A会话 `01a262dc-c6e9-7532-b3b1-82d266d22aef` 已确认负责唯一集成及Unity协调。

共同基线：`0997cfe65296d008ec3d66201c5908da6b32d423`；B分支 `codex/miniwow-battle-20261211`，开工核查干净。没有提交、切换主分支、启动离线Unity或改工程身份。

工作包与实际分配：
- B主Agent：集结、资格/所有权、保存与结算、播放表现接入，维护交接及跟进实际集成。
- `battle_rules`：FightResolver/FightRuleSnapshot/FightReport与必要纯规则类型，研究并实现配置效果/Buff；旧v2/v3保持。
- `battle_closure`：192主线关卡引用闭包、原表精确行值、资源依赖和配置请求，仅写tools证据/脚本。
- `battle_acceptance`：独立R，准备完整功能/原过程UI/规范矩阵，禁止参与实现；冻结候选经A明确移交后实跑。

写入边界：业务与证据位于B工作区；主仓库仅本文件。共享HomeVillage/注册/Excel/场景由A语义合并。DeployHero/Tax、唯一英雄HP和装备快照继续沿既有聚合事务，无需等067全完成。

开发证据入口：B `tools/battle-system/`。规则与配置schema正协商；本轮文案保留370000～379999，实际查重由配置Agent执行。就绪补丁将登记文件、哈希、最小语义diff、源表Sheet/键/列/值和资源请求，当前尚无待合入补丁。

第一批配置请求已准备（不打断A早期R独占；待其明确归还后排队）：
- B `tools/battle-system/config/battle-source-plan.json`：`sheets{file,sheet,fields,rows}`，原连续101005～101012、Rule4、RoomPath、完整奖励列表与Skill/Effect/Buff/Play/Show配置；精确旧列不覆盖。`apply_source_plan.py`默认只读，只有A可执行`--apply`，复用正式`prepare_regions.apply_plan`。
- 同目录 `stage-source-request.json` / `stage-source-evidence.json` / `schema-contract.json` / `resource-request.json` 为行值、来源和资源最小请求。原192关169关有三项Reward，新增Rule奖励数组，旧两列保持v2/v3兼容。
- 原map14/10对应8连续代表内容；58怪物可按精确Model别名，50007～50012同原moster_59_chailangren。`battle_assets`正负责原网格/模型测量及最小原生资产安装器；model59 DisplayHeight须以其真实测量回填后才能正式应用该模型行。
- Battle规则/报告、状态播放及Buff原图标/详情在开发，当前不能运行Rule4或冻结为可验候选；表schema及资源输入可先审查准备。

当前独立R已建71项矩阵，0通过/71未验，仅完成只读来源核查与外置观察器准备。准备完成释放的槽位用于`battle_assets`，R后续复用原Agent独立实跑，未参与实现。

## early-01 可集成开发切片

入口 B `tools/battle-system/handoff/early-01.json`，SHA256 `225b11c36eb391fc0529372a03afef2e127dbc583d9e1d028ff7d2e6a8bd2ebd`。19份源码与8份作者输入均在B `client/Library/GameCLI/BattleSystem/handoff/early-01/source/` 留不可变副本；manifest含逐文件SHA及tracked最小patch（新文件按manifest复制、由正式Unity生成meta）。此切片用于尽早真实101005链，不是完整068签收。

- 正式配置封存最终版 `battle-source-plan.json` SHA `611d8ab8a111fb9e8765af5526cad3cc2465e1045793ba56abc8738e54c0ed0e`，替代此前0221版本。A已归档并开始1222行正式CLI apply；后续结算配置另delta，不改封存包。
- 规则5文件62项真实C#自检；旧4关×3血量输入逐JSON与共同基线一致。主Agent离线480份源码不可变诊断快照用实际151个Unity/框架程序集和WidgetGenerator编译0error；诊断引用有System.IO.Compression版本冲突warning，不能代正式Unity编译。表现12文件code/13零error，1个review仅Editor定位原生BuffIcons子树，运行时不按路径绑定。
- A正式编译后调用 `MiniwowBattleFoundationAssetsSetup.Install(true,true)` → `Install(false,true)`，early-01作者SHA `1a995059831d91b74c0d08651d0245d9f1bbbdeb7260fd65d3ae7b4bebc6b7bc`，仅几何/模型/挂点：原map14/10、64怪物映射与134实际hit_3，保持旧效果。不能用未经审核的全效果安装。
- 然后 `MiniwowBattleBuffSetup.Install(true)` → `Install(false)`：原血盾、ShowId图标/省略、详情页/正式Metadata、原Buff红绿及格挡/连击/反击图像。payload来源均由作者输入哈希核对，A只复制所需源与工具输入，主共享文件不整覆盖。
- 验证请求：原真实装备档→合法101005集结→规则4/format6完整播放→真实胜败/实际奖励→返回/重启，当前用户完整保护、原生namespace及typed双备份和同步录屏沿既有入口。先实际跑这条切片，再继续收口全部效果和新结算分支。

已识别待完：原Boss59与部分Buff需要源Uber程序35/36/152/158/180等，资源Agent正按原GLSL做独立新Shader，不改旧Shader/旧材质GUID。4.1完整固定/随机原结算范围已纳开发和R矩阵，当前正在另包实现真实分支/导航/统计/奖励；不把early通用结果当最终交付。独立R正只读复核v4规则，未取得Editor或签收。

早期验证请求：A排队核现自然101004赢战链兼容；新原配置切片一旦就绪，优先验证真实入口→集结→战报→播放→胜败→回城保存。B不操作Editor。完整主线机制/多队/波次/CD/效果/Buff/旧报兼容/恢复与共存回归全部通过才申请068 done。


## 正式导表与 EditMode 集成增量

A 已完成封存611d方案的1300正式CLI动作/1222行；B只读校验当前正式输出通过：14个触及Sheet所有实际XML源行逐字段相等、1222 proposal行相等、CommonText1402行别名/NumID/Language解析通过。证据 B `client/Library/GameCLI/BattleSystem/development/formal-export-base.json`；校验器 `tools/battle-system/config/verify_formal_export.py` SHA `790de6276ad7701490139a92a618ae5fd6ac28df5f8a81e52848dd177912977f`。既有CLI插行不更新dimension元数据，校验通过reset_dimensions扫描真实XML，不修改源表或忽略差异。旧规则空数组可导出null或[]，逐源数值仍严格核对。

资源作者最终版 `tools/battle-system/assets/delivery-manifest.json` SHA `2a177e7e89d545bd4a74cc5cf0fb5be96ff275907d3914567609457285f988b2`；作者93f2b632…，独立新Shader27d6bada…，保留旧GUID。EditMode通过`Library/GameCLI/BattleSystem/assets.request.json`显式geometry-plan/geometry-apply/full-plan/full-apply，响应assets.result.json，Stopped/idle专用。新Shader GPU与实跑仍待A，不能以离线审计代签。

Buff EditMode入口增量 `tools/battle-system/handoff/editmode-02.json` SHA `b162a6f6ca65d831c0ff2b51369a974c24724da91d8bd767803bd666c44e612d`，替代editmode-01且均不修改early-01。`buff-ui.request.json` operation plan/apply，响应buff-ui.result.json；仅Stopped/idle。18份根责任源码规范零error，2人工review已核为Editor原生定位及既有随机空事件返回Locked。新六表安装类与bytes为FightSkill/FightSkillEffect/FightBuff/FightModelSkill/FightBuffPlay/FightBuffShow；既有变化生成类/bytes与common/Excel走正式导出。

独立R已扩至81最终矩阵条款，当前仍未签收。规则首轮R01～R05及随后R06～R10已修并独立复验；扩查原147暴击触发时点R11仍在修复，Rule4实跑继续hold。原失败证据保留，不把开发自检视作验收。完整固定/随机原结算、原始返回/再试/下一步导航与真实经济快照另delta开发，未混入本批配置。


## 完整结算与通用投射物就绪

A已正式compile-r02通过（Console0error），64模型/134hit挂点、map10/14、Buff24原图/详情/Metadata plan/apply成功；旧GUID保留。4.1完整结算UI/原生作者包`config/settlement-delivery-manifest.json` SHA f75382f5a42389d8c7eee1ef277ba27a27665e75c250c935b3248f9f84143fbb；新表9c60…690正式CLI完成。原TaskGuide8000006.NextID=-1被提案规范成0，现以A单独68d234aa…修正plan恢复原值（不放宽验、不改封存）。严格验证器当前SHA03c55713a824bcf31052f0b401f3abe979cc3e9e2a086919e382706b387cf1c9；三plan正式导出18sheet/1903提案行及全部真实源字段、EnumDefine/生成常量/语言通过，报告B formal-export-settlement.json SHAaf9585338858151d51c69c1d785b6d5d74873922eab0bc4cac9c8b5f01a58991。

根聚合/导航7文件`handoff/settlement-core-01.json` SHA800ba7b3cca4fcb386e3b1416ddc5ddb4fcad340fe2b2a8f3f29ef03a35c5c24，20KB最小补丁。Home两共享文件A语义合并；独立R已复核原调用/实际RuntimeManager及TbGuideTask链，实际待验。

规则fix03/selector01原冻结独立R分别13/13、16/16绿，已报数值缺陷离线关闭，原失败留存。但R/开发实际差集发现必要Curve/Scatter/Team/multiFire机制未实现，已继续补齐，不把所有未铺Play当未来英雄：当前14关24必需Play零缺，192主线190个Play有160未铺源内容；独立资源/字段机制差集清楚列出，不声称全部192资源已导入。

投射源表`config/projectile-source-delta.json` SHAc2ab96ee1d4a59e3ed052e8919535fb48b08b907c59d6fd1119f66481570179c：FightProjectile60行×21原字段、随机2行新v4/map11，已交A可正式apply；旧FightPlay不扩列保旧JSON。代码`handoff/projectile-code-01.json` SHA36d9a5fca04b737a6c5c80811aea7df97adf8ecf99f5feda87cf24d84e39aa00，9个B独占源码含累计fix03/selector01与表现元数据，494源/151refs编译0、87规则/12旧JSON、24实际Unity程序集几何、9文件规范零issues；R正在对新冻结hash独立复核，不能套旧绿。资产作者另包追加原散射粒子/TrailRenderer和map11绑定；新随机在正式表/代码/作者齐前不跑。

B最终81项仍未签收，无B Unity操作/最终三签。A持Editor，B R准备现有入口/完整namespace保护与合法fixed/random及声明播放专项runner；正式候选由A明确冻结移交。合法全绿装备与固定阵位研究可预算5～9赢2路，但非自然签收；不送数值、不补通关、不挑seed，后续实际前置沿正常制造/购买/阵位。

## 独立真实链首批与当前修复队列

2026-12-11，A 已正式制作投射物、原 Trail/Animator、完整 8 页结算及 UIFight Metadata；fix03 解决保存后 Rows 根名绑定。冻结候选 8870 项 manifest `3298083a4cd44444d2cfff1d87c0337fd63de617e8c71f0a4dd769ad6d8b7499`，B 独立 R 取得并已明确归还 `R-exclusive-battle-legal-chains-r01`。R 期间主写暂停；现 A 恢复唯一 Unity，B 仍不开离线 Unity。

- 固定 101005：合法输入 57e7…，实际 v4/format6、99 动作、三队 2 胜，实际奖励 83008×1、70008×100；HP 账本、返回清场、完整重启和收据通过。独立媒体另确认 `MEDIA-FIXED-01`：实际 finalReturnButton 高度 0、文字在屏外，脚本射线返回不能代签玩家可见返回，因此完整 UI 链未通过。
- 随机 201001：合法 86ca… / Available event5081…，实际 v4/2 倍速、70 动作、原 Curve30044 三次，真实 gross455/net360/tax95 守恒。`O-R01` 确认真实 3 队的 visibility 未赋值，fadingParts/visibility 保存为 null，Bind 失败后 VM 解绑，入口动画另持续空引用。背景返回和完整 UI 链未通过；不将其解释成纯观察器问题。
- 本轮最新保护 044430Z：typed 与完整 native7 精确恢复，三组镜像逐字相同、canonical `9efc1a2ddad11f445a1be2fe989562ec0609e4c70ffcecaf5e7bf149b937a8ed`，Stopped/noBackup、8870 候选零漂移。独立归还证据 B `acceptance/LEASE-RETURN-LEGAL-R01.json`，原失败 Console、视频和报告均保留。
- `battle_closure` 正负责两项真实 UI 故障的独立 fix05：原生保存前/后及 Metadata 后自定义引用检查、原按钮几何与运行时布局；不加 nullguard 跳过原动画。已就绪 fix04 SHA255092d2…仅清理本次作者拥有的异常临时根，不扫描用户场景。
- Buff 已挂接一次性粒子修复：`handoff/buff-particle-lifecycle-01.json` SHA2144d07a…；原 OnDestroy 仅回收 loop，非 loop 由既有 liveEffects 自然结束。新增属性格式单独 `buff-particle-format-03.json` SHA981ac673…，最终 LaneEffects `2d5cc61f…`。**撤回 02 的延迟 Attach 推论，不合入**；实际目标 DOTween 反编译不支持该推论，原 DLL 未恢复，当前 11 BuffPlay Delay 全为 0。取舍单 `buff-particle-lifecycle-final.json` SHAb62c534f…及独立源审均保留。
- Shader 新 56 程序的源审与原 GLSL 硬件编译已准备，仍须独立 GPU 像素/实际 PS 流/视口验收。`shader-native-fix02` SHA f002aa17… 只增加完整流诊断，不更改 Shader 或旧断言；A 下一批执行。其源码独立通过不代表原生 UV 或像素签收。
- 用户已明确回复：**“允许隔离夹具，自然前置保留未通过”**。仅指 101007/101012 以声明、隔离进度及奖励的原配置夹具验证机制和表现；自然入口前置单列未通过，不补通关、不送数值、不挑 seed。B `SCOPE-DECISION-20261211.md` SHA429be365…记录原问题及原话；其他完整范围继续。

规则累计独立复验 R18 为 18/18；最终 81 条款仍按功能、原过程/UI 动态、规范分别签，不能用规则或资源制作替代完整系统验收。独立 R 正准备修复后复验与高阶声明夹具；A 安排其后续完整建筑动态批。无 Git 提交、推送或发布。

## 06:46Z 后续集成与完整验收准备

A 独立 R 已于 2026-12-11 06:46:39 UTC 明确归还 `R-exclusive-building-complete-dynamic-r01`：052345Z 原档 exact、8874 候选零漂移、Stopped/noBackup。当前 A 重新持有唯一主工程/Unity，B 恢复仅本 STATUS-B 主写；其余交付仍只在 B 离线区。B 不操作第二个 Unity，不把 A 十子批代作 MW-068 完整验收。

- 两个结果 UI 原故障的 fix05 已正式制作/验证：8 页真实自定义引用、保存/重载/两 Metadata 边界、12 个非空布局分支和18项正式检查通过。固定按钮用 LayoutElement.ignoreLayout 退出旧垂直布局，随机组用 Unity 对象 bool 判空正确创建 CanvasGroup。两 P1/O-R01 的动态失败仍保留，须新冻结候选重跑两条合法链和 fresh 媒体批次。
- 排队源码：Native Shader03 `fcf61ba0…`（原 Vector 模块初始化，保原 UV 断言，另真实 PS GPU witness）；GPU 时间修 `0fed20eb…`（CPU/GPU 各自保存/恢复）；验证器07 `06d59437…`（8页/12布局/4精确正负例）；晕眩表现 `64a7d690…`（只 Freeze PlayType 暂停动画）；Item70047 两图导入队列 `bf70673b…`（精确 request `db7582f1…`，preview/import-only、不重制8页）。这些新 Native 操作尚未执行，不把源码或离线编译计入实际通过。
- 新共享 Sprite 修复最终包 `handoff/sprite-pending-02/manifest.json` SHA `2ca82a79373dd3bfe5812ab359108b7cf175cff36d7e842fac4f91709dcbd3be`。仅现 SyncSprite 与 UIResourceManager.Shutdown 清理钩子，等待时清旧图/隐藏、真实成功启用，UnSync/复用/同路径合并/会话退出不允许旧图回写。首版被独立源审退回 Shutdown pending 残留，原失败封件保留、不能安装。第二版9包源/101实际引用编译0、25受控断言与独立源审 `85160098…` 通过；96绑定/36预制/5初始disabled消费者已逐项核，7射线目标、首次冷开部署与共享物品/服务 UI 实际回归未验，禁止预热伪过。
- 原闭包独立复算进一步确认：192关→384组→1536怪物，加57英雄推荐/委托技能，共206技能/267效果/213Buff，实际11类直接效果；Execute三效果/21公会龙与此闭包交集为空。C03是12种已见效果逐项判是否必要，不是本轮必须另做公会Boss。`handoff/execute-scope-01.json` SHA `c78933ebbd7baf115c4bc7b594405153159ca59f2151a52e17fb82e7e55b211c` 清除未经证实的 HP 阈值/反推伤害分支，保原ID25并在副作用前拒绝域外配置；Mechanics `666ce9c3…`、enum `7230a7f9…`。125开发检查含旧12完整JSON、8当前v4前后完整JSON和6明确拒绝通过；独立新源复核待完。原 support-layers 的70304注记应为实际70302，旧封件不改，后续勘误留证。
- 独立 runtime 静态首块 `acceptance/runtime-source-review/SOURCE-REVIEW.md` SHA `c075030587952c7e3782865bbcda2452769a6b0f3652e5c32b54ae72f9bdd03d` 核冻结/旧v3/v2/Hunting/旧报nullable和206/267/213逐原数值字段；完整Buff形状第二块继续。type52原所有友方与实现排除owner的差异已退最小规则修复，沿原OnAction/触发字段，不教新技能或扩内容，待独立增量封存。
- B R 已准备真实 PlayerLoop 同帧 probe/page/pointer/trace（参考A已签窄入口机制但保独立DLL）、7/12 full-stage及单Boss隔离、旧v3报告重播、Curve/Scatter/持续粒子、Buff/盾/Freeze/真实Spine轨道中断、结算分支/统计工具。离线编译与 wiring 不是 Native；当前81条款尚未签收。共存复用先对照 A551/raw/source-impact，不全重066，下一冻结候选仍需实际差异核验。
- 新 A 自然村落3档 `fd35bfda…` 实际只拥有6人（初始125+recruit五人），证明 capacity7/新增空位，不冒称已拥有7人；真7人满额另沿57e7合法7拥有者档，不拼接角色。绿色201002的真实未付预览观测已找到，R正在核同次任务保存谱系，未将非原字节重建数据冒称原样 checkpoint。

最终需新共存候选、最新保护、明确 B R 租约、完整功能/原过程UI动态/规范三签；7/12自然前置继续单列未通过，用户允许的隔离机制/表现范围不缩其他81条款。

Type52增量现已就绪：`handoff/type52-owner-01.json` SHA `c4ef2af259e3fab17a65e64b97c9ac5505b025401b4eb64da9ebd03e7392aca6`；唯一 Mechanics `666ce9c3…`→`2c3fc73330d8ccf07f996e3754738f38789de00ea666663132067983b40974aa`，仅去掉所有友方效果的施法者过滤。132开发检查含7条真实原技能/Buff链，旧12战报和8个actual v4报告不变；独立 R20 的原18项及 owner52 链已通过，最终候选仍待正式集成。原 Execute 包保持不变。

新 `RULE-R17/P1` 已由 R20 在该不可变源独立确认：145 原两来源盾100/200，删第一后仍有Shield200，护甲Bonus却4000→0且战报错误移除145010202。raw `rules-semantic-r20-source-buff-dependency/independent-results-R.json` SHA `3f0417f6e2868bf0528bca63bce0c0e32bee42fccdfe0808d307c07e2b3e7156`。原Finish9只有cfgId、无source，当前已声明来源独立策略下需在最后同cfgId有效实例消失后才结束依赖；已退开发最小修，源审亦复核该实际失败，不能套旧18绿。尚无新修复通过声明。

R17 修复交接已 ready：`handoff/multisource-finish9-01.json` SHA `70748bc7b0b33075676a44c2d3ee77ee11ace2724506fe3d37b5f0e5bed1e1ba`，最终 Mechanics `ef566379ee1045f82aee5606d9a2a36d1d7a8a3a2a43ea7708b3fd14c0956ffc`；原实例移除记录保留，只在同owner仍有同cfgId有效实例时延后cfgId级Finish9。最小after-type52补丁与after-impact02累计补丁（包含前两个修正）均封存，enum仍Execute包7230a7。142开发检查、旧12与8actualv4 JSON保持及规范检查通过；独立新源复验待结果，原R20失败和各旧包保持不变。

独立复验已实际返回：R21 原20/20通过，R另选150010203/10015多来源边界后 R22 共21/21通过（未运行开发10断言替签）。145第一盾退仍Shield200/Armor4000、最后退0；150第一来源退203仍1、最后退0，故RULE-R17纯规则修复关闭。type52 owner/livefriend/dead分支与10015→203也已由R独立验证；原R20失败保留。此结果仅该不可变数值源，不替Unity播放/UI、全213条件组合或最终三签。


## 2026-12-11 repaired UI / cold batch r02: returned with actual statistic defects

A lease `R-exclusive-battle-repaired-ui-cold-r02` was explicitly returned by B independent R. Candidate a9935e5ee824720de62478508d2e35735b4d748f4f12eda2c2c4afea2310fd94 / 8894 files remained unchanged. Latest restoration source was exclusively `HospitalSystem/20261211-083112Z-current-user-protected/protection.json` (1ab0155af169b5c93f3182cb83af0aabbc013ab97dc9eacfcbb9ded7a1183f1d). Full native7 / typed3 / paired mirrors were exact, canonical 9efc1a2d…, Stopped/unpaused/no transition/no backup. A has acknowledged return and resumed sole integration/Unity ownership.

Cold Heroes used actual fd35 six-owned village3 input, not seven owners. Functional sampling found no enabled-null bound body/half images; original deployment remained unchanged. Fresh independent media passed the actual clip scope: two opens/two closes = one reopen, two Tank/All filter rounds; six subjects/portraits visible and no sustained white rectangle. Cold report 8729af83… in B acceptance/media-repaired-battle-r02.

The two pre-battle fixed attempts were external-tool refusals (obsolete hidden Home.MapClick shim, then a real map transparent hit face whose visible source image is a sibling). No attempts were manufactured. New R41 tools were separately frozen (7df033a9… / 67 files; Python and DLL lineage included). Independent tool source review 98f5700c… permits only this frozen candidate's two map controls and same-component serialized graphics, preserving ordinary pointer/visibility/frame/top-handler guards. Source GUID/fileID plus unique path/type mapping is not a claim of runtime prefab correspondence.

Actual fixed101005 run `20261211-170511-party-MW068-fixed-101005`, attempt 222f9870ecf94f3e80c1a56e1c4ac8f6, entered via real401 map/card/gather/depart and produced v4/format6, wins2. It reached result and three statistic tabs, then failed on actual product resources: 16 load errors for naked statistic bar paths; invisible close icon caused correct pointer refusal. No actual statistic close, return or full restart; random and remaining declared cases were not executed. Closed video cc409ed5… / capture196aeef8… remains failed-scope evidence. Fresh media report FIXED56a90b71… / COMBINED401589e0… confirms MEDIA-R02-FIXED-01 P1 invisible close, MEDIA-R02-FIXED-02 P2 missing faces and nonzero fills. The result's blue return button and MVPs are visible at100.8s; this is not navigation approval. B closure owns the minimum source/catalog/author repair and checks both shared mask consumers and random statistic/status references.

Queued after this candidate, never mixed into its acceptance: configuration/DTO bde4e52a… -> revival runtime01 612c67bc… + additive runtime02 4a606386…; narrow original-particle mapping76206084…. Cumulative independent source review acaab3be… supersedes the original01 complete-source statement (explicit HOLD retained). Pure compatibility manifest fea02ec2… passed142 checks including12 old canonical full JSON and8 strict full-v4 comparisons. Native revival timing, owner following, speed and teardown remain unverified. Sampler diagnostics02 e45b8f92… is independently source-testable bbeca3e6…; actual resource/sampler association and56-program pixels remain unverified, and leftover sampler9 is not accepted.

Normal namespace restoration success does not approve the inherited Dungeon Stopped exception branch, which still contains Play-only calls. A is preparing a separately reviewed stopped-safe wrapper; no Hospital generic write-restore API is claimed. Full06881 and the three final signatures remain incomplete. Natural prerequisites101007/101012 remain unpassed under the user's approved isolated-fixture boundary.


## R03 两合法链功能完成、归还与随机原过程修复

独立 R 已明确归还 `R-exclusive-battle-statistics-repaired-r03`，A 恢复唯一 Main/Unity。候选 `ef2d057a522e13d44c5c1236721be1f7164f4f8df9292ae1a69b21c278c332de` / 8920；最终 Main `client/Library/GameCLI/BattleSystem/acceptance/statistics-repaired-safe-r03/R03-final-restoration-exact.json` SHA `99fd1bd20ec52240fe7d2c5c5c79a942f2e170c30bd4d8068b951d0e34e4bdbc`。唯一111032用户原档 native7/typed3/三组镜像及四run fingerprint exact、候选及144/159工具零漂移、Stopped/unpaused/noTransition/noBackup/Console0。后续须沿111032或更新保护，不能恢复旧100057/083112。

固定194734 / attempt67bd395b3ab2452ea959dede28ddf37a、随机195956均实际完成原入口/集结/战斗/各自结算/三统计tab/可见关闭与返回/完整StopPlay，重启同场次与收据、Console0。固定fresh媒体报告 `media-statistics-repaired-r03/REPORT-FIXED-SECOND.md` SHA84a3fce8…签本case连续可见流程；随机最新closed片d425aa65…已由同fresh媒体检查，三统计/关闭/Loading/回城可见，最终追加报告待封。首fixed几何失败、首random精确按钮名工具超时均保原件；新namefix包3ed54c…/独立源审ab101e7c…/A接续handoff1edd…/159runtime77bdd…独立封存，旧6d/71f6不改。

随机原过程P2仍开放：原合法半透明bg之后透出固定Overview/TeamsLayout三大头像/卡层，原DungeonProxy按fixBoss互斥开页。B根窄修 `handoff/random-overview-visibility-01/manifest.json` SHA `24b0a328a39f76b06d32b6a1f02cbdbfdfc66657ea8543b7e3f9e4587bfb2480`，唯一UIFight.ShowResult赋值改为 `overview.SetActive(report.mode != FightMode.Random)`；Main基线4c43748e…→payload c3dec59c…，不改bg透明度、字段、资源或经济。原随机/统计页在独立BattlePassage sibling，固定分支仍true。正式编译/实际层级/随机入场与统计返回动态影响复验待A排；源码包不是独立UI通过。

实际Shader范围按用户最新要求限本轮used闭包，全56/204不作前置。独立审计 `acceptance/used-shader-closure-r01/USED-SHADER-CLOSURE-REVIEW.md` SHAddd1d146…确认4room125材质14原程序，与GPU14失败集交集空，新56Shader当前无材质消费者，原34通过/14失败保持未用未来验证。必要缺口窄包 `assets/buff-catalog-fix01/delivery-manifest.json` SHA `e24d9e3abe46f08bcbfc1168c5218ba287a37d8367acc6257e957f16a743423b`：Foundation69dd…→07e6528…沿既有queue仅补10/14各11 Buff目录并四房间保存重载/其它字段及GUID守恒，独立program180六实际材质同步编译，未新建GPU捕获或框架。Native尚待A；不能用69编译替180或数值代Buff动态。

两子Agent在正式归还后遇usage limit，部分最终矩阵文字与随机最小修源报告未收尾；原raw与exact完整已封，B根接管上述窄修交接。最终81/所有适用分支/隔离7与12/共存/完整三签仍未满足，MW068不置done。用户批准7/12隔离，真实自然前置仍未通过。无Git提交推送发布或第三系统。


## first15-r04 工具前置阻断与正式归还

B独立R已正式归还 `R-exclusive-battle-settlement-first15-r04`。本批候选66fff189…/8928，唯一保护131449/e1cd75…；首S-F01在真实正常Return至Login且Runtime.instances=[]后，被外置BeginPrepared的HomeEntity.IsInitialized守卫错误拒绝，无结算显示/branch签，其余14项未跑。不判产品缺陷。HomeEntity.IsInitialized仅说明配置缓存state存在，HomeSystem卸载销毁HomeRuntime而保留缓存；工具应检查真实登录及运行/卸载中的经济Runtime边界，不能单删安全条件。

独立归还 `acceptance/settlement-first15-r04-failed-tool/LEASE-RETURN-R04.json` SHAd784cabec68b1339e6cbfdd9386939a9ea500d016be8bb729c84bf0601780cf9；manifest779537a8…；131449 full7/typed3/全部镜像与fingerprint exact、8928及1949运行工具/refs/snapshots零drift、Stopped/unpaused/noTransition/noBackup/Console0。11.466秒启动拒绝闭片1a125345…保，fresh媒体仅核失败边界不签结算。A接回唯一主工程/Unity，B只此STATUS写；后续保护以A新捕获为准，旧131449不覆盖后继新保护。

有限31工具包da878…/独立源审1822…以及first15精确队列e3c3122…全部原封不改。新工具作者正独立copy11桥与原compiler，仅修实际Login/停止Runtime guard并绑定新sourceGraph，待另一人源审和A新授权；不改产品、原11桥或原封件，不借已归还旧lease。

安全区补项f84aad86…独立审查384caefd…为部分通过：zero/tie两项source-ready，viewport两项HOLD（声明safe未传新版Random/Statistics各自BattleSettlementViewport）。根准备的最小生产方法提取 `handoff/settlement-viewport-apply-02/manifest.json` SHA1259a13cfbf53a9c55f2c0779b94c784a670598aed9d8ddf9d1be7b3f1424641 已获独立SOURCEPASS55cbb102…：正常LateUpdate仍用Screen.safeArea，原计算体原封移入Apply(Rect physicalSafe)，无新状态/字段/provider/资源；CodeVerify无issues。待A归还后合/编译，后续owned-clone工具须调用本算法并精确恢复自动更新，不能复制公式凑通过或声称真实OSsafe被改。

纯源码复用另封：C01/C03/C04/C06/C08可source-pass；C06独立19sheet/2209原生dryapply对真实XML到输出/安装/生成枚举语言严格核。Q01/Q02当前318手写+64生成/382覆盖及9人工review真实审查通过。各追加封件保留，不扩大为完整81/三签；真实Again/Next、共享Sprite/旧报/投射/复活与长safe等仍按缺口推进。现Normal候选原4项缺映射不能代表总体；全25已装映射求交有其它真实Normal见证可复用，不新增未来资源凑测试。

## 2026-12-12 第 2 整轮集中验收归还

用户已明确旧局部不占整体轮次。本系统已用 2/3 整轮，A 已接回唯一主工程和 Unity。第 1 轮 5997de1c 有 45 个入口，16 项通过、19 项实跑未通过、10 项工具前置受阻。第 2 轮 518cc153 已按序实跑 38 项各一次，33 项入口通过，12、21、31、32、37 未过。41 段原片已独立审完。已停止，无活动备份，111049 原档全 7 值、业务 3 值、镜像及候选与工具并集 9760 文件精确。后续仅以 A 新捕获的保护为准。

第 2 轮证据在主 client/Library/GameCLI/BattleSystem/acceptance/whole-r02 的 WHOLE-R02-EXECUTION-LEDGER.json 与 LEASE-RETURN-WHOLE-R02.json。B tools/battle-system/acceptance 中 whole-r02-results/REPORT-R.md、media-whole-r02/RESULTS.md、whole-r02/ISSUES.md 与 whole-r01/ROUND.md 记录结论、集中缺陷与复用依据。产品集中处理标题、过波和结束遮挡、Buff 顺序。工具集中处理提前关闭时间窗、末行、旧动作回调与首败对话路径。仅失败和受影响代表进入末轮，保留 7 和 12 隔离证据，自然前置未通过。无整体验收完成声明。

## 2026-12-12 最终交接 · MW-068 独立总判通过

B 会话 01a262dc-e82f-74c2-8ee4-08726fc0f560。整轮 3/3 已结束，不再追加。主工程最终候选 481aa40376e80cca2411ce40ada2dc8724d752ed80e20a99e057c49917355a80。第 3 轮只修订了四个显示源和外层 UIFight 六个原生引用，末轮 7 个入口各一次全部通过，闭片 10 段。A 复核 ROOT-RETURN-READBACK.json cb6cd3f2，最后保护 131623Z 已逐值恢复，停止、无备份，9745 项零漂移，Unity 已明确归还。后续不得拿该历史保护覆盖新用户档。

B 工作区 D:/sv_client/miniwow-parallel-battle-20261211/GameCLI/examples/unitys/miniwow/tools/battle-system/acceptance/

- whole-r03/DELIVERY.md 与 FINAL-EVIDENCE-INDEX.json，75 份原件索引 SHA256 19a05d43759217c9ff54acd0bcd5abbee1f9751bb76eeda60ab907a030c68029
- whole-81-readback-r03/MW068-81.md 8850d8ca，JSON 0c5c4d6e。44 项复用、34 项含末轮复核、3 项按范围说明通过。独立功能 FUNCTION-PASS.json b91a8257，原过程 UI 动态 media-whole-r03/RESULTS.md 67c54767，规范 whole-fix02-code-review/Q-R03-PASS.json 17db3e81
- C05、S02 按用户允许的原配置隔离高关核验，101007 和 101012 自然前置未通过。S13 按实际可发生的 89、91、92 计，112 的四个正向观察未实现，地区品质条件归后续 MW-046。首次失败历史、区域展示与旧回调均有声明。2 倍速未直接见末路失败章，主城 NPC 两帧文字溢出约 77ms 和短转场白帧已保留，未阻断本轮业务。未扩大未使用 Shader 范围。
- 工单状态由唯一主写 A 更新。保留全部历史记录；无 Git 提交、推送、发布或后续系统启动。
