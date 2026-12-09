# 材料副本与税金批次交付

2026-12-06，M集成、A/B隔离开发、R独立验收。最终候选05的唯一真正新档在单个run `20261206-184623-party-dungeon-natural` 连续完成前六章，41个原主线任务及10010均实际手领，第六章60756已领取。无合成玩法字段；最终签收见[独立报告](acceptance/REPORT.md)、四份SUMMARY和[原始索引](acceptance/RUN-INDEX.json)。

已接通60432手领→下一真实探索完成发现→原地图入口/号角/部署集结→201001五波实战→英雄真实回村至原TaxPoint交税→税和事件奖分别手领→110004卖139、110003卖133→原数组第五、六章。

## 最终候选

`client/Library/GameCLI/DungeonTaxBatch/candidate05/manifest.json`：6343文件，SHA256 `5ced89d3c900bb9e239fc9de5d1f88c4d02e416a11d0f550363bb0d5af8bb176`。相对04仅4文件变化，无增删：UIBattleEntry原生预览布局、对应Editor作者、HomeSystem两文件删除无生产方的税页事件。无Excel/战斗/经济/清理规则变更。精确差异见candidate05/delta-from04.json及[独立复用判断](acceptance/reuse-final-candidate05.json)。

|分组|文件数|规范清单SHA256|
|---|---:|---|
|Scripts与Editor完整目录（含metadata）|703|`d4ea2ff09cb2681ae47ea89c9bbbb422ac575f1fe0f10ce5fa65e44ae441a1d9`|
|产品Excel|17|`78bcb6d690e0ef0c819e7080bf741a2e68648e247cf7de86470a4998374264bc`|
|Data与Scenes资源/metadata|4100|`c54335c092137a00ba536d47308c9f89a9df773b6787a85a971c1959bdd529b5`|

分组算法和完整项在candidate05/input-group-hashes.json及manifest。上批6225文件开工零漂移、旧33run/39段媒体1548文件保留完整性另有证据。首抽13行自动部署修复保留，没有扩为所有新英雄自动上阵。提示基线为4eee5f46c3b1438ba9f0938dac67cf5c868e773e；最终只读核对发现HEAD为c17ff6704eec9e9b518c8254b7d0e6d8039756dc（2026-12-06 14:17，上批能力提交），已记录在candidate05/git-closeout.json并保留，不重置。本批未执行Git提交、推送或发布；最终6343文件清单仍逐项相等。

## 实现、来源与批准差异

复用Explore、BattleEntry、FightRuleSnapshot/Resolver/Report/Runtime和HomeVillage唯一聚合，新增事件/模式隔离、原五波冻结、号角收据、逐人收益/待税/已交税/领取收据、原税页/报告和原角色/税点绑定。Excel先改后正式e2cs导出；没有手写生成类或YAML。map_11为原13节点/4网格、battle-9→rm5，复用SourceMapUnlit/program30；30085..30091为七怪，90001仅预览。

实际方法/输入/状态/提交→目标已有机制→必要差异见[MECHANISMS](MECHANISMS.md)、[CONTRACTS](CONTRACTS.md)、[A机制](a/MECHANISMS.md)、[税导航原点](b/TAX-NAVIGATION-ROOT-CAUSE.md)、[原入口布局依据](a/preview-layout/REVIEW.md)。development漂移仍stale559/196，未刷新基线冒称全库逐行审阅。

按明确批准的离线规则：60432后下一真实探索完成发现1事件，无到期；按原权重/MinMax逐路冻结，混合1精英，总胜至少2路；成功集结扣1号角，提交后取消/失败不退；仅胜利路已杀怪Gold均分全部冻结参战者、余数按槽位，按当时20/21/22%逐人向下取整；净额/待税同事务，真实到原税点才入可领余额；事件另手领20钻/500金。不冒称原服务端算法，不增加未知Drop、经验、持久掉血、挂机、号角恢复/新增购买或其他经济。

同Play历史绝对进度投影保留，60437由真实历史首胜满足，未强耗额外号角。原TaskProxy消费服务端TaskMeta，不能据此声称原服务器累计算法，见[TASK-SEMANTICS](a/TASK-SEMANTICS.md)。原101003/4首奖、138初星/三目标播放、人数观察及旧报告清理按精确差异复用。

## 唯一最终新档账本

