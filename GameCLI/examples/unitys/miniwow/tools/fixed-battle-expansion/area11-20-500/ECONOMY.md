# 结算、经济与存档

逐关 tbbattle.Reward 读取见 rewards.csv。合计 70047 × 1000、70008 × 50000、83106～83115 各 10。各区材料按原表发放，未按总数分摊。保留原配置 DropTips、PassedNeedWinTeamNum 和推荐战力。

固定战胜利经 BattleSystem.OnFinished → HomeVillageEntity.SettleFight 提交。首通集合和战斗收据分别约束资格与幂等。重复挑战、失败不另发首通包。独立逻辑逐关核 firstClearRewards 定义且 grantedRewards、regularRewards 为空。所有新关实际首通、实发和重启验证均为 0。

本批不补充英雄或资产。真实档只读核对发现 101002 有两次、101003 有一次历史集结无对应战斗收据。RecordAssembly 在集结时独立落盘，不能据此推断胜负。最近战报已有战斗收据，无待支付交易，不重放任何历史请求。每次真实操作使用原保护工具和独立历史副本，核对 source、protection、transactions、restoration 及原生命名空间。
