# 2026-12-11 双系统协调

规则见[共同计划](../development-tasks/NEXT-PARALLEL-FOUNDATION-PLAN.md)。此文件由A维护；STATUS-A由A写，STATUS-B由B写。准备阶段没有启动开发或Unity操作。

- A：MW-067，建筑worktree，唯一主工程集成者。
- B：MW-068，战斗worktree，只提交最小补丁及精确配置请求。
- 唯一Unity：`D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow/client`。
- 2026-12-11 A/B已开工。当前Unity独占者为A主Agent；尚未启动本轮Editor操作或冻结候选，这不是对当前Editor状态的探测结果。
- 两线开工先登记会话标识、当前HEAD/差异、输入与接口。A读B就绪请求，写当前占用者/交接时间、冻结候选哈希及待办；R明确释放后才接下一请求，不超时抢占。
- 独立R持有期间A暂停主工程写入；离线worktree可继续。存档保护、正常停用/恢复结果与Editor状态一并交还。
- 集成记录追加每批来源/补丁/表单元格/资产来源、前后哈希、已验与需要复验项，不另建调度程序。

## 当前接口/队列

- A/B实际HEAD均为共同基线，离线worktree开工干净。主仓库规划差异保留。
- B聊天 `01a262dc-e82f-74c2-8ee4-08726fc0f560` 已联络；目前无就绪集成包。
- 继续使用唯一HomeVillage Snapshot/Commit、DeployHero/Tax、通关/区域/钱包/实际HP。A将为村落升级增加expectedLevel参数，现有读取契约保持。
- 业务开发 `building_logic` 只写A离线业务范围，主Agent负责UI/源表/资源及所有主工程合并；独立R尚未取得Unity。

## 2026-12-11 早期101004基线独占交接

- Unity独占权已明确移交 `/root/building_reviewer`，lease `R-exclusive-building-baseline-101004`，直到R明确归还。A暂停主工程代码/表/资产写入、导出与Unity操作；离线开发继续。
- R冻结当前主工程实际候选，执行原101004自然合法输入兼容链；该候选不冒称067最终交付。B知悉这一早期验证。
- 本轮最新保护：`client/Library/GameCLI/HospitalSystem/20261211-021426Z-current-user-protected/protection.json`。完整native7项，typed及镜像齐，canonical SHA256 `9efc1a2ddad11f445a1be2fe989562ec0609e4c70ffcecaf5e7bf149b937a8ed`。正常Return/Stopped前后零变化，备份路径沿用既有工具但时间和内容均为本次新捕获。
- 完整成长配置proposal已准备，尚未apply。等待R恢复原档并归还后进入正式Excel/生成/编译队列。

## 2026-12-11 R归还与正式配置队列

- R已明确归还 `R-exclusive-building-baseline-101004`，归还证据时间UTC 02:30:14.962。当前Unity由A主Agent独占。
- 基线7803文件SHA `0400fb896a87276a23f79014745722112f4fa9fb63060d0286dc5c5d9479a4b0` 无漂移；自然101004六成员、三路胜利、首奖83003×1/钻100、回城及完整Stop/Play通过。UI动态待单独媒体批次，非067最终签收。
- 原档7项恢复exact，canonical与021426Z保护相同，activeBackup=false，Stopped/unpaused/无转换。独立审计在 `client/Library/GameCLI/MultiPartyBattle/acceptance/20261211-102552-party-explore-early/independent-baseline-audit-R.json`。
- A正式源表先执行，B已就绪schema/行值紧随；B方案SHA `0221f8bf3f093f23709ac2e4529ad502cd06d93b440abf149c30c029c8af3f05`。表/资源可提前导入，但新Rule4待B代码切片才实跑，旧v2/v3保持。

## 2026-12-11 A/B正式导出与源码第一批

- A1702+B1300+修复3项CLI动作全部完成；A464建筑等级/39村落/126图纸及B14触及表/1222行严格逐源校验通过，旧15项Python配置验证全部通过。正式e2cs及安装日志：`client/Library/GameCLI/BuildingSystem/configuration/combined-export-r03.log`。
- CLI现有insert保留旧sheet dimension元数据，read_only流式读取会截断；实际XML新行完整。验证器使用reset_dimensions或完整读取，未跳过实际cell检查、未重写业务值。B源表封存使用611d版。
- 已原生导入A34份原始依赖/图纸；B107资源中57份原生导入、50份原字节复用。主既有同路径不同字节会拒绝，未覆盖旧meta/GUID。逐哈希与CLI原始响应位于各System/integration/native-imports目录。
- 源码第一批A25 tracked+19 new、B19 source已按最小patch与不可变payload合入；共享HomeVillage/注册/场景业务由A语义合并。集成前后hash与patch：`client/Library/GameCLI/BuildingSystem/integration/source-r01/manifest.json`。当前A持Unity，正式compile进行中，尚无067最终候选/签收。
- B EditMode作者采用editmode-02（b162a6f6…）与基础assets manifest2a177e7e…；先几何/UI，不运行Rule4，B独立R仍持续修trigger时点。完整4.1结算另delta。
- 原未建流程补充纠正：实际BuildingInteractiveModule中opBubble可见时隐藏传统Entrance；没有证据支持曾摘要推断的OnTriggerStay自动OpenBuilding路径。保留world原导航五币修复链与type3可调用契约，不造近身按钮，也不声称自然两条入口均可达。

## 早期建筑自然链独占移交

Unity正式移交 /root/building_reviewer，lease `R-exclusive-building-early-growth-r01`。A暂停全部主工程写入/Unity操作直至R明确归还。候选8412文件SHA `90318064875a5fb7cc86a1bd92e92250af853e7595cf78bdc666fb58731cc640`；清单 `client/Library/GameCLI/BuildingSystem/acceptance/early-growth-r01/manifest.json`。最新原档保护033513Z完整native7项/typed双镜像，canonical9efc1a2d…与本轮原用户一致。仅A自然链及隔离规则早期验证，不含B原生结算/投射待完部分，不冒称两系统最终三签。B已知悉独占边界，离线工作继续。

## R明确归还与第二批修复

独立R已明确归还R-exclusive-building-early-growth-r01；A恢复唯一Unity/主集成。自然同帧升级只3处diff：1114→14、60002由1→2、目标收据60002002；15项事务/持久化限定审计passed，自动探索真实新增草药按既有event与回执单列，未重演掩盖runner失败。五组隔离规则12+61+13+123+1共210项passed，live/typed/native与配置原引用/值逐组exact恢复，最终8412候选零drift、033513保护原7值exact、Stopped/noBackup。报告A acceptance/EARLY-GROWTH-R.md，主early-growth-r01/R-final-restoration-exact.json。

媒体确认厨房退出HUD缺席：新repair close在无确认页时仍广播false，间接令普通Inn占用HUD。已修只在实际widget存在时发关闭，Home按实际沉浸设施/确认页派生控件覆盖；待R实际复验。另多气泡是5个真实NoFood owner/单浮字的原可聚集表现，原几何/层级不隐藏；只将旅店speech挂点按原2.4m纠回。Growth原shader 1/2/24/122已精确移植，等待原生修与视觉复验。

