# 圣印塔挑战和扫荡

工作区起点为 70fe67c2，竞技场遗留签收与本批分开。系统工单 MW-043、MW-047 共用[轮次记录](ROUNDS.md)。本目录的运行路径简写以 client/Library/GameCLI 为基准。存档、原生命名空间镜像、原片和 CLI 全量日志仅在本机。

## 开发映射

- development GamePlugin.ReadConfigFiles、TryGetExcelFields 和目标同名方法使用资源名、IConfigData 及 Excel 静态表。propFunctionSystem 的 10020 经 MasterSystem.RequestActivation 在 Home 前激活。源码漂移检查为 stale，核对本次实际调用，未覆盖旧基线。UISystem.OpenWidget、TryGetWidget、CloseWidget(Type[], ..., immediate) 按加载所有权和当前页面处理回调。TowerSystem 只编排，HomeVillageEntity 负责核对、快照和提交。参考 ShopEntity.ConfirmPurchase 重新验余额与购买次数，本地改用 ActivityCandidate 和 Commit 原子处理。
- [章节资料](chapter/)和[任务、引导矩阵](chapter/tasks.csv)记录 102001 与 23 个塔任务位置。第 15 章现行 61501、61502、61506、61507，NextChapterID 为 0。只接受 61506 双收据。保留 61505 定义和未派发状态。Arena 试炼第二项按 UIPlayModeView.OnClickDungeon 关试炼并开启塔。
- [原始表和本地规则](config/README.md)、[独立基线](independent/BASELINE.md)及[界面](ui/README.md)分开记录。DungeonBattleGroup 与 SetGroup 的 parties 来自实际已获英雄，按战力选前五并按 Column 排列。DungeonBattleResponse.battleMeta 在本地由 FightResolver.ResolveTower 生成。沿用已批准战斗计算、技能和队伍生命初值。原表敌人属性按 TypeID 读取，基础值只做一次 NormalizeHero，命中、闪避评级修正按同类倍率折算，Power 只显示。DungeonBattleController.Init、WalkInMap 与 Destroy 对应原 BossBattleScene 的坐标和相机、各走 1.5 单位、0.6 秒移动及 0.2 秒等待。跳过由 UIDungeonBattleView 的延时开放。有速度偏好处理，原界面未提供切速控件。
- 本次批准的本地规则为出战冻结战报、重入续播，FinishTower 核对 attemptId、模式、版本、目标与历史胜利。胜利的首奖、抽奖、通关及下一层一起写入。胜利响应按原 FinishDungeonBattle 的下一层含义处理，末层改用 currentId 为零，保留 clearedId。失败不扣费、不通关、不发奖。GroupBattle 的集结、税、背包和掉落不参与塔结算。HomeVillageChanged 触发 VillageTaskObservations，读取实际 victories 和激活后的扫荡次数。
- DungeonBattleStamina 返回 buyLimit 和 nextRefreshTime。本地按日历日重置购买余次，低于上限按 Unix 秒结算完整周期，保留余秒，回拨不重置。解锁不发钥匙，外部奖励和购买允许超额。SweepRequest.times 按最新完成层结算，实际扣费和实例一起入库，过期 revision 拒绝。每次首胜与每次付费扫荡各抽一枚，同阶同品质基础圣印等概率。预览物不入库。
- MW-044 接口为 HomeVillageSave.totems 和 lastTotemId，归所属村庄，HomeVillageEntity.ReadTotems 返回独立副本。每个实例持久化 id、defId、来源 receipt 和未装配的 heroId=0。Grant 与 GiveTotems 同一候选内消费 GiveTotemEffect。610102 直接产出 10102，task:61507 与 tower:场次、sweep:层号:版本号分账。暂无随机词条、装卸、强化和属性计算。

## 复现入口

配表、矿井和页面见各子目录。prepare_battle.py 从 v106 原缓存恢复原始角色挂点、BossBattleScene 节点、粒子及依赖，源计划在 TowerSystem/battle。首次新增行经 tools/hero-system/completion/apply_cli_plan.py 对 plan.json 逐项 dry-run 和 apply。先执行全局导表再原生制作。verify_battle.py 对照实际动作、资源 GUID 和完整的名称引用。离线逻辑测试详见[隔离记录](isolated/README.md)，不得替代游戏实点。

## 验收结论

MW-043、MW-047 共用两轮，第二轮通过即结束。见[整体验收及本机证据索引](ROUNDS.md)、[独立首轮](independent/R1.md)、[独立复核](independent/R2.md)、[Excel 服务逐格比对](config/PROVIDER.md)。原生 Unity 实战通关 1、2 层，第二层扫荡 1 次及 2 次，最终持有 6 个实例。全表验证与数值隔离范围另见 [配置](config/README.md) 和 [隔离验证](isolated/README.md)。保留 61505 定义，未开放装配、强化或后续章节。原服排行、活动和通用物品详情的边界见 [界面说明](ui/README.md)。原实机影片未找到，动态对照依据为原组件、客户端动作时序与原始资源。
