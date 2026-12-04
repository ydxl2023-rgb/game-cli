# MW-023 · 霍尔山 1.山脚（101001）首战契约

供 MW-024 实现首次入场、战报播放、通关与返回 Home。采用本地确定性结算，规则版本 1。本文中的生命、攻击、三路编排及发奖策略均为 Miniwow DEMO 产品设计。

## 关卡、队伍与资源证据

以下数据来自本地原包 Configs.bytes，SHA-256 为 `f486fe024d0426f6a310880e3d888d9fab1ffc5b1ac28ae36e4bf3714e044b69`。按[解码说明](../../tools/config-study/README.md)生成 tables 后可按数字主键复查。

|配置或客户端方法|101001 的取值与用途|
|---|---|
|tbbattle[101001]|区域 1、序号 1、固定 Boss、场景 map_0、图 Background/map_2、推荐战力 370。PassedNeedWinTeamNum=2。推荐战力仅用于展示。|
|tbbattle → tbmonstergroup → tbmonster|普通组 10001 含 30001–30005，精英组 20001 含 30006、30007，各项权重值均为 100。波次 1 为 Normal、3–4 只，波次 2 为 NormalAndElite、3–4 只。BossMonster 为 50001。|
|本地首战选用的原始模型键|30001 野猪用 moster_1_yezhu/moster_1_yezhu，30006 豺狼弓箭手用 moster_5_chailangren/moster_5_chailangren，50001 豺狼人霍尔用 moster_3_chailangren/moster_3_chailangren。键来自 tbmonster.Model，资源导入与画面验证归 MW-024。|
|UIBossListView.RefreshBattleData → HeroProxy.GroupMatchRequest|列表检查已部署英雄，再发送区域、关卡、eventID=0、rate=1。请求方法遇到 DeployedHeroes.Count <= 2 会提前返回。成功回包的 groupMap 指定各组英雄。|
|tbbattle.Reward、BattleDrop、tbitem|页面遍历 Reward 展示狮鹫哨 81001 ×3。BattleDrop 指向 1001 ×1，当前解码表缺少对应的掉落池执行规则。|
|tbtask[60111]|任务条件 PassedBattleId(101001)，目标 1，领取金币 70001 ×400。首关入口沿用已接入的探索解锁条件 60101，60111 是引导任务。|

原客户端在 DungeonProxy.EnterGroupBattle 中从回包读取每路 battleMeta，以 battleIdx 区分战报。BattleUtility.BattleMetaToData 读取初始角色、胜负、交战和动作；GroupBattleController.ToNextAction 在播放回调后推进队列。结束回包另带 win、battleId、英雄状态和收益，固定 Boss 获胜才写入 passedFixBoss。详见 [DungeonProxy](../code-study/managed/decompiled/HotUpdate/Zombie/DungeonProxy.cs)、[集结请求](../code-study/managed/decompiled/HotUpdate/Zombie/HeroProxy.cs)、[战报转换与播放研究](../code-study/GAMEPLAY-STUDY.md)、[任务条件](CHAPTER-EXPERIENCE.md)及[当前产品入口](../../tools/recruit/README.md)。

**未恢复的原作规则**包括服务端组队分路、波次抽样、先手与目标选择、攻防换算、命中、暴击、护盾与技能伤害公式，以及掉落池 1001 的物品、权重、抽数、保底、首通与重复通关分配公式。原客户端展示和战报消费仅提供静态证据，本次没有原服对局样本。

## 本地结算接口 v1

|调用与所有者|必需字段及行为|
|---|---|
|入口 → 战斗实体，开始一次尝试|输入 attemptId（存档内唯一非空串）、battleId=101001、ruleVersion=1、按路排序的三个英雄实例 ID。实体校验入口开放、三个 ID 互异且均已拥有可出战，从实体读取各自的英雄配置 ID 和当前生命百分比并冻结快照；旧档缺少必要英雄时返回阵容不足。页面选择关卡不启动结算。|
|战斗实体 → 结果消费者|成功返回不可变报告，包含 attemptId、battleId、ruleVersion、lanes[3]、wonLaneCount、win、battleDrops（v1 为空列表）。每路含 lane（1–3）、英雄实例及配置 ID、怪物配置 ID、双方起始生命、按序 actions、双方最终生命和 laneWin。每个 action 含 round（从 1 开始）、actorSide、targetSide（hero 或 enemy）、targetHpBefore、damage、targetHpAfter。damage 为实际扣减值。|
|开始失败|关卡未开放、未知关卡或版本、阵容不合法时返回具体原因，无报告、无进度。相同 attemptId 和输入重试取回原报告，同 ID 更换输入返回冲突。重开对局使用新 ID。|
|表现消费者|FightRuntime 从快照初始化，按 lane、round 和动作数组顺序播放，以 targetHpAfter 刷新血条。加速只改变等待时间，跳过直接显示报告终态。关闭、切场景或重播时取消尚在等待的回调。|
|结算 → 任务与经济|业务层原子保存报告收据与胜利关卡集合，成功后才通知任务刷新。失败保留报告，已过关记录单调累积。读档以通关集合重建条件。任务沿用现有领取收据，在领取 60111 时发 400 金币。跳过、重播或再次胜利均无法再次领取。|

**项目设计的确定性算法。** 本地选择三名已拥有的可出战英雄，每路一人。当前首章的英雄配置为 125、129、133。每路仅演示一名敌人，依次选 30001、30006、50001，将原始两波怪群压缩为三个独立交手。英雄开场生命取业务当前生命占上限的百分比向上取整（1–100，死亡者不可上阵），每击 20。敌方初始生命依次为 40、60、80，每击依次为 15、20、25。每轮英雄先攻，目标生命降至 0 立即结束该路，否则敌方反击。实际扣血取攻击和目标剩余生命的较小值。三路全部结算后，获胜路数达到 2 即通关。实现时将这些本地参数放入产品配置源表，并随规则版本冻结。

对局生命只用于本次演示。v1 的战斗奖励为空，原始页面所列 81001 ×3 保留为研究记录，结果页只展示实际所得。演示不进行随机抽取，不从战报反推掉落，也不回写战斗生命或升级英雄。任务领取沿用已有任务奖励链路。

## 验收记录（2026-11-30）

|工单验收项|核验方法与结果|
|---|---|
|输入、结果、表现契约及关卡证据|重新解码 166 表，166 成功、0 失败。逐项核对上表的关卡、怪物组、模型、任务条件及集结/结束回包分支。上节给出三方字段、拒绝输入、重试和跳过语义。|
|列出未恢复公式|已在关卡证据末尾列出伤害、命中与掉落池等缺口，并区分页面展示、战斗结算与任务领取。|
|标明本地算法来源|上节明确标记项目设计。以下用例给出 MW-024 可直接断言的规则结果，Unity 运行验收归 MW-024。|

|三路开场生命（英雄顺序 125、129、133）|按 v1 规则的期望结果|
|---|---|
|100、100、100|三路胜，英雄终态 85、60、25，敌方均为 0。|
|16、41、75|前两路胜，英雄终态 1、1、0，第三路敌方剩 20。两胜触发通关。|
|15、40、100|仅第三路胜，英雄终态 0、0、25。关卡未首次通过时，60111 进度仍为 0。|
|同一获胜报告正常播放、跳过、重进再播放|均读取同一战果。首次领取 60111 金币增加 400，重试领取增加 0。|
