# 配置驱动的建筑修复

状态：accepted（2026-12-11，Unity Editor 完整交互及独立审查通过）。

任务导航将角色带到配置交互点。进入半径后，建筑上方显示修复按钮，离开后隐藏；到达本身不扣费。点击后，服务器在同一 SQL 事务中校验任务、距离及资源，扣费、完成任务、自动领奖并解锁。重复点击不重复结算。

HomeDisplayWorld 播放原作施工烟尘与工具动画，结束后原地替换完整网格，最后显示 NPC。暂停冻结效果与计时；施工中退出后重登直接恢复完整建筑，不重复结算。逻辑与保存不依赖粒子回调。

旅店、医院、商店、铁匠铺、珠宝店、裁缝店及银行采用 RepairFacility。商店采用用户选择的双坡棚，旧破损模型及此前修复模型均保留。

## 配置复用

- propTask：Condition=RepairFacility、Parameters.facilityId 和 costs、AutoReceive=1；奖励沿用任务配置。
- propFacility：RepairModel、RepairEffect、RepairDuration、RepairButtonHeight；既有 ScenePath、X/Y/Z、Radius、NpcCharacterId、Yaw 定义建筑、交互点和 NPC。
- propConst：CONST_FACILITY_REPAIR_WIDGET 指向公共按钮预制。

当前施工时长 3 秒。其他建筑添加对应资源和配置即可复用，无建筑 ID 分支。

当前替换支持单 MeshFilter/MeshRenderer。修复模型须保持原模型本地 pivot、轴向和尺度。只更换 mesh/materials，保留 Transform、碰撞、导航、交互节点及原 Renderer 的生命值属性。未来若修复改变占地，需要同步设计碰撞与导航。

## 来源与验收

参考小骑士 HomeVillageRuntime.MoveToDestination、HospitalSystem.OnHospitalArrived、UIHomeHospitalEntry.PlayRepair、HomeOpeningScene.ShowHospitalConstruction/ShowVillage。原施工资源 e_jianzhu_jiesuo_priest_smoke_1.prefab、Construction 动画及依赖保存在 Assets/Data/Effects/FacilityRepair/Source；外层预制归一化坐标，旧工程只读。

runs/20261211-facility-repair/unity-result.txt：PASS ALL。使用隔离 SQL 数据库、不改用户存档；任务与修复按钮通过 EventSystem 射线实际点击。

覆盖三建筑导航、到达不扣费、出圈隐藏、重复点击、施工、暂停/恢复、模型与 NPC，错误目标/位置/会话/顺序/余额拒绝，旧 Ready 兼容、五任务链与七设施保存、施工中退出及重登。Console 零错误；代码、架构检查零 error。截图见 button-*、construction-*、complete-*。

独立审查 task_source_review 通过，无阻断项。非阻断后续改进：提示文字和参数可改为任务或目标变化时刷新，减少逐帧分配；位置投影仍逐帧更新。

临时 Editor 探针已删除，源码与导入工具归档在 runs 和 tools/facility-repair。未执行独立 Player 构建，本轮不宣称发布验收。

银行（设施 12）在裁缝店后通过任务 62009 修复。旧档登录按 UnlockTask 回收早期默认开放的银行。银行沿用非战斗设施设置，木材飞向设施包围盒中心。BankRuins 和 BankRestored 共用原宝箱枢轴，后者合并原箱桶网格，原碰撞体与 NpcAnchor 不变。模型生成脚本为 tools/repaired-buildings/build_bank.py。
