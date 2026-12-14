# MW-054 R1 独立配置与架构复核

仅签静态范围。未参与实现，未操作客户端、Unity 或用户存档。实机操作由独占操作者代执行，原始数据另审。以下文件相对产品目录。

## 身份与差异

- 当前 HEAD 1464eb3c96b43ec5e1dba4bd82552664d87393e8，保留已有未提交成果。client/Library/GameCLI/MW054/candidate01.json 的 SHA256 为 bff500717e2c0ee44fdef24b48addc3a40472cd8a3eef67ad45321735161a257。独立逐文件复算 11978 个不同路径，无缺失或哈希不符。
- 与 tools/task-dialogue-guide-foundation/evidence/candidate05.json 交集 8246 项。旧任务实体、章界、条件观察、背包事务沿用。原已纳入清单的业务源码变化涉及 HomeSystem、HomeScene、UIHomeBuildingEntries、RecruitEntity、RecruitSystem。额外审查新 UIFeatureUnlock、VM 与配置，旧清单外的资源不能按交集结论签收。
- 源码基线检查返回 stale，未刷新共享基线。实际核对 development 与本产品 GamePlugin.ReadConfigFiles、TryGetExcelFields 的类型映射及失败路径。目标新增 HomeFeatureConfig 走既有 IConfigData 和 Excel 字段映射，重复、缺失、反序列化失败拒绝启动。目标 LocalPackages/com.oathx.widget.extension/Runtime/Scripts/UISystem.cs 的 OpenWidget 加载回调以 loadingMap 请求身份取消旧请求，关闭走 Type[] 重载并立即释放。
- MW054/code8.json 的 392 个文件、architecture8.json 的 479 个文件均与冻结清单逐项同哈希。代码 0 error，架构 14 系统 0 issue。人工核 11 个 review。OX017 为 GamePlugin 编辑器与运行时条件编译，两分支最终读取同一正式配置。OX020 分别为 GamePlugin 资源缺失、ActorEntity 和 HomeEntity 的出生数据、HomeScene 场景绑定、BattleEntryEntity 和 ExploreEntity 的事件合法性、BattleRandomMapCellView 空格、UIBlacksmith.Deal 空装备、UIHero 空技能、TaskEntity 缺奖励接收器，均有有效拒绝或空展示语义。compile8 已结束，console8 的 error 为 0。以上不代表 Player 构建。
- 实时 tasks-db.mjs --get 回读 054 in_progress、078 planned，原任务数组逐位等于 1～10 章 63 项、11～14 章 33 项。055 依赖 078，076、077 为 done，034 仍 in_progress。沿用原台账，未以本批重开基础轮次。

## 原表逐项复算

独立加载 research/config-study/tables 下的 tbchaptertask、tbtask、tbtaskunlock、tbguidetask、tbguidetrigger、tbconversation、tbfeatureunlock、tbitem、tblanguage，另读村庄、建筑、冒险、招募、升星、配方、战斗及商店表。用 openpyxl 只读正式 propTask.xlsx，对照 Assets/Data/Jsons/Excels 实际导出。

