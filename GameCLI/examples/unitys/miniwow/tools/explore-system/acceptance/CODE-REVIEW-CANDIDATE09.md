# Candidate09 独立代码、职责及来源补充审阅

结论：candidate09 在本报告与保留的 candidate08 报告合并覆盖的 C01、C03、C04、C05 静态范围通过。未发现尚未关闭的确定规范或职责缺陷。本签字不覆盖功能实跑、动态UI、编译程序集身份、生命周期实测或用户档恢复。

审阅者 `code_review`，日期2026-12-10。未参与产品实现，未修改产品、配置Excel、用户档或数据库，未操作Unity。独立阅读后向开发退回缺陷，由开发修改。08原报告保留；本报告仅扩展到最终09候选。

## 候选与范围

- 清单：`client/Library/GameCLI/ExploreSystem/candidate09/manifest.json`，SHA256 `adab13f1a1617f45e9687863e70a689fe0a0e9ef6f972a9151e03bc81df2107e`，8074项。独立逐项活hash核对零漂移，policy按不可变快照及logicalSource归一比较。
- 相对08：五个原生普通页根、四个Editor源、六个runtime源（含MapCell纯XML）、三份policy快照及MECHANISMS改变。没有业务Entity、原表或导出配置变化。未把快照目录更名当成新增政策。
- 原HEAD仍为 `40fee36d6a7340090c87e73131bb65eb3369f5b2`。08原86个手写源范围延续，09新增涉及原审阅集合之外五个既有文件，合并为91文件、其中14个Editor文件。覆盖完整变更、必要原方法与调用方；新增源按08报告所述全文读审。不是全仓库逐行审计，原dirty六项规划文件不归作本轮实现。
- 未变的HP、医院旧单位/已付截止、Freeze v3/单次Commit、Graveyard、attached门、强类型请求及资源所有权结论，精确复用 `CODE-REVIEW-CANDIDATE08.md`。原方法索引全部SHA重新核对一致；309项原表/导出独立比对证据可复用，未伪称09重跑309项。

原始证据目录：`client/Library/GameCLI/ExploreSystem/acceptance/code-review-r01/`。09主证据是 `audit-candidate09.json`、`scope-candidate09.json`、`actual-reference-reads-candidate09-addendum.json`；后者列18项本次实际阅读的方法/范围与SHA，并连接未变的 `actual-reference-reads.json`。清单用于确认身份，不代替人工阅读。

## C01：规则与人工规范

|检查|读取结果与界限|
|---|---|
|code-candidate09|passed；273 sources，逐项sourceSHA与活文件一致；10个review提示均与08相同，沿08逐项人工判定，不称零提示。|
|architecture-candidate09|passed；327 sources、13系统，逐项sourceSHA一致；不据此覆盖任意反射、动态派发或Unity程序集行为。|
|Editor人工审阅|四个09差异完整读审，核英文XML、命名、逻辑分组、成员顺序、120列、原生作者及队列职责；新增代码无超120列。Editor自动检查仍只有namingSources，不称全Editor自动规则覆盖。|
|compile-candidate09|completed、waited=true、isCompiling=false，响应UTC08:06:55。只读取现有原件；原件无sourceSHA，不据此独立签C02或程序集身份。|
|console-candidate09|读取原件UTC08:07:44，error条数0。是该时刻记录，不代表本审阅者运行了产品或覆盖全部动态分支。|

四份检查原字节副本及SHA保留于专属证据目录。06退回的长行与动画名称重复问题沿08已关闭，09未重新引入。

## C03/C04：D05 页面根与借用契约

实际读 `MiniwowExploreLevelSetup.Page`、七个调用、Supply作者、窄修作者和队列，以及三个受影响页面的完整目标方法和调用方。

五普通页BigMap/Cloud/RewardPreview/LevelTips/HornReward使用普通Stretch Rect根，继承系统Canvas。Level/Horn显式popupParent=true，保留自身Canvas/Scaler/Raycaster；二者已挂dialog后在原 `PrepareBackdrop` 恢复stretch，再调用原Capture。其原因已实际核 `GrowthPopupBackdrop.Capture(previous)` 对previous自身Canvas/Raycaster的借用，不是任意按名称删组件。共享helper与关闭释放协议未改，原小地图自身Canvas也保留。

Preview唯一自身Canvas读取改为实际祖先rootCanvas；没有第二套适配器、父页借用协议或业务状态。实际UISystem.CreateWidget重载只归零offset等，不保证修复旧根anchor，因此在既有已挂层回调恢复伸展有明确必要性。

`RepairPageRoots` 沿现有PrefabUtility作者逐页加载、比较子对象/Metadata、只修根、保存并finally卸载；全作者同步普通/借用根区别。已阅读 `page-roots-native-fileid-preservation-audit.json`：五页仅rootGO/Rect及三根组件移除，子文档未变；两host完整原生字节保持。该审计是静态修改范围证据，不是本人的运行或视觉签字。

## C03/C04：D06 同页切区与固定格恢复

实际读原反编译 `UIExploreMapView.SelectedMap/InitLevelMap/InitHeroes` 完整分支，原机制复用地图页并刷新子展示。目标 `BattleSystem.OnExploreAreaSelected` 现在仅对当前存在的UIBattleEntry调用原RefreshEntry，已关闭页面拒绝迟到重开。实际核UISystem.TryGetWidget/关闭所有权及TaskGuideTarget.OnEnable/OnDisable；没有放宽重复注册、加页面代次或改框架Destroy语义。

RefreshEntry仍从唯一村庄/地区快照刷新固定关、区域背景/标题/预览、随机入口、探索者与任务，并关闭旧stage展示。已读InvalidateArea、roster/detail的清场景与camera/RT流程、背景实际sprite及detail ready的ACK条件、ExploreSystem.OnAreaViewed当前区域核对；未发现这次同页复用遗漏额外业务提交或伪造资源已显示收据。

本审阅曾退回确定遗漏：1→2使固定格OnDisable把elapsed设-1并停动画，2→1只SetActive会保持停止。09修复在SetActive之前捕获 `fixedAvailable && !activeSelf`，之后仅该false→true分支调用现有Open。实际重新读Open/Update/OnDisable：同态刷新不重播，原0.5秒转idle与动画常量不变；MapCell文件除说明XML无机制变化。静态缺陷关闭。

M160353只有1→2实际证据，不能代替新增2→1分支的真实返回验证；该动态签字留给R。

## C05静态来源、政策与未运行边界

源漂移仍按08保留的stale结果处理：实际旧方法和真实目标重载已读，没有刷新研究baseline。09新增方法/SHA详见addendum索引，原方法与配置不变证据保留原件。

已实际比较三份policy快照：UI教训记录五普通根/两借用host与同页刷新；workflow更正历史手工录制命令的固定灰边描述；README新增生产帧预检四项隔离检查，实际时钟为PartyReviewObserver.Snapshot.frame，而非被CLI过滤的getter。MECHANISMS的D05/D06描述与上述实际源码及M有限范围一致。这些文本不扩张本人的动态验收结论。

本报告没有操作Unity，没有观看或签署本候选真实画面，没有执行卸载/重装、旧payload、重启/已付截止、往返动画或最终档恢复。薄验收脚本 `run_lifecycle.py` 的准备与离线检查是独立辅助工作，不计入本次产品功能通过项。最终三签中，本报告仅提供有范围的规范/职责静态签字；功能与原过程UI仍须各自独立报告。
