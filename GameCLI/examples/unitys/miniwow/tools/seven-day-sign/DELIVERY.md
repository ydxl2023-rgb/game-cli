# MW-039 七日签到

产品根为 examples/unitys/miniwow，唯一客户端为 client。基准 ef796d6cf87fb34c351530f239a6e1bc64965da5，保留工作区已有改动。第 11～14 章未开放。参见 [UI 与动态调用](UI.md)、[原生资源](art/README.md)、[轮次与原片](ROUNDS.md)、[独立核验](INDEPENDENT.md)。

## 原始事实与用户确认

research/code-study/managed/decompiled/HotUpdate/Zombie 的 UISignSevenDayView.OnShow、Refresh、OnRefreshTime、OnHide 由 ActivityProxy.RequestSevenDaySignInit 和 RequestSevenDaySignReceive 提供数据。zfoocs 七日协议的初始化不带业务参数，返回 day(int)、nextTime(long)、reward(List)。每项 needDay、status、itemId、itemNum 均为 int。状态 1 可领、2 已领，未达日格由页面置 3。领取请求 day(int)，回复 code(int)、days(List<int>)、reward(List<DropItemMeta>)，实际掉落 num 为 long。showRewards 只在本地选反馈。HeroProxy.Compose 另发 HeroActiveRequest，签到不发手动合成请求。TaskProxy 对场景任务的激活道具单独展示，签到走自己的 ActivityProxy 回调。

无原服实际回包或周期算法。tbglobal.DailyResetTime=0 缺时区，UIPopupQueueManager 的 DateTime.Now.Day 只控制自动弹窗。用户本次明确批准以下本地规则。

- 按 tbglobal.SevenDaySign.Items 源顺序映射 needDay 1～7。0 领全部已达未领，正数按 needDay 单领。普通批领保留天序，原服同物品合并方式未获证实。
- 领取 61420 后开放。开放当日为第 1 天，设备本地零点切换，累计登录日期。缺席不计天，已达可补领，连续在线跨零点计一个新日。无补签付费、自然过期或循环。全领隐藏入口，最后一次页面可显示全部已领。弹窗保留设备日号去重，与签到资格分开。
- 日期回退不增加天数。未修改系统时间。业务以本地档为准，未实现服务器时钟校准或线上请求。

|日|原物品|数量|消费|
|---|---|---:|---|
|1、4、5、6|70008 永恒晶钻|各 1000|村庄库存|
|2|30145 圣光骑士|1|tbitem.AutoUse 及 HeroActiveEffect 指向 145，首次入队，已有转 31145 × 10|
|3|81001 狮鹫哨|5|既有哨子库存|
|7|70021 传说万能碎片|50|独立大格，普通物品分支|

## 配置和框架

[configure.py](configure.py) 将 research/config-study/tables 中 tbglobal、tbitem、tbhero、tbfeatureunlock、tbmainactivity 的值投影到 [propSevenDaySign.xlsx](../../config/propSevenDaySign.xlsx) 及 Home、propHomeBuilding、propCommonText、propFunctionSystem、propTask 源表。SevenDaySignSetting 的 FeatureID、EntryID、ActivityID 和 SevenDaySignDay 的 ID、NeedDay、ItemID、ItemNum、HeroID 为 int，AutoUse 为 bool。按 NeedDay 排序，当前页要求 7 个唯一连续阈值。支持普通库存和现有英雄激活，新增物品须有匹配的 TaskRewardDisplay，英雄需要成长、职业、资源和战斗资料。新效果由基础系统负责。未扩展招募池。

重建顺序为 python -X utf8 tools/seven-day-sign/configure.py、python tools/home-ui/export_config.py、pwsh.exe -File tools/town/export-scene-config.ps1。本机只有 .NET 10，导表和 verify 使用进程内 DOTNET_ROLL_FORWARD=Major。e2cs 自行生成类型和 bytes，70004 名称键因去重由 1027538014 变为 1610232934，同为“七日签到”。TaskChapter 后继和领取范围保持原状。原生重建见 art/README.md。

