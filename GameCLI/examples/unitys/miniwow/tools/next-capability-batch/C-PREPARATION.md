# 材料副本与税金准备边界

> 后续规划更新（2026-12-06）：用户已明确选择“采用修订方案，接通副本税金并连续推进第四至六章”。新批准的五项本地规则及原答复见[副本税金能力批次](../development-tasks/NEXT-DUNGEON-TAX-BATCH-PLAN.md)。下文“未批准”是候选05交付时的历史边界，已由新计划仅在明确五项范围内替代；54000秒到期不执行，其他新经济/供应规则未获扩展。本文件的原方法/资源查证继续有效，批准不等于已经实现。

2026-12-06；此文件只准备已查明的输入、所有权和原资源，不表示061能力或自然章节通过。未批准的经济方案不实施，也不重复向用户提出相同问题。

|原实际链路|可确定的接口/身份/状态|目标已有所有者及接入边界|
|---|---|---|
|LevelProxy.RequestAdventureInit / OnAdventureRandomEventCreateNotice / RemoveNotice → UIExploreMapView.CreateRandomBossCom|字典按事件实例id；defId查地图事件配置；status=2才手领，其他状态打开入口；协议只有id/defId/status/x/y，没有客户端到期时间|Explore现有聚合内接入事件身份和真实通知；发现或本地到期算法未获授权，不以54000配置臆造已证触发|
|UIBossEntranceView → HeroProxy.GroupMatchRequest / DissolveGroup|areaId、battleId、eventId、rate以及真实部署；入口MonsterShow仅预览，不是战报敌人|BattleEntry输入沿现固定场次机制增加事件身份/模式；号角83008×1原表明确，扣费提交/取消失败策略仍待定|
|DungeonProxy.EnterGroupBattle / FinishGroupBattle(s)|原战报逐路处理；全部完成才最终请求；仅fixBoss且win才写passedFixBoss；随机结算独立heroGold、heroReward.tax/items、passedReward|沿FightRuleSnapshot/Report/Runtime播放与HomeVillage单次结算；不得用201001污染passedStages或固定首通，不建第二套通关存档|
|BuildingHeroStateGotoTax.Check / OnEnter / TaxProcess / OnBreak / OnExit|taxGold或税包非空才进入；从两个原TaxPoint中选择真实移动，到达飞物后0.5秒RequestSubmitItem(heroId)；中断StopMove、停止timer；原表现随后清税包|Home现角色/导航投影持久待交税意图，统一聚合持有经济数据；本地持久提交不能照抄网络表现无条件清零；不得以动画回调重复发净收入|
|TaxProxy.RequestInitData / RequestReceiveTax / OnTaxUpdateNotice|读取余额、请求领取、服务器通知更新tax；领取响应提供物品；RequestDailyReport / SubmitItem均按原heroId分类|HomeVillage维护一次扣/发/领取收据；原余额/个人钱包/玩家金币/铁匠待收分别记账。税率、分账算法尚未取得服务端实现|
|UITaxMainView.Init / Refresh / OnClickReceiveBtn / OnHide|并行请求Tax与Idle两种来源；页面显示GuildLevel.Tax；分别领取后合并展示；Hide清ack并停止signal|真实税金与挂机收益不得混称一套已实现业务；后续只显示真实税源/报告；不能为填满原页虚构挂机收入|

已经阅读上述选定原方法，以及当前HomeVillageEntity.Grant/Commit/SettleFight、HomeVillageRuntime真实导航取消链、FightRuntime卸载至Stopped、目标UISystem的loadingMap关闭所有权。C的新业务仍待必要规则，原方法读到的服务器数据消费边界不当成本地算法授权。

资源准备沿已存在原独立材料：`extracted-resources/fairygui/Level/{BossEntrancePage,ExploreMapPage}.json`、`Tax/{TaxMainPage,TaxReportPage}.json`、`GroupBattle`组件；原`models/room/map_11.prefab.json`与`explore_map_11.prefab.json`可用于真实引用定位，尚未声称已导入可运行场景。201001原map_11、5波Normal/Normal/NormalAndElite/Elite/Elite，BossMonster为空；不能把入口展示90001拼成第六波Boss。已查技能、模型/动画/材质/Shader及挂点仍须按每个真实引用导入核对，不用页面截图或同名替代。

确定待接的通知和事务继续放在既有Explore、BattleEntry、FightRuntime及HomeVillage中；此处不新建另一套地图、钱包、结果或存档框架。发现算法、随机波次分配、号角取消/失败不退、逐人分账/税率及未知掉落裁剪均保持待定。60330/60431及其后连续自然章因此仍未完成，A/B/D独立工作继续。

## 同版原资源补充

A已完成有界离线补齐，详见[材料副本资源输入](a/MATERIAL-DUNGEON-RESOURCE-INPUTS.md)及`a/material-dungeon-resource-inventory.json`（SHA256 `fedbe1a80a085860e80de82fc89c2dadbb18e61eeaba0539464f0bb4136ba3a2`）。五个同版原包与选定对象在忽略的Library/c-resource-preparation：map_11实际13节点/4网格，共用battle-9材质→Zombie/UberShader→rm5纹理，不能按地图名猜rm11或直接套battle-12。原shader压缩程序与已提取shader完全一致，JSON标准化后ParsedForm一致；SourceMapUnlit/program30可复用，材质uniforms、正式生成与动态画面仍未验。

七怪皮肤、七个Play及相应特效GUID已安装；30085..30091/预览90001尚未注册为正式FightModel/房间身份。正式没有map_11/rm5。Home中原TaxPoint1/2位置及对象身份保留，但当前没有MonoBehaviour业务序列化引用，不能将节点存在写成已接真实纳税流程。本补充只使原始资源输入和复用边界具体可查，不导入新场景、不增加未使用业务字段，不构成C运行验收或done。
