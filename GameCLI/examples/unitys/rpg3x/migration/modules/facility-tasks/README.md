# 配置驱动建筑解锁任务

2026-12-10 self-tested。

## 范围与来源

复用当前TaskSystem/TaskEntity、生成RPC、LocalServer和SQL事务。当前旧任务资料来自migration/modules/prebattle-reference（小骑士/miniwow），D:/Works/rpg3x/master/v0仅有未完整配置Battle任务，不将本轮任务线描述为旧Lua原样迁移。用户指定本项目顺序为旅店、医院、商店、狮鹫、铁匠铺；旧小骑士医院先于旅店的顺序保留为历史参考。

场景对应：现有inn→旅店，tent→医院，pavilion→商店，gryphon_1286→狮鹫站，forgebase→铁匠铺。保持原场景布局与导航。旧NPC为二维Spine，本轮使用已迁移三维职业角色、去武器并播放Idle适配，不宣称已迁移原NPC模型。

## 配置

- propTask：保留旧18任务，追加62001..62005；TaskChapter顺序引用新任务。Condition=InteractFacility，Parameters是强类型facilityId、costs、unlockFacilities。现有Target、Rewards、AutoReceive复用；代码无任务ID或五建筑顺序分支。
- propFacility：建筑路径/ID、显示名称、NPC角色ID、世界站位XYZ/朝向、交互半径、功能标识、UnlockTask。站位经过Unity包围盒及导航可走邻格检查。
- 本轮默认第一个任务免费，后续各5金币；每项奖励10金币，是本项目可调起始配置，不声称原作数值。
- propWorldEvent：IsFacilityUnlocked(5) && GetEnemyCount() < 6，原每日06:30触发保留。只限制未来刷怪，不抹除旧存档中已生成怪物。

## 流程与存储

HUD任务按钮或场景建筑点击→HomeWorld寻路→逻辑位置进入配置范围→TaskInteract RPC→LocalServer身份校验→SQL校验任务顺序、目标、距离与成本→原子扣费并完成条件。点击“解锁”领奖后奖励、claimed、设施解锁同事务提交。成功快照应用MasterEntity，再显示对应NPC。

SQL v9新增独立master_facilities，解锁永久状态与建筑HP分离；SaveWorld不能覆盖设施解锁。重复交互/领取不重复扣费或发奖。旧任务行与玩家资源、英雄保留。客户端实体复制解锁快照，NPC预载但未解锁隐藏，关闭统一释放；暂停冻结NPC Animator。

## 当前边界

这是可复用的“设施交互、配置扣费、奖励与解锁”任务切片。未增加每日重复、多目标AND/OR、击杀计数等未使用能力；未实现旅店招募、医院治疗、商店购买、狮鹫出征或铁匠打造的经营界面。建筑点击会提示解锁状态，相关功能标识留在配置中供后续系统接入。

本地服务依据请求中的逻辑坐标做范围校验，正式远端需要以服务器权威位置替换，当前不构成防作弊。NPC是静态交互表现，不作为可攻击战斗单位或动态导航阻挡。

验证证据：runs/20261210-facility-tasks。真实Unity运行124项断言及PASS ALL：实际登录与HUD按钮raycast、五段真实寻路/交互/领奖、错误目标/越序/距离/未授权/资源不足拒绝、重复扣费及领奖幂等、五NPC显示位置与阴影、暂停恢复、退出清理、SQL重开和重新登录、v8→v9旧存档迁移保留英雄资源。代码及架构检查passed，独立审查通过。未做Player构建；旧存档测试使用副本，不改用户存档。

操作：登录后点击左下任务“前往”，到达建筑后点击“解锁”，依次完成五建筑。已解锁NPC可点击显示当前解锁提示；经营功能后续接入。

临时探针清理后Unity重载完成，Console错误数0（console-final.json）。

### 旅店站位修正（2026-12-10）

用户指出首次任务走到树后。原包围盒最近可走点只验证导航，未检查门口方向和树冠可见性；ID1改为正门前(-15,0,-2)，Yaw=0。任务目标与解锁NPC共用该配置，其他设施保持。建筑布局和导航不改。证据runs/20261210-inn-point。
实际HUD前往/解锁专项PASS ALL；角色停止于(-15.41,0,0.12)，NPC位于(-15,0,-2)，arrival.png已人工检查，双方在门前无遮挡。独立测试存档未修改用户进度，临时探针已归档并通过AssetDatabase移除。

### 任务消耗显示错误修复（2026-12-10）

UIHome错误用金币资源ID70001查询装备ItemConfig，导致医院起的有成本任务刷新抛KeyNotFoundException。改为CommonText.Get(resourceId)，propCommonText新增70001并引用现有金币语言ID2104579515。资源余额与装备配置分离；不吞异常、不回退空文本。新增资源消耗时同步提供对应资源显示文本配置。
完整五任务回归PASS ALL：显式刷新HUD、四项金币5文本、全程Error/Exception为0、重登/存档升级通过。code passed，Console0错误；证据runs/20261210-task-cost-fix，临时探针已归档移除。

### 商店NPC遮挡修正（2026-12-10）

用户截图为pavilion商店NPC被建筑遮挡。Facility ID3从建筑背侧移到朝广场的空地(1,0,14)，Yaw=0；同步任务目标，其他四行不改。以游戏35/-135度视角分别检查五处，结合中心及四向0.65导航净空，不能以自选近景相机替代游戏视角验证。场景、碰撞和导航资产不变。证据runs/20261210-npc-visibility。
五个实际NPC以游戏角度截图逐一检查可见。真实任务线、金币显示、暂停清理、重登存档回归PASS ALL且全程Error/Exception为0，Console0错误。临时探针归档后经AssetDatabase删除。
