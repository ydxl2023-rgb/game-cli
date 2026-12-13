# MW-070 动态招募事务契约

2026-12-13。只记录本次新增实现，不覆盖 MW-069 的原三轮记录。下述业务代码仍需主工程集成、Unity 编译和独立整批验收，不能据本页签 done。

## 实际来源与沿用机制

已逐方法读取原 `Zombie/HeroProxy.UpdateCallPool`、`RequestCallHeroInitData`、`RequestCallHero`、`RequestHeroCallRefresh`；原 `UIHeroCallMainView.Refresh/OnSecond/OnCallInvalid/RefreshFirstCallBtn/RefreshAgainCallBtn/OnClickMultiplyBtn/OnClickFirstCallBtn/OnClickAgainCallBtn/OnClickChangeBtn/OnClickRefreshBtn/OnHide`；刷新、等级、结果页面与 `UICallHeroSpine` 的加载、点击和清理；`UIHeroCallingView.OnShow/OnHide/DoLooping` 的剩余候选和加减速演出。原文件与表哈希见 [recruit-sources.json](recruit-sources.json)。

原客户端只消费 ACK 中的候选、概率权重、等级经验、倍率、价格、免费次数及绝对毫秒期限。结果为一名 heroId/newHero/fragmentNum，不是三个不同英雄。原调用层先提交 ACK，再按抽前可用候选演出，演出取消也进入结果；结果关闭后提示招募升级，主页面关闭释放骨骼、门和计时器。不能从这些客户端方法宣称恢复了服务器候选算法。

原 `tbherocalllevel` 100 行保留 Drop 顺序和 NeedExp；`tbherocallpool` 41 行保留池、英雄、Probability、NeedActive、WishWeight。当前 NeedActive 全 false、WishWeight 全 0，不另造许愿机制。品质枚举原值是 0 Elite、1 Rare、2 Epic、3 Legendary、4 Star，权重依次 60/40/30/20/10。全局原值为 81001×1、倍率3、钻石70008、续招80/80%、免费3、付费50、每日自动10、期限1800秒；81001 原 Price=100。

参考工程漂移检查运行后为 stale（559 文件），未刷新基线。核对 development `CharacterSystem.OnActive/OnDetive` 后，仍按现行规范排除其旧匿名订阅及重复激活检查。目标 `XEntityManager.QueryEntity<T>()` 缺实体抛异常，`TryGetEntity` 返回 bool；原村落 `ExecuteRecruitCall→Snapshot→RecruitEntity.Call→Commit` 是成功调用方。继续复用其唯一库存、所有权、任务观察、持久随机流及提交点，不新增存档、系统或随机服务。业务子模块不加载 UI；UI 异步所有权与清理由主工程既有 UISystem 管理。

## 新事务与批准本地差异

动态资格从 `VillageSetting[1].HeroID` 和 `RecruitHero.TaskID>0` 的五个实际归属判断，共为已批准新手六人；不按历史计数跳过，不硬写英雄 ID。旧新手算法、v2 pending、旧调用收据和随机流保留，不追补招募等级经验。旧无新字段档案以 DTO 默认值迁移，动态首次 Prepare 才置等级1。

三候选按原等级 Drop 池权重，再按池内 Probability 抽取；已选英雄从后续槽位排除。实际招募按候选品质权重选择，抽中者本轮不可再抽。使用与旧招募相同 LCG 和拒绝采样规则，所有新池、抽取与随机状态一起持久化。显示和查询只读取候选，不推进随机。

1倍首次扣1哨、3倍扣3哨，均为同一英雄的等价值份数。未拥有时新增1名，其余单位乘原 TranslateChip；已拥有时全部单位转片。续招用原100钻×本轮倍率×本次80%，第二、第三次不复合折扣。每次成功操作只使 regularCount/激活后的相对任务加1，招募经验加倍率点，按 NeedExp 连续结转至100；最高行的经验条封在该行 NeedExp，收据仍记录本次实际经验点。

