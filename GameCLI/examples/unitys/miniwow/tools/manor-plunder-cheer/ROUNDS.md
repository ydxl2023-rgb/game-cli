# 抢夺与助威共同验收台账

原授权最多 3 轮，首轮计入。第三轮结束后用户单独授权一次专项修复与验收，至第四轮总计 3+1。用户随后明确追加最多两轮收尾验收 R5、R6，全部通过即停。沿用领地采集及祝福联合 4/4、秘境 3/3、战役 2/3 的已验部分，不重开历史轮次。独立审片、配置复核和业务复核共享本表。冻结清单由 freeze.py 在 c92cb75a 的改动上计算，未提交。下述目录相对于 client/Library/GameCLI。视频与存档仅保留在本机。

## 开发检查

每次执行使用当时全档和完整原生命名空间双镜像。各运行目录的 protection.json、source.json、transactions.jsonl、checkpoints、actions.jsonl、recordings-000001/video-index.json、restoration.json、duration.json 对应原始记录。按实际生成文件为准。历史辅助档从 Campaign-R2Main/20261217-044451-75994808/checkpoints/00020.json 读取，已核上游哈希和恢复，未使用另测 00021。未启动新档自然经济验收。

|目录或记录|结果|
|---|---|
|ManorPlunderCheer/export.log、compile.json、apply.json、lake-completion-apply.json|雷恩对话、关卡和章界旧断言扩展后正式导出，19 层原生生成完成。首次 Helper 元数据冲突已修。|
|ManorPlunderCheer/check-1797487466605-*.json|Manor、Home、Task 专项通过。全局 ViewportSafeArea.cs 48 和 FirstRechargeSystem.cs 96 的 OX007、后者 145 的 OX013 为未改文件。架构 9 处条件编译未覆盖，保留历史边界。|
|Continuous/Plunder-Dev01/20261217-055828-c0bb1e37|误选不含 MiniwowProgressProbe 的中间 DLL，Home 查询超时。异常封片后两份恢复精确，改用实际 New-route 产物。|
|Continuous/Plunder-Dev02/20261217-055944-ce4aadd6|现有辅助档无额外补给。首次实点领主 26、实例 37。预估前后同一哈希 f32ab1d3，派工 141 对 67，重启结果玩家得到 83038×12。发现末格和按钮重叠、攻方预估为零，已修复后重新制作。|
|ManorPlunderCheer/assisted/delta.json|仅主线分支向隔离副本添加不足材料，输入 8bcc5da1，输出 7d9ecc50，逐项余额及完整哈希见原件。已有 16 名可用英雄，无新增英雄。|
|Continuous/Plunder-MainCheck/20261217-060310-11a47e92|辅助主线前三项实购并逐一手领，00013 已领 62814，未领取 62815。|
|Continuous/Plunder-DevCheer/20261217-060533-92954584|同正式构建。取消前后哈希 912f09d7，一名助威工人支援 39 对 26，重启后 39 赢得 83056×12，再次完整重启。没有派发 64224。|

## 第 1 轮

[冻结清单](candidates/R1.json) SHA256 5c1e48664881d20e2224b2e2a26b0ccbb3808b369d1c17c53e16f9dc91445dc3。独占 Unity，外部观察器 PlunderB1New。执行顺序为多尺寸、抢夺分支和主线。主线沿用同一父链的 MainCheck/00013，其余分支只从原始 00020 进入。抢夺和助威分支不并入主线。

[独立复核](independent/R1.md)未通过。实测目录均在 Continuous/Plunder- 前缀下。

|批次和目录|时长|结果|
|---|---:|---|
|R1Layouts/20261217-060746-d597ad1d|59.82 s|五档实点，橙色区下溢。|
|R1Raid/20261217-060846-408735f4|168.78 s|本人攻 26 号点 35，派工前后 0，邀请后攻守 326/62。在途重启，00009 得 83038×14，00012 再启共一收据。本人点 25 被 52 抢得 10。单件反馈偏低。|
|R1Main/20261217-061136-054e26c4|122.71 s|同一辅助链继续，103007 的第 1 队显示在下路获胜，其余两路失败。62815 尚未完成，00006 保留败局。|

### 集中修复

