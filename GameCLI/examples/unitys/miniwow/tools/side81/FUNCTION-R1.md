# MW-081 R1 独立功能验收

2026-12-30 上海时间 21:49:40 起，验收人 accept81，未参与实现。**本批通用支线及 150002、150005、150006 功能通过**。暂缓三条的隔离检查通过，未签收这三条的生产者或整单。界面动态、架构和构建分项另审。只读复查开发方留存的实操和交易原件，未操作 Unity、存档或改库。

## 版本和复核方法

- PostgreSQL 只读查询 miniwow_resources.development_tasks，MW-081 仍 planned，依赖 MW-076，定义 b203f3e30f2a3292086b50cb4ca6dc1c24bb0ad1ef6399ce196ae7e0d46cb74d。对照原件 development_tasks.json 的 acceptance 三项，分段接入获准，主线和支线分账。
- freeze.py R1 复算 81 个文件通过，HEAD cdf79081aab7f5c68cd07e587150da0447d8e3f4，候选 7783f05ff3289249c325c99a5b182c6219c43fad6de91d5deed61c17fb3b512d。R1.json 本身 SHA256 1f1fee21de1e13a9e97bbcbf5082a629a1d7316faed81c2cb88beb1de6e79870。development 漂移检查 stale，未刷新基线。独立重算 mono/f2e55a3480154838b8124a4685074a5b/sources.csv 的 709 份产品源码均相符。
- 原件均相对 client/Library/GameCLI/Side81。以下六位场次前缀均唯一，文件精确路径、哈希和时间见同目录报告旁 movies.csv、hits.csv、ledger.csv。将 media.py 的写出函数在内存中换为逐字段对比，重新读取 manifest、媒体及 PTS 哈希、点击和账本，33 段、90 请求、84 账本全部吻合。89 次派发，212902 的 BackClick 被 UIFeatureUnlock 拦截，212946 补操作。独立运行 source/verify.py、reconcile.py 均通过，并另比原始村庄字段与失败日志。

## 原作及批准差异

research/config-study/tables/tbtaskunlock.json、tbtask.json 六行与 TaskUnlock、Task 导出匹配。tbguidetask.bytes 对照解码及导出，唯一缺边为 1028007→1028008，FNextID 为 0。62202 原 1026001 到产品 1031001 的既有批准映射保留。反编译 HotUpdate/Zombie/PlayerProxy.cs:680–710 逐项且判定，TaskProxy.cs:290–320、438–442 旧项原位、新项头插，UIMainView.cs:610–688 待领优先，其次活动，单条领取。服务端时序不可由这些材料推定。本批依据批准规则采用已领收据、真实开服日、已开放区域及领地等级，新旧档同判，表序头插，仅计激活后成功事务。

产品 Systems/Task/TaskCollectionEntity.Side.cs:43–161 索引全部支线，仅接纳三个已接生产者，按活动状态、类型、参数过滤和封顶。TaskCollectionEntity.cs:213,283,384,416,487 隔离手派、主线和广播。Home/HomeVillageEntity.Side.cs:39–95 合取门槛，逐槽发奖。TaskSystem.cs:255–315 和 TaskSystem.Side.cs 在注册、主线领取、村庄与日期变化检查。Home/Storage/MiniwowStore.Ledger.cs:33–95、HomeVillageEntity.cs:1620–1648 和 com.oathx.sql/Runtime/SqlDatabase.cs:191–235 同事务写资产与支线，提交后发布。主线领取与其后派发有各自事务。领取按 Completed→Claimed 校验。

