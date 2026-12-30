# MW-079 未持有藏品图标

下列应用步骤已执行，补丁无需重复应用。Unity 重新生成后 30/30 个绑定通过，见 [复验结果](../TIME.md)。

原始 UIRelicSetCell1.Refresh 根据 IsOwn 选择 IsComplete=0 或 1。art/source.json 中 RelicSetCell1.icon 在控制器 1 的页面 0 为灰度、透明度 0.6，默认值为原色、不透明。仅 icon 受此设置影响。图鉴卡、套装列表、套装详情和探索预览分别通过 RelicSetCell2 或 RelicSetCell3 的 relic 子节点进入共同工厂 AlbumSlot。

参照 GrowthTrialSetup.LockAppearance 的完整灰度校验，沿用 MiniwowRecruitCompletionSetup 绑定和 UIRecruitCall 恢复默认材质的做法。原有序列化组件绑定增加共享 Material，保持 VM 字段及绑定索引不变。未持有时图标 RGB 均为 1，透明度为 0.6。已持有时清除共享材质并恢复 Color.white，覆盖循环列表复用。开发参考工程漂移检查返回 stale，未更新共享基线。

## 应用及核验

旧 Prefab 的预检结果为 0/30。正式代码已包含修复，重新生成时按以下步骤核验。

1. 等编译完成并核对 Console。沿用 MiniwowArenaSetup.PollRelic，在 client/Library/GameCLI/RelicSystem/ui.request 依次写入 dry-run、apply，每步等对应新报告 ui-dry-run.json、ui-apply.json 返回 ok=true。两次请求间必须等待前一次处理完。
2. 运行 python -B tools/relic-system/closeout/album/verify.py 验证全部 30 处引用，预期图鉴卡 1、套装列表 3、详情 3、探索预览 23。复核资源依赖图中的 miniwow_ui_rewards。再核对已持有、未持有和滚动复用的实际表现。
