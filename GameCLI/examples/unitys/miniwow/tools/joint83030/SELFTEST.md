# 早期工单联合自测

2026-12-30，基线 1cc5c2d1b。证据根为 client/Library/GameCLI/Joint83030。所有运行均使用本机 Unity 2022.3.61f1 Android 编辑器，窗口直录证据与时间由 [movies.csv](movies.csv)、[hits.csv](hits.csv) 和 [ledger.csv](ledger.csv) 关联。ledger 的 0、1、2 分别表示进行中、待领、已领。原始目录含 capture/capture.mp4、video-timestamps.tsv、manifest.json、unity.jsonl、点击射线和业务账。只读事件观察不代替窗口操作。辅助样本单独列示。

## 首章实测

- 174523 新档登录，174614 片头自然结束后跳过对白。首次取水阶段任务条隐藏，等待任务条超时已留档。174722 执行 MiniwowPlayerProbe 的真实输入组件捕获与取消检查，WalkToWater 给方向输入，移动到原触发区取水。返回登录使用既有 MiniwowSessionProbe.Return 入口事件，无伪造返回按钮。角色和输入全部释放，重进及 175117 独立进程仍持水 10。
- 174904 携水点任务栏只提示滑动。175135 气泡在屏外拒绝，未派发。175210 沿实际 NavMesh 路径用 HomeSceneInput 的指针拖动进入视野，真实点击 RescueClick，10→0，交易行恢复、商人出现，3043 后待领 60001，实领后才进入第二次取水。175248 实点井和两处建筑，水 0→10→5→0。175359 清障烟尘启动且先保存 RescuePerson。
- 第二段从 175248 的 ledger-9.json 跨进程恢复，stage.py 按固定哈希原样解包三键。180326 与 180536 实测 60002 待领无抢播，完成高光可见且不拦截，点击后立即隐藏。180536 两次 ClearClick，清障后 60003 仍进行中，救出才自动领取，转 60004。ui-7 和 ui-8 及约 36 秒画面中，HP 两处偏移均为 -0.08，48 像素贴图，红条 0.2。
- 180620 先对白后招募。索引 2、3 的 heroId=125、60004 待领，临时实体形象及血条均已隐藏。4、5 关闭获得页后已领，跟踪 60101，3045 未确认。180717 重启 1 与上次 5 三键完全相同，复播 3045。继续后第 3 项出现村民，火圈归零、井两状态均隐藏，英雄恢复，未建医院。首英雄唯一身份由 heroId 持有，RecruitEntity.Rewards 与 HeroEntity.ReadMaxHealth 同时检查它和其他招募列表。开场比例不写入成长上限。
- 180348 的 Home 和 180748 的章节页分别切 1080×1920、2160、2340、2400，正常和顶部 96、底部 72 模拟区域。check.py 对 16 组像素、状态和区域断言。180424 初测只套用 Home 的 ViewportSafeArea，章节页使用 SafeAreaLayout，已改探针重新采 180748，四种高度 BackClick 下边距 57→129。章节 4/18 实际定位到 60101，2400 安全区返回，恢复后 1920。章节页仅预览时也未改任务或经济字段。
- 180815 真实 TaskClick 从起点走到医院，导航开始后尚未扣费。到达后修复并显示对白。旧 MiniwowOpeningProbe.Snapshot 误取另一 UIRecruit 的播放器，读取不存在的 AudioSource 失败。该片保留失败日志及自动封片。180854 的 before 已确认 60018 等级 1、19000→18720、60018001 一份，跳过开场播放器探针，保留独立账本及真实关闭。180916 手领 60101 至 18740，180959 新编辑器进程仍有同样的两份不同收据，跟踪 60102。
- 181047 的不足样本来自 180717 的 ledger-3，shortage.py 单字段派生 279 金，原三键及所有任务、英雄、基线、收据不变。实点 RepairClick 时进入医院专属分支，不走通用 Building 拒绝文案。前后账本相同，文字“金币不足，无法修复医院”来自 TEXT_HOSPITAL_NO_GOLD，遮挡问题见下。此样本不证自然经济。

## 代码与资源

参考 development MasterSystem 的延后请求和 Home 事件装卸，目标 UIWidget.Send(IUIRequest)、XPluginUtility.FireEvent、PostEvent 和 SqlDatabase.Transaction 对照见 EDGES.md 与两份分项矩阵。源索引 560 文件 stale，不更新。实改 Home、Opening 和编辑器原生制作入口，保留作者制作工具和静态绑定。没有新增系统、任务 ID 分支、事件监听、运行时预加载、跨系统实例调用或业务全表筛选。高光和血条展示只随既有节点启停，未将演出 HP 当作成长属性。完成文字按原括号空格和 #4FEC18。扫光按原图剖面及时间参数生成原生 UGUI 网格，默认 Alpha 混合近似原粒子叠加，保留该视觉核查限制。