B投射源表60行及两随机Rule已正式83动作完成，四plan/旧验证整链passed；16份A修复+B冻结投射/lifecycle/state/原生作者源已语义集成，正式compile进行中。原生projectile/particle-animation及完整结算页随后串行执行；新随机v4尚不实跑，最终两系统签收仍未完成。

## 第二批原生进展及新规则修复

A继续持有Unity。repair-and-projectile-r01正式编译成功，成长5材质/7sampler精确shader修复原生preview/apply成功；projectile的map11映射/两Trail、particle-animation四原Clip原生plan/apply均成功。原始响应在BuildingSystem/native-r02与BattleSystem/native-r02。早期HUD与新shader的动态复验尚待独立R。

B结算作者首次apply被正式Metadata拒绝：StatisticHero头像父容器和Image同名，保留原失败。已接独立fix01（manifest5c2be90e…，作者b2f786ad…）修真实唯一绑定和嵌套prototype扫描，不跳dryrun；待正式重编/重做。impact-time02/state04已按当前源码最小patch合入，69Shader887原输入逐SHA验证，battle-mechanisms-r02编译成功；CodeVerify13项目316手写源passed/9人工review，architecture380源14系统0问题。作者fix01随后单独正式编译中。当前尚未跑新101005/随机v4，不作最终签收。

原生继续验出两项实际缺陷（未签过）：69Shader plan在PreviewScene SetCustomParticleData时粒子数0抛错；结算fix01越过6绑定后BuildTeam预读未初始化的runtime CommonText失败。两者已分别退B作者，原始响应native-r03及Console2条存档；不删检查或用Play绕过Stopped作者。作者fix01正式编译已passed。

## 剩余A参数及消费者独占验收

A正式将Unity和主工程写入权移交 /root/building_reviewer，lease R-exclusive-building-remaining-coverage-r01。冻结8814文件，manifest client/Library/GameCLI/BuildingSystem/acceptance/remaining-coverage-r01/manifest.json SHA9551b5cc9039a86b01991d5b81454068506788da29a500d3e4e81cdcb0175fa8。仅A剩余39投影/实际消费者/2100报价/HP及受影响A UI子批，不含B未完结算原生与shader stream作者验收，不是两线最终三签。最新保护042722Z原7值/typed三组双镜像canonical9efc1a2d…，原用户未变化。A/B主写暂停至R明确归还；两B作者fix02与shader-native-fix01已ready但排归还后，不打断R。

## 剩余A参数子批通过与明确归还

R已明确归还R-exclusive-building-remaining-coverage-r01，A恢复唯一主集成/Unity。123027四组全passed：40行39实际只读投影/条件、79行实际DeployHero与Tax纯消费者、401行覆盖400级分组/2100原服务报价、31行HP边界，共551行结果；各组sameFrame/live/typed/full native/配置原引用和值exact，Console0；未运行HUD/native呈现或自然村落/首建，不扩签。最新042722Z原7值、typed及三对mirror exact，canonical9efc1a2d…，Stopped/unpaused/no transition/no activeBackup，8814候选零漂移。raw remaining-coverage-r01/R-final-restoration-exact.json。

A已接B settlement-ui-fix02（27c6d76d…）及shader-native-fix01（db982464…），两作者最小patch+23输入逐SHA，integration/native-fixes-r03/manifest.json 2e574013…；正式编译进行中，仍待原生plan/apply/实际两链。

## B最短两合法链独占移交

结算fix03正式compile与Stopped原生plan/apply成功，8页+UIFight共18项Metadata validate-existing/recursive widget inspect全passed、0missingScripts/0missingReferences，raw BattleSystem/native-r05。当前8870文件候选主BattleSystem/acceptance/legal-chains-r01/manifest.json SHA3298083a4cd44444d2cfff1d87c0337fd63de617e8c71f0a4dd769ad6d8b7499。最新用户保护044430Z完整7值、typed及三组双镜像，canonical9efc1a2d…，Stopped。

A正式移交B独立R，lease R-exclusive-battle-legal-chains-r01，仅合法101005固定+201001随机v4链及对应冻结report/结算/返回/重启/恢复，不是完整81条款或两系统最终签。A/B暂停全部主工程写入和Unity直到B R明确归还。新增56源Shader专项的BakeMesh/GPU通道诊断尚未通过，该新Shader未安装；不影响本批已安装24内容，不冒称全源GPU签收。后续ready队列：Shader诊断fix02、Buff非loop生命周期2144…、作者finally fix04等均排归还后。

## B两链限定结果、UI失败与明确归还

B R已明确归还R-exclusive-battle-legal-chains-r01，A恢复唯一主/Unity。8870候选零drift；044430Z原typed/native7与三对mirror exact，canonical9efc1a2d…，Stopped/unpaused/noTransition/noBackup。固定101005数值/奖励/返回重启限定功能过：2胜/99actions/Buff63/Curve30044两次/83008×1+70008×100；独立媒体P1 MEDIA-FIXED-01为结果返回按钮高0且文字界外不可见，故完整UI未过。随机201001已真实v4/2x、70actions/Curve3次，gross455/net360/tax95守恒，但UIBattleRandomTeam的fadingParts/visibility序列化空引用导致Ref解绑和每帧异常843项，未完成背景退出/重启，完整链未过。保留raw及failed媒体，禁止nullguard/筛选掩盖；B正交fix05与自定义字段原生保存前后验证。

已登记用户明确允许7/12隔离夹具而自然前置仍未通过的新边界；两合法固定/随机要求保留。后续01非loop补丁仅89dd（02/2a97已撤回），作者finally fix04、Shader诊断fix02及新UI修复按就绪串行。

## A完整动态/自然十子批独占移交

当前正式源码compile passed/Console0，结算fix05原生坏资产负例false→plan/apply/verify true；49次自定义保存/Meta边界记录、8页真实根组件/自定义refs、12例actual controls final1/nonfinal2（各357×141.525、title在safe内）及18正式Widget检查全passed。仅制作/几何过，B两UI媒体失败尚需新动态复验。已合Buff01+format03最终2d5cc61（02从未进主）、作者finally04/修05、Shader诊断02、两Buff原生组件bool与A活跃Outline bool；GPU fixture源已编译但时间恢复边界hold，不执行capture。

现A正式移交/root/building_reviewer，lease R-exclusive-building-complete-dynamic-r01，A/B暂停全部主写/Unity至R明确归还。8874项新manifest client/Library/GameCLI/BuildingSystem/acceptance/complete-dynamic-r01/manifest.json SHA bbda5e5c600b5889e5602b82feedef287c9b038f4b59075d23fdbefc72b4ff41。最新052345Z用户完整7值/typed三组双镜像，canonical9efc1a2d…未变化，Stopped。Scope为已封10case：HUD尺寸安全区、自然村落2→3/Deploy、医院旅店武器三首建/取消、真实税206、两真实在途升级、声明高级native页；未覆盖剩余矩阵条目不自动勾过。不重跑未变210/15/551，最终三签仍待完整收口。B native03/GPU时间修/validator06等ready队列排归还后，不超时抢占。

