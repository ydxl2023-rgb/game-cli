# MW-037 独立整体验收

## R1 未通过

冻结记录为 client/Library/GameCLI/MW037/freeze-R1.json，UTC 2026-12-14 15:12:21，SHA256 为 5bdb5bb03c13b8fcf9d647d123e97951512c1837a4ce738167b0b541c5a5a04e。独立重算 1308 项，缺失和不匹配均为零。原始证据下文相对 client/Library/GameCLI/MW037。主 Agent 单独执行 Unity 与录制，验收只读核查候选、原始数据、事件与时间索引，未操作游戏、修改存档或产品。媒体画面结论另见独立审片记录，本文不以命中或 PTS 代签可见表现。

### 可确认范围

- 原版 UIMainView 分开创建 UIMainActivitiesCom 与 UIMainFunctionBtnsCom。后者按 tbmainfunctions 过滤，功能 2 对应 1019，红点 113000。PlayerProxy.IsFeatureUnlock 使用服务端集合，OnFeatureUnlockNotice 发布并按 ShowPopup 过滤，条件核对取 FinishedChapterTasks。TaskProxy.UpdateTask 以 status 2 加入。第 13 章 61316 已领奖才开放，1055006 为弱引导 FunctionBtns/0。原枚举 OpenSystem.DailyTask=1，未查到该页面调用 RequestOpenSystem 的直接证据。正确显示后提交是工单明确的产品规则。
- 独立核对 propDaily.xlsx 和导出 DailySetting、DailyPool、DailyStage，按原表复算两池、三阶段、11 行任务的标题、原条件编号和参数、目标、跳转、奖励。两池分别 7/11 行，每行目标 1，奖励 20005×10、70008×20。阶段 30、60、90。TaskRewardDisplay 对 20005、70008、83008、70047、81001 均有记录。UIDailyTask 和 UIDailyTaskRow 两份资产表共 20 项原图、登记 SHA256 与导入文件一致。UIDailyTask*-metadata-False.json 为 5/5 与 8/8，issues 为空。冻结清单未覆盖复用的 Task/UIChapterReward.prefab 与 Task/UIChapterTaskReward.prefab，需补依赖身份。
- 原 UIFundTaskMainView 依 ActivityProxy.IsOpen(ActivePass) 决定是否显示战令页签，关闭时取消红点和定时器。UIDailyTaskType2View 只更新类型 10 的现有任务，状态稳定顺序 1、0、2。领取提交全部状态 1 的 ID，使用 TaskProxy 默认 Popup，Scene 与 Backpack 不是本页调用。阶段请求无参数，服务端以 progress.received 和 dropItems 回传。批量阶段奖、UTC+8 零点过期和无建角日期的旧档起算采用本轮批准规则。原客户端 nextTime 为服务端毫秒时间戳，未证明具体时区与未领策略。
- 静读 HomeVillageEntity.Daily、RecruitEntity 及 Dynamic、HomeVillageEntity.Dungeon、医院与旅店收款路径。候选以村庄提交前的真实招募、随机集结首次扣费、非空收款和开放后的登录分别更新独立进度。领取使用 ActivityCandidate 副本，复核日期与状态，物品与任务或阶段收据同次 Commit。日常与主线收据分离。该结论只覆盖调用和数据路径。每日积分跨日、退款或中断、重复领取、重启后的防重没有真实开放档证据。
- DailyTask-candidate、Task-candidate、Home-checks、Recruit-audit、Master-audit、architecture-candidate 的 JSON 均 passed。compile-candidate 完成等待，console-candidate 的 error 过滤结果为零。静检没有验证下述语义与视觉问题。

### 产品与规范问题

1. 功能列表位置与引导语义冲突。Home.json 201 集市在 202 日常之前且可见可用。UIHome.Invalidate 按可见序号依次分配间距 112。DailyTaskSystem.InstallDaily 只增加日常并把 FunctionBtns/0 注册给它，实际仍在第二位。原 1056 需 62701，1013 需 61431，因此原版 61316 已领至 61431 未领期间首位才是日常。保留现有集市可达性时也要同步可见顺序与目标，不应只改手指。R1 的 006 证明集市当前处于首位，解锁后位置为代码推断。
2. 原 DailyTaskCom 的 Progress1 只在可领显示，Progress2 只在进行中显示。已领时两者都隐藏。UIDailyTask.Invalidate 持续填入进度，未实现双状态样式。DailyRewardBox.n15 已领勾选、SetBoxes 两层 ef_baoxiang_kelingqu_1/2 与对应移除路径缺失。原版每次领取前后应核特效、遮挡及对象清理。
3. ShowItem 与 ShowStage 共用居中 600×260 弹框。原 OpenScoreBubble 与 OpenShowRewardListBubble 按触发物及箱体锚定，带箭头。当前缺少对应组件布局和原操作反馈。未见战令打开时的切换和红点逻辑，当前无活动服务端开放证据，不要求虚构开启。
4. DailyTaskSystem.OpenWidget 两处没有显式 IsActive 前置，关闭数组声明不符合项目格式。HomeVillageEntity.daily 直接暴露 state.daily 及可写字典和集合，外部可绕过事务。Refresh 只比较进度键数量，若以后同键从 1 增至 2 不会刷新。当前原表 11 行目标都为 1，后者属于接口限制。Presented 只看背景、行 VM 数量与组件状态，不能证明实际行完成绑定或画面就绪。
5. 80003、80004、80007～80011 的塔、竞技场、采集、抢夺、扫荡、藏品、助威未见成功观察来源。OnGoto 仅核引导配置存在就关闭，不能证明消费者就绪、前往成功及失败恢复。不得把指南数据存在当作玩法可用。

### 实跑和恢复

