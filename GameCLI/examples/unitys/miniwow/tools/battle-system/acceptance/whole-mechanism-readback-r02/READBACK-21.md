# MW068 第 2 整轮 21 号 Buff 详情复核

**failed，产品存活状态顺序出现逆序。** 首轮工具漏清第二来源的问题本轮已越过。当前超时由还原后顺序失真引起。没有缺行，不能反转工具喂入顺序或把展示顺序判据改成集合相等。

Main MultiPartyBattle/acceptance/20261212-195431-party-MW068-mechanism-101007。case-21.json 附原文件哈希、来源键、轮询与控件证据。仅审原件，不签媒体。

## 证据链

- 356 帧血条 −1317322 有六键，按输入顺序为 10003、10006 来源 1 五层、10007、10008、10010、10006 来源 2 一层。前三图标 41、42、43，第四省略。364 帧真实点击 accepted。369 帧弹窗 −1318194 坚固、标记、会心、灼烧、破甲，图标为 42/44/45/41/43。
- 373 帧 clear，384 帧同窗 active 且零行；declared-detail-empty-bar 确认状态空且 canInspectBuffs=false。397 帧 restore。410–678 帧 unity.jsonl 行 108–160 中 27 次完整页面轮询均为同一弹窗、五行，图标变成 42/45/44/43/41，文字为坚固、会心、标记、破甲、灼烧。与首帧同为 ShowSort 0/0/0/2/2，但平级顺序不再相同。run_battle_system.py:1344 等待原五行逐项相等超时。
- 782 帧故障快照独立复算，按 (buffId,sourceId) 索引的六条完整状态与此前快照的 operation 改成 Add 后逐字段一致。实际枚举顺序却完全反转，1042 第一来源变成来源 2。血条前三图标变为 42、45、44，第四省略。故障影响玩家直接看到的图标，并非仅仅相同优先级文案位置变化。

## 来源和归因

原 Zombie/UIBattleCharacterAttr.cs 第 30、182–217 行以 List<int> 依次 Add、Remove，按存活加入顺序去重显示前三及省略号。原 UIBattleBuffDetailView.Refresh 第 86–95 行稳定 OrderBy(ShowSort)。当前 BattleReviewMechanisms.DetailBoundary 取满六键，清空和重加均按同一份副本顺序传给生产 Apply。目标 BattleHealthIndicator.ChangeBuff 第 165–181 行按复合键移除和添加，CaptureBuffs 第 186–189 行直接从 Dictionary.Values 取每种 showId 首条。此轮删除后再次加入实际反序，与字典复用空槽一致。目标 UIBattleBuffDetails.Invalidate 的稳定排序保留了错误平级顺序。集中修复应保留来源键与存活加入顺序，原键刷新位置不变，删除后重新加入排尾。复验保留原顺序及六键完整性要求。

## 可核界限与后续

410 帧同窗 VM、五个文本及五行已绑定图标存在。Rows 透明可射线区域为 x562.86–804.36、y254.61–529.11。前四图标未被裁剪，第五图标 cull=true。现有证据不能签第五行已滚动可见。CloseClick −1318206 覆盖 1080×1920，透明 Image 已启用且接射线。detailBackground、transparentSurfaceAllowed、ownsTopRaycast 均真，detailPage −1318194；实际检测点是中心 (540,960)，位于面板外。BattleReviewPointer 中该门禁包括唯一 SyncClick.closeClick 的绑定对象与组件相符、面板图可见和首命中一致。后继计划点 (0.02,0.98) 按当前矩形在面板外，但没有在重新打开后真实点击。源码 StartWave 调 FadeHeroHealth(0,.3) 并在移动结束恢复；Fade 低于 0.5 关闭，CanInspectBuffs 要求至少 0.5 且有状态。实际未到移动关闭、恢复、0.5 开、外部关、0.49 拒绝、再次打开和死亡关闭，均 incomplete。未发现其他由当前证据明确证明的必现绑定故障。

故障时 Console 错误 0。故障前完整缓存恒等、轨迹持久投影相同，异常清理后房间、舞台归零且场景相机恢复。unity.jsonl 171 行 End、188 行三键匹配、189 行 Restore，111049 用户 native7 及 typed3 原值精确恢复，无活动备份，Stopped，最终审计无错。缺正常路径末端检查，集中复验本例。