## 完整动态首轮限定结果与明确归还（06:46:39 UTC）

独立R已明确归还 R-exclusive-building-complete-dynamic-r01，root恢复唯一主集成/Unity。052345Z用户typed/full-native7及三组镜像精确一致、canonical9efc1a2d…，8874清单及封存工具零漂移，Stopped/unpaused/noTransition/noBackup。原失败/视频不改。成功限定子证据包括自然村落2→3与重启、九次HUD关闭/尺寸、医院/旅店首建取消、旅店已付服务升级保原价/截止/owner与下一报价、真实税206收款。医院在途当前输入143约83%高于普通80%门槛，180秒无paid，前置不足未验。声明native22目标仅武器1/18/999三组各5尺寸完成；第四60003进入UIBuilding即异常停止，其余未验。

实际缺陷D067-R03：三forge constructionAnchor为0，武器初建提交后连续异常；原bundle无PeopleBubble且UIMountCom回退worldZero已核，开发做源机制的窄原生绑定，不伪造偏移/guard。D067-R04：UIBuilding SafeAreaLayout14项中7项target0，Region.Apply31异常，退单页作者修复/保存重载。新媒体P2为气泡遮Header，原BubbleLayer顺序在Header之前，目标PlayerInput50却Header1，退owned子树Canvas映射。村落红价/原临时Tips累计r02已ready。B Sprite02/Native03/GPUtime/Validator07/stun/2图import及随后必要规则delta按ready串行。尚无067/068最终三签，不把首轮子批当完整交付。

## 修后8894候选移交B独立R（2026-12-11 08:xx UTC）

A已完成r08/r09/r10/r11源码串行正式Unity编译（最新07:42:43 waitedtrue/isCompilingfalse），当前全项目CodeVerify13 316源/52634行/6240成员passed（9人工review保留）、architecture380源/14系统0issues。A三forge worldZero绑定原生保存/重载5views+独立Scene对象差分仅3引用；Inn ownedCanvas层级三步；UIBuilding七safe regions及5隔离几何三步；村落Tips原生校验纠正Standalone/实际parent语境，真实Play503与25Metadata正式dry/apply/validate过。B Validator07八页/12非空按钮分支/四精确负例过，2Common图已导入且旧rewardGUID/表/UIFight不变；Recruit3装饰原false已正式改，整prefab其余字段/Meta exact，实际点击未签。CodeSource ef566/enum7230a7、LaneEffects fb9d、SpriteFactory50274/Manager主LF2b403已集成。当前Console0。

额外GPU测量不扩签：4种真实PS输入/4096像素源审通过；program10三profile的CPU/GPU时钟独立恢复过。GLES严格ForceEnable policy未明拒绝；随后native sampler16槽无target SRV身份亦拒绝，观察到Max9不能当该纹理policy。56像素/69compile与非零复活新包均排后，不拦本批真实UI。

现明确将主工程/Unity独占移交B独立R：lease R-exclusive-battle-repaired-ui-cold-r02。清单client/Library/GameCLI/BattleSystem/acceptance/repaired-ui-cold-r02/manifest.json SHA a9935e5ee824720de62478508d2e35735b4d748f4f12eda2c2c4afea2310fd94，8894文件。唯一最新保护为HospitalSystem/20261211-083112Z-current-user-protected/protection.json，7原值/typed3及双镜像canonical9efc1a2d…精确，Stopped/noBackup。先cold与合法固定101005/随机201001修后UI/返回重启，后按ready真实专项和7/12隔离（自然前置仍未通过）；不冒完整81或067/068最终三签。handoff.json列范围/待验及恢复要求。A/B暂停所有主写含STATUS和Unity直到R明确恢复/归还；离线开发及只读可继续。A下一8case/容量附包已准备，不抢此租约。


## 2026-12-11T09:18:17.912739+00:00 — B R02 returned; A integration resumed

B independent R explicitly returned `R-exclusive-battle-repaired-ui-cold-r02`. Root readback: all8894 candidate files unchanged; latest083112 full native7/typed3/all3 mirror pairs exact, canonical9efc1a2d; no active backup; actual CLI Stopped/unpaused/noTransition. Evidence `client/Library/GameCLI/BuildingSystem/integration/post-r-r12/lease-return-readback.json` SHA3970c9683077da193ba235720c355bea5c08eab3fc69f6533a8d099138b578ac.

Cold functional and fresh media scoped pass (2 opens/2 closes=1reopen). Fixed actual101005 attempt222f9870 reached result and3statistics tabs but new product P1: missing fight_bg_41/42/43 resources and close sprite null/disabled. Full fixed return/restart NOT passed; random/advanced not run. Preserve170511 raw/video/16errors; B owns fix. Root resumes sole Main/Unity; B only STATUS-B handoff, other B offline.

Next ready integration: reviewed revival config bde4+runtime01 612c+02 4a6063 cumulative and mapping7620; sampler diagnostics02 e45b source-testable only, no effective-policy/GLES acceptance. Do not fold these changes into priora993 signatures. A independent remaining tools safe actual-lease/Stopped restore wrapper and separate red-refusal/two-forge presentation fixtures remain offline preparation. No final067/068 signature, no Git actions.


## 2026-12-11T10:00:31.336889+00:00 — post-r-r12 installed; statistics Native correction pending

Root integrated cumulative revival bde4/612c/4a6063 and native mapping7620 plus sampler diagnostics02e45b:7 exact source payloads/metas preserved;135formal Excel CLI dry/apply actions; project existing town export completed and five proposal plans/all19source sheets strictly passed in output and installed directories. Formal compile-r03 completed09:33:24UTC after two retained domain-reload transport closures. Code316files/6248documentedmembers/zeroerrors9preexistingreviews; architecture380files14systems0issues. Fourroom revival plan/apply/verify true, oldcatalogs/GUIDs preserved. Revival timing/ownerfollowing Native remains unverified.

The first manual export accidentally copied unrelated Home.xlsx into the temporary e2cs input; it failed before installation. Root removed only this byte-exact cache copy under the checked workspace and used the existing standard export script. SourceHome workbook untouched; both failure logs retained. Foreign language columns were empty; installed LanguageConfig bytes remain unchanged despite official sourceLanguage workbook regeneration.

Actual sampler02 Native0631327d…:4rows complete, WithFlagsDefault uniquely observes targett0/PS/context-device for requested1/2; ordinary callback still has PSnull/noSRV. All attribution/acceptance flags remain false, so observed s0max9 is not accepted policy. Independent Shader port2fef9b… native author plan/apply35335f1b… created GUID41169ef4b5f8e6e4680bf65425b95752;69source combinations force-sync compiled with zero messages. Existing shaders preserved, no review samples/future chapter particles installed, no56pixel claim.