- 20261214-150733-preflight 用时 123.26 秒。核对 unlock 与 manual 原 MP4 文件哈希和 PTS 索引，分别 251 帧至 10.431 秒、103 帧至 4.261 秒。024-initial-persisted-daily.json 保持锁定，无 daily。
- 20261214-151235-R1 用时 83.30 秒。003 与 022 的任务内容及 56 条村庄收据一致。004 与 023 都是未领前置、入口不可见、Invalid、page 未开、period 和 createdDay 为空。002 自动首充无事件，007 手动首充仅发已渲染的 OpenSystem(4)，隔离 61431 拒绝该参数且进度为 0。009、011、013、016、019 依次为 1080 宽、2160、2340、2400、2400 安全区和 1920 高。005、014、017、020 顶层命中并接受 CloseClick、Day5、Day4、CloseClick。021 无失败，024 关闭。shared-window-video/capture.mp4 与 manifest 哈希一致，shared-pts.json 为 313 帧至 13.010 秒，最近视频 PTS 为 1.929、7.759、9.875、12.014 秒。这些是共用接口与锁定检查，未执行每日任务页实点。
- 两次运行分别校验 protection.json 下全档、完整命名空间、类型化备份双份文件哈希与登记一致。typed-backup.json.fingerprint 解码后逐条等于 typed-restored.json。两次 restoration.json 均 exactNamespace、exactTyped，namespaceHash 与各自保护记录相同，值为 dae9e06543a8a7996d12fc23f583c242b635dee682b706b157027b85b28d31ee。结束时未播放、未暂停，活动保护、录制进程和恢复错误为空，R1 final-console 错误数零。无本轮正式工具失败。
- 业务未验包括 61316 真实领奖、1019 开放、61431 的查看和拒绝、日常两种以上实际事件与失败防重、两类奖励、日切、离线及重启。每日页多尺寸射线、列表复用、弹层、输入、关闭重开、迟到回调、动效与动态素材均缺运行证据。第十章历史专项档不能证明新档连续通关。MW-037 修复本单机制后，待 MW-078 按合法流程达到第十三、十四章再联验，不能标 done。未使用 MW-054 或 MW-076 轮次。
主 Agent 传达用户批准的修复口径为保留现有集市可用，并在 61316 已领至 61431 未领之间把每日任务排在首位。该批准不改变 R1 冻结候选判定。

## R2 独立差异复验，仍未通过整单

冻结记录 freeze-R2.json 的 UTC 时间为 2026-12-14 15:20:05，SHA256 为 f9376bbbe6468ae7263cf53d23926724a83cf2bae589e9bd6a3a3c6e923734f6。重算 1329 项全部一致。相对 R1 修订 11 项、增加 21 项，已纳入复用奖励页和条目预制及 meta。DailyTask、Home、Task、architecture 的 repair JSON 均通过，compile-repair 等待完成，console-repair 与 console-applied 的 error 过滤结果均为零。两份最新预制所有非零内部 fileID 均能解析，metadata-False 为 5/5 和 8/8、issues 为空。页面 16 项与行 5 项图片源、登记及实际导入文件 SHA256 均一致。

- 已静态确认 InstallDaily 在刷新前选择目标，UIHome.Invalidate 同步排列实际槽位，领取市场前置后重新刷新，按批准口径保留集市可用。两处打开均加了激活判断。CaptureDaily 复制进度和两类收据，刷新比较键值。Presented 对照实际 content 子项数量、激活状态和对应 VM。该机制与目标包 SyncScrollRect 添加条目、按 VM 移除及延后销毁路径匹配。
- 已静态确认已领进度隐藏、条目状态颜色、三个箱体勾选、预览锚定到实际按钮和箭头、物品数量及两条奖励显示。原 UIChapterTask.PlacePreview 仅调整方法位置与可见性，计算逻辑未改。未证明实点、射线、特效及动态还原。关闭日常时仍按可见性分开调用共享奖励页关闭和日常关闭，未合并一次数组。原双层宝箱特效缺件、战令开启分支、未开发玩法的真实消费者及失败前往恢复仍未闭合。
- 本轮仅做冻结差异静核，未启动 Unity 或触碰存档。R1 锁定、首充、分辨率及恢复仅适用于该次历史运行。无第 13 章自然开放和第 14 章合法观察输入，R2 不对日常操作、奖励、跨期、重启和 UI 动态签字，不为相同阻断空跑。保留 MW-037 机制与缺件问题，待 MW-078 达到真实前置后联验。

## R3 最终差异判定，整单仍受阻

冻结记录 freeze-R3.json 的 UTC 时间为 2026-12-14 15:22:46，SHA256 为 38211970a4d515890337ae9e2c477c4e76a8d93c4b1206d26b0983a38e0f2f93。独立重算 1329 项全部一致，相对 R2 仅 DailyTaskSystem.cs 变化。DailyTask-final.json 和 architecture-final.json 均为 passed，Unity 编译由主 Agent 单独核验。

关闭流程的静态复验通过。Close 先停止展示观察，日常已显示时按共享奖励页、日常页顺序一次传入类型数组立即关闭并归还输入，未显示时只取消日常加载。OnGoto 在关闭前检查活动状态、日期和引导配置，仅放行随机集结、英雄招募与建筑收款三种条件，其他缺消费者的目标不再关闭当前页。此项证明未开发目标的静态拒绝，未证明已接入的目标实际到达或失败后恢复。

R3 未操作 Unity 或档案，未新增运行证据。保留 R2 的缺件及未验清单，不将 R1 锁定路径扩大为本轮实跑。受限于日常宝箱原特效缺件、必要消费者和合法开放档缺失，无法签收功能、UI 动态、日常收据及重启恢复。已到 3/3 上限，停止追加验收，MW-037 保持 blocked。