- 取消即时 Power 指令，预估后只在正式派工扣除使用卡。单独购买仍按一次一张扣钻。展示从实际队伍求工人原力，助威和卡率分列，合计才计疲劳。保护标签用助威人数门槛。
- 六路地图和全域队列分开，按需创建原生 QueueCom 并复用，召回和前往重查 UID、实例。原场景 xian_0～5 三套节点恢复，入库动效依据该实例到期和本人胜利。
- 保存分倍率奖励组并兼容旧汇总，显示带符号收益。RewardPanel 源高 478，实例高 939，按高度关系将内底板延长 461。LootScrollCom 恢复原视口裁切，缩短内仇人视口 51，攻击者战力条上移 46，日志时间宽度调整。
- chapter.py --verify 只读核表。辅助主线先真实消耗祝福材料到 29，预留最后一级给原引导。追加回切实点、改阵买卡与撤销、本地防守和弱方助威检查。
- 独立进程 116 项通过。Unity 编译、dry-run、apply 成功。Manor、Home、Task 专项通过，全局历史问题同前，见 ManorPlunderCheer/full-r2.log。

## 第 2 轮

[冻结清单](candidates/R2.json) SHA256 a336f383ad8e3f8d639c0084673422d1b520bcdb2f456a07c819fbeed6fbe371。观察器 PlunderC1NewNew-route。主线输入为 R1Main/00006，SHA256 2797ecb8a8903e1e00e8ce731331117b81d73adee759109d348f5806b7af00c5。其余各从上一批 00020 隔离运行。

|批次和目录|时长|结果|
|---|---:|---|
|R2Layouts/20261217-062938-db45eead|72.26 s|五档底框已完整。回到 1920，第一邻居和仇人同为 26，外部观察器按 UID 找到两枚按钮，拒绝派发，属工具定位失败。|
|R2Cards/20261217-063051-1de7ae49|142.97 s|26 号点 37。钻石 12966→12936，卡 0→1，改阵取消哈希仍为 482fd681，重新确认才扣为 0。受邀后力量 330，最终初始 16、本人获 83041×16，00015 再启无重发。本人 24 号点由 52 赢得 83047×10。|
|R2Defense/20261217-063314-805c8a60|122.48 s|39 来袭点 19，实派防守并确认求援。攻 73 守 241，初始 10，本人防守赢得 83038×10，00008 再启一致。|
|R2Cheer/20261217-063518-f7dac83d|154.69 s|取消再进，工人切换，39 号领主守点 51，攻 70 守 156。初始 4，39 赢得 70008×4，本人 0。另点 22 被 52 抢得 70064×2。完整重启两次。未抽到受助方落败。|
|R2Main/20261217-063753-d2e4f935|195.44 s|祝福 2→29 逐级核销，预留最后一级。重新布阵，103007 第 1 队（下路）胜，第 2、3 队第三波败。00034 的 SHA256 为 5ccddf3a1ee728447bd9dcdeee9bc4a30ed6252d70c67c1c77de798e5f87b0e6。|

以上已终局实例均剩余 0，双方仅胜者获得实物，衰减和额外补足都是 0。物品已到账后关闭奖励只确认提示。各分支不合并，全部逐值及命名空间精确恢复。

[第二轮独立结论](independent/R2.md)未通过。分组见[列表与战力卡](independent/media-list-cards-R2.md)、[防守和助威](independent/media-defense-cheer-R2.md)、[章节及祝福](independent/media-chapter-R2.md)。

### 集中修复

队列、奖励重用项目原生动态列表，消除 6 行、24 格截断和手工克隆。补强读数对比。外部观察器以来源列表加 UID 筛选，回切另验 sourceIndex=0。手指条件仍需真实引导。保留已占点和僵持分支。主线只对 R2Main/00034 隔离副本追补 31125×7030、31127×5535、31129×7030 和 77101×14，计划按 UI 真实升星和治疗。操作前已核技能资产、本人钱包与原生命值。未新增英雄，保留全部历史血量、装备、地图、工人、战斗和已领任务。

## 第 3 轮

