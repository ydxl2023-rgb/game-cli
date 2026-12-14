# 第 7～10 章自然接续工具

此目录只提供操作者工具。只读静态核验已执行，未据此签署任何实际游戏流程。不得和其他 Play 或导表操作同时运行。正式验收须由整批接收者统一使用，同候选、同一真实新档产生的第 6 章末检查点才可用于连续证据。外部输入必须另核来源，不因哈希匹配或前 41 项状态合格就认定属于本次自然链。

## 使用

在产品根运行下列 PowerShell 7 命令。观察器输出目录必须为新目录，Unity 编译和正式配置完成后再构建。参数 path、hash、source 由同一存档证据索引获取。默认不连接 Editor。仅由当前唯一操作者在核过工作区、独占权、原档镜像、工具预检和候选后，对同一命令追加 --execute。

```pwsh
$h = 'tools/mainline-chapters-01-10/late'
$o = 'client/Library/GameCLI/MW054/obs-late-' + (Get-Date -Format yyyyMMdd-HHmmss)
python -X utf8 -B $h/build_late.py $o
python -X utf8 -B $h/late.py --observer $o/HeroReview.dll --checkpoint $path --sha256 $hash --origin $source
```

[观察器构建](build_late.py) 使用既有 MW077 returning1 在 Library 的实际阶段源码和编译命令，加入 MW076 章节、MW070 真实按钮、探索等级界面以及 HeroReviewObserver.HeroBattleReturn。后者读取 BattleOutcomeView 的 returnButton，未激活时读取 finalReturnButton。两者按 final 互斥并绑定 Return。沿用现有 Editor 组件的顶层射线，出发后 ContinueClick 用于战斗播放，结算单独点击实际返回。观察器及引用版本变化时重新构建。保留原 DLL 和既有证据。

[接续脚本](late.py) 复用 MW077 EquipmentReview、MW075 runner.Review、MW072 Routes 和 MW076 的章节行点击。只从已有自然检查点读取完整键值，不合成输入。每次执行走 protect_current_user、verify_original 及缓存原档比对，finally 进入既有清理路径，检查命名空间、类型化镜像、无活动备份、录制及 Editor 终态。窗口捕获沿用 start_capture/finish_capture。每个运行目录在 client/Library/GameCLI/MW054 下，含 source.json、unity.jsonl、章节各阶段 JSON、*-window-video/capture.mp4 与 manifest、PTS、continuation.json、restoration.json、duration.json。发生中断时最后一个已写入存档必须连同对应 UI、收据和失败阶段审阅，不能盲目重试购买或重新随机。

## 真实执行边界

- 入口核原数组及 41 项唯一 Claimed，60001～60004 无奖励，其他 37 项要求经济收据。当前任务采用实际 HUD 跟踪，完成优先。新四章均走实际章节页手领，每次核对应奖励、唯一收据、后继与存档。60972 领取后先关奖励，再等两店开放弹窗和 FeatureCloseClick。章界完整 Stop/Play 并检查恢复。末章要求全 63 项均已领、章号仍为 10、未派发第 11 章。
- 单件制造复用 MW077 原点击和同帧核账。实售仅选已拥有、可用、个人资产足够且符合职业的英雄，柜台录制原购买观察器，按英雄钱包核对实扣及三店收入。缺铜通过 6011 实际购买。涉及其他材料时先打对应自然事件；未遇目标品质时只能消费真实已出现的事件。真实结果不受控制。
- 60974 复用第六章累计，60646 对 127 用 15 专属片升星。第八名候选依据实际拥有集合与双就绪投影，复用原 MW070 召唤操作、候选和价格核验。优先查看候选再用免费刷新，有真实可部署的新英雄时才支付首抽或续抽，保留同组续抽所需钻石。若无可用候选、无免费刷新或资源不足，保留本次原始状态。没有额外赠送、指定随机结果或调时间。
- 观察器不能替代独立 UI 动态、手指、时序和真实经济审查。界面遮挡、角色阵亡、未就绪、并发收入和中断恢复需要分别复核。工具不会自动重放已付款的中断场景。

## R1 旧档专项与 R2 接续

R1 的 `client/Library/GameCLI/MW054/20261214-102322-late/source.json` 记录来源为 MW034-legacy-branch-only。该目录的 `0125-interrupted-natural-preferences.json` SHA256 为 `8049c991fd7b31ee6f16693715d9becf49c23654752b0d36974ce89a8de9a889`。R2 仅以此完整检查点接续同一旧档专项，保留该来源标记。不得拼入真实新档链。旧观察器引用已变化，须在本轮实际编译后重新构建并核哈希。