免费/付费/抽后放弃/自动分别记来源，不互扣次数。北京时间日期用 `(UTC毫秒+8小时)/一天`，零点补至3免费并重置自动次数。1800秒在配置秒→绝对毫秒边界只转换一次。离线恢复每次 Prepare 最多自动补一次，截止置本次时间+1800秒，不追赶。自动次数耗尽时保留现池与过期期限而不循环换池；现池仍可招募，新的合法主动刷新或下一日自动刷新生成新期限。该上限行为属于本地执行规则，不称原服行为。

pending 优先：任何 Prepare/Refresh/倍率操作都不能覆盖未展示已付结果。动态 paid pending 冻结抽前 available 候选、倍率、前后招募等级、结果身份与碎片；正常关闭只清展示状态，调用历史不删除。第三名结果 ACK 后下一次 Prepare 免费生成下一池；该操作不扣自动额度，也不增加招募次数经验。

## 接口与原子性

所有修改都接受 HomeVillage 的 detached candidate，返回 true 后只由 HomeVillage.Commit 落档。费用、所有权、碎片、次数、任务相对计数、经验、候选已抽标记、期限、日额度、随机流、pending、操作收据随同一村落 JSON 提交。

- `PrepareCallPool(next, step, nowMilliseconds)`：初始化/日界/到期/全抽完后的池推进，只有实际变更返回 true。
- `SetCallMultiply(next, step, multiplier)`：只能在本轮未抽且无 pending 时选择1或配置 Multiple。
- `RefreshCallPool(next, step, kind, transactionId, nowMilliseconds)`：免费、付费、放弃剩余、到期自动分别核准后生成池；重复事务拒绝。
- `Call(next, step, tasks, transactionId, multiplier, useDiamond, nowMilliseconds)`：当前候选与倍率重核，首招只用哨，续招只用钻石；旧重载保留自动选择现有倍率/续招状态。
- `GetCallCandidates`、`GetCallProbability`、`GetCallDiamondCost`：只读投影。GetCallCandidates 在 pending 时返回抽前可用身份供原演出，主面板在无 pending 时返回完整三候选；已抽概率为0。

`callResults` 保存新结果的池序号、实际费用、倍率、拥有/转片、前后等级、经验点、抽前候选与随机前后值。`refreshReceipts` 保存生成原因、费用、日期、候选和随机前后值。旧 `callReceipts` 仍负责调用防重。倍率和候选池变更不依赖按钮显隐决定合法性。

## 当前验证边界

4个业务文件已执行当前 CodeVerify oathx-code/13，错误/提示均0；规则 SHA256 为 `0979e1f14c74ead55bda1e76f33f27a12fc348094dd4d95a56c18f6bc1822c0b`。开发离线实编译实际三个 RecruitEntity 源文件，外围村落/任务/框架及尚未导出的配置类型用最小桩隔离，配置数值读取原 JSON；39项边界通过。覆盖新手资格、候选唯一与只读流、概率归一、3倍新拥有价值、经验结转/满级、两次固定续招价格、pending/ACK、第三次抽完、各刷新来源/防重、UTC+8零点、离线只补一次/自动上限和完整聚合序列化。编译先暴露一处真实局部变量重名，修正后通过；不把外围桩检查称作正式Unity编译或独立验收。

本机原始开发材料在 `client/Library/GameCLI/HeroCompletion/dev-recruit/`：`Check.csproj` 显式引用真实源文件，`Check.cs`、`Stubs.cs`、`source.json`、`result.log`、`code-verify.json` 和 `validation-manifest.json` 保留范围与哈希。固定随机输入及手工未拥有候选是明确隔离边界，不是自然抽到或挑 seed 的证据。没有操作用户存档、Unity、资源或正式表。

正式源表由主 Agent 统一维护；仍须正式导表/Unity编译和完整独立批次。原招募演出目前固定 heroIds，动态 UI/演出及结果投影必须集成后才能跑新候选；这属于 MW-070 基础播放与交互，不能交 MW-071。主工程新增 `HomeVillageEntity.Recruit` 通过 Snapshot→校验→Commit 接这四种业务操作，旧 ExecuteRecruitCall 重载保留首招自动部署和兼容调用。
