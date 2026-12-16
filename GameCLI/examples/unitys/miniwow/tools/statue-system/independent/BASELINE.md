# MW-044、045 独立验收基线

2026-12-16，准备阶段。起点 ea27558b34151cb682bf905f378f2ea74ec54db9。只核参考和验收要求，未接收候选、未操作 Unity、未占正式轮次。唯一轮次记录为 [ROUNDS](../ROUNDS.md)。本页不作通过结论。

## 来源与适用范围

独立读取产品目录下 research/code-study/managed/decompiled/HotUpdate 的 ILSpy 反编译件，下文未注明目录的类在 Zombie，GuideManager 在上一级，协议在 zfoocs。配置来自 research/config-study/tables 下原包解码 JSON。无原服实现，未以原作实拍确认动画时序。原包控件、静态方法、原表、既有产品契约和批准规则分别判读。

|原件|SHA-256|
|---|---|
|StatueProxy.cs|1f30052270df44dd68845caa3d7923a942f661a3b80c430b9bb03af2c5735775|
|tbtotem.json|774f81ecae3f05a8536ec680dcc7429bd66a5c3b821716fb302ee30e6bdc095f|
|tbstatuepart.json|dd60611206fadbc95e3e4b5bf2df15626bf9f49e7d8c9039fd5f8991e359eb05|
|tbtotemattributelib.json|81cdac038928e78891a77febde311a593ecced1c6fdd98bf5d9b561b28254c2f|
|tbtask.json|7d53a8e02a33ef2cc97bee2ab2cb8a26ba5208edf107d114531f5b108624a4a7|
|tbguidetask.json|5c87361943f9ba492b45424995180b6d088758d601e1af0c0700d44f87ede5c4|
|lord_fui.bytes|476336b0c4e0b58c3a81968e40a088497b3eb5d45642aa1f54b9a32f0ed87e97|
|main_fui.bytes|af11117d9e7d9e92566ae7724989bba9e5c92fed569cbd751dd3026526c6cf5d|
|common_fui.bytes|0224d5e27c5834aa0f0c72c6d5aeb031e75a800137bfc93734bae16229838202|

只读 tasks-db.mjs --check 78 项，missing、changed、dangling 均空。--ready 与 --get 核 044、045 均 in_progress，044 依赖 043、063，045 依赖 044。043、047、063、068、070、076、077 已 done，055 planned。两单同批，最多三轮。塔 [原基线](../../tower-system/independent/BASELINE.md) 与 [R2](../../tower-system/independent/R2.md) 只支持既有来源和未变流程，塔用过两轮。R2 第一层胜利、手领、重启的两枚及过往六枚都只是输入样本。

## 开放、主线与引导

- UIMainView.OnClickTaskBtn 按 status 0 前往、1 领取。TaskProxy.GotoTaskGuide 查 JumpType，章节更新状态 2 才加入 FinishedChapterTasks。PlayerProxy.IsMeetCondition 对 ChapterTask 查已领，IsFeatureUnlock 实读服务器集合，OnFeatureUnlockNotice 逐项广播并汇总 ShowPopup。无法由客户端证明服务器通知精确时刻。本地查真实已领及村庄奖励收据，待领不开放。tbfeatureunlock 1040 RunesTower 为 61506、Function_7，1020 Estate 和 1021 Statue 同为 61507、ShowPopup=true、Function_8 和 Function_22。Function_22 为图标，tblanguage 没有该 ID。UIMainTabsCom 的 Tabs/1 和 MansionFuncBtnList/0 均检查 Estate，列表顺序 Estate、Relic、Pet、Book。
- tbchaptertask 15 原序 61501、61502、61506、61507、61505。本地 NextChapterID=0。61506 要求 102001 胜，61507 要求 10001 首层；61507、62001、62201 各手领 610102、620102、630102 一件，tbitem.AutoUse 与 GiveTotemEffect.DefId 分别直达 10102、20102、30102。tbtaskunlock 六条不派这五项圣印目标。