- 63 个唯一任务的章内顺序、矩阵 ID、源表 C～X 列含条件名、数值、参数形状、条件物品、数量、奖励、建筑、对话、延迟与原始字段一致。导出的数值源条件、参数、物品、目标、跳转、NPC、延迟、奖励及语言解码描述无偏差。章数 18/5/4/5/5/4/6/5/6/5，NextChapterID 逐一指向后继，章 10 为 0。tbtaskunlock 无直接命中。仅从 JumpType 沿正反后继可达 114 节点，已比对 NextID、FNextID、NeedSave。矩阵 119 行另含完成引导。动作实际命中须看运行记录。
- 原 Zombie/TaskProxy.cs 138～179、372～411 通过通知更新章，领取按展示来源拆分英雄与场景道具。UIMainView.cs 689～706 区分前往和领取，UIChapterTaskView.cs 68～125 显示状态、奖励和跳转。TaskEntity.Apply 对装备和入驻观察允许进行中回落，其余观察累计。Claim 先校验奖励接收，TaskCollectionEntity.ReconcileRewards 只复核已有经济收据。OpenChapter 先核当前全领和新章去重，只允许已有配置代表在直接后继复用。DispatchCapabilities 有后继即拒绝旁发。章内待领优先，因此 60972 位于章首与旧档先跟踪待领项兼容。
- 60003、60004、60112、60113、60114、60218 按批准自动，其余 57 手领。前四项无物品收据。30138 是本批奖励中唯一 AutoUse，核英雄激活。60758、60979 均无品质参数，BattleSystem.cs 619 观察真实累计 randomVictories，不从文案另造绿色限定。60974 为 regularCount 达 6。60646 使用上阵者相对初星增量。101005 的原关名为霍尔山 5.半山营地，集结状态和两路胜利后的结算分开核。
- 原 PlayerProxy.OnFeatureUnlockNotice 聚合 ShowPopup，UIFeatureUnlockView 取原图标、名称并绑定 BlurBG。首领投影经 HomeSystem.OnTaskClaimed，章节奖励关闭后再显示，退出清 pendingFeatures 并关闭窗口。六行触发任务、图标名、文件及语言回读均符合原表，包括 1006 原名「炼金商店」。60972 合并 1006、1008。根据用户答复限五个节点六项，61194 的邮件、首充、游戏圈未实际接入，按范围差异不弹。旧档不补弹。双店同屏及关闭仍需实点。

## MW-034 及资源、经济

- 原 StoryManager.GetCurrentUnfinishedMainTaskID、BuildingInteractiveModule.cs 574～615、UIBuildingEntranceBubble.OnTalk、ConversationManager.GetConversationList、UIConversationView.ShowLine/EndConversation、GuideManager.CompleteStep、UIGuideFingerView.OnHide/OnClickCloseFinger 对照 RecruitEntity.FindStep、RecruitSystem.OnNavigationFinished/OnOpen/OnContinue。任务顺序、前置、建成一级和完成凭证参与资格判断。导航回调核 action 身份，手动移动可取消。到达只引导点击，实际交谈完成才提交。61082 经 1023003 到 60016、3039，61088 经 1000002 到 60003、3040，均手领。1023004 指 upgradeBtn，不能把命中升级按钮当作完成交谈。
- 实读原 FGUI FeatureUnlockPage、ConversationPage 为 720×1560，BuildingEntranceBubble 为 78×83。以 SHA256 比对 extracted-resources/assets/data/ui/fullbody 与 Recruit/Portraits 的裁缝和珠宝匠原图，分别同源 d8c9c750c4b01b、3c65ef05341004 前缀。原 Building/images/hub_button_15_1 与 Home/Images 同源 c404c43c58848b。3039001、3040001 原台词与正式语言逐字一致。3030001、3033001 附图按用户批准生成，不计原图恢复。
- 原 ForgeProxy.GetFormulas/DealWithHero/SellEquipment/OnSellEquipment、BuildingProxy.UpgradeBuilding、ShopProxy.RequestAuctionHouseItemBuy、TaxProxy.RequestReceiveTax、HeroProxy.GroupMatchRequest/UpStar、LevelProxy.AddExploreItem、DungeonProxy.RecordProgress/ReconnectGroupBattle/FinishGroupBattle 为服务端提交口径。产品观察来自已提交装备、部署、集结、通关等业务值，网络应答由本地事务承接。村庄 4 级需 101004，容量 9。裁缝、饰品两店各两级共 4400 金，110011 和 110021 各需 12 铜、5 对应白材和 67 金。110111 和 110121 各需 18 铜、8 对应绿材和 67 金，五件各需 40 绿材。仅靠任务奖励不闭合，仍需真实经营补给。
- 原招募池一的 125、129、133、137、141 等权。137 和 141 正式 WorldReady、BattleReady 均真且骨骼路径存在。未见可保证第八名的规则，哨子用尽仍未获新英雄时有耗尽风险，不能按有利随机结果签收。新英雄参战、材料持续来源、穿戴人数、升星、真实交易和存档恢复仍待运行证据。

## 复验边界

静态所检查的原任务字段、章序、导出与架构通过。开场及 60101 的工具中断前证据按实际结果单独判定。下一候选若只改观察器，原账本不变则可复用有效前段，从同档 60102 真实前往继续。若改共用装配、交谈资格、领取事务或奖励投影须按影响复验，不能将独立旧档拼入自然链。
