# 装备迁移续做记录

用户要求：修复待机剑盾脱手，使用旧工程已生成资源，保留目录结构并放Assets/Data，修改角色配置。

已复现：before-fix.txt，Home的AddShape禁用再Spawn激活清掉fight参数。ActorShape已改用Unity2022.3实际支持的keepAnimatorStateOnDisable=true。ActorShapeFactory与ActorAvatarLoader改用XRes全资产路径。

资产计划：asset-plan.json，共467项。Resources内容→Assets/Data保留内部结构，Art依赖→Assets/Data/Art。238个新资源已复制；229个既有GUID等Unity调用AssetDatabase.MoveAsset移动，保留GUID。不重建武器prefab。骨架沿用已适配挂点和动画路径的同GUID资产。

待解除阻塞：Unity的Script Updating Consent需要点击No；源码API已手动修正，自动鼠标/键盘因Windows GetCursorPos拒绝访问无法完成。已通过异步问题请用户操作。Library/EquipmentDataMigration.request已经排队assets；关闭对话框后会运行Editor临时迁移工具。首先检查asset-result.txt与migration-error.txt，失败时按实际已移动状态恢复，不盲目重跑全部移动。

配置：config-changes.json共1646处变更，10个Character、1483个Item。ExcelBatch复用目标UnityCLI ExcelService源码，在暂存工作簿上执行相同dry-run/set，成功后覆盖两份源表。结果见excel-backend-offline.jsonl。原始备份propCharacter.before.xlsx/propItem.before.xlsx，不重新覆盖备份。旧逐CLI进程批处理已停止。

配置导出与同步已完成：e2cs.log，config-result.txt验证1646项源配置/导出/运行数据一致。后续：刷新并编译；确认Data依赖/旧脚本/控制器、运行HomePartitionProbe，验证真实Home待机及3次启停后fight和左右手挂点距离；截图；移除临时Editor脚本并归档；更新规范和迁移状态。当前未宣称Unity运行验收通过。

## 已完成（2026-12-07）

上述阻塞已解除，资产移动结果PASS。467项Data资源与原GUID逐项检查通过。真实Home动画、3次启停后的武器挂点、退出重进及取消失败恢复PASS ALL；见../20261207-locomotion-fix。临时Editor迁移与验收脚本已归档为.cs.txt并移出Assets。历史待办不再有效。