R1 在第八章 60980 已装备 2/3 时等候 150 秒超时。七名英雄均已回村，行动力为零，旅店七笔等待记录的 waitReason 为 3（缺食物），库存有 55 条鱼、0 份餐食、0 张搜索券、16 个号角。此时有 4 份 76005，下一把绿武需 8 份。此记录只能证明该路线遗漏补给操作。

- 脚本先读区域一可用事件。首次空图时打开原搜索页，无券时实际点一次并保存拒绝画面，核券余额及购买收据不变。有券时仅在空图上付券，按 ExploreSearch 校验扣款、唯一新收据和实际发现清单。原商店 413 要求村庄 7 级，本批不会为测试补券。号角只用于集结。
- 空图缺餐时按当前建筑容量和实际等待人数取较小值。一级旅店本次最多制作 3 份。复用 MW070 的真实材料格点击，逐批检查 77011 到 77111、冷却、原料与成品同帧变化。缺药时同样处理 77001 到 77101。库存不足只通过实际交易行 6006、6001 购买缺额。保留已有自动生产状态。等待角色到店、本人付款、恢复、重新探索和真实发现，检查新增餐食收据与餐次增量。原始依据为 InnEntity.Arrive、Advance、ExploreEntity.AdvanceDispatches、DiscoverRandomEvent 和 SearchEvents。
- 取证查看 `actual-craft-*`、`*-production`、`*-service`、`discovery-receipts`、`search-*` 和对应 MP4。区分生产、付款、餐毕和探索四个时点。本人钱包及营业收入另存差额，跨窗口的并发服务仍须核对原始快照。缺个人资金时只让已上阵且合资格的买家通过真实副本获得净收入。缺村庄金币时先结算真实副本、交税与事件奖。付钻购买号角前为第八人保留一组续抽预算。
- 工具在首次服务回执处最多观察 55 秒，空图补给与探索轮询预算 210 秒，号角不足且当前不能购买时观察 120 秒。连续五场未获得所需材料、缺钱买家未获得净收入或任务与业务收据均无变化时保留现场并停止，检查 `failure.json`、`continuation.json` 和当前资源记录。上述是工具观察范围，不改变游戏时间、掉落、扣款或领取口径。R2 是否实际通过以独立运行原件为准。

## 材料和等待成本

铁匠铺配置与原表对照见[经济矩阵](../matrix/economy.json)。五人三槽绿装各需 40 件特材。76005 在 60860、60861、61082 共得 22，76006 在 60979 得 16，76007 在 61088 得 16。假定没有额外消耗，仍需 18、24、24。第八章第一项三把绿武需 24 爪，早于 61082 可取得 14 爪，另需至少 10 爪。ShopGoods 无三款商品，BlacksmithMaterial 的 BuyoutPrice 为 0，区域一只有 201002 可持续获得这三种。分解消耗库存，仅退还部分材料。

原 tbbattle.RewardPreview、BattleDrop.Num 结合已批准本地权重。FightRuleSnapshot.FreezeRandomWaves 每路五波的精英数量为 0、0、1、2～4、2～4。FightMaterialDrops.Freeze 每精英一抽，Assign 只按赢路的实际击杀加总胜一抽。三路全胜全杀 16～28 抽，均值 22，两路全胜全杀 11～19 抽。76001、76005、76006、76007 四项权重依次为 10000、3333、3333、3333。三路全胜下每种绿材单场期望约 3.67。66 个材料的理论下界为 3 场，每种库存充足没有有限场数保证。每场扣 1 号角，容量 20，未满每 3600 秒恢复 1，100 钻购买 1 个，每日 UTC+8 最多 10 次。初始额度、真实开局时间和正常手领钻石不同，没有无条件固定等待时长。

原 TaxEntity.Submit 已在回城交税时入库材料，ReceiveTax 才手领税金，事件奖单独点击。工具复用 MW072 acceptance/ledger.py 对冻结抽取、三路击杀、按英雄分发、毛额、净额、收据守恒复算，独立扣除区域一探索事件 2 的并发铜收入。离线验证使用 [MW072 第三次历史证据](../../random-dungeon-system/acceptance/CANDIDATE03.md) 中的 20261214-101730-party-072-candidate03/natural-2-03-settled 和 04-arrived，得税 63，材料按上述顺序为 8、1、3、2。该历史战斗约 72.5 秒回村，另有交税及领奖时间。历史 MW031 337 档只验证原始字段和前 41 项断言。两者均不计入本批签收。
