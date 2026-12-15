# MW-039 独立验收

## R1 未通过

2026-12-15，独立验收者 review。产品根下的 client/Library/GameCLI/MW039 为本轮本机原证据根目录。freeze-R1.json 的 SHA256 为 9402fe8458afeb02dec8492347df1b6c64ea1a31420ac42df825a974c5e03672。开跑前及恢复后分别重算清单内 1418 项，均一致。仅运行一次 shared.py R1 observer1 --execute，未改动产品，未启动其他工单验收。实跑 10:05:21 至 10:06:47，duration.json 记录 85.460 秒。以下编号相对 20261215-020521-R1。

### 退回开发

1. 签到批领及单领英雄后的奖励弹窗缺详情。复解原 Common 包，RewardPage 的 itemList 在 btnEmpty 上方，itemList 与 RewardItem.item 可触摸。原 Zombie/UIRewardView.OnRenderItem 调用 UICommonItem.Show(DropItemMeta)，UICommonItem.cs 第 54、124～127、157～200 行分别绑定点击、投影和弹出英雄或普通道具详情。候选 Systems/Task/UI/UIChapterReward.cs 第 93～100 行 ShowSevenDaySign 只调用 UIChapterTaskReward.Create，该方法未填 InspectVisible 和 InspectClick。签到底页此时禁用输入，不能承担反馈弹窗内的点击。须让签到反馈内对应条目可查看本条目的详情，关闭详情返回奖励弹窗，关闭奖励后再交还签到页，验证列表重用及解绑。该结论是静态差异，未伪称运行失败。
2. Systems/SevenDaySign/SevenDaySignSave.cs 第 12、35、42、82、99 行，以及 SevenDaySignSystem、UISevenDaySign、UISevenDaySignDay 和 HomeVillageEntity.SevenDaySign，使用 int 和 1、2、3 表达本地生成的有限状态。违反共享开发规范“状态类型”。保持原序列化数值，用带命名成员的枚举贯通状态计算、投影及判断。
3. 收据观察缺有效性检查。HomeVillageEntity.SevenDaySign.cs 的 sevenDaySignCount 直接读 receipts.Count，SevenDaySignSave.Capture 用非空引用认定已领。VillageTaskObservations.ReportProgress 据此发观察。若读入不完整记录，例如字典有键但值为空，界面判为未领，任务仍会计数，再次写入同键会失败。要求在恢复或消费边界拒绝无效记录，校验天数、键和收据身份、状态及正数奖励，避免抹档重发。仅发现静态路径，未构造或改写用户档。

### 已核范围