development 源码检查 stale，559 项中 196 项漂移，140 项可由换行解释。未改共享基线。复核 SevenDayLoginSystem.OnDetive 释放订阅，GiveReward 和 UISevenDayLogin.ClaimSucceed 仍未提供发奖实现。旧模板的选日和日历不决定本产品规则。沿用目标 GamePlugin.ReadConfigFiles 加载生成的 Excel 字段，MasterSystem.RequestActivation 装配 10017，RuntimeSystem.OnActive/OnDetive 管订阅与清理，XEntityManager.QueryEntity 获取本档，UISystem.OpenWidget<T>(Action<T>, Transform) 和 CloseWidget(Type[], Action, bool) 管异步身份及释放，XPluginUtility.FireEvent 同步转交已提交状态。未刷新参考哈希或改动框架。

## 保存、失败及恢复

HomeVillageSave.sevenDaySign 老档缺省为空。首次合法访问才初始化，不回推历史签到。lastLogin 保存设备公历日期序号，day 封顶 7，popupDay 只记录自动弹窗。receipts 按 needDay 唯一，保存实际物品、数量和已领状态。HomeVillageEntity.TryReceiveSevenDaySign 重读资格，先筛可领项，整批在 Snapshot 分离副本里调用 Add 或 RecruitEntity.ActivateSignReward，再 Record。共用 ActivateHero 以 HeroGrowth.ChipID、TranslateChip 转换，待展示收据用 SevenDaySign/天数区分。领取不消耗英雄碎片。关闭英雄页只确认队首，不再次发奖。

候选校验拒绝或 checked 运算失败时没有执行 Commit，跨日期登录记录可以先独立生效。库存、归属、碎片、英雄展示队列和日收据同一次村庄序列化提交。成功后 HomeVillageChanged → VillageTaskObservations.ReportProgress → TaskSystem.OnProgress → TaskEntity.Apply，按持久日收据数报告绝对值，恢复时复读，重复报告不增加进度。普通提示不持久重播。村庄与任务是两个 PlayerPrefs 键，依赖村庄收据重放，未声称跨键原子性、断电或物理磁盘写失败保证。

## MW-078 消费矩阵与恢复条件

|环节|契约|本次边界|
|---|---|---|
|入口|原活动 4，基础活动 1002，主活动 3，Feature 1018 按 HomeFeature.RequiredTaskID 已领奖开放，Entry 102|第十章真实旧档锁定，未验证解锁|
|引导|1055001 → 1055002，检查前两活动确实可见才会有 Activities/2 对应签到，下一步定位有输入权的 GetBtn|待自然入口和真实射线|
|观察|第 14 章第 6 位 61421，源条件 98，EmptyCondition，目标 1，任务另发 70001×10|未派发，禁止以页面打开、点按、协议声明或隔离结果签收|
|真实恢复|自然推进至 61420 已领，按原顺序核 61421、弹窗排队、关闭返回与重开、遮罩、红点、迟到回调|MW-078 提供前置，MW-039 负责实际消费者和缺陷|
|跨日|保留合规档，分别实测批领与单领、当天重复和连点、漏登、英雄首次与重复、末日与补领、失败中断、完整重启、四档适配|恢复联验须有真实时间跨度、业务前后账、MP4 和恢复证据|

未在业务代码中按 61420 或 61421 特判。原位置、条件及目标见 tools/task-dialogue-guide-foundation/matrix 的 positions.csv、conditions.csv、guides.csv、deferred-targets.csv。MW-054 仍为 blocked，3/3 已用，旧档专项到第十章与新档连续 12/63 分开。MW-076 已按基础范围结案，未增轮次。

## 第二轮修复后的契约

状态为 SevenDaySignStatus，协议及 JSON 数值保留 Available=1、Received=2、Locked=3。SevenDaySignSave.IsValid 校验现有非空账本的登录日期和天数范围，日收据须落在已达范围内且键、状态、物品、数量与正式配置一致。异常时禁止打开、重领或提交观察，保留既有档案。缺省没有签到字段的旧档仍按原门槛初始化。维护者不能直接更换已发行日的奖励，否则旧收据与表不符时会暂停该活动，需要明确迁移依据。正文的领取资格与回放均服从此校验。

奖励弹层详情和归还顺序见 UI.md 的修复段。R1 与 R2 的运行记录分开索引。受测共用界面通过不构成第 14 章联验通过。
