# A3 与 A4 研究记录

本次跑 index_sources.py 得到 stale，560 个文件中 changed 列表长 205。保留 [drift.json](drift.json) 和定点核读的 [SHA-256](study-hashes.csv)，未刷新参考基线。下列结论来自实际方法和调用链，未据此判定运行通过。未访问个人档或 Unity 进程。

## 来源与边界

- development/client/Assets/Scripts/Systems/Login/LoginEntity.SetServers 在验证后替换整个目录，GetServers 创建独立副本，CanEnter 在持有者内部查询。Shop/ShopEntity 的 SelectProduct、CancelPurchase、ConfirmPurchase 区分预约、取消和完成时复核。沿用 Entity 持有、按需读取、展示脱离、提交前复核。Miniwow 额外区分真实到达、付款提交、成交后等待和清理，订单在最后等待仍占用英雄。
- Miniwow 的 XEntityManager.QueryEntity<T>() 缓存类型名并按名取当前实例，缺失会抛异常。TryGetEntity(string, out XEntity) 才是普通未命中。XPluginUtility.FireEvent<T> 同步进入 XPluginManager.FireEvent，PostEvent<T> 入队等 DispatchEvents，不改派发模式或监听集合。HomeVillageRuntime.Tick 的顺序是更新收益、退出旧路线、投影村庄、移动与入口、探索和召回、派遣和墓地、税务、采购、旅店、医院。Inn/Hospital 的 Arrived 可以在正在遍历时同步发布新状态，外层遍历按原次序冻结当时的数据，逐英雄占用查询必须读取当前权威状态。
- research/code-study/managed/decompiled/HotUpdate/Zombie 的 BuildingHeroStateBase.GetPriority 与 BuildingHeroAI.CheckNextAction 显示治疗和休息分别为 2/3，交税 20、购装 99、排队靠后，另有强制打断和 CanBreak 约束。本地沿用现有路线和占用判断，不引入另一套 AI。HeroData.GetAttribute 用基础值和万分比补正，UpdateHp 按时间接受服务端数据。产品离线沿用 HeroProgress.ReadBase 的有检查整数运算、截断和本地事务，不能把原作 double 计算或网络时间戳迁入。
- 不改序列化数据类型、SQL、配置或包。HomeVillageEntity.Candidate 只在 VillageWrite.Tax 时复制税务域，其他候选共享此域。SaveVillage 成功才在 Commit 中发布 state，随后刷新建筑与英雄。税务写入为 TaxEntity.AccrueBattleIncome 添加，SubmitHeroTax 标记交付，ReceiveTax 变更余额和领取收据。不能从候选提前填入已提交索引。

## A3 设计和对照点

|路径|修复前|候选原则|
|---|---|---|
|HomeInnRuntime.Tick、HomeHospitalRuntime.IsBusy|按英雄复制税单，旅店还按英雄复制全部病人|沿用 TryGetHospitalVisitTiming，仅成功且 phase 不等于 Complete 算占用，不能替换为 IsHospitalServing。保持聚集、派遣、服务、预约、税务、治疗原有短路关系及旅店的按位或赋值|
|HomeVillageEntity.CapturePendingTaxes|反复 Where、复制、扫描已交付历史|村庄持有按税务域变化重建的有序待交记录和英雄集合，沿用 TaxEntity.IsPending。只读命中不分配，调用方拿走的整笔记录仍须独立复制。多笔同英雄不能按英雄只留一单|
|BlacksmithEntity.HasPurchase|orders.Any 每次捕获 heroId|预约由 ReservePurchase 限制同人和同装备不可重复。当前 orders 是临时小集合，空或短表直接顺序查找，不维护失效源。保留取消、等待和最终释放|
|HomeInnRuntime、HomeHospitalRuntime、HomeScene.ShowVillage|退役和可见性判断也先复制访问者，Tick 再 ToDictionary|退役按身份读取路线所需字段，场景按现有住院和用餐隐藏规则取英雄 ID。Tick 只冻结一次有序遍历快照，保留同步到达回调期间的冻结范围。HomeOpeningScene.ShowVillage 只问主角是否 Dining|
|HomeEquipmentPurchaseRuntime、HomeTaxRuntime、ExploreEntity.Dispatch|同时涉及遍历冻结和标量查找|税单按原插入顺序每人只走首笔。保留已有批次冻结点，不把税单、购买等可变对象交给外部写入。Explore.Dispatch 的候选只写 Dispatch 和 Events，读税务需区分合法独立候选|

验证用例为无记录、Complete、Waiting、GoingToHealing、Healing、Leaving、已提交与未提交、零税但有材料、同英雄两笔先后提交、重复提交、订单中断及最终等待、同帧到达后下一英雄、失败回滚和退出重启。逐项对照旧谓词、路由标识、税单和材料先后、付款与交付收据，核实无额外提交。用正常操作核验 0.5 秒成交及 2 秒等待、税点等待、服务支付及截止时间。

## A4 设计和对照点

HeroEntity.Restore 目前沿 ReadHealth、ReadMaxHealth、ReadHealthPercent 的嵌套合计求上限四次。每次经 BlacksmithEntity.CaptureAttributes 复制技能、装具、词缀、修饰字典，计算无关属性与战力。恢复、治疗、探索资格和英雄展示均须在各自有效的局部输入内复用，禁止缓存跨越同帧换装或候选发布。

共用装备槽位 0/1/2、庄园光环、词缀和雕像贡献顺序。原 Worn 和 StatueAttributes 为 yield，StatuePartId 有捕获谓词，标量实现需排除这些隐性分配。保留按 Trade 匹配的雕像固定值、强化 Health、4101 固定加成、4113 万分比和 HeroEntity.ReadBase 的有检查运算及最终除以 10000 截断。展示保留全量 modifiers、skillIds、深拷贝装备、装备 ID、ruleVersion 和归一化战力。无主返回 0，实际 HP 夹在 0 到上限，缺失值沿主角、招募旧百分比或初始百分比向上取整；死亡不得药物复活。展示百分比和回血仍向上取整，派遣门槛严格大于 80%。

用合法输入按英雄逐项比对旧版和候选上限、当前值、百分比、预览星级及全量展示字段，并测试治疗、换装、升级后立即读及重启。检查已装备槽、无装备、初始与高星、光环与雕像、随机词缀实际覆盖，缺失样本不能算通过。测试须分开纯函数边界和实际操作。每项热标量预热后独立 10000 次，先用已知分配哨兵验证计数器。另对 113 章无遮挡同档运行配对，统计 Capture 调用及字节、TaxEntity.IsPending 次数、Restore 到上限次数、每帧分配与 CPU。原 audit22 数据只作定位。