[冻结清单](candidates/R3.json) SHA256 e81cafa8b8e8ed55d13bbef6d00c3b7291e95ead646d93f8ac9f3028fd91985a，共 210 个文件。首次启动前，外部观察器依据 Assembly-CSharp 哈希拒绝引用规范修复之前的 DLL，没有创建测试目录或进入 Play，见 ManorPlunderCheer/R3-before-entry.log。用相同冻结源码编译 PlunderD2New-route，复验 210 项全等后正式开始。最终编译成功，Manor、Home、Task 均通过，full-r3.log 仍有原三条错误与九个条件编译边界。

|批次和目录|时长|结果|
|---|---:|---|
|R3Layouts/20261217-065941-21be20ee|64.6 s|五档、回到 1920、首行访问 26、回家与置顶 52 均派发。此样本同 UID 重复的是 52，未再现第一行同时为仇人的情形。|
|R3Queue/20261217-070046-7a8d8271|45.2 s|移动中的 res_5 未满足外部观察器稳定矩形条件，超时 moving。点击未发出，打飞、插队和队列访问未验。|
|R3Support/20261217-070132-70ea99ba|107.7 s|五次受邀，含攻守两向，选择一人后受助方均领先，五次队列召回后无助威工人占用，最后无可用新邀请，重启精确恢复。无实机助威败局。|
|R3Defense/20261217-070320-8824bd03|145.14 s|本人点 23，攻方 39，攻 64 守 242，守方获 70008×4，初始 4，损失、补足、剩余、攻方实得均 0。重启一致。|

[列表及队列原案审片](independent/media-list-queue-R3.md)和[助威与防守审片](independent/media-aid-defense-R3.md)均保留原片 PTS。取消最后一名助威工人时，总战力与受助方已有兵力显示不同。原 UIManorResWorkerView.OnWorkerChanged 和 OnHalfSecond 对空选仍发预估，RefreshSelfPower 依回包合计显示。当前 UIManor.Preview 将选择合计用于 labels[9]，空选未请求重新投影，故出现 0。已记缺陷。动态奖励图标比数字晚约 47 毫秒，未据此认定重复或遗漏入库。上限内无后续复验轮次。

R3Main/20261217-070546-b7651ef5 的输入为 ManorPlunderCheer/assisted-stars/preferences.json，SHA256 48ba3de760895e264ab95e70c1e109886b4f98a081878d52bb5e3576f3e915ec。delta.json 指向 R2Main/00034，差异限定在 village.items。各次实跑的核验索引见 [EVIDENCE](EVIDENCE.md)。

R3Main 用时 1817.63 秒。[前段](independent/media-main-a-R3.md)、[中段](independent/media-main-b-R3.md)、[跨章和橙装](independent/media-main-c-R3.md)、[末段](independent/media-main-d-R3.md)按 10 段原片分组。三人经 68 次实际升级至 24 星，治疗后再布阵。月影湖 7～14 均三路获胜。探索 4 级第 33 次付券搜出 defId 12，检查点 00179，00182 三路击败 203005，00186 已领 63002。橙甲和 14 人入驻均已达成。

[第三轮终审](independent/R3.md)未通过，累计 3/3，停止。主线 24/59，最后已领 63010。63014 进行中 4/5。310103 两次只读命中通过，实点 ShopPointer 返回空，未得派发或打造证明。原生界面仍在配方列表。保留末点和工具失败，不将缺证计作产品拒绝。终检使用 client/Library/UnityCLI/UnityCLI.exe 的 run status 和现有 console error 查询，ManorPlunderCheer/final-status.json、final-console.json 显示停止未暂停、错误 0。MW024-player-backup.json 不存在，无 ffmpeg 进程。

## 用户追加专项 R4

2026-12-17 按要求先关闭并重启目标 Unity 2022.3.61f1，PID 80408 → 73852。核对 R3 清单后修复。R4 冻结 211 项，摘要 6d59db33e92f48ffa4ef3ae6c2479ec4ec3ca4e65be9e9e2f67ca0606d432004。沿用前三轮证据，不重开已通过用例。

