# 圣印系统与第 15 章末项

范围为 MW-044、MW-045。原编译件、控件哈希与任务矩阵见[独立原件基线](independent/BASELINE.md)，源表和导出命令见[配置](config/README.md)，原图、控件和特效见[界面](ui/README.md)，属性与五种战斗的隔离证据见[核算](battle/README.md)。验收状态以[唯一轮次记录](ROUNDS.md)为准。文中证据目录均相对 `client/Library/GameCLI`，含账号的快照、命令原始结果和 MP4 留在本机。

## 运行路径

MasterSystem 按 propFunctionSystem 注册的 10021 激活 StatueSystem。原 UIMainTabsCom 检查 Estate，tbfeatureunlock 1020 与 1021 都要求领取 61507。HomeEntity 展示和点击时核验前者，StatueSystem 打开和每次交易时复核两项。TaskCollectionEntity.IsClaimed 与经济收据必须同时成立。试炼中的 1040 仍要求 61506。原 UIStatueMainCom.OnShow 经 StatueProxy.RequestStatueInit 得到全部实例与部位，失败不派发成功事件。本地 UI 从 ReadTotems 取得分离副本，按钮请求携带页面读取时的版本和 long 实例 ID，原请求中的单件和批量 ID 均保留精度。

沿用 development 的 ShopEntity.ConfirmPurchase 按当前选择重新验余额和额度，产品在 HomeVillageEntity.ActivityCandidate 上计算，成功才 Commit。Commit 同时保存等级、材料、词条、累计和递增版本，保留已冻结 lastFight 和竞技场档案。XPluginUtility.FireEvent 同步派发 HomeVillageChanged，VillageTaskObservations 重读真实值。编程接口 QueryEntity 缺失会抛错，按 Master 激活次序和 Home 会话管理。OpenWidget 异步成功后检查当前会话，退出使用 CloseWidget(Type[], immediate: true) 释放页面或取消在途加载。参考工程的源码漂移检查为 stale，559 项中 363 项原样一致，140 项仅需归一 LF 即一致，另 56 项未按换行消除，未更改共享基线。

## 实例、材料和恢复

- 原 tbtotem.Part 决定村庄部位，Slot 不用于占用英雄。HomeVillageSave.totems 唯一持有 id、defId、receipt、inStatue 和 attrList。旧 heroId 仅保留兼容。塔首胜、扫荡与任务领奖仍按原入口分账，任务 61507、62001、62201 的自动使用物品依次为 610102、620102、630102，分别给 10102、20102、30102。lastTotemId 只增。分解后不复用身份。
- 按用户批准方案，同阶同部位按品质递增累计 AddNum。用实例身份、获得收据与新增词条的定义作为稳定随机种子，按 AttrRandom 权重排除已抽属性，按同阶库 QualityParam 再抽品质。数值由源表脚本按同阶对应职业白色基础属性的 10%、15%、20%、25%、30% 向下取整。已有结果保留，晋升仅追加缺少的词条。旧档在首次投影英雄属性前补齐。服务端没有提供原数值区间。
- 装配只替换同部位，旧件回包。原 RequestTotemReplace 没有独立卸下请求。部位从配置 1 级开始，仅已装配的部位生效。每次按当前部位 Cost 付 70043 并取后继，快强循环选最低可支付等级，同级按部位升序，升一级累计一次。单枚晋升按当前 PromotionCost 扣 70044，保留身份和部位。分解按 Disassembly 全选或单选最多 100 件，仅返 70043。未在当前章节增加 70044 来源。
- 版本过期、错部位、已占用、重复或无效批量 ID、材料不足及满级均不提交。TaskCollectionEntity.RestoreSnapshot 先按原表顺序重建，保留原任务状态、基线、对话和收据。发现新增任务才立即 Save。若奖励已落经济键且任务键仍待领，OnRewardsRegistered 调用 ReconcileRewards，Grant 见旧收据直接返回，完成任务确认。交易已提交而进度未更新时由村庄绝对值重放。

## 主线与后续联验

第 15 章顺序 61501 → 61502 → 61506 → 61507 → 61505，NextChapterID 为 0。61505 领取原 70001 × 10。HaveStatueNumber 按最低阶 Param1 与最低显示品质 Param2 同时过滤，显示品质为 Quality 整除 2。未完成按当前值，可下降，完成后保留待领。CumulativeStatueUpGrade 只读已支付部位等级累计。开页、预览、替换与晋升不增加累计。

|任务|目标|原引导|后续条件|
|---|---|---|---|
|61505|装配 1 枚，参数 1、1|1031001～5|当前止点|
|61802|累计强化 1 级|1027001～5|MW-055 接入 61801 材料后验既有累计及快速操作|
|62002|装配 2 枚，参数 1、1|1031001～5|联验 62001 固定实例|
|62202|装配 3 枚，参数 1、1|1026001|原表跳宠物十抽，保留矛盾，未改绑|
|62402|累计强化 2 级|1027001～5|联验 62401 材料及既有累计|

1031 经主城 Tabs/1、MansionFuncBtnList/0、LordMainPage/pageList/0、Bags/0、NextStatueCom/ChangeBtn。1027 末两步换为 ComponentTabs/1、FastStrengthenBtn。当前 Lord 原包没有 pageList，保留原引导表达式，目标挂到可见圣印页签。Bags 首项按阶、定义品质降序、部位升序排列。后续只在 MW-055 获授权时继续衔接，未派发第 16 章。

## 复核命令

在产品目录使用 pwsh 7，设置 DOTNET_ROLL_FORWARD 为 Major。运行 `python -X utf8 tools/statue-system/isolated/check.py`、`pwsh.exe -File tools/statue-system/isolated/recovery.ps1` 和 `python -X utf8 tools/statue-system/battle/check.py`。第一项在独立 .NET 环境引用生产交易代码，外部存储、查询和余额采用隔离输入。第二项在 Mono 中使用编译后的真实任务程序集与历史快照，第三项生成隔离战报。不能把这些数据当玩家档。正式检查入口 `node tools/statue-system/verify.mjs Home Task Master Tower Blacksmith Statue architecture`。
