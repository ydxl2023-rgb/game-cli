# MW-049 领地战役配表

产品目录为路径起点。2026-12-17，基线 0d62b467。正式源 [propManorCampaign.xlsx](../../../config/propManorCampaign.xlsx) 的 SHA256 为 `47444272146a43cba5b3b21a5ccfc0ad701ae347a4c283ee344fa294f74875b8`。本项只计配置与来源核验。

## 复核与生成

```pwsh
python -B tools/manor-campaign/tables/prepare_campaign.py --dry-run
python -B tools/manor-campaign/tables/prepare_campaign.py --build
python -B tools/manor-campaign/tables/prepare_campaign.py --verify <正式导出目录> --installed
```

[生成器](prepare_campaign.py) 复用 manor-mystic-realm/tables.py 的原表访问和导出核对、statue-system/config/prepare.py 的建表与 Provider.cs。openpyxl 负责表头，产品 LocalPackages 的 UnityCliExcelService.Execute 每行先 dryRun 再 apply。首版生成在 client/Library/GameCLI/CampaignTablessw_o3fo2。增加四个离线战斗输入后重建，原始日志在 client/Library/GameCLI/CampaignTabless1ipo5d3。4 张表共 513 行，1026 条服务回执。写入前暂存区与写入后源表逐字段回读均通过。数字键唯一，物品、自动使用工人、人口、属性、领地升级门槛、地图及列表区间逐行核验。静态验证没有运行战斗或领取奖励，不能折算为实打关数。

沿用 development 和本产品 GamePlugin.ReadConfigFiles / TryGetExcelFields 的 TextAsset 名称、IConfigData.GetName/GetData 与 Excel 公共静态只读字段映射。产品额外拒绝类型不符、重复表和缺表。源码漂移检查为 stale，未重写共享基线。导出和 Unity 安装由唯一集成者统一执行。原始输入位于 research/config-study/tables，tbmanorbattle.json SHA256 为 `3deb3b8b6d1c13cdc2350b6e28a1a698f7daa9d844f17d7f7a4ac695b47a9bf8`，tbmanorglobal.json 为 `b28545612a2e7d6911e9a40cca2da502a13b71aab88a069486c6eb618fcfeab3`。

## 关卡与领地

ManorCampaign 保留 tbmanorbattle 原序 ID、ShortName、Name、Type、Pop、CombatPower、RecommendPower、Kill、Map、MaxWarLevelID。RewardItem.Id/Num 投影为同序 RewardItemIDs/RewardAmounts，Attribute.AttributeID/AttributeValue 投影为 AttributeIDs/AttributeValues。每关三项奖励、一个领地属性、目标 50 击杀。关卡 ID 1～500。Type 0 普通 400 行，Type 1 困难 100 行，困难关原短名为空。UIManorWarLevelMainView.OnRenderWarLevel 的 specialType 控制器使用 Type，战力文本使用 CombatPower。第 360 关起首次出现超过 Int32 的战力，第 352 关推荐战力已越界，均使用 long。关卡变化并非单调增大。

|关卡|名称|战力|推荐|展示上限|
|---:|---|---:|---:|---:|
|1|战役1-1|12413|16137|60|
|5|困难战役1|17155|22302|60|
|6|战役2-1|18856|24513|60|
|60|困难战役12|1125672|1463374|60|
|61|战役13-1|1102599|1433379|105|
|236|战役48-1|131131534|170470994|240|
|237|战役48-2|136127197|176965356|285|
|500|困难战役100|202584463681|263359802785|500|

UIManorWarLevelMainView.OnShow 取当前行 MaxWarLevelID 决定显示数，优先定位首个 CLEAR_CAN_RECEIVE，否则定位当前关。区间起点与上限为 1→60、61→105、106→150、151→195、196→240、237→285、286→330、331→375、376→420、421→465、466→500。ManorWarProxy.InitManorWar 分别读取 currentStageId 和 stages，GetLevelState 缺失按 LOCKED，ManorBattleChallengeRequest 发送 CurLevelID。能看到某关不等于能挑战。UIManorMainView.RefreshWarLevel 区分本人当前关与 VisitManorLevelID，OnClickWarLevelBtn 访问他人时提示返回。tbfeatureunlock 1058 是领地入口，tbmanorfunction 无战役独立右侧功能。ManorProxy.IsUnlockUpgrade 和 UIManorUpLvView.Refresh 取当前 tbmanorlv.BossLevelLimit 限制升级，8 级首次要求第 60 关，98 级要求第 500 关。该条件方向不可反用。

Map 前五关依次为 Room/explore_map_0、1、3、5、4，余 495 行均为 Room/explore_map_7。原 ManorWarBattleGameMode.Preload 加载固定 ManorWarBattleScene.prefab，ManorWarBattleController.PreLoad 按队伍索引找 map_{index}/rooms 与 team_0、team_1。未见以关卡 Map 直接加载该场景的调用，素材还需以场景及其依赖实查。

## 奖励与属性