|任务|判定与精确证据|
|---|---|
|150001|领地 ≥2，OpenSystem 7，商队预览缺 MW-086。暂缓，未派发、未发 70065×100。|
|150002|通过。63213 已领且开服日 ≥2。212902 5.4405s，ledger-before→paid 券 0→10。212955 十抽未确认即待领，213727 重启保留结果，213738 确认，213752 3.6743s 实领 500 钻。另见 214333 before→after→ack 券 31→21，进度 0→10，重复片 180005×30，214356 3.448s 钻 23630→24130。HomeVillageEntity.Relic.cs:273 按成功数量。|
|150003|63509 已领且开服日 ≥7，捕捉待 MW-084。暂缓，未派发、未发 59001×10。|
|150004|63817 已领且开服日 ≥15，抄录待 MW-085。暂缓，未派发、未发 70055×10。|
|150005|通过。开放区域含 7。mono/f2e55*/issue.log 76101、104、107 各增 20，76110 三槽共增 6。213927 3.5424–9.019s 实点含六个引导目标，ledger-start→after 英雄 153 实例 167 配方 520404 等级 0→1，76101 减 20、76110 减 2，进度 1。TaskGuideRunner.cs:166–189 缺行清空退出，213947 缺料未扣未升，可退出，214017 3.5146s 实领 300 钻。BlacksmithEntity.Operations.cs:252 对应成功操作。|
|150006|通过。214625 61431 待领无支线，214639 5.2987s 点领，before→paid 金币 115079→119079，新任务 0。类型 18 的 54 商品行对表。212806 取消村庄不变，212825 异类 403 不计。212838 商品 414 扣 12000 增 100 钻，212850 实领 300。213906 商品 425 扣 40000 增 100 钻，213918 3.5215s 另领 300。214540 7.366s 余额 39766 确认失败，start→end 全村相同。ShopEntity.cs:761 按 ShopType。|

## 共同机制与失败历史

- mono/f2e55*/issue-dispatch.json 按 2、5、6 尾号通知，首追踪 150006。business.log、business-after.json 实际强化、抽取、购买依次完成，完成优先，拒绝早领、旧等级、错版本、抽取重放、取消、重复确认及售罄。claim.log、reopen.log 无新派发。213851 三条活动进度均为零，实领五次各仅新增对应收据一条，主线行不动。214356→214444 重启保持三条已领及 329 收据。隔离准备核 stage.py、stage_shop.py、mono 的 resource-delta.json、business.log 和 b5fda*/poor.log。离线制造补缺及差额 4234 用于成功路径，余额不足窗口另走真实拍卖消费。未据此评价自然经济。
- mono/fault-7b41913504c94860887bcbd1b50b1393 的 old.log、gear.log 逐行比较 before/after 摘要，派发、三业务及三领取各 SQL 1811、787，合计 14 次失败，SQL、内存、缓存、追踪与通知均回滚，重试一次成功。两个 *-reopen.log 重开及重领拒绝。早期 fault-6f8ba*/old.log 抛 Stale side task progress，触发器额外写入干扰影响行数，未算 COMMIT 验证，后轮已实际命中 787。
- 同目录 old-results.json、old.log、old-reopen.log 和 tools/side81/fault/Checks.cs:144–198。每日 80001、80010 各 1，支线独立 10，过期日、重领和未达阶段拒绝，重启保持。试炼已过期，封存 90002–4、90065–69，历史计数未追补，过期入口、任务和阶段均拒绝。开放期试炼、实际跨午夜及开服日不足到达标的实时转换未实测，日期条件仅核代码与真实旧档，未调时。
- 214031、214142 旧程序集 f281588d 视频停止，券 31、进度 0。Manor/UI/UIRelicDraw.cs:837–874 修复无完成回调的清理路径。214322 重启、214333 新程序集 fb0dab48 成功，未在新版本强制制造相同停播。此前商店、强化账本按未改业务路径复用。213648、213703 录制未成，不作成功证据。
- 末章通过。terminal.json 记录经授权 Joint5357/isolated-closeout-final 的源 SHA256 1e1e499f180e48c359e3f8091bb66f5808a0bff97c0db374ae29c135bd42f695，副本无进度修改。214731、214830 的 ledger-home.json 任务全等、物品与收据集相同，114 章 64221–64227 全领，NextChapterID=0、751 收据，三支线活动零进度。214743 4.6306–6.6613s 章节页进退。未开启新章。

## 个人档及收尾

通过。stopped-end.json 的 isPlayingOrWillChangePlaymode=false。独立核 protected/a、b 和 final-check-1798638738593206700 的 miniwow.db 三份 SHA256 均为 72d45a0c2d5712e333609e931dd5d25e5c5a0d273c0241f76781b16d1b4b4414，before.json 与 after-1798638738676235300.json 逐值相同。双份 native.json 哈希同为 9f8d564c7919a92fb687b63447516809e6c3288d5bca1f8227b4a12ee1cb2bd6。早期质量和两个会话键差异已由操作者恢复，最终 verified.json 的 fields、mirrors、nativeBusiness 均 true 且 changed=[]。依据留存快照与操作者核验结果，未直接读写个人注册表。

21:53:15 结束，独立功能审查约 3 分 35 秒。D 盘余 97.24 GiB，未创建工程或构建，回收 0，本批原件保留供审查。