|位置|tbtask 条件及目标|JumpType|手领奖|
|---|---|---|---|
|15-5 / 61505|HaveStatueNumber(1,1) 达 1|1031001|70001 × 10|
|18-2 / 61802|CumulativeStatueUpGrade 达 1|1027001|70001 × 10|
|20-2 / 62002|HaveStatueNumber(1,1) 达 2|1031001|70001 × 10|
|22-2 / 62202|HaveStatueNumber(1,1) 达 3|1026001|70001 × 10|
|24-2 / 62402|CumulativeStatueUpGrade 达 2|1027001|70001 × 10|

获准按最低阶、最低显示品质过滤当前已装配实例，持有、预览和重复替换不另加。检查进行中回落、完成待领、已领取锁定及幂等。强化只按真实扣费升级数累计。后续章节只核机制与矩阵，055 再验自然派发。

1. tbguidetask 的 1031001～5、1027001～5 均为 Weak，前三步 Main/MainPage/Tabs/1 → MansionFuncBtnsPanel/MansionFuncBtnList/0 → Lord/LordMainPage/pageList/0。后两步分别是 StatueMainCom/StatueEquipAndRuneCom/Bags/0 → Lord/StatueChangePage/NextStatueCom/ChangeBtn，以及 StatueMainCom/ComponentTabs/1 → StatueStrengthenCom/FastStrengthenBtn。1027005 结束，没有串到 1027006～9 的残留晋升路径。
2. GuideManager.GuideFinger 先取顶层，再每 0.1 秒最多 10 次查找，失败中断。UIUtils.GetComByPath 与 GetChildCom 对数字列表索引先 ScrollToView，再 ItemIndexToChildIndex。UIGuideFingerView 按真实目标点击完成，弱引导外点可中止。核复用行、首射线、取消和输入恢复。
3. **原表与原件冲突**。LordMainPage 仅 StatueMainCom、n0、backBtn 三个直接子项，无 pageList。UILordMainView.OnShow 直接进圣印。ChangeBtn 也实际位于 UIStatueDetailCom.Refresh 动态加入 AttrComs 的 StatueDetailButtonsCom 内。原查找方法无法据此证明两条原路径可贯通。验收要保留路径并明确本地衔接依据，实际目标必须有效，不得臆造原页按钮或用事件跳过真实装配。62202 的 1026001～4 走 ShowMain、Tabs/1、列表 /2、Pet/PetGachaPage/DrawTenBtn。1076 Pet 条件为 63509 和 ServerDay 7。保留冲突，不改绑、不用抽宠记数。

## 原始界面和操作依据

借 tools/fairy_catalog.py 的 Reader 直接读取 v7 包组件段及子项坐标。主包路径 extracted-resources/assets/data/ui/atlas；Lord 取 tools/first-recharge/visual 下对应路径，原 manifest DefaultPackage_106.202611191278.bytes，bundle MD5 6d062d7be1e2b2846fe8762da7d6c8fd。以下为原始设计坐标，运行适配另核。