ManorCampaignItem 共 8 行，来自 tbitem、tblanguage。七种关卡奖另加宣战卡。首关 70062×5、70064×1、70008×4。困难关另涉及 83023、70069、83030、110100001。第 5、15、25、35 关各有 AutoUse 人类农夫一名，UseEffect.WorkerId=110100001 引用 tbmanorworkers，占两人口，该四关 Pop 均为 2。45 起每十关至 495 各加 1 人口。原 ManorWarProxy.GetLevelAwardRequest 成功才设 REWARDED 并展示 ack.rewards。关卡物品与主线奖励、秘境暂存各自核对。

ManorCampaignAttribute 取 tbattribute 的 AttributeType 连接 tbtotalattribute 和语言。UIManorWarLevelMainView.OnRenderWarLevel 和 UIManorAttrBuffView.GetAttrDesc 按 Absolute 或数值除以 100 显示百分比。原总加成来自 ManorAttributeResponse.battleAttribute。以下均属 Produce 类领地增益，未见把这些值用作英雄或敌人基础攻血。

|ID|类型|每次展示|关卡数|
|---:|---:|---|---:|
|200017|20017|佣兵助战战力 +3|200|
|200016|20016|佣兵出战战力 +2|200|
|200004|20004|自己领地中的佣兵总战力 +2.00%|50|
|200006|20006|他人领地中的佣兵总战力 +2.00%|50|

## 全局参数及离线差异

ManorCampaignGlobal 单行。tbmanorglobal.InitManorBattleID=1。BattlePlayerNum=3 用于 UIManorWarLevelPartyView.RefreshView 和 UIManorWarLevelReportView.OnRenderReport，空位单独显示。OnClickChallengeBtn 检查 HeroProxy.DeployedHeroes 非空，未见必须三位玩家的前端判定。UIManorWarLevelAdjustView.OnClickHeroList 最多 5 名英雄。BattleWaitTime=30000，UIManorWarLevelConfirmChallengeView.OnSecond 读取通知截止时间与当前毫秒之差再除以 1000。BattleMaxRound=20，UIManorWarBattleView 显示各队剩余大回合和合计击杀，ManorWarBattleController.OnMonsterDied 更新击杀。结算页胜负用 ManorWarProxy 从完成通知读取的 win，UI 汇总 players.killNum，客户端未提供服务器判胜算法。

BattleHelpTimesLimit=3、BattleRecordLimit=30、BattleLevelRankMinReq=20 保留表值。原助力上限取 InitResponse 和 ManorBattleNotice.maxHelpCount，未见据榜单门槛限制挑战。BattleCardRate=1000、BattleCardLimit=5 由 UIManorPowerCardView 的战力卡界面消费，单张显示 10%，PowerCard=83023。WarCard=83027 是宣战卡。挑战请求只填 stageId，未见两张卡为战役费用的客户端依据。BattlePartyShareParam 供原外部邀请使用，离线未导入外部链接。

离线参数单列。TeamSize=5 来自原调整页。FightRuleID 指向 propFight 的 201001 计算规则 Version 4、OrderVersion 5。ActionGap 取 FightLane[1] 的 0.337。WaveMonsters 取 FightWave[1] 上路及中路首尾组成 30005、30001、30001、30005、30001，均能查到 FightModel 和攻击播放 ID。该模板与规则仅为本地战斗计算输入，原服务端 BattleMeta 的敌方编排及数值公式缺失。未把普通关通关条件、奖励或组队数作为战役配置。

## 导出回读与修复

首轮配置导出被静态校验正确拦截。生成类已声明两个 long 字段，但 500 行 CombatPower 和 RecommendPower 各自全部为 0。tools/e2cs/Utility.cs 的 UpdatePropertyInfo 支持列表、复合结构内 long，却缺少标量 Long 的赋值分支。补充数字单元格经 TryParseNumber 的 double 直接 checked 转 long，未经过 float。只依赖 Excel 能精确表达的整数，本批最大 263359802785，生成器拒绝大于等于 2^53 的输入。未修改生成文件。本次没有验证任意长度的文本型整数。

集成者再次执行 tools/town/export-scene-config.ps1。静态回读先核 client/Library/SceneConfigExport/output，再于文件复制结束后执行以下命令。安装前的一次提前检查因文件尚未复制而失败，安装后 513 行全部字段、语言映射、两个 long 声明、4 份 C# 和 4 份 bytes 文件内容均通过。导出日志在 client/Library/GameCLI/ManorCampaign/export.log。本地内存分别注入错序、非法显示上限、零战力、推荐战力溢出、零击杀要求、空地图、未知类型、错误人口，8 个反例均被拒绝，未改源文件。

```pwsh
python -B tools/manor-campaign/tables/prepare_campaign.py --verify client/Library/SceneConfigExport/output --installed
```

|安装版 bytes|SHA256|
|---|---|
|ManorCampaignConfig|3140BF4E1ACBF619556CABAFAA1C803C751D766BEB0884B69D977B4727E4A6CE|
|ManorCampaignGlobalConfig|707189971E05B434BC08A473DD3828DB348C75812D8120F1C4646F1E001627A3|
|ManorCampaignItemConfig|48A86111B61E8C4D9AD8A72D23010C4418DAFFB2142704AC4098D706557AB532|
|ManorCampaignAttributeConfig|51FBCE36D80068F2B4273404D72CB41B01A77CA179877D3BF3E40F247AA3B342|
