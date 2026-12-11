# NPC 场景站位编辑

2026-12-10 self-tested。

## 使用

1. Unity 菜单 `Rpg3x > Home > NPC 站位编辑器`。
2. 点击“打开 Home / 创建缺失站位点”。已有位置不会被覆盖。
3. 从窗口列表选择建筑，或在 Hierarchy 的建筑下选 `NpcAnchor`。W移动，E旋转Y轴；Inspector调整交互半径。不要缩放或倾斜站位点。
4. Scene 中显示对应角色静态Idle预览、朝向和交互圈；支持撤销/重做。预览仅Scene可见，不进入Game/构建。
5. 点击“同步全部站位到配置并保存场景”。写propFacility.xlsx的位置/朝向/Radius，调用原e2cs导出FacilityConfig，两份bytes和js同步。重新进入Home生效。
6. “将选中站位还原为配置值”可撤销尚未同步的站位调整，并支持Undo。

场景保存只保存编辑用站位点；运行仍只读取配置，NPC与任务导航共享位置。保存场景不会自动导表；同步按钮才发布配置。五个EditorOnly节点已按现配置安装到Buildings下的对应建筑，建筑本身不移动。

## 边界与实现

FacilityNpcAnchor仅存编辑身份和半径，Play中隐藏且EditorOnly构建剔除。真实预览用已有骨骼/装备资源无武器组装，静态Idle，去除脚本/碰撞/音频，DontSave；窗口销毁或进入Play清理共享资源引用的实例，不销毁源资产。

同步工具tools/facility-points使用项目原NPOI和e2cs，无全局工具依赖，需已有.NET 8 SDK。先复制配置表到暂存目录，避免导表改写语言源；仅发布Facility有关文件。源Excel导出期间变化、文件被占用、未知/重复ID、不合法数值或半径、名称引用变化均失败；全部输出先锁定再写，普通写入失败回滚。并非断电跨文件事务。

窗口先保存点击时的场景快照，导表过程中再拖动、关闭Home或进入Play，完成后提示重新同步，不把新位置误报为已发布。

## 验证

Unity编辑器验收PASS ALL：五站位创建、世界坐标、真实模型、仅Scene预览、Undo/Redo、位置/朝向/半径实际同步、同步中修改不误报且保留新位置、关闭清理、保存重开恢复。运行完整五任务/重登PASS ALL，锚点隐藏、无预览泄漏，全程Error/Exception0。代码和架构检查passed，独立审查通过。未做Player构建；EditorOnly剔除依据Unity标签规则。临时探针已归档移除。证据runs/20261210-npc-anchor。工具隔离副本已通过成功发布、未知ID、锁定输出、并发修改Excel、缺语言引用拒绝，实际配置不作为失败fixture。

