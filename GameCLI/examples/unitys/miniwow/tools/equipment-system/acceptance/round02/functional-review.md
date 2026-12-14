# MW-077 第二轮独立复核

**未通过，禁止将未执行组签为合格。** 2026-12-14 14:07:41 至 14:08:32 上海时间，耗时 50.618 秒。候选 11832 项，前后哈希 fa8448f4fbc57d5d2e348f14a4a657bd7400c4af3b3b6af688a04d6858ebd499。见 handoff.json、closed.json、../runs/20261214-060806-761688-round2。审查者 /root/review 不改产品。

## 结果与分类

* standards / resources 两个独立子进程完成，规范签字另列。
* 002、003、004 证实初始任务 60972 未领取，真实系统开启失败且经济请求拒绝码 30602，内存门槛仅在该隔离会话借用已领取的 60329，未改任务状态、交易账本或磁盘配置。最后还原 60972 且不可用。
* **产品缺陷**。直录 counter-60016-window-video/capture.mp4 在 1.00s 显示“完成并领取任务60329后开放铁匠铺”，与防具店真实前置 60972 不符。UIHome.ShowFeedback 有独立关闭操作。
* **工具故障与证据不足**。003-armor-walk-60016/walk-60016-0.json 的 input 为真，有两点真实路线，freePointers 为空。反馈弹窗仍挡住操纵。移动先于关闭导致断言，紧接着 075 的无显著变化断言将该短片分类为录制共性故障。故后续 ring、batch、buyback、supply 未执行，armor 未操作交易。实际 PID 66688，窗口 438×778，53 帧，PTS 0–2.167436s，正常封片和解码，SHA256 d4244363eea37730485fa91f32f4b665c43af11f8c3b3c9d1c2d98a141c4bc6f。不将静止反馈当作受验业务动态。
* **交互差异**。复查 HotUpdate/Zombie/UIShopPaperCom.RefreshTier 和 OnClickInfoBtn、ForgeProxy.GetMaxTierAndQuality 和 GetAllPapers、UIForgeView.OnClickEquipment，参考按常驻配方上限默认选择最高档，锁定其余下拉项，按品质与星数降序，右上打开说明，确认框可见产物预览。现候选循环切换档位、说明位是职业筛选、按ID排序，确认框缺预览。已交回开发集中调整。

## 安全和日志

原用户完整命名空间与 typed 双镜像校验一致。restoration.json 已停、未暂停、无活动备份、无录屏进程，exactTyped 和 exactNamespace 均为真。Console 不合格，四条 Release of invalid GC handle 保留。007-armor-console.json 的 14:08:29.310 与 final-console.json 的 14:08:31.085 内容相同。PID 66688 真实日志为 client/Library/GameCLI/MultiPartyBattle/acceptance/20261213-144432-party-hero-completion-batch/editor-restarted-user-request.log。原行 314896 至315092 的字节片段见 GC-native-log-slice.txt。314992、315013、315037、315058 行为同一次进入 Play 的域恢复期间，堆栈含 Coroutine::CleanupCoroutine、UnityWebRequestAsyncOperation、RestoreSceneBackups、EnterPlayMode。原日志无行时间，CLI 界定为第二次启动 14:08:13.678 到首次成功 SetResolution 14:08:17.039，早于本次外部观察器装入 14:08:23.055。未清空 Console。

## 复用和下一批

与首轮相比，产品变更限于 UI 编辑器生成器、五个预制及 UIBlacksmithConfirm。实体、装备表、42属性、任务、战斗及持久化实现未变，复用首轮 104 任务与激活基线、实体、战斗、英雄强化、自然经济、提交、重启证据。不得把首轮旧页签作新页面。下一候选须重核两个侧店、受影响页面、门槛与关闭、单件及批量进度、修复过的确认按钮、回购列表、职业与说明、预览及其他实际受影响路径。继续检查全档、Console 和停止状态。