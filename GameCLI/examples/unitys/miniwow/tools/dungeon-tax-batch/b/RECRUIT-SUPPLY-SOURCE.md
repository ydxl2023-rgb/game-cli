# 第六英雄普通招募供应：原入口复核

2026-12-06；静态原方法/配置复核，不是原服实测，不改变批准规则。

`tbshop[405]` 是 Material 商品，一包狮鹫哨81001×5，钻石70008×500，Sort4、Limit30、RepeatType.Day，无商品额外 UnlockCondition。**这不代表早期可买。** `tbshopshow[Id1]` 将 ShopType.Material 关联 Feature1013 MaterialShop、Component `Shop/MarketShopPage`。`tbfeatureunlock[ID.value1013]` 要求 ChapterTask61431（第14章）。

实际链：`UIShopMainView.OnShow` 遍历 TbShopShow，仅当 `playerProxy.IsFeatureUnlock(data.Feature)` 才把该页加入 shops；默认或请求 ShopType 只会在这个已开放列表中选择。`UIMarketShopView.OnShow` 再请求 Material，`OnRenderGood` 显示服务端 goodsList/limitTimes 与单商品条件，付费商品打开原 `Shop/ShopBuyPage`。因此不能从商品自身无条件推断第四至六章可购买405，也不能把它移进60019拍卖行。

`UIHeroCallMainView.OnClickFirstCallBtn` 按 HeroCallBase.NeedItem81001/NeedNum1（倍率为3时乘3）检查哨子，不足仅提示“请前往集市购买”，没有自动补货。`OnClickAgainCallBtn` 确有原钻石再次招募，但使用 `heroProxy.CallDiamond.Item2`。该值来自 `HeroProxy.RequestCallHeroInitData` 的 `ack.originalDiamond/discountDiamond`，后续 Call/Refresh 回包继续更新；现存服务端价格算法不在资料中。

`tbglobal.HeroCallOnceAgain` 只有第二/第三次折扣80，没有基础钻石价格；`tbitem[81001]` 的 Price/BuyoutPrice=100 不足以证明本次 HeroCallRequest(useDiamond:true) 的真实售价，不能把405折算价或物品静态价格直接当原算法。没有得到完整原规则前，不新增钻石单抽消费。

其他哨商品：GoldShop411需GuildLevel5（2哨/4000金、日1），更高417/426/436/455等级门槛更高；TimeLimitShop12004虽5哨/40钻，但该页Feature1061要求61206；ManorResource1商品需要领地货币。它们均不提供第四至六章的已证合法入口。本批没有擅自接这些供应，也没有接任何号角商品。

结论：继续使用用户当时合法哨子和原既有招募随机流；不挑seed、不重置新档挑成功、不保底或扩池。如果真实新档未获得127且已耗尽合法哨，记录具体自然阻塞，不能用该市集商品绕开开放条件。已保护的用户实际档或上批合法检查点是否拥有127，由当时 typed 状态核实；本文件不以历史成功序列保证新档。

对应源码/源表SHA见同目录 `SOURCE-HASHES.json`；没有刷新 development 的共享 stale baseline。