普通首抽139，第3抽127、第4/5抽重复、第6抽143，有限合法哨子补齐六人，未选seed/重置。60753实际手领30138激活138，完整重启后个人钱包仍0；实际部署7后两场本人净额63+68=131，实付113买武器，余18，无玩家金币代付或赠款。

材料逐笔来自10010微光10、60432/60437各铜30/微光15，以及原6011实买铜24、支付玩家金币240。铜84/微光40，七武器消耗84/35，最终铜0/微光5。60543按真实集结观察；真通101003并付3000才升3/容量7。60540/60755分别装备6/7，60754实际部署7，原3036/3041对话和普通招募累计完成。

|真实随机场次|队伍/税率|获胜路可分配怪Gold|个人净额合计|税|
|---|---|---:|---:|---:|
|首次|5人/21%|345|275|70|
|138资金1|7人/22%|480|378|102|
|138资金2|7人/22%|480|376|104|
|合计||1305|1029|276|

最终玩家金币21371、钻660、铁匠待收791；待交税0、可领206、实领70。三次事件各另手领20钻/500金币。固定passedStages仅101001–101004；随机、固定集结与税领取分账。个人钱包125=499922、129=500087、133=500031、139=500090、127=500030、143=499959、138=18。完整逐人/材料/装备/收据及起始来源见[NATURAL-C05-LEDGER](acceptance/NATURAL-C05-LEDGER.json)和原始run。概览不是额外发放记录。

## 验证与限制

最终代码168手写运行时源、0error/9review；架构217源/11系统、0issue，全部source hash与最终manifest零漂移。Unity明确编译成功NextCapabilityBatch/integration/20261206-183700-017047.json；正常原Play奖励队列/实例自然清理后立即采Console。人工与静态范围见[CANDIDATE05-REVIEW](CANDIDATE05-REVIEW.md)、[STATIC-REVIEW](acceptance/STATIC-REVIEW.md)。Inspector桌面目视限制保留，原生GUID/API/Selection不冒充目视；静态不保证任意反射、全部条件分支或Player构建。

R独立覆盖自然5/7人及声明6人、2/3人路取整、号角不足、重复/错英雄、付费取消不退、A→B旧关闭/完成/加载、取消完整重启、模型故障与新场恢复、换位/倍速不重抽、真实全败/一路胜总败、交税中途领取、同def不同event独立、旧rule2/3与format3/4/5生产JSON往返、税/报告/地图null与迟到、资源清理。1920/2400普通及安全区真实点击，2160/2340几何；同步录像按analyze-video先scan聚合图/索引后inspect疑点，见[MEDIA-REVIEW](acceptance/MEDIA-REVIEW.md)。边界夹具不证明自然来源，04自然链未拼作05。

保留并区分工具失败：net8工具进程用已有DOTNET_ROLL_FORWARD=Major；UnityCLI既有请求超时变量解决默认5秒重载取消；大JSON走RestoreUser文件；不同fixture需完整重启HomeEntity；共享加载按实际合并机制释放；换位和任务顺序按真实生产JSON核对。工具故障不算产品通过。候选修复史与早期开发账本保留在candidate05/DELIVERY-pre-final.md和原报告/原始run。

## 用户档恢复与收口

最后测试前现场双备份为client/Library/GameCLI/DungeonTaxBatch/acceptance/20261206-r-final05-sole-fresh-current-user。结束正常Return/停用/缓存持久化→本次真实typed恢复→Stop，完整native namespace7项逐值相等，activeBackup=false；原始最终状态11:06:37Z两Play flags均false。没有用测试续档、历史S0或1321/0857覆盖用户进度。源文件hash和恢复收据以R最终RUN-INDEX及本run restoration-summary为准。

R已最终独立签收四份SUMMARY：MW-061为3/3、MW-028为7/7、MW-029为8/8、MW-031为3/3；[FINAL05-INDEPENDENT-RESULT](acceptance/FINAL05-INDEPENDENT-RESULT.json)确认同最终候选新档条件和无开放产品缺陷。M核对当前定义SHA后已将四工单更新done，读回及最终check63项无缺失/漂移/悬空；原058/027/059/060/062/063均仍done。收据索引见[DATABASE-CLOSEOUT](DATABASE-CLOSEOUT.json)，逐笔事务前后值在client/Library/GameCLI/DungeonTaxBatch/database。无产品阻塞，覆盖限制如上。
