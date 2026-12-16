# Home 主界面

2026-12-16 起，运行时使用 `Assets/Data/Widgets/Home/UIHome.prefab` 和 `UIWorldTime.prefab`。新版在 Unity 预制中直接维护。此目录原先的 UIHome.payload.json、bind.ps1 和截图记录了初次迁移的布局，重新导入它们会覆盖新版的布局和组件引用。

- UIHome 根节点的 Metadata 保留 VMHome 的 12 项绑定。SkillClick 打开英雄页，TaskClick 触发当前任务。静态标题保存在预制中。
- SafeArea/Village 管理资源、任务、侧栏与底栏。SafeArea/Combat 管理生命、法力、敌方信息和五个技能槽。Portrait 在两者之间共用。
- HomeWorld 在战斗批次完成后更新显示。技能栏优先展示手动技能，再按当前武器的键位顺序补足主动技能，点选沿用 RequestSkillSlot。点选型环境魔法仍走任务入口。
- 任务交互和复活使用 UIFacilityRepair 预制。底栏、头像框、昼夜图标与圆形按钮资源放在 Assets/Data/Widgets/Home/Hud。
- 编辑器隔离存档验收记录见项目根目录 runs/20261216-hud。