Statistics package94c57+inactive-mask0234bf integrated fourCS exact, compiled09:52:42UTC; code/architecture zeroerrors. Actualpreview027460d9… passed. Apply89066fe4… failed at formal nested Metadata dry naming on prefixed UIStatistics prototype; first3prefabs saved/last3unchanged, all6metas exact. Original6bytes saved post-r-r13/before, root error/missing-field raw preserved. B owns narrow correction using actual existing Metadata references/API; do not skip validation/claim19controls passed. No Play or user business write occurred during integration. Root remains sole Main/Unity owner, no new R lease yet.

A safe-wrapper-r05 04f252… source-ready9cases, plus independently source-reviewed settlement-refusal4e02… for10thcase; neither Nativepassed yet. World961b driver remains blocked on oldlease/incorrect audit module/rawCRLF SHA provenance; separate immutable delta underway. Final067/068 signatures remain incomplete.


## 2026-12-11T10:22:08.211294+00:00 — A repaired10case independent exclusive handoff

Root now explicitly transfers `R-exclusive-building-repaired-dynamic-r02` to `/root/building_reviewer`. Main writes (including STATUS-A/B) and Root/B Unity operations pause until explicit exact restoration/return. Manifest 4a4bbbc13c809a54fa30e25b7efc5278e964fc69e94f9c6c475706e8c104fab1 / 8920 files; handoff 8d47aa2615dcf9e328e20515e2030550a7bca176f37fe48791837158f2915f50. Sole latest protection100057 SHA99ca7f9bd1bfad822b3568ad573f11cd745803173a94f0885c5656a36e2d6d52; native7/typed3/threepairedmirrors exact canonical9efc1a2d, no active backup, actualpre-freezeStopped/unpaused/noTransition/Console0.

post-r-r14 actualStats6prefabs14contexts19negatives5rootdry/threephase77Bindingrefs exact, allpassed; oldr13failed89066 retained. Samplerboundedbinding1ab1c3ab measuredt3/s5, wrongtarget controls, independently reviewed89policy byB; no56pixel/UIpass claim. Newsource/nativecodechecks0errors and unchanged380sourcearchitecture reuse recorded.

Allowed10case IDs and order inhandoff. Fresh realMain observer+refusalbridge compilation required. SafeWrapper04f252 and entry1e0ca usedwithout oldtoken/fallback. Independent media fresh no devhistory. World961b remainsdriverblocked/unallowed; fullmatrix/B/Inn066residuals/finalsignatures notcomplete. Root resumes integration only on explicit return.


## 2026-12-11T14:56:30.920960+00:00 — B安全归还后暂停，A完整验收优先

用户在规划聊天01a25a46-ea32-7d82-bf98-28b84dcf3770、turn01a26592-8b1e-7920-9ca8-1b94809189b8明确：“先集中完成A的验收，B先停止，A完整通过后再通知b会话验收B”，并授权通知两线。Root已实际读取原human消息。本节取代旧A/B交替排队及“A须等待B完整验收才能结束A”的等待关系；两系统原完整定义不删。

B当前在途运行已正常安全收尾，独立R明确归还R-exclusive-battle-settlement-presentation-first2-r06。Root实际只读复核143435/32c562原native7、typed3、protection metadata及全部三对镜像/两场fingerprint精确一致，8928候选及每场2054工具/source/ref快照零漂移，实际CLI Stopped/unpaused/noTransition/noBackup。B按用户要求暂停，非done、非技术blocked；既有已集成代码/表/资源保留，不回退或卸载，不新排B集成/专项/实跑/离线扩展。未集成RecruitO03等只作暂停交接，不插入A范围。

A现在只按MW-067自身完整定义、当前共存候选必要受影响兼容、独立功能/原过程UI动态/代码规范三签及最新用户原档精确恢复收口。不把B其余结算/技能/Guide/Shader全范围验收当A前置。先集中修已有且阻断A必验项的工具问题，用现有最短代表用例验证启动与真实输入加载→真实操作→状态观察→有效录屏→正常退出/停用→最新原档精确恢复，固定实际工具版本与依赖后连续跑剩余A必验。代表条件一致的产品证据同时计入，不重复已过未受影响长链，不逐项新造自检，不扩测试/录制/调度框架，不放宽门禁或删判据。

A现有工具问题/负责人/受影响入口/修复状态集中在A工作区tools/building-system/acceptance/post-r02-required-followup-r01/FOLLOWUP.json的knownToolFaults。旧依赖Refusal/NPC与共享恢复已有真实稳定证据复用；Forge world原入口修复f216待一个既有短case确认；Inn原录制/except门禁新r03/source5c01待现有Live完整链；Text参数/恢复/编译flags已知三缺口新r02处理中。工具错误与产品缺陷分记，原失败和已通过证据保留。全量Shader像素对照继续不作前置。

只有A全部通过并有最终独立签字、交付/恢复索引后，Root主动向B会话01a262dc-e82f-74c2-8ee4-08726fc0f560发送一次恢复通知，附A最终共存候选/改动与证据、当时最新用户保护和Unity状态。用户已授权该通知，无需再批准；A完整通过前不通知B恢复。

B最终归还文件：B tools/battle-system/acceptance/settlement-presentation-first2-r06-bounded/LEASE-RETURN-R06.json SHA78be0278031d2a0ef8557acfcf9f42fee065eaf20c71a9c0169912f4c0af4231。首S-F01媒体0952d9f6…显示范围通过；S-F02已闭片但媒体未审、余13未跑，B恢复时按当时差异复用。RootA读回在A Library/GameCLI/BuildingSystem/coordination/return-r02/b-presentation-first2-r06-return-readback.json。


## 2026-12-12T00:45:27.992585+00:00 — 最新用户三轮硬上限：安全停止等明确决定

已读DEVELOPMENT-WORKFLOW最新顶部及共同计划：MW067整个系统最多3轮，历史计入；整体验收统一收齐、整体修复、影响复验，不按点/换名/工具重置。历史8874完整动态→8920修后综合→8928剩余17项已有至少三个整体候选启动，后续又有分点产品/工具往复，不能记0/3或从今日重新获得3轮；均未完整69通过。唯一实际总账：D:\sv_client\miniwow-parallel-building-20261211\GameCLI\examples\unitys\miniwow\tools\building-system\acceptance\whole-system-cycle-limit-stop-r01\MW067-CYCLES.json；安全停止报告：D:\sv_client\miniwow-parallel-building-20261211\GameCLI\examples\unitys\miniwow\tools\building-system\acceptance\whole-system-cycle-limit-stop-r01\STOP-REPORT.md。现停止新增验收/修复/MP4实测，等待用户明确决定，不自行追加第4轮。

R25在途已正常安全结束，Root再次独立核000819/0eae原native7、typed3、metadata三镜像/fingerprint、8935/198编译依赖/150运行源exact，Stopped/unpaused/noTransition/noBackup、Console0。原477JPG仅历史，不再新增普通JPG分析/编码。原MP4根因未证实、未新patch/实测，不能认定GDI整体不可用。原MP4only约束保留；若用户后继授权继续，必须一次整体候选/整批独占、普通缺陷收齐再整体修复并按影响复验，不逐例冻结交接。代码规范当前8935独立PASS；功能/UI整体未签、067不done。B继续完全暂停，A未完成不发恢复通知，无Git提交推送发布。


