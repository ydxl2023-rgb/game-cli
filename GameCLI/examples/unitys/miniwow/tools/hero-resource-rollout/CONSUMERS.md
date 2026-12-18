# 实际入口与消费者

[逐人表](heroes.csv) 的 consumers 是共享入口覆盖，具体实例状态以 detailRuns、draw、fight、arena 和 history 为准。

|入口|身份及资源消费|验证边界|
|---|---|---|
|普通招募及奖励|RecruitEntity.Dynamic.PrepareCallPool、GenerateCallPool、单次消费及 pendingCallReceipt，UIRecruitCall 与 UIHeroReward 各自绑定 ID 和骨架|129 重复，哨子扣 1，转片 10，重启保持。首次新获得沿用历史范围|
|英雄详情|HomeSystem.OnHeroEntry → OnRosterOpened → HeroCard.Capture → UIHero.Invalidate，按上阵、星级、战力和 sort 排序。Step 沿当前列表循环，未拥有者可预览|57 人实点，未拥有预览不改变所有权|
|主城|HeroResources.WorldReady 查标志与演员资源，初始身份走 VillageSetting。导航由 ActorShape 驱动|57 场景映射，未逐一观察进出建筑|
|旅店、医院、墓地、铁匠|InnEntity、HospitalEntity、GraveyardEntity、BlacksmithEntity 分别查 WorldReady 与服务资格，墓地按 HeroEntity.ReadHealth 区分死活|历史 145 服务机制，不扩签全员|
|探索|ExploreEntity.Dispatch 同查两类 Ready。ExploreEventDetailView 选择事件动作|57 模型，158 缺 mining|
|集结和固定战|BattleDeploymentEntity 结合生命、拥有和 BattleReady，UIBattleDeployment 分列半身、全身及框。UIBattleEntry、UIFight、BattleLaneView 按英雄及场地模型读取|15 名真实部署，106016 获胜|
|随机副本、塔、领地|塔与秘境、战役在 HomeVillageEntity 各入口及 FightResolver 分支核对队伍、星级和资格，共享 BattleLaneView 与 BattleLaneEffects|全房间静态，未重跑 MW-073，未签多玩法逐人切换|
|竞技场|UIArena.Actor 按 modelIds 下标取 models，ArenaBattlePlayback.FindModel 按 heroIds 查 heroes。原只到 153，前者可能越界，后者缺引用。现同步补至 57|160、166 双人挑战、恢复同一记录和关闭通过，未看到 157 委托实放|

BattleReady 只另查 FightModel 与 BlacksmithHero 项；不能独立保证 UIArena 映射、Shader、生命或所有动作。没有改变招募池、生命、部署规则、战斗计算或原有受击声。
