# 铁匠铺修复流程

2026-12-11。沿用已有配置驱动的RepairFacility，无新增通信协议。公共修复表现增加RepairHidePaths配置，支持完成修复后隐藏独立破损部件。

Facility5保持用户重新调整的站位(1.76000047,0,27.562)、Yaw277.629974、Radius2.5，场景NpcAnchor与源表/导出数据一致。完整模型为forge_building-60002-39e3cc643c9f9b0e5f63_repaired.prefab，使用公共施工特效，时长3秒。

任务62005仍在狮鹫之后、珠宝店之前；原成本5金币、奖励10金币和解锁目标5不变。Condition从InteractFacility改为RepairFacility，AutoReceive=1，描述改为修复铁匠铺，恢复营业。

未完成任务：角色前往新交互点，进入范围后显示按钮，点击提交结算，施工期间隐藏NPC，结束后切换完整模型并显示铁匠。

旧存档已领取62005：重新登录直接显示完整铁匠铺，不重复施工或收费。旧存档62005已达成未领取：沿用Ready领取分支，不重复扣除原交互已支付的费用；领取后施工并解锁。没有主动重置用户任务或货币。

炉火仍使用模型中的静态几何，不将本次施工效果描述为动态炉火。已有七任务顺序和入侵门槛保持。

配置变更与源表保护记录：runs/20261211-forge-repair-config/validation.json。运行证据：runs/20261211-forge-repair，使用隔离GUID数据库；anchors.json记录全部现有站位。临时工具只准备测试入口，不重新生成Home场景。

RepairHidePaths指定Decorations/planks下两组60002旧木板（1a5c7778382899dd0dd5、b7518b48efd9358c709d）。施工期间保留，换完整模型时隐藏；已解锁存档重登直接隐藏。原场景对象和资源保留，其他设施为空列表；导航烘焙数据不变。


验收：完整七任务真实UI点击与导航、修复效果/暂停/换模/NPC显示、重复提交、SQL重登、旧铁匠Ready领取、施工中退出均PASS ALL。两残骸修复前/施工中保留，修复后/重登隐藏断言通过。两个修改的运行脚本CodeVerify零error，architecture零issue；临时Editor脚本已删除，最终编译通过、Console error=0。未执行Player发布构建。


独立复核：修复和解锁通过。导航限制：Home实际引用HomeGrid.asset，HomeBakeProfile包含Layer0且扫描Renderer；旧木板虽无Collider仍参与烘焙。隐藏后世界格中心(5.5,27.5)、(9.5,26.5)仍不可走，位于完整forge占地外。本轮保持原导航，任务交互路径可达；未实现修复前后导航重建，不能声称残骸导航阻挡已消除。