## 2026-12-12 原 MP4 窄排障恢复与正常重启实测

用户追问原 MP4 旧画面为何未修，并提出重启 Unity。Root此前把三轮上限扩大到暂停录屏排障，现纠正：仅恢复原 window-video/gdigrab 必要排障，不恢复整系统第四轮，不切 JPG/后端，不新建框架，B继续暂停。

已确认历史失败的213个编码前输入样本全相同，问题不在MP4封装或编码。原入口本就已有Focus/Repaint/RepaintAllViews，不能重复添加当修复。首次旧进程实测在进入Play的域重载超出旧60秒等待、未开始录制；没有加载测试输入或写业务键。已恢复原始引擎session两键，7项namespace/typed3 exact、Stopped/noBackup，再通过正常关闭退出旧PID105776，不强杀；用同Unity2022.3.61f1、同Main工程重开PID75308，身份文件保持。

重启后以最新014547唯一保护重跑原Session及原start_capture/finish_capture，12.552秒/301帧/159输入checksum，closed/exit0/geometryReviewRequired=false/全解码通过，原gdigrab源码0d9d50…未改。实际Login→Home约5.2秒可见，早于额外RepaintAllViews约8.5秒；独立媒体正在按原scan→inspect收口，不以数字替像素。正常Return/Login/原Session.finish后，Root再次核8935候选零漂移、最新原生7/typed3/三组镜像exact、Stopped/unpaused/noTransition/noBackup/Console0。保护最新为HospitalSystem/20261212-014547Z-current-user-protected/protection.json，旧013350仅本次重启前历史。

本次实际恢复措施是正常重启并按新窗口实际GameView几何重新标定原录制区。尚未证明旧进程内部具体是D3D呈现、DWM还是GDI/DC哪个触发点，不能声称源码根治或GDI整体不可用。Root审计与片源索引：A tools/building-system/acceptance/original-mp4-restart-recovery-r01/ROOT-AUDIT.json（b0ca94d9…）；原MP4位于Main client/Library/GameCLI/WindowRecording/20261212-original-mp4-repair/014604-original-window/direct-window-video/capture.mp4（88b650c2…）。系统69项及最终功能/UI完整签仍未完成；整体三轮上限的停止记录保留，本次不借录屏名义重置或启动第四轮。无B恢复通知、无Git提交推送发布。


2026-12-12 原MP4本次独立媒体已正式收口：original-mp4-restart-media-r01/REPORT.md e84550fb…，约5.2秒Login进入Home、8.504秒额外重绘前后均人物持续移动，完整矩形/301帧逐PTS/原VFR解码通过。结合Root最新原档和8935零漂移审计，本次正常重启后的原录制链最短代表通过。底层历史触发点仍未证实，未声称源码永久根治；无新录屏/验收批次，B暂停，三轮总账未重置。


## 2026-12-12 用户授权检查并精简不必要日志

原Editor.log3.18GB保留；样本6546条中6317条（约96.5%）来自资源成功登记/事件派发trace。最小精简仅3个LocalPackages源文件：删这两条高频Debug.Log，原CLI详细镜像默认false并持久化false。资源/派发/异常/返回JSON未变，Verbose关闭普通ERR Console镜像的现有边界已明示；未清Console或屏蔽粒子警告。formalcompile+独立source89297e通过，正常短链/原MP4解码/最新015914全7typed3三镜像exact/Stopped/noBackup/Console0通过。修后增量窗口313201bytes/93条，3类噪音均0；不是严格性能对照，不据此宣布MP4根因。旧8935仅声明3源变化，其余exact，A离线同步，B暂停，不重置整体三轮。证据：A tools/building-system/acceptance/log-noise-reduction-r01/REPORT.md。


## 2026-12-12 用户明确恢复 A 整体验收（原 MP4、整批后集中修复）

用户在原三轮停止报告、原MP4重启恢复及日志精简之后明确：“继续A的整体验收，用原MP4录屏，整批跑完再集中修复，不要再逐点来回折腾，B继续暂停。”据此恢复本次完整剩余验收续轮；保留历史至少3个整体候选及全部返工，不重计0、不重新授予3轮，也不自行追加本次之外的新循环。唯一计数续记A acceptance/whole-system-continuation-r26/USER-CONTINUATION.json关联原e4b3台账。

一次实际整体候选、一次整批Unity独占交接，既有可执行剩余项全部依赖排序连续跑。普通功能/UI失败进同一缺陷清单后继续无关项；仅真实操作/证据有效性/原档安全阻断暂停相关部分。分段原MP4与原始日志保留，独立媒体只读随批审，不逐例等报告或归还重封。全部可执行项跑完统一归还，集中修复集成，然后只复验失败/受影响范围并复用未变有效证据。验收者不修产品，批内不改候选或工具。每项仍保输入来源、正常关闭/停用与同一最新sole原档精确恢复。

开批前仅集中对齐现有JPG写死入口到原MP4共享begin/end和安全恢复，不新增框架或采集后端。医院实际HP新guard、Inn全部HP/经济guard、已有新35编译器/真实引用与输入不回退；69条逐项组合核查，不仅凭几个子批宣布A完成。B继续全暂停，不用B全范围验收阻塞A收口。无Git提交推送发布。


## 2026-12-12 A 原MP4整体验收续轮 r26：一次整批独占

已核69完整复用/缺口清单，原MP4必要Python合同21b87/46775经独立SOURCE f5307通过，原HP/账本/恢复及35与side编译源保持。实际当前整体8935 manifest8633348f…仅三日志源变化。最新022736原档完整native7/typed3/metadata三镜像exact、Stopped/noBackup；该原档与旧村落数据已不同，严禁旧015914/000819覆盖。最终R-exclusive-building-whole-continuation-r26 handoff一次授权医院legacy/1to2/2to3/liveStop四项→Inn原6e9完成UI→forge60016。普通失败记录/精确恢复后继续无关项，全部跑完才整体归还集中修复，不逐例等待媒体/新冻结/授权；仅真实操作证据或原档安全阻断停相关部分。医院constructioncaption旧片缺证另在共同问题单，不偷签全U03。B暂停。Root自本最终派发起全停Main含STATUS/Library/Unity，直到R明确整批归还。


## 2026-12-12 R26整批一次归还：集中修复阶段

独立R一次按序跑完6项，过程中未改产品/工具/输入/guard或逐例归还。legacy actualHP/幂等、forge60016功能通过；医院2/3/4均真实治疗已Complete后错过futurepaid窗口，Inn严格Stopped窗口晚deadline .2590888s，均failed/UNVERIFIED未冒绿。14原MP4/10099帧全closed/exit0/geometryfalse，独立媒体防具3s→2s/bar/清尾通过，医院首建caption仍缺证，Inn完成UI未达。R明确归还b8823bc7…；Root实际重核022736全7typed3exact/Stopped/noBackup、8935零漂移和4组实际编译源refs精确匹配。Root恢复唯一Main/Unity；现在才集中修工具短窗口顺序/声明HP释放时机与医院显示必要源缺口，两责任域A离线并行，统一集成一个新候选后仅失败/受影响范围复验，不重跑已过自然/迁移/防具长链。原失败/旧封件保，B继续暂停。


