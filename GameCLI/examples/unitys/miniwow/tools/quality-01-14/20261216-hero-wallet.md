# 2026-12-16 英雄个人钱包

奥术科恩 138 由激活道具 30138 加入。旧表中他的 InitialGold 为 0，另外 51 行也是 0。首位英雄走 VillageSetting.HeroGold，另外五位 129、133、127、139、143 的 RecruitHero.InitialGold 原本已经是 500000。

本次离线产品采用 tbglobal.HeroInitialGold 作为首次持有英雄时的个人金币，并保留独立钱包。所有 57 行均为 500000。HomeVillageEntity.Commit 仅给缺少钱包键的非首位英雄建立钱包。已落盘的 0 也是有效余额，重登、重复获得、部署变更均不补发。旧格式缺少该键时仍按原迁移路径初始化。没有对任何存档执行修改。

## 证据边界

- 原表 tbglobal.json 第 1164 行 HeroInitialGold 为 500000，第 125 行另有 HeroInitGold 为 8。HeroData.SetData 从 hero.gold 载入，未找到原服发放公式。500000 是沿用现有开场规则的离线选择。
- UILeaderView.Refresh 读取 CenterEffect.HeroInitGold。MainBuildingID 60008 对应钱堆，BuildingInteractiveModule 第 550 行交互分支直接结束。原包 building_fui.bytes 未发现 LeaderPage，当前 tbguildlevel 无英雄初始金币字段。没有把这个旧建筑的六档数值套到村庄等级。
- 原 UIEquipmentDealView 第 350 至 373 行比较 heroData.Gold 与装备 Price。原包 common_fui.bytes 写明“角色个人财产，可用于购买装备。”本次沿用原提示及扣款逻辑。
- 原 DungeonProxy 更新英雄金币。产品 TaxEntity.AccrueBattleIncome 按胜利分路入账本人净收入。原 ShopProxy 第 277 行装备回购回写卖方余额，产品 BlacksmithEntity.Operations 执行回购时亦向原物主入账。原 ShopProxy 第 292 至 304 行另有英雄自主出售探索材料的服务端回执，未找到原服定价与结算公式。本次没有把玩家购买材料的付款记为英雄收益。
- 历史 dungeon-tax-batch/acceptance/REPORT.md 中奥术科恩零初值、两次净收入 63 与 68、购武器 113 余 18 的证据适用于当时版本和已有钱包，不用于判定新初始余额。

## 配置与验证

正式源表为 config/propRecruit.xlsx 的 RecruitHero 页。通过离线 Excel CLI 对 52 行分别预检、执行，使用产品 e2cs 导出。逐格复核除 InitialGold 外无值变化，RecruitHeroConfig.bytes 仅 52 个初始金额变化，生成的 RecruitHeroConfig.cs 与原文件逐字节相同。工作副本与原始记录位于本机 client/Library/GameCLI/Dec16Fix/WalletExport。

tools/hero-system/completion/prepare_config.py --only RecruitHero 可复核首次钱包配置计划。tools/recruit/verify.py 与 tools/dungeon-tax-batch/verify.py 对当前全部正式 bytes 通过。首次校验暴露来源清单仍记录 138 为 0，已同步。Windows 默认 GBK 读取 UTF-8 原表出错，已改为直接读取 JSON 字节。当前结果只验证配置、导出和代码路径，不计 Unity 运行、原生端新档、重启及交易验收。