Android ChunkBasedCompression 实构建 153.923 秒。109 包、8574 个输入、325750549 字节，0 缺失、多余、循环和公共包反向依赖。Home 场景资源包 40165408 字节，闭包 44526786，直接依赖公共粒子及开场美术。两原图和两材质均归 Home，Home.unity 依赖无 FirstBattle/Health。导入首轮 48×8 自动缩放检查失败，设置 NPOTScale.None 重做后通过。场景内 HP 挂点最终按原 Transform 设为 -0.08，子 hpBar 再 -0.08。构建后仅调整位置和脚本，资源归属与依赖未改变。原生制作入口见 MiniwowHomeHighlightSetup、MiniwowOpeningHealthSetup。因 UnityCLI call 仅可在 Play 中使用，制作和构建从临时 Editor 更新回调启动，回调脚本已移出 Assets，源码存于本目录。
- 181301 同一不足副本复测，12.713、19.547 秒两次真实修复点击，15.5 和 20.3 秒画面提示完整可读，末帧已收回。沿用 UIHome 已绑定的公共 TipsBar 和 ArenaNotice.Show(int) 的两秒非阻塞时间轴，取消医院在世界气泡下写字，未增加资源。六份观测中始终为 279 金、未建成、任务未完成、无扣款收据。
- 验证器运行环境仅 .NET 10，以 DOTNET_ROLL_FORWARD=Major 执行仓库 CodeVerify，初次高光脚本行长、顺序、参数注释违规已修。最终 Verify/3d0e4760-4554-49ac-b666-d52cafebcfa7 通过。默认架构仍有 10 条 OXA_CONDITIONAL，不能称默认全通过。symbols.mjs 五种实际条件组合各 704 文件、22 个系统零问题。离线编译 foundation83finalUi 47 条 PASS，scene/domain.txt 记录最终程序集。未对原源码索引执行 --write。
- 181416 从 180717 原三键未改副本复走成功分支。12.597 秒 RepairClick，移动和飞金期间仍 19000。索引 3 到达后为 18720 和单份建造凭据，23.633 秒真实关闭后续对白，29.549 秒 TaskClick 后 18740 和单份领奖收据。两种入口都保留未领取→手领顺序。
- 总计 23 个正式窗口开发录制，13756 帧，42 次通过的真实射线，另保留一次越界拒绝。脚本 media.py 检查文件哈希、解码、PTS 严格单调、首尾和派发目标，check.py 核 95 份观测及关键业务不变量。受测原始媒体不进入 Git。正式验收轮次独立计算，见 ROUNDS.md。

## R2 交接自测

R1 冻结的全部非 capture 文件按路径归档于本机 round1/inputs.zip，原 capture 和原 R1.json 保留。R1 的 13 项通过结论不重新计轮。R1 所述“没有新增资源引用”已更正，新增四个 Home 资源引用无新增分包。

原 GuideStoryController.Story5 的一秒回调在过场全黑时执行。现在 ShowCampNarration 在第一个 elapsed ≥ 1 秒的播放帧只发一次 narrationCovered，OnVillageAction 核前置领取后确认并刷新模型。UIHomeOpening.IsNarrating 保持场景输入关闭，原全屏旁白层拦截点击，结束时 narrationFinished 只刷新输入和显示，不触发任务或提交。未增资源、监听、持久字段或额外奖励。校验器 Verify/37f18225-1be6-4392-8fb1-162b1562f80e 通过，默认条件编译限制同前，五种符号各 704 文件、22 系统零问题。

从 180620 的 ledger-3 原样恢复。182010 点关闭前状态为 125 已有、60004 待领，与源完全一致；关闭后为已领和 3045，三键与原 180620 关闭后相同。182101 完整编辑器重启，重进仍在 3045，后台帧号 385 未推进，继续点击等待稳定超时，无派发。沿用既有 MiniwowHomeProbe.SetResolution 设 1080×1920 恢复后台帧推进。

182202 原片及 transition.json 共 571 条帧尾观测，5.520 秒继续按钮实际命中，5.551 秒帧 1040 开始过渡，6.572 秒帧 1098 不透明时提交，6.576 秒帧 1099 火焰组 5→0、居民组 0→4。7.1 秒画面纯黑背景带旁白，8.28 秒淡出时无火圈，8.544 秒帧 1217 输入恢复。全过场无提前放开。后续 4 次账本和 180717 过场结束完全一致。原始检查采用设备窗口 PTS，帧尾样本时间按同次录制 inputStartUnix 对齐。

182307 重新启动 Editor 后三次账本不变，无 3045 再播，无火、无井状态图、角色归属 125，已恢复输入。合计 27 段原片、15612 帧、47 次成功命中、2 次未派发、111 份账本快照。新增独立审查只复核过场、资源说明和受影响边界。
