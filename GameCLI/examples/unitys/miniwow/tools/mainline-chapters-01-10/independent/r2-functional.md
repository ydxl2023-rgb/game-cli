# MW-054 R2 独立复验

本轮合并复验 R1 开场交互、购买和探索驱动、未验流程、旅店反馈及其影响。Unity 由同一操作者代执行，以下核验直接读取 CLI、原始配置、源代码和持久化证据。预检 opening-pointer 不计正式输入。独立旧档不会并入新档计数。

## 候选和复用

- client/Library/GameCLI/MW054/candidate02.json SHA256 为 94eeeab841fa00eda5ce5911aef88824216eb1e600523f7a462262881aeb1d4f。复算 11989 个不同路径全部一致。code11 与 architecture11 分别 392 和 479 源文件逐一对齐，0 error、0 架构问题，11 条 review 与 R1 原样一致，沿用 [逐项复核](r1-static.md)。compile11 编译结束，console11 错误 0。
- 对比 R1，运行时变化为 HomeSystem、UIHome、HomeInnWorldView，资产含 UIHome、GuideDrag 和制作工具。配置、业务实体、奖励、任务章界与代表承接未变。沿用 R1 原表和导出、两份第六章旧档、60432 交谈中断和幂等事务、60972 双店解锁专项结果。主城首段任务按钮重新验证。新档账本从本轮起算。
- 原 GuideStoryController 的 Story1_2、Story1_3、OnClickTask1、后续消防与清障操作泡，及 UIFakeGuideFingerView.OnShow/OnAction/OnHide 对照 UIHome.InvalidateOpening、OnOpeningSwipe、HomeSystem.OnHomeShortcut、OnOpeningRescue 和 OnOpeningClaim。携水点击重指摇杆，世界泡实际发起救火，首招由配置动作排除任务栏代办。手指收起有 0.5 秒限制。原版监听全局滑动，本地监听场景接受的摇杆输入，遮挡区域的空滑不保证同效。未证实全部触屏设备表现。
- HomeInnWorldView.Present 对等待原因 Locked、Full、NoFood、NoGold 才显示对应原句，Busy 返回 0 隐藏。只投影现有状态。未改 InnEntity.CheckService、扣费或冷却。实际气泡表现由媒体核定。

## 同一新档

目录 MW054/natural-r2/20261214-104119。lineage 的根为本次目录，source 为 None，观察器 437d88366c6868e772e05e0eede66f05406880ac5371eda5c689ae426113d0d5。

- 005、006 实点跳过影片及确认。009～013 摇杆按下与释放后进入 CarryWater。014 点击 HUD，015 仍为携水 10，016～031 继续摇杆接近，032 世界 RescueClick 命中，036 待领，038 手领，039 跟踪 60002。
- 041 实点 ResourceClick 再取水，045、049 分别命中世界 RescueClick，053 手领。055～059 清障和救人两个阶段分别点 ClearClick，060 自动领 60003。065、066 招募及关闭，071 英雄 125、60004 自动领。前四项未增加经济收据。原作入口差异的功能部分已关闭，影片完整播放仍未验证。
- 073 实点修复医院，074、075 金币 19000→18720，076 手领，077 金币 18740、新增 60101 唯一收据、跟踪 60102。
- 084→086 通过 085 ConfirmClick 购买商品 6001 一次，金币 18740→18710，77001 从 0 到 1，shopPurchases[6001]=1，60102 待领。088 ClaimClick 后 089 金币 18720、77001 为 51，经济收据两张。R1 购买工具故障关闭。
- 094 TaskClick 后 095 已打开医院，材料模板下 Select 可交互，未制作。failure.json 显示 route.py 469 等待 CraftClick 超时。UIHospital.prefab 6705 和 UIInn.prefab 4376 对应旧按钮均 m_IsActive 0；UIHospital.OnMaterial、UIInn.OnMaterial 才按实际配方发送制作意图。归工具失败，60103 起 57 项自然链未验。095 本身不能证明材料卡顶层射线或引导可用。
- 产品引导另有风险。60103 原 1013001→1013002 导航后指向 Consumable/ConsumableShopPage/materialList/0。HomeSystem.OnVillageAction 的 Craft 直接送 ReqHospitalVisit，而 HospitalSystem.OnHospitalVisit 发出无 action 的导航，未见同一路径启动 TaskSystem.OnGuide。章节页 Jump 走 OnGuide。应分别验证 HUD 前往与章节跳转，不能以进入医院代替原手指。
- 60102-claimed-natural-preferences.json 和 interrupted-natural-preferences.json 逐字节同 SHA256 2eb9b38b176d3f9a102d41c50fa6c64ec5b91f9105b40937085489f26669e42d。若改动仅限后续操作、配置和前段入口无影响，保留 R2 前六项，下一候选从该原始三键检查点 60103 继续；禁止重抽、回写、用其他档拼接。