- Main 1pyb9685 的 MainPage 720×1560，Tabs(130,1426)，MansionFuncBtnsPanel(0,0) 内列表(179,1018)。UIMainView 初始化 Tabs_In、Tabs_Out 并转交 UIMainTabsCom。Lord h7lzbbau 的 LordMainPage 720×1560，StatueMainCom(0,-3)，backBtn(20,1424)。ComponentTabs(7,1243)。UIStatueMainCom.ChangeTab 实际只进 0 装配、1 强化，红点 110003、110008 由服务器注册。晋升组件虽已构造，原方法没有展示分支，启用为批准差异。切页停止特效，退出清代理临时列表，重入重新初始化。
- UIStatueEquipAndRuneCom 移除 RuneBtn1、2。Bags(34,802) 虚拟列表只收未装配，KindComboBox 为全部或 Part，Tier 降、原 Quality 降、Part 升，同键保持来源顺序。红点比较更高阶或同阶更高原品质。首层掉落包含白、绿，固定绿按上述顺序参与排序，不能硬选 10102。装配后五槽显示等级、阶与图标，按槽打开 StatueDetailPage，再 JumpToStrengthenStatue。五槽扫光 e_ui_diaoxiang_shengyin_saoguang 系列，ChangeStatue 对目标槽播 e_ui_diaoxiang_xiangqian_01～05。原红点与替换直接索引已装槽，空槽及稀疏数组是本地必验边界。
- R1 独立勘误。准备时沿用塔独立基线的“白或白+1”，复核正式 TowerDropConfig.bytes、RollTower 及塔配置说明确认 71302 为 10102、20102、30102、40102、50102。同定义相同品质时允许更早获得的实例排首。原塔记录和冻结文件未改。
- StatueChangePage 当前与候选卡(10,449)、(363,449)。UIStatueChangeView 和 UIStatueDetailCom 对同属性 ID 比大小，当前卡独列强化，候选卡可分解或替换，点 BlurBG 取消。Common g1d8o2bx 的 RewardPage.itemList(360,805)，CommonItem 和 CommonStatue 均 154×157。UIRewardView → UICommonItem.Show(DropItemMeta) 带 totemMeta，点 Totem 进 UIStatuePreviewView，有实例读实值，无实例按定义累计未知项。ItemProxy 只列正数且 ShowAble 的普通库存。UICommonStatue.Show(id,level) 仅正等级显示级别。EquipmentIcon g8gbqjvf 的 shengyin_lv_1、Statue_Item_1 均 154×157，CommonIcon p5rgfp2d 的 Statue_Item_2 同尺寸，FunctionIcon 14pwp6qn 的 Function_22 为 86×92。
- 强化和晋升页底部装备列表分别位于(54,1128)、(54,1129)，单次(72,967)、快速(369,967)、晋升(220,965)。UIStatueStrengthenCom.SelectStatue 按当前 defId 和后继展示，比较所有 Cost，成功更新列表、当前卡、红点并播 e_ui_xianzudiaoxiang_qianghua_1。UIStatueUpgradeCom 预览 NextId 和新增未知项，获批启用后按当前 PromotionCost 扣料，播 e_ui_xianzudiaoxiang_shengpin_1 与 e_ui_shuxing_saoguang_1。停用时检查效果及回调清理。
- UIDecomposeStatueView.FilterBag 只列未装配，按阶及显示品质+1筛选，保留原序。筛选重置选择，快选前 100，手选以 long ID 去重，上限 100。单选图标走 0.75 秒贝塞尔和 0.7 秒缩放，提交时锁定并播 e_ui_diaoxiang_fenjie_01，1.6 秒后才请求。核中途关闭、变更选择、重复提交、失败与重入清理。原定时回调再读选择，禁止旧回调误消耗新选择。

## 协议、数值与账本预期

StatueProxy 业务响应经 UIUtils.CatchError 判 code=0，非零提示并拒绝成功分支。以下对照 zfoocs 同名 Request / Response 和 Meta。原服随机算法、快速分配、交易持久化不能从这些数据结构反推。

|操作|请求、回包及事件|
|---|---|
|StatueInit|无参，返回 parts、totemMetas、runeMetas。TotemMeta 含 long id、defId、inStatue、attrList，无 heroId。按 Part−1 建 equipedStatues，再 InitStatueMain。StatuePartMeta 另持 defId、totemRuneMetas。|
|TotemReplace|仅实例 id。回包 totem 和 last 同步背包及装备，关闭回调后发 ChangeStatue。没有独立卸下协议，TotemRuneRemove 只移除符文。|
|StatuePartUpGrade / StatuePartQuick|单次传 partType，返回 meta；快速无参，返回 parts。空结果提示暂无可强化部位，其余按 Part 刷新，StrengthenStatuePartFinish 发列表，不能按事件次数计费。|
|TotemUpGrade / TotemDecompose|前者传实例 id，回 totem 并发 UpgradeStatueFinish。后者传 List<long> ids，回 itemMetas，展示奖励、移除所选并发 DecomposeStatueFinish。两者均不计强化。|
|StatueTotalAttribute / StatueTotemRuneAttribute|无参，前者回 baseAttributes、addAttributes，UIAttributeCheckView.ChangePage 实际只请求前者。后者回 attributes，另有符文刷新方法，不能计两次。|