## 2026-12-12 R26集中修复统一集成，准备一次影响复验

R26完整六项已跑完后才集中修复。产品仅UIHomeBuildingEntries.RefreshHospitalMarkers追加!construction.activeSelf，按原people bubble施工期间不可见机制防止人数黑底遮住施工倒计时；无clock/model/mount/经济/资源变化。正式compile、318手写code检查及382架构检查通过；独立SOURCE d572通过，显示动态仍未签。整体8935候选e4fefe仅较R26多这一行。

必要工具统一封clinical-short-window-timing-r01/35d3ee7f：原伤情数值延到MP4/行走/存药准备之后释放，由生产自动收费治疗；医院和旅店慢封片移真实Stopped原生采集之后。原>=1s future、严格deadline、全部HP/quote/账本/恢复guard不变。五项为原医院1→2、2→3/nextconsumer、paidStop、Inn原reservations未来Stop及受产品修复影响的既有医院60018首建cancel-first。只复验这五项，旧legacy/forge/自然长链未变证据复用；一次候选/一次整批交接，普通失败保raw并精确恢复后继续，无逐点修复/重试。独立工具源审进行，尚未授权运行；最新032513保护native7/typed3/三镜像稳定，canonical与022736同。B继续完全暂停。


## 2026-12-12 最新调度：先完整短窗口脚本代表，再剩余影响复验

用户明确先把医院/旅店完整验收脚本修好，以真实短时窗口验证通过再批量。当前整批尚未派发、无测试在途。最终集中工具2505已封，独立源审终核；Root随后仅授权医院1→2（真实已付款且未完成前升级）及Inn原预约futureStop/completedUI（真实Stopped存档在原deadline前、之后原MP4封片）两个完整代表。条件与必验一致的独立有效证据直接计入，不再重复。代表稳定、精确恢复后再剩余医院2→3/nextconsumer、医院paidStop与首建显示一次整批；普通产品问题统一收齐，不逐点修复。

原R26三医院与Inn一项追加勘误为工具/执行前置失败，对应升级/停用/完成UI业务未验证，非对应产品功能失败；原run failed结果/raw/片保持。医院施工marker遮挡是独立确认产品缺陷，源修062及独立d572已留，动态待验。所有原期限/收费/HP/quote/seed/clock/恢复守卫不变，原MP4正常闭合；不新增框架，不重置历史轮次，B完全暂停。勘误索引A whole-system-continuation-r26/TOOL-TIMING-CLASSIFICATION-ADDENDUM.json。


### R26完整短窗口两代表正式独占

Root已最终核e4fefe8935+实际程序集全0drift、2505工具445源项全exact，独立SOURCE d24ce38b通过。唯一032513原档bf840133/canonicalb4a9f0…7，正式lease R-exclusive-building-r26-clinical-window-representatives，handoff fcabac36b65b365dac26e1e2ac7bf27ffd4dde1b1ced187a00db19778a90f347，仅hospital1to2与Inn originalfutureStop/completedUI两完整代表；其余3未授权。符合正式条件证据直接计入。自本次派发Root和其他全部Main/Unity写入含STATUS/Library停止，待R一次明确归还。原MP4与严格服务窗口/HP/账本/恢复不变，B暂停。


## 2026-12-12 最新时间节点与额度决定；第2轮两代表已安全归还

用户明确：付款/截止/升级/真实停用及持久化/重启补结算按既有实体收据和实际业务节点判定；CLI返回、磁盘captureEnd、MP4封片/解码完成只是取证时刻。慢准备提前、慢封片后置；动画按实际帧率/采样给合理帧级范围，经济和到期业务不以动画容差豁免。旧Inn .2590888s的已有上下界跨deadline，无法证真实Stop早晚，只业务UNVERIFIED/工具取证不足，非产品失败；原failed/raw保。

用户又明确R26六项整批计本次额度第1轮，之后最多2轮。当前修后两完整代表已实际03:39:17.856694Z启动，计第2轮，不因tool/impact/samecontinuation免计；现2/3已用，最多还1整体批。唯一MW067-CYCLES.json已追加最新决定，旧e4b3原全文另留，历史至少3次尝试不抹去；先前notnewround文字被最新决定覆盖。达到第3轮未全过则正常恢复并停止追加，不拆批/换名/换Agent重置。

第2轮Hospital113918写HP前baseline一致性guard拒绝，目标paidUpgrade未达，TOOL前置失败/业务未验，未改guard/重试；Inn114324完整脚本独立功能boundedpass：原12910秒/paid1238，Stoppedcapture上界尚余8.1107007s；125/129/133三付款、库存-3、收入+3714、三个钱包各-1238和唯一收据精确，全部7HP含143原Hunting收据变化精确，CompletedUI真实Close/重开Native完成。媒体正只读审新6MP4，未先签完整UI。R明确归还010788c6，最终03:47:52ZStopped/Console0/noBackup；Root03:50:16Z实读native7/typed3/三镜像全exact、8935零漂移/Stopped/unpaused/noTransition，恢复唯一Main/Unity。

剩余医院baseline混用JObject.Parse与FromObject的Float表示候选正在原工具作者A离线集中取证/最小修；真实frame545局部未输出不能冒证。Inn通过证据直接复用，不再为.259或命名重复长链。最终剩余医院3+首建显示计划必须在最后1整体轮内一次连续收齐；具体源审与新授权尚未发。B全暂停。


## 2026-12-12 第3轮/最后整体影响复验正式独占

医院窄比较修313fad已独立SOURCEb3e8通过，529依赖Root全exact；完整69独立最小剩余映射62a8fb确认仅医院3业务+60018首建4项，无新增mandatory专项。Inn第2轮功能75e545/媒体9916限定通过、迁移/Forge/自然等未变证据直接复用。整体e4fefe8935及实际程序集全exact，最新035602sole保护df18/canonicalb4a9，已正常Stopped。正式lease R-exclusive-building-allocation-round3-final-impact，handoff ac52579ca55ec83b184748386e9db3f4b4676afe14f770cb85756307ba3465aa，准确4项一次依赖冻结/独占连续执行；先首项真实完整短窗口脚本验证，符合正式条件直接计入后继续，不逐点归还修复。普通产品缺陷统一收齐，tool前置失效分类目标未验，业务按实际实体/提交节点，外部取证不冒业务时刻。原MP4/恢复/经济严守。

本批实际启动计最新额度3/3，不用samecontinuation或tool排除；完后未全过正常恢复报告停止，不追加第4轮。最终完整69/功能UI规范三签仍待实际结果。Root从派发开始全停Main含STATUS/Library/Unity直到R一次明确归还，B暂停。


## 2026-12-12 3/3额度收口：MW067未完整通过，停止追加循环