### 余项真实入口及可复用证据

- 60103 与 60109 按页面及配方（Hospital 77101、Inn 77111）定位材料模板的 Select，复用 CompletionReviewObserver.UI.cs 的 CraftReady、Craft，确认 VM、射线、冷却、材料扣除及产物。60104、60105 看真实治疗和探索；60106、60112～14 按现有 BrotherClick、HornClick 和 UIRecruit.ContinueClick 实点。60112 由原影片结束回调结算，RetryClick 仅解码失败时重试原已付操作。
- 60107 经建筑修复确认，60108 商品 6006 的 ConfirmClick，60110 依次 RestClick、按 UIInnHero.vm.heroId 找 HeroRestClick、HeroesCloseClick。60111 从任务前往，实际 MapClick、StageClick、101001 对应 SelectClick、GatherClick、已集结后出发、战斗继续与结算返回。60212 由进入医院发起收入收取，CollectClick 属于铁匠。后续招募 FractureClick、DrawClick、AgainClick、ResultCloseClick 与 PopupCloseClick 须按实际页面、资格及结果操作。控件存在不等于操作已验。
- 可预先准备手动接管，在同一已保护的实跑中以真实可见入口和顶层射线接续尚未操作的步骤，保留同段录像、业务状态与原始输入。不得临场修改工具、调用内部完成方法、改时钟、回写状态、重复扣费或对已确认阻断续跑补证。

## 第八章独立专项

MW054/20261214-104409-late，261.304 秒。source.json 指向 R1 的 0125-interrupted-natural-preferences.json，重算 SHA256 8049c991fd7b31ee6f16693715d9becf49c23654752b0d36974ce89a8de9a889。未据此替代自然链。

- 012～019 旅店消耗 3 鱼，77011 从 55 到 52，批次 4→7。原旅店收入 68 被领取，村庄 25319→25387。125、129、143 各付 17，新增三张餐费凭证，余收入 51。新增探索收据和真实副本，R1 断粮阻断已在该档闭合。
- 020～031 实际 201002，税金 +75、结算金币 +1000，村庄 26462。76005 从 4 至 10。032～062 制造 110101，兽爪余 2。127 个人余额 500220→500035，实例 10 替换 4，村庄 26462−67+185=26580。60980 达成 3 人。066 领取后 072 余额 26590，45 张收据，跟踪 61082。
- 076、078 章节跳转，080 确认 60016 修复。081 已一级，金币 26590→25490。081、082、084 首个可交互按钮是 UIBlacksmithUpgrade.CloseClick。此时 input=true，页面尚未关闭。late.py 242 再开章节页时 TaskChapterPlate 未获得顶层射线，超时。083 失败段无有效动作，不能用于证明交谈成功或判定产品故障。归工具漏关真实结果窗。61082、61088 对话、白品和绿品两店成交、装备人数及后续业务未验，MW-034 不签收。
- 接续仅限专项 0085-interrupted-natural-preferences.json，重算 SHA256 27a46a52dc48d73c4ee68aea5fa6d47688949058f262cad65e8e6fd2fdc42e2e，与 086 一致。持久态 60980 已领、61082 进行中且无交谈凭证、60016 一级、25490 金，原 45 张收据。恢复后以真实当前界面为准，若仍有结果窗则先实点关闭再前往，不重复修复或扣费。其余同类店铺修复也要核对结果窗与顶层射线。

## 恢复及签收

分别复算两组 protection.json 的 archive、completeNamespace、typed 文件与镜像 SHA256，全相同。独立按键排序规范化后，原生命名空间 7 值与 restoration.namespaceHash 一致，为 dae9e06543a8a7996d12fc23f583c242b635dee682b706b157027b85b28d31ee；3 键与 typedHash 一致，为 1d69c251efa05cb84fa58d982fed1aebd0948b84393502546f62fd0dc66e0f93。typed-backup.fingerprint 与 typed-restored 逐项相等。两次 exactNamespace、exactTyped 均真，Editor 停止未暂停，无备份活动、录制 PID 或清理错误。final-console 错误均 0。未访问实时用户存档。

**R2 整体未通过**。静态检查与存档恢复通过。自然链完成 6/63，开场入口和购买问题已复核。60103 与 61082 两处工具失败阻断各自后续，60103 引导覆盖另须比对 HUD 和章节入口。R3 限同档连续链及未验和受影响项，保留有效前段、独立迁移和旧档证据。禁止将不同输入拼为全流程。