- 对照原 UIManorResWorkerView.OnWorkerChanged 和 OnHalfSecond，助威空选保留 Detail 从争夺点读取的两侧力量。仅本人防守时单独写入本侧预估。参考 VMShopProductCell 和目标 MetadataSyncFactory 的 SyncSprite.Sync，VMManorGrant 直接交付已装载 Sprite，避免异步字符串加载期间空帧。原生制作 dry-run、apply 及编译记录见 ManorPlunderCheer。full-r4.log 中 Manor、Home、Task 专项通过，历史全局问题保留。
- 取证工具对移动资源点保留实例、顶层命中和连续稳定性检查，80 毫秒内容许相对位移小于 15%。装备按钮在同帧核对归属、射线与点击。首次抢夺沿用当前录制段，避免嵌套。没有自动重发变更指令。
- Queue 57.32 秒，实点购买打飞、驱离、插队和召回。Support 81.48 秒，四次空选对比后派出、撤回并重载。没有实际助威败局。Defense 93.79 秒，受邀增援后守住点 25，83031 × 10，损耗与补足均为零，重载核对。以上三条独立分支均恢复，不合入任务链。
- Main 从 R3Main/00224 接续，未追加资源。此前两次辅助增量仍属辅助验证。

Main 211.94 秒，63014、63015、63016 实领并核唯一收据，见 [逐项进度](PROGRESS.md)。63017 需要通关月影湖 16。进入 103015 集结时 MiniwowPointerProbe.Poll 在 08:28:01 UTC 返回调用取消。actions.jsonl 中 Cancel 回读为 clicked，7228 帧已派发。停止前 UIFight 位于顶层，没有 DepartClick，未发起新战斗。保留工具失败，不判负，不重发。00019 和 00020 只差旅馆、领地、医院与挂机数据。

[领地审片](independent/media-manor-R4.md)覆盖 86 次点击和木材奖励首帧，未再次获得钻石同态。打飞画面存在裁切和底边横带，插队入口跨出卷轴。详见[主线审片](independent/media-main-R4.md)、[独立结论](independent/R4.md)和[原始索引](EVIDENCE.md)。四组 5 段原片与 PTS 摘要通过，四组双镜像精确恢复。ManorPlunderCheer/final-status-R4.json 和 final-console-R4.json 核对停止、未暂停、零错误。无活动备份和录制进程。冻结复核 211/211。追加授权已使用。

## 收尾开发与 R5

先核 R4 清单 211/211。2026-12-17 复查 development 源码索引 stale 559，未刷新基线。ShopSystem 及目标 UISystem.CloseWidget(Type[], complete, immediate) 沿用按类型即时关页，当前项目把原 OnGather 中的关闭移至 FightRuntime 首次 Assemble 完成，保留前页到集结接管。原始入场依旧使用 BattleGatheringView.TickGather 分组时序。原牌动画 UIManorCardAnimView.OnShow 使用 cam_a、cam_b 和零偏移，原资源详情插队与打飞按钮近乎同位。本地需同时提供助威及卡片，插队移到下一行。SkeletonGraphic 在当前画布下缩至原先的 54%，补齐底色。打造进度填满后等待帧尾再换页。

- 本机 Plunder-GatherCheckColdMain 从 R4Main/00020 进入 103015，只测到集结就收尾。Unity R4-editor.log 的 GatherProfile 累计 9、17、616、618、1153 ms。首次重建前观察器依赖摘要不符，守卫在进入 Play 前拒绝，按新 DLL 重建。临时计时代码已移除。三次独立开发测量的 GatherClick.workMs 依次 1158.88、1017.30、991.34。5.87 秒峰值的全部来源尚不能确定。固定关卡 FightRuleSnapshot 仅读取出战者及三路波次引用的模型，保留冻结后的技能列表和原结算公式。未发布的新战报将独占的规则传递给运行时，旧档回放保留复制及兼容迁移。
- 上轮 Cancel 回读显示 7228 帧输入已处理。按实际 MiniwowPointerProbe.Poll 的只读语义，遇调用取消只在原期限、相同录制进程下重查同一 ID，不重发 Begin。用 R4Main/actions.jsonl 末项回放一次取消，得到一次 Begin、两次 Poll、一次 dispatch。三次开发自检均精确还原。
- ManorPlunderCheer/compile5c.json、dry-run5.json、apply5.json、full-r5c.log。Manor、Home、Task、Battle、Blacksmith 专项通过，全局仍有三处历史错误，架构未完全覆盖。领地原生制作 325 图。独立进程 [125 项断言](isolated/result-r5.txt)包含实际助威 4 胜 1 负、平局冻结重载及召回。满额夹具仅用原工厂补齐独立领主池，经 50 次真实邀请校验从第 5 人触发保护，第 51 次拒绝且不修改账本。此为容量测试，不证明 Unity 自然达到人数。
- 候选 216 项，SHA256 6ce8840563a0d777f06cd52a970669ccc120687ddcc7b7b183f36c061a7b7143。Queue 实点卡片，AidMain 沿用 R4Main/00020 的隔离支线，仅将 83031 从 0 补至 2340，见 assisted-aid/delta.json。主线从同一末点直接接续，不并入支线。