最后四项按序各一次已全部尝试。1→2真实paid窗口升级及paidStop/重启唯一收据功能+媒体有限通过；2→3目标125真实同帧ExploreExecuting/IsAway，写HP/升级前正确拒绝，业务未验证；60018取消合法402路径触发UIBattleDeployment.Appearance244运行时appearanceIds空数组异常，未第二次付款施工，062caption仍缺证。磁盘prefab有7项，运行时为空原因未唯一证实，未假称Native漏数组或录屏坏。Console1真实错误保留、未clear。三签未成立，067未done。

独立R明确归还5d547334，035602原档full7/typed3/三组镜像/fingerprint exact；Root04:22:42Z实际重核同canonicalb4a9、8935及程序集0漂移、Stopped/unpaused/noTransition/noBackup。原MP4三批30片及全部旧失败资料保留，Inn/迁移/Forge等已有效证据未重跑。

本次最新额度R26=1、两代表=2、最后四项=3，剩0，历史更早尝试保留。按用户硬约束停止新增实施/工具/实际验收循环，仅完成本次证据收口；不擅开第4轮/换名重计/改范围。B继续全暂停，A未完整通过前不通知恢复。Root为唯一Main协调者，当前无R租约/无运行测试。完整报告：D:/sv_client/miniwow-parallel-building-20261211/GameCLI/examples/unitys/miniwow/tools/building-system/acceptance/allocation-round3-final-closure-r01/REPORT.md；独立功能71e0a8/69处置1ec2db、独立媒体c6d4fc/封件566745。


## 2026-12-12 用户明确追加唯一一轮：集中修125归队前置与Deployment运行时空数组

用户原文：把剩下两个问题集中修好，医院2→3先处理英雄真实归队前置，部署页查清运行时空数组原因；允许再补一轮，只复验失败和受影响项，已通过不重跑，原MP4，B保持暂停。原3/3及更早历史保留，本次新增恰1轮，下一实际补验计第4，不重新发3轮。当前Root恢复集中准备、尚无实际测试/验收租约，开发仅A隔离区/Root唯一Main原生诊断。

临床仅原输入125等待真实Explore返回并解除Inn/其它实际占用，在原同PlayerLoop入口确认Home后紧接原单HP650提交；busy时只读waiting，所有HP/owned/DTO/全经济/收费收据/期限/原档guard保持，不能改dispatch/phase/clock/seed或等待heal凑baseline。部署已有关键原生证据：当前磁盘prefab含原UI组件/7数组，而实际Native读取根仅Rect+Metadata；框架GetComponent缺→Add空组件的运行时失败链已定位。一次官方同字节单prefab导入后仍缺，源/meta全文未变；正在只读窄查MonoScript.GetClass/实际asset/ownedclone，不猜磁盘漏数组/缓存形成原因、不添加空数组兜底或新框架。

集中修完并独立有限源审后固定一个候选、一次整批独占，仅2→3及首建/实际受影响Deployment验证；1→2/paidStop/Inn/legacy/Forge等未变有效证据直接复用。B继续暂停，无Git提交推送发布。


## 唯一第4补轮正式移交：仅2to3与60018/Deployment影响

两修已集中完成：临床57fbd/a429源码通过；部署直接MonoScript导入类型失配经同字节exactscript正式导入恢复，原组件/原七数组不变，独立Native278042已逐值确认，低层最初失配原因仍未知。当前8935 manifestee634118b9aaea2ea2a1fbdd0b2e293dea10e7f1e37e58bc3543d724b6a9f428，只2Editor只读诊断源差，无runtime/data/config/VM资产改写；正式compile+当前code/arch passed，源Console当前0/旧错误raw保留无手工clear。最新sole045503 d0ba608edca19e2e7ba2259ee529a1cb36df962d92da67751c59fc16b5deb368，native7stable/canonicalb4a9。handoff 488038a4d10bac7725d4c753d1af712490ba5e24af67df87d5f528923dcfc8f7，lease R-exclusive-building-extra-one-round4-failed-impact只两项一次新shared35/实际refs，已过不重跑，原MP4。用户明确唯一额外轮4，旧3/3保，之后0。Root从派发起全停Main含STATUS/Library/Unity直到R明确归还，B暂停。


## 唯一额外第4补轮完成：125/2→3与部署映射已验证，143新消费仍缺

两项各一次收齐后正常归还，真实最终05:07:05ZStopped/无backup/Console0，Root05:19:42Z复核045503 native7/typed3/镜像exact及8935/DLL0漂移。125真实归队同call650释放→原52/4s服务→2to3扣280/旧receipt唯一已验证；部署MonoScript单脚本同字节官方重导恢复7映射，本轮实际402及143移出无旧异常，媒体卡/关闭可见。医院13.415s原片3s/绿条无遮挡关闭062唯一显示缺陷，旧取消/完工清理按实际未变合格范围继承。

仍未验：143移出部署后真实ExploreMoving/IsAway，脚本只wait125、遗漏后继143同类归队前置，这是脚本覆盖遗漏，不是产品消费价错。B15/B16/B17/J03相应子项及函数/UI总签仍保留。首建当次取消导航晚于实际提交.331s，前置时点失效，不报产品应回滚。原完整真实3级typedcheckpoint71c8已保存可追溯，非用户原档/未授权续跑源。

原3轮+本次唯一追加1轮均已耗，后续0；停止进一步修复/验收循环，不借tool/分段/改名增轮，067不done/B继续暂停。完整报告：D:/sv_client/miniwow-parallel-building-20261211/GameCLI/examples/unitys/miniwow/tools/building-system/acceptance/extra-round4-concentrated-r01/REPORT.md。独立合成32d9bd/31a645、新媒体e5d298/569b4e，全部旧失败与正面片保。Root唯一Main协调者，当前无R租约或在途测试。

## MW067 第5轮准备 2026-12-12T07:45:51.696798+00:00
用户追加一批，仅医院3级143真实归队、入院及结算。从上轮真实检查点继续，旧125收据不变。前四轮及早期记录保留，仅一次执行，不重复已通过项目。沿原MP4直录及最新用户档保护。B暂停。

## MW-067 第5轮交付 2026-12-12T08:00:37.521842+00:00
独立三签通过，69/69。143 真实归队后仅声明伤情，治疗扣53、4秒、占1/3后释放，恢复461，收据唯一。主工程候选 ad384e07094c2235462aeb7f910e967ce2ef3c266f7162f5293885d4cdc464b8 与上轮同文件，外置脚本 r08。保护 075152 完整恢复，Stopped，控制台错误0，无租约。额外一批用完。B保持暂停，未授权其执行。

交付报告 D:/sv_client/miniwow-parallel-building-20261211/GameCLI/examples/unitys/miniwow/tools/building-system/acceptance/extra-round5-concentrated-r01/REPORT.md

证据索引 D:/sv_client/miniwow-parallel-building-20261211/GameCLI/examples/unitys/miniwow/tools/building-system/acceptance/extra-round5-concentrated-r01/FINAL-EVIDENCE-INDEX.json SHA256 f429357433aa30a396c2b81d948625b020008e693f8e74f250102034b4a45810

