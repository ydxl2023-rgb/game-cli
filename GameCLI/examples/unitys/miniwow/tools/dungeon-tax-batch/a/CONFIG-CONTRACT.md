# A/M 配置契约

所有列由 M 写产品 Excel 再正式导表；A 不改生成源码。

| 表 | 新列 | 类型/语义 |
|---|---|---|
| BattleEntry | Mode | int，0固定/1随机；原四固定行0，201001为1 |
| FightWave | MinCount,MaxCount,WaveRule | int；原范围含两端；1普通、2一精英其余普通、3全精英 |
| FightWave | NormalMonsters,NormalWeights,EliteMonsters,EliteWeights | List<int>，原组10013/20013池与对应权重 |
| FightModel | Gold | long，原怪物Gold，英雄为0 |
| HomeSettlement | Tax | int，原1/2/3级20/21/22 |
| ExploreRandomEvent | ID,BattleID,RequiredTaskID,AreaID,CostItemID,CostAmount | int；首个事件def1→201001、60432、area1、83008×1 |
| ExploreRandomEvent | RewardItemIDs,RewardAmounts | List<int>；事件手领原20钻/500金币，真实物品ID由M核原配置 |
| ExploreRandomEvent | IconPath | string，原Level/expl_icon_45映射正式资产路径 |

随机FightRule沿已批准v3归一化参数、RegularRewardPolicy=0、WinsNeeded=2；第一/额外首奖均0（事件手领另计），配置加载必须有五波且无BossMonster第六波。Snapshot只在首次Gather构造时抽样，每路每波独立含两端取数量，原池加权抽每个slot；普通池不进入精英波、混合波仅slot0精英。换位及Capture均深复制既有编队，不再次抽样，不消费招募或探索随机流。PRNG为本地Guid派生System.Random，属于批准离线替代机制，非原服务器PRNG声称。