[第五轮终审](independent/R5.md)主线通过，整体未通过。Queue 39.50 秒、AidMain 129.65 秒、Main 3495.77 秒，累计 326 个快照，24 段录像。主线 16 次集结均出征，103015～103030 三路获胜，连续新增 32 个唯一任务收据。第 33 章对话 3051、祝福 30、采集、塔 16～70、9014 抢夺均已实领及重启。具体操作见[59 项逐位状态](PROGRESS.md)及终审所引九份审片。保留主线末点，不继续发任务。另测六次助威先派出后召回，无终点败局。卡片横带、三店提示抢先以及助威败局缺证集中移交 R6。

## 收尾复验 R6

冻结 217 项，SHA256 c357487f02b7709b91fec97f31353f40e764eeab155a9e0e0d6e7b42dca14719。只改卡片原生布局、打造成功提示时机及对应复验入口。正式表、争夺事务和任务发放均未改动。ManorPlunderCheer/compile6.json、dry-run6.json、apply6.json、full-r6.log 核编译、原生制作及五个专项。保留全局三条历史问题与架构边界。

- 以 Unity 当前 spine-csharp.dll 读取原 skel.bytes 和 atlas，在两个镜头 2.05 秒处核 root 的 ClippingAttachment 范围 x=-1903～1982、y=-569～1875。ui/uiguaii 是外框下边，ui/ui3 标题左达 -2040。此前仅看到被放大的下边。保留原 graph 中心和独立的背景遮罩，按 720 设计宽内 680 的可见宽度适配整个标题、外框和角色。诊断源码留本机 ManorPlunderCheer/spine-check。
- 原 UIForgingView.OnShow 的进度在完成回调才切 ForgeFinishPage。此前 BlacksmithSystem 先显示成功文案，再调用 PlayProduction。现在制作仅由 AnimateProduction 满条显示后在结果页提示一次，修理反馈、原有提交和支付均未变。ForgeMain 仅续 R5Main/00118，SHA256 fb325b4f6ad5b27b272ef7ff507ba679b7fba28e61d0efa6a3b4742c52978000，复核 63209～63211，支线不累计任务。
- LossMain 独立接续 R5AidMain/00022，SHA256 743bccc5487346b3dd9fe416e0952e5fd067f2f3aa6feb2899e9f35943f6051f。该记录是已实点派遣的原快照。并未引入 00023 后续撤回。未修改时钟、对手或工人。工人 1 助威守方 67，点 78 攻守 212/170。实际离线到期 1797499211742，攻方 93 获 83041 × 26，玩家无分成，工人已释放。助威和抢夺均未加次数，结算收据唯一，重新启动后再次核对一致。

Queue 41.60 秒，LossMain 37.24 秒，ForgeMain 197.47 秒，三组共 4 段原片。见[卡片与离线败局](independent/media-manor-R6.md)、[三店复验](independent/media-main-R6.md)和[终审](independent/R6.md)。R6 冻结复核 217/217。本批本机 30 组运行均已核对原始双镜像、命名空间精确恢复、停止未暂停、无活动录制及 Console 零错误，逐片 MP4 和 PTS 摘要见 [EVIDENCE](EVIDENCE.md)。终检见 ManorPlunderCheer/final-status-R6.json、final-console-R6.json。没有活动备份。原三轮、单次专项与收尾两轮均已登记。

独立终审已签 MW-050 及 MW-053 的本批领地助威范围。两动画原有标题和完整边框可见，三家店六次单件打造无抢先提示，助威失败离线结转和重启通过。回读结果见 [DELIVERY](DELIVERY.md)。按授权到此停止。