1. 逐组核 1600 行 tbtotem，5 部位 × 20 阶 × 16 原品质，MaxQuality=15、Slot=5。NextId 在同链推进，末项为 0。GetQualityByQualityLevel 为整数除 2，奇数是 +1 变体。各链仅品质 4、6、8 各 AddNum=1，每次 AttrRandom 有 15 项，权重各 100；其余 1300 行无随机池。10102 原品质 2，物品品质 1，无词条；高品质直接获得或旧档补全须逐链取对应池。300 行 tbtotemattributelib 为每阶 15 个 AttributeID，QualityParam 0～4 权重 500、300、150、100、60。批准按权重无重复抽属性、再按权重抽品质，以同阶白色同职业对应值的 10/15/20/25/30% 下取整。AttributeMinMaxDefPoMeta 有 defId、value、quality、min、max。旧词条保留，晋升只增新增项，重开与重启不重抽。
2. tbattribute 与 tbtotalattribute 映射显示这 15 项都是 Absolute。部位 1～5 依次盾战 43xx、盗贼 47xx、法师 45xx、猎人 46xx、牧师 44xx，尾号 00、01、07 对应攻击、生命、护甲。随机池跨职业，按词条自身适用职业计入。原详情和总览 Percent 按万分比显示两位。HeroProxy 接收 AttributePoMeta 更新 HeroData，GetAttribute 按 Addition 除万乘算再转 long。DungeonProxy 和 PvPArenaProxy 消费 Battle/BattleUtility.BattleMetaToData 的战前战后角色与回合，未提供原服战力公式。实际对照同英雄、异职业、同阵容战力、战前输入及固定战斗、塔、竞技场新战报，核旧战报冻结与溢出。
3. 2000 行 tbstatuepart 每部位 1～400 级，Slot 在 1、15、25、110、130 升至 1～5，与 tbglobal.RuneSlotUnlock1～5 对应。tbtotemrune 1600 行、tbtotemenergyattribute 350 行独立，槽数不决定词条数。批准已装部位从 1 级算，换件保留等级。各部位前两次花 70043 × 20、40。盾战 10102 按攻击、生命、护甲为 128、514、64，部位 10001 为 100、400、50，合计 228、914、114。升到 10002 后合计 233、934、117，10003 后 238、954、119。按当前级全量生效，禁止把历级属性相加。满级仍有 Cost，必须看后继。
4. 批准快速强化依次挑可支付的最低等级，平级按部位，逐级扣到不足。例，同为 1 级的部位 2 和 5，余额 19 无变化，20 仅部位 2 升，40 各升一次，80 最终为 3 和 2 级且累计 3 次。空槽不得参与。全表分解只返 70043，tbglobal.TotemDecomposReward 同值。70044 文案提分解来源，与原表不符，按批准不补发。10102 分解返 54，晋升花 70044 × 5。无合法材料须列缺证，隔离样本不得签自然获得。

## 冻结后分项复核

- 按 [任务存档](../../task-dialogue-guide-foundation/SAVE.md) 区分跨键顺序。复用 HomeVillageSave.totems、lastTotemId、来源 receipt、英雄字段历史值及单次经济候选。核同定义异 ID、重复实例、错误引用整批拒绝、消耗后重载、挑战扫荡不覆盖、过期提交、无双花。任务完成 → 村庄交易 → 领取状态与章界，中断靠真实收据幂等续接。第 15 章旧四项全领、61507 待领、进行中、新进入分别查缺项补一次与基线保留。领取 61505 后完整重启停在第 15 章。
- 实跑按 [输入规则](../../continuous-01-14/INPUT.md) 先识别自动顶层、再等主城。要求真实点击、原始 CLI、完整快照、Int64、重启、原 MP4 与 PTS 节点、全档和原生命名空间双镜像逐值与哈希恢复、停用未暂停、无活动备份和录制。静态、隔离、正式业务、画面分别记录，产品失败、工具失败、未验、缺证分列。
- 开发参考漂移检查返回 stale，559 files，未更新基线。development 的 GamePlugin.ReadConfigFiles 后 InstallEntitys、InstallSystems；目标 UISystem.OpenWidget<T> 加载回调按 loadingMap 请求身份过滤，CloseWidget(Type[]) 逐项取消，数组完成不表示动画已结束。XEntityManager.QueryEntity<T> 缺失会抛出，TryGetEntity 返回 bool。正式核数字 Excel 与生成导表、事件与实体边界、订阅释放、VM 绑定、代码与架构原始输出及基线差异。此处只记录框架核对点。
