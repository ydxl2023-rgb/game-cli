# 101001 实现与复验依据

| 阶段 | 原客户端机制 | 首关对应实现 |
| --- | --- | --- |
| 选关 | Zombie/UIBossListView 从区域 Boss 列表读取关名与锁定状态，展示推荐战力和掉落预览 | 霍尔山五行来自 tbbattle，首行高亮。其余四行锁定。详情可返回地图。 |
| 集结 | BuildingHeroGatherState.MoveTo 抵达后发送 GatherHeroOneFinish，UIGatherHeroView 齐员后允许出发 | 冻结三名已拥有且可出战的英雄。用实际 Spine 跑入集结位，依次点亮卡片，通过传送门转入战斗。场景中的集结路径适配为 UGUI 坐标。 |
| 三路 | GroupBattleController 独立消费 fight、round、action。BattleScene.Action 解析播放配置，BattleCharacterEntity.Attack 分开安排动画、粒子、弹道、命中和属性更新。HeroEntity、MonsterEntity 的 Injured 播放 hit 并显示伤害 | FightReport 格式 3 按角色实例记下效果、目标与血量。三路各持游标，使用 FightPlay 播放时间和 Spine 完成信号。霍尔 8000001 的三次命中在 0.2、0.5、1.7 秒。首领提示使用原包 e_ui_bosslaixi_1，1.5 秒后显示血条。 |
| 结算 | GroupBattleToNextFight、TeamEnd 与 UIGroupBattleOverviewView 分开呈现路线结果、整队结果、passedReward | 整场提交后首通 81001 × 3 随存档落地。返回村庄后，60111 的 70001 × 400 须手领。重复回调、重复首胜和重复领取均有存档收据或通关集合保护。 |

采用本地 v2 胜负与生命计算。视频队序和战力用于首关展示，三人依序为 129／508、133／522、125／499。首领技能轮次和闪避演示为本地确定性安排。普通施法、命中、弹道、碎石余光分别由恢复贴图适配，镜头构图和播放总长受本地三波战报与 9:16 Game View 影响。原片为 9:20。

共用语言表重新导出时，任务 1-18 和首通横幅的同文“通关霍尔山1.山脚”合并到现存语言键 1298575020。任务配置校验已通过。

独立录像、帧时间、操作日志与逐轮报告在 acceptance 下。round3 的 healthy.jsonl、weak.jsonl、legacy.jsonl 记录经济、存档和场次隔离验证。运行前备份，退出 Play Mode 前恢复原玩家档。