## MW-068 恢复验收 2026-12-12T08:03:19.1131539Z
用户已指示恢复 B，已向原会话 01a262dc-e82f-74c2-8ee4-08726fc0f560 发出接续通知。A 任务库 done，69/69 完成，三签及交付索引见上。当前共存候选 ad384e07，08:02:45Z 复核 8935 文件及 5 程序集无变化，Unity Stopped，未暂停、无过渡、无活动备份。075152 原档精确恢复，仅作历史凭证。B 运行前重新保护最新用户档，旧交接不再有效。
B 按自身总轮次台账和 81 项核对，沿原 MP4 直录，整批独占、集中收齐、统一修复、按影响整批复验。旧有效证据复用。A 仍唯一集成和 Unity 协调，未发新的运行租约。A 补轮额度不转移给 B。

B 已回执复核候选一致。按用户在 B 会话的最新明确口径，之前局部验收不计整体轮次，B 第 1 整轮准备中，最多 3 整轮。旧证据保留，不重复已通过且未受影响的验收。已发送原公共 MP4 直录入口和依赖，尚未交接 Unity 执行权。

## MW068 第 1 整轮独占交接 2026-12-12
B 历史局部验收按用户决定不计整轮。唯一产品差量 RecruitSystem e4b47，主工程候选 5997de1c，实际编译、代码、架构通过，Console 错误 0。工具 70ed0943 独立源码审查 8825e2ff 通过，旧第 38 项时序冲突记录保留。仅使用 085013 用户原档保护。正式交接以 Main client/Library/GameCLI/BattleSystem/acceptance/whole-r01/handoff.json 和同内容手交为准。R-exclusive-battle-whole-r01 仅 /root/battle_acceptance 顺序执行 45 项一次，逐项还原，原 MP4，集中收齐后统一归还。A 及 B 根暂停主写和现场调用直至明确归还。源码通过不代表运行通过。

## MW068 第 1 整轮归还 2026-12-12 10:21 UTC
A 已核正式归还 b7bcb466、原台账 197e9bc2 及 41 份恢复与终审记录，085013 用户原档全7/typed3、镜像及指纹一致。主候选8935和5程序集复读一致。Unity Stopped，无过渡、无活动备份，A 接回唯一协调权。详见 Main client/Library/GameCLI/BattleSystem/acceptance/whole-r01/ROOT-RETURN-READBACK.json。
45 个身份依次处理，35 实跑，其中 16 入口通过、19 未通过待按根因和媒体分列。另 10 项工具在 Play 前阻断，其中 6 项归档路径，4 项参数类型。40 段闭片另审。入口通过不代替功能或媒体三签。第 1 整轮已用，剩余最多 2 整轮。B 汇总产品、工具、证据问题集中修复，不逐点交接或重跑，待下一整包。

## MW068 第 2 整轮交接 2026-12-12
首轮集中修复2b873及灼烧制作前置修正2dd36完成。初次灼烧预览无发射未写入，保留原始记录。后续原控制与实际候选核实触发、活跃及粒子数，原生写入与重载通过。结算5预制与布局同批完成。候选518cc153，8948项，规范与架构通过，Console错误0，工具1443、76套纯参数和依赖按新候选核验。复用未变7项，38项按清单7b9d顺序整批执行一次。新保护111049，独占 R-exclusive-battle-whole-r02 仅 /root/battle_acceptance，正式授权见 Main client/Library/GameCLI/BattleSystem/acceptance/whole-r02/handoff.json 和相同手交。不得用旧保护。每例恢复，统一归还前 A 和 B 根停主写与现场操作。预览不替代正式验收。

## MW068 第2整轮归还 2026-12-12 12:51 UTC
已核 e5bcb7ea 归还、c3c6e3d3 台账、38 项顺序及恢复记录、41 段原 MP4 和 capture 哈希。111049 原档 native7/typed3 及镜像和指纹一致，8948 文件及 5 程序集无漂移，Stopped 无备份。A 接回协调权，候选保持不变。Main whole-r02/ROOT-RETURN-READBACK.json SHA 5633fec55bbf09d97f1992792b9bd50cb7286feff23e9ac7e11905bea939178c。
33 项入口通过。12 点击时点晚于指定窗口，21 五行弹窗重建观察超时，31/32 后续轨道前置未满足，37 旧相对路径断言与完整资源路径冲突。5 项入口未通过不直接判为产品故障。媒体、功能和剩余证据由 B 集中复核归因。最多余一次整轮，仅失败和受影响范围。

## MW068 第三整轮候选已集成，未交接运行
已收第二轮41段录像审查结果。按 B-CONSOLIDATED-02-FINAL 6a504b85 集中合入，主工程 whole-r03/manifest.json SHA256 481aa40376e80cca2411ce40ada2dc8724d752ed80e20a99e057c49917355a80，8948文件相对上轮仅4源、UIFight。原生六引用已绑定，两个数组以外仅3条同实例stripped映射，剔除后与原文件字节一致。1054节点、818引用无缺失，正式编译、代码、架构通过，Console无error。独立工具静态审查83ecc69c适用a74a首版七项。待核原V10旧加载回调后新场实际播放证据与最后参数，再保护当时最新存档及统一交接。未进入第三轮Play。

## MW068 第3整轮独占交接 2026-12-12 13:16 UTC
Main whole-r03/handoff.json SHA a86f809fdc7b87a026254053a5e19474ced7b7a0b587450692c7c43151626f24。R-exclusive-battle-whole-r03 仅 /root/battle_acceptance。主产品481aa403，最终工具5e178a21覆盖静态基包a74a，独立补审198f5cd8，现场依赖7c676711、双参数dde9d5c2。7项顺序不变，原第37项末尾另录V10，区分显式旧回调与自然行为。唯一最新131623Z保护37c0c058，7值与镜像已核，交接前Stopped无备份。根A/B均停主写和Unity操作，待整批明确归还。原窗口MP4，按例正常恢复，普通失败继续，无逐项补跑或第四轮。

## MW068 第3整轮归还
A 已接回。归还c524caf8、台账02b917df、主工程 whole-r03/ROOT-RETURN-READBACK.json SHA256 cb6cd3f2dbdb1d3758a741373b581de4ab3656c5273afb4904d2d756440943f5。七项按序一次入口全过，逐例终审恢复通过。独立重算9745文件并集无漂移，10段窗口MP4与capture逐SHA匹配且均closed/exit0；当前原7值、typed3和镜像精确，Stopped无备份。V10旧回调为显式触发，新场实际失败零奖励。回城NPC气泡约77ms溢出列共存观察。已用3/3，不再实跑。保留功能、录像和规范独立签字及81项最终结论待核，工单尚未置完成。

## MW068 最终交付
候选481aa403，独立三签通过，81项按约定范围通过，34复核、44复用、3范围说明。已核B acceptance/whole-r03/FINAL-EVIDENCE-INDEX.json 19a05d43全部75项、whole-81-readback-r03/MW068-81.json 0c5c4d6e全部277项。101007/101012隔离通过但自然前置未过，112四个地区品质条件未实现，保留MW046范围。界面观察与V10显式回调详见交付报告。仅更新MW-068，2026-12-12 13:49:58 UTC回读done，9条证据；数据库68项检查missing/changed/dangling均空。Unity已停，无第四轮。
