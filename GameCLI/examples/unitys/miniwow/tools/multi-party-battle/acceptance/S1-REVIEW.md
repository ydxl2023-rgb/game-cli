# S1 独立可验收性审查

2026-12-04，R。审查对象为 CONTRACTS.md 的“S2接口冻结1”，不是产品验收通过；未操作 Unity、未运行共享分析器、未修改产品。

已知本轮用户批准：后续三候选143/127/139按20:20:20本地抽取，重复按原TranslateChip转碎片，PRNG与结果同事务保存；101002允许独立本地v3公式，101001兼容v2。它们是明确产品差异，旧提案中的“待用户决定”不能再作为阻塞理由。

## 已独立核对的原方法

|原方法|独立核对事实|契约判断|
|---|---|---|
|HeroProxy.RequestCallHeroInitData/UpdateCallPool/RequestCallHero；UIHeroCallMainView.RefreshFirstCallBtn/OnClickFirstCallBtn|请求只有useDiamond/multipleCall，没有玩家指定heroId；成功ack先保存结果/池和等级后展示；库存不足不请求；UI锁按钮不是事务幂等|保留结果先提交、表现不发奖符合机制。后续池/PRNG/TranslateChip必须注明用户批准的本地规则，不能声称服务端算法已恢复|
|HeroProxy.InitHeroesData/UpdateHeroData|以heroMeta.id查找或更新拥有记录；已有ID不生成第二份英雄|唯一拥有键与战斗instanceId分开可验；重复结果核对原ChipID和TranslateChip，不能拿StarCost代转换值|
|UIDeployHeroView.RefreshDeployedHeroes/OnRenderDeployHero/OnClickHero；HeroProxy.GetMaxDeployCount/GroupMatchRequest/GroupSwapRequest/GroupKickRequest/DissolveGroup|总部署数查当前村庄等级DeployHero；GroupMatch消费ack.groupMap的有序heros；换位踢人只在ack成功后变更；解散清集合并应用statusMetas|原一级DeployHero4、三队；四合法英雄可2/1/1，不需要静默实现058。总第五部署保持锁定|
|UIGatherTeam.ConstructFromXML/Init|分配五个heroHeads；按heroIds顺序填入，其余Init(-1)，未见第二头像独立锁门|每队5作为明确本地限制可验，不能称服务器硬上限。需真实操作同路第二人并保留五头像结构证据|
|UIForgeView.OnClickForgeBtn/GetMaxNum/GetCurNum；ForgeProxy.ForgeEquipment|逐材料检查，数量限制；成功ack才把装备实例插仓并展示制作动画|候选统一扣材料/创建实例后Commit符合离线适配；拒绝和取消不得留部分扣款，1秒动画不发第二次装备|
|UIEquipmentDealView.OnShow/OnRenderDealList/OnClickDealBtn；ForgeProxy.DealWithHero/SellEquipment/OnSellEquipment；BuildingHeroStateBuyEquipment.BuyEquipmentProcess/OnBreak/OnExit|页面明确heroData和buildingId，按实例交易，英雄Gold检查；原世界到达后0.5秒请求；成功ack更新英雄/仓库；失败解除dealing；中断停止移动/计时及占用|保留当前直接确认离线提交是已说明差异，不能宣称复现世界取货AI。返旧装备由原ack表达，目标返仓规则需在交付说明中明确是沿用目标机制|
|HeroData.SetData/GetAttribute/UpdateEquipment/GetEquipmentAttr|HeroMeta.attr为权威输入；按EquipmentType存装；百分比addition/10000后转long；GetEquipmentAttr返回首个匹配，不能证明服务端全装备合算|原单位输出与本地战斗归一分开正确；不能持久第二份属性缓存或从该读取方法冒称已还原服务器公式|
|目标UISystem.OpenWidget/LoadAsyncWidget的泛型与Type重载、CloseWidget(Type[])及Type重载；UIWidget.Ref/Bind/Unref/Send|loadingMap保存请求身份，关闭移除，过期加载不创建旧页；Open返回请求接受，完成回调才就绪；Ref完成Metadata与VM监听再Bind，失败清理；Send每次创建请求|按现框架取消/绑定复用可验；不再造等价页面代次。实际页面关闭重开、连续Invalidate、点击一次只响应一次须实跑|

## 已核哈希与版本边界

A 的source-hashes.json原24项中22项保持一致；两项目标共享源码HomeVillageEntity/HeroCollectionEntity已因M正在实施而变化，这是交付前重新冻结项，不是原作漂移。B 的source-sha256.json原21项全部一致。逐项expected/actual在 `client/Library/GameCLI/MultiPartyBattle/acceptance/s1/`。这些核验不等于逐行阅读全部列入文件，也不等于实现或运行签收。

原表一级DeployHero=4、AdventureTeamNum=3；二级DeployHero=6，条件为ChapterTask60220。Icons中的“村庄容纳6人”是预览，不能当一级容量。configs.sqlite在本机缺失，完整原解码JSON存在；只读使用这些JSON，不因查询工具报错捏造缺原表。

## S2交付前必须补齐

1. 招募事务token由UI何时生成、pending/receipt/PRNG实际字段、确认后何时允许下一抽；旧token迟到与新token都要有可复现入口，不能仅按钮禁用。真实入口在60219已Claimed后仍应能打开，不能靠TaskClick重置旧任务。
2. 新候选127/143的归属、金币初始化、模型/头像/职业及属性配置要完整，导入映射到原包PathID或FGUI itemID和Unity GUID。重复139碎片不初始化或重置英雄金币。
3. M迁移heroGoldById需一遍性证据：旧档缺额外钱包初始化一次，Restore/登录/重复抽取不补满；失败交易和不存在英雄不创建钱包。
4. 062需要实际目标英雄选择和只读属性快照CLI入口。原五配方均Weapon，E05“同英雄多部位”若不可由本批合法源配方产生，应拆分统计语义并以源范围说明该子分支N/A；不同英雄同部位和人数/件数仍必验，不可整项豁免。
5. 独立测试输入的来源、保护记录、候选manifest、编译/检查与UI交接。旧BlacksmithProbe.PrepareReplay会人为加入60329和库存，只能标专项夹具，不能据此宣称最终I01玩家入口已合法开放。

## 060后续必须补证

- 8000001原技能为CD2/InitCD0、AllEnemy，Effects是有序列表 `[800000101,800000101,800000102,800000103]`，不能去重。前三次伤害各Value6300；末项SelfApplyState引用buff800000103、Round2/Rate10000。v3文档必须逐项写沿用或本地替代，并区分技能数据、播放数据和服务器执行未知部分。
- 101002的BattleDrop1002独立于首通Reward[81001×3,70008×100]。重复通关/常规掉落策略须明确；不能静默设空再称原作一致。B07核对首通、其他奖励、任务手领奖励三类收据。
- 101001兼容v2不应因公共多人签名扩展而改变旧属性/波次/奖励；改造前报告迁移按冻结快照重播，不按当前配置重算历史奖励。

S0原片短预检可引用 BASELINE.md 的真实帧18→165、约0.129653秒激活恢复、自然结束和原档恢复结果，但不计本批业务通过项。

结论：S1分工和权威边界具备可验收基础；059/062尚无冻结交付或独立运行证据，当前不签收、不解除063正式实施门槛。
