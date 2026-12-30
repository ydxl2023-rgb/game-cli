# MW-079 碎片合成测试来源核查

本次只读核查未发现可直接完成首次合成的已验证测试库，也未找到已批准的通用发碎片工具。以下记录为初始只读筛查，后续窗口结果见末尾。

## 核查证据

- scan.py 以只读模式检查本地导表和隔离测试库。scan.json 保存核查时的配置命中项、文件哈希和汇总。源检查点为 MW052-R3-113/20261218-100904-685f45d3/checkpoints/00021.json，校验 SHA256 与 restoration.json 后确认源物品中没有藏品碎片。
- 31 份 storage-* 的 provenance.json 对应此源哈希及指定隔离路径，另查 2 份历史隔离 UI 库。33 份均通过 SQLite quick_check，位于第 113 章，任务 63213 有已领取状态和收据，无待展示结果。检查前后文件哈希相同。没有一份同时满足未持有目标藏品、对应碎片达到 RelicDefinition.Synthesis。未回档或筛选随机数。
- client/Assets/Scripts/Systems/Home/HomeVillageEntity.Gm.cs 的 GmItems 和 CreditGmBalance 双重限制物品入口。按导表还原 176 项，含 190004 卷轴，46 种碎片和 83061、83062 箱均不在其中。HomeSystem.Gm.cs、UI/UIHome.Gm.cs、tools/relic-system/RelicSupplyProbe.cs 以及 storage 下的 Arena 和 Checkpoint 测试均受此限制。tools/continuous-01-14/assisted/flow.py 直接修改数据，tools/mainline-chapters-41-113/tail.py 使用合成场景，均不符合本次要求。
- ShopGoods 无相关商品。原始研究表 tbshop 的矿战商店 705 和 tbitem 的随机箱不能视为当前客户端已接入渠道。RelicProgression.TrySynthesize 排除已持有藏品，重复整件拆分得到的碎片无法验证首次合成。

## 卷轴路线的局限

若只用卷轴，从全新空库存出发，假设各抽独立、每次命中碎片获得 1 片，按 tools/relic-system/probabilities.csv 对指定藏品命中碎片或整件的事件作条件化。首次整件前凑齐 k 片的概率为 (碎片权重 / (碎片权重 + 整件权重)) 的 k 次方。单池无限抽取的并集上界为 5 × (1/2)^30 + 12 × (862/1401)^40 + 6 × (1/2)^50，约 4.85 × 10⁻⁸。该估计不预测任何具体存档或随机序列。

若后续获得来源可核验、自然积累足额碎片且未持有对应藏品的授权检查点，可从图鉴走正常合成并复查库存扣减、所有权和重启状态。自然积累路线仍未实测。

## 补测结果

使用用户已批准的隔离资源辅助。RelicFragmentFixture 仅允许 isolated-closeout-32、已解锁、零抽取、没有 30003 且 180003 数量为零。通过村庄 Candidate(Core)、Add、Commit 补入 30 片。此专用测试入口不经过 GM 白名单，没有修改白名单、直接写数据库、设置持有或伪造抽取。closeout-fragments.json 与 133532 的 ledger-4、133649 的 ledger-0 对照确认。随后 133649 选择卡片，133705 正常合成并扣完碎片，编辑器重启后复读。详见 [收尾索引](../README.md)。