- 原表 tbfeatureunlock 1018、tbactivity 4、tbactivitybase 1002、tbmainactivity 3 与 tbglobal 的七项逐一核对。正式导出顺序 70008×1000、30145×1、81001×5、70008×1000 三天、70021×50。显示行、英雄关联、图标及框路径均存在。原 PlayerProxy 第 690 行与 TaskProxy 第 276～278 行以已领奖为准。产品 TaskChapterConfig 第十章 NextChapterID 为 0。原 61421 条件 98、EmptyCondition、目标 1，与任务自身 70001×10 分开。1055001 和 1055002 是不保存的弱引导。原 UIMainActivitiesCom 过滤后排序，UIUtils.GetChildCom 读实际索引，当前 UIHome 重绑显示位置，只有商城和首充均在前才对应 /2。
- 原 UISignSevenDayView 与 ActivityProxy 的批量和单领、重新初始化、页状态、提示与关闭已经对照。原始 FGUI Activity 包 SHA256 为 d963b8f9b829adea96da0b20e0eadbee7e8f9752d24f323b3cea6308a52ee4c5。独立解码 m4070、SevenDayMiddleCom 和 SevenDayBigCom，核对三列两排和独立大槽、第二天高级底、顶部提示切换、领按钮显隐和原 0.6 秒飞包目标。原三组件无内建过渡。候选预制哈希 7fd2a4c2765cd882d414f16dc8394f8fd59fe0323257229571a6e3a4cf5dcf0a。art/native-index.json 中 20 张精灵、4 个特效的 GUID 和 SHA256 一致，四档各 12 个静态矩形未越界。materials.json 为实际使用材质编译回读，不据此判效果通过。
- 代码路径采用村庄脱离副本，顺序加库存或调用 RecruitEntity.ActivateSignReward，由成长表 145、31145、10 提供激活和转片。七日收据、经济和待展示队列同一 Commit 后才发 HomeVillageChanged。英雄反馈预制数组包含 145。未用招募抽池硬加英雄。旧档无此字段，未开门不创建。UISystem.LoadAsyncWidget 使用请求身份，CloseWidget(Type[]) 清除加载，UIWidget.Ref 先绑定 Metadata 再 Bind，SyncGroup 对直接子项绑定与解绑。development 示例 GiveReward 与 ClaimSucceed 为空，漂移检查 stale 未刷新。
- 代码报告 SevenDaySign、FirstRecharge、Home、Master、Task 的 -candidate.json 及 Recruit-final.json 通过。Recruit-candidate 早期失败保留。architecture-final.json 无问题，compile-final.json waited 为真且已停止编译，console-final.json 与最终 final-console.json 均无错误。OX020 旧项涉及配置加载、角色及场景初始化或奖励接收方的失败分支。OX017 为 GamePlugin 条件编译覆盖边界。自动检查不覆盖上述三项手审结论。
- 隔离独立执行 dotnet run --project tools/seven-day-sign/CalendarCases.csproj --artifacts-path client/Library/GameCLI/MW039/independent，退出码 0，18 个断言通过。覆盖同日、跨年零点、缺席、时钟回退、未来/非法日、单领、丢弃候选、序列化往返、防重、补领、第七日和不循环。仅验证纯逻辑，未运行村庄经济、磁盘失败或真实重启签到。

### 共用运行、恢复与缺证

- 仅使用历史十章已领首充前置档。004、010、013、016、020、024、029 七次读数均为 61420 未领、签到隐藏、页面未开、请求 Invalid、收据 0、七行导出，Int64 时间戳未截断。006 的 101、104 可见而 102 隐藏。007 有一次已渲染的首充 OpenSystem 参数 4。017、021、025 为 2400、2400 安全区、1920 的实际 Day5、Day4、Day5 命中，005 和 026 为关闭。009、012 为 2160 和 2340。027 为空，003 与 028 的任务和经济任务收据不变。入口 104 没有单独射线证据。unity.jsonl 中完整重启期间有取消及 token 暂态失败，原脚本重连后完成，未追加运行。
- shared-window-video/capture.mp4 哈希 dfa2033eb7e9fbea6afe8ce8b3df3f4d59cba0862fdaa71ea76c44fa6bc81501。shared-manifest.json 记录 438×778、337 帧、PTS 0～14.005332 秒、解码退出码 0。独立媒体审查结论由主 Agent 汇总，共用首充预览通过，未拍到签到页面。
- protection.json 中原档、完整原生命名空间、类型化三对镜像逐文件复算一致。对当前原生命名空间 7 项及类型化 3 项重新读取，逐值及规范化摘要同 restoration.json，分别为 dae9e06543a8a7996d12fc23f583c242b635dee682b706b157027b85b28d31ee 和 1d69c251efa05cb84fa58d982fed1aebd0948b84393502546f62fd0dc66e0f93。typed-backup 的 fingerprint 解析后与 typed-restored 一致。无活动备份或 ffmpeg，final-editor 为停止且未暂停，已归还 Unity。
- **业务未验**。MW-054 自然档 12/63 且 3/3 已用，MW-076 已按批准范围结案。MW-078 尚未自然接续，61420 无法合法领奖。须待其自然开放并完成前置，再联验 61421 入口及 GetBtn、红点、公告与弹窗队列、签到页四档及安全区、重开和迟到回调、真实拒绝/取消/连点、单领与批领、物品和英雄反馈、领取完成关闭、跨日与重启收据及失败恢复。实际玩家签到视频及原版动态对照缺证。不能将共用首充、静态检查或隔离逻辑计入上述通过项，不签 done。

## R2 受影响项复验

2026-12-15 10:13:29 开始。冻结文件 freeze-R2.json 的 SHA256 为 69274fbe1bd56979702c6b38cfe371eb167a6b9d60bbf98d2b8389995586cdd1。运行前与恢复后重算 1418 项均一致，与 R1 相比同名文件 14 项改变。R1 原生图、特效和基础布局、锁定及共享首充尺寸证据未受改动影响。只执行一次 shared.py R2 observer2 --execute，实跑 82.173 秒。以下编号相对 20261215-021336-R2。

### 三项退回的复验结果

1. **详情入口与生命周期静态修复通过**。UIChapterReward.ShowSevenDaySign 为每条返回项设置 InspectVisible 及捕获该行 itemId 的 InspectClick，仅签到账单启用。确认实际预制包含 InspectClick、InspectVisible 及两项 Metadata。UISevenDaySign.InspectReward 在弹层就绪后移动 DetailLayer 到当前奖励层，沿用英雄、技能、词条和物品详情。ReleasePresentation 在 Close 和 Deactive 两条路径先归还详情，再释放背景，重复调用时引用已清空。details-dry.json、details.json 均成功。独立回读 427a3f141bdbe39e917076da96b6f2d34f6c72f47e105c9aa90a0f1df5c49bd6 的页面预制，序列化 detailLayer 指向 2293555603987025185，PreviewVisible、BubbleVisible、LinkVisible 三项均直接位于该节点下。签到奖励详情实际射线、内容、重用和异常关闭未实测。
2. **枚举修复通过**。SevenDaySignStatus 在存档、选择、投影、显示及领取中保留 Available=1、Received=2、Locked=3。JSON 数字兼容断言通过。
3. **无效记录检查修复通过**。SevenDaySignSave.IsValid 拒绝登录计数越界、空集合、空记录、无效或未达天数、键与记录不一致、未领取状态和物品数量不匹配。sevenDaySignCount 在无效时返回 0，ReportProgress 仅提交正数。TryGetSevenDaySign 在访问新登录日和生成候选之前拒绝无效账本，因此该分支不会发放或覆盖。隔离复跑 CalendarCases.csproj，输出目录 independent2，30 项断言通过，其中 12 项为新增检查。该证据没有覆盖整个存档损坏、强制终止或磁盘异常。
4. Home、Task、SevenDaySign、architecture 的 -repair.json 均通过，review 为原有未改项。compile-repair.json 已等待编译，console-repair.json 和 console-details.json 错误数为 0。

### 共享奖励关闭与恢复通过

- 承接第十章合法历史档，002 到 013 的 61194 从 status 1 到 2，经济收据从 0 到 1，70001 从 31756 到 31766。004、006 实点章节和领取，007 为弹窗，008 关闭后 009 可命中 FeatureCloseClick。010 自动首充事件为空，011 关闭，012 命中 BackClick，015 返回。003、014 均未开放签到，计数 0。该路径仅核公用奖励关闭、遮挡及后继输入，不计入自然主线和签到实际领奖。
- release-window-video/capture.mp4 的 SHA256 为 b1a955238fdfd7c579f8e819a15b3f7f10fc41dbcad1872e34b1babd081d5c4d，438×778，239 帧，PTS 0～9.928164 秒，解码退出码 0。原片视觉判断独立交由媒体审查。unity.jsonl 中重启连接暂态错误经原驱动恢复，未另行重跑。
- protection.json 关联三对镜像文件哈希分别一致。独立重读完整原生 7 项、类型化 3 项，逐值及规范化哈希均与 restoration.json 和原档一致，摘要同 R1。typed-backup 指纹与 typed-restored 一致。未见活动备份或 ffmpeg，Unity 已停止且未暂停，最终错误数 0。

**结论**。三项静态缺陷已修复，可达共用回归通过。R1 列出的签到真实业务与视觉缺证继续保留。受限于第十章末无后继，MW-078 自然领取 61420 前不能签收 61421 和签到闭环。未发现需要再次空跑的不同条件，当前已执行两轮，整单不签 done。
