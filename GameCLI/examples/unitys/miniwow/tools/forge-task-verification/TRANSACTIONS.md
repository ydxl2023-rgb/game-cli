# 制造、资源与计数

两配方均为普通品质 0，非一次性图纸。tbheroequip.FormulaCost、config/propBlacksmith.xlsx 的 BlacksmithRecipe 和 BlacksmithCost、同名 Config.bytes 一致。110001 为 60002 武器，每件铜锭 76001×12、微光碎片 76002×5、金币 70001×67。110011 为 60016 防具，把碎片替换为轻羽毛 76003×5。60003 饰品共用事务。按 HomeBuildingLevel.NormalFormula 或店铺 TierFormula 加 PaperID 持有量验证，单单最多 10 件，每店货架上限 300。图纸按件扣。

tbshop 6011 每份 10 金买一个铜锭。ExploreRandomEventConfig[1] 对应地区 1 的 201001，含 76001～76004，FightMaterialDrops.Freeze 按正权重固定候选，结算取决于胜负。金币也有战斗和税收来源。持续材料、个人钱包和税收历史实测见 ../random-dungeon-system/DELIVERY.md，商业供给见 ../shop-market-system/DELIVERY.md。本次实测铜锭购买，碎片与羽毛使用检查点库存。四材钻石补给仍仅 76055、76077、76078、76079，未动 76043 和 1000017。

|条件|观察|
|---|---|
|ForgeAnyEquipment|所有店 forged 合计相对签发基线的新增件数，批三一次记三件|
|BuildEquipmentTimes / TradeEquipmentTimes|分别按 forged / sold 历史值，列表形态按配方 ID 去重求和|
|CumulativeBuildEquipmentConditionTimes / CumulativeTradeEquipmentConditionTimes|CountEquipment 按相同阶级、品质及指定部位或 -1 过滤对应历史字典|
|EquipHeroTimes|BattleSystem.cs 614–621 合法上阵槽数|
|HeroEquipmentLevel|CountEquippedHeroes 按最低阶级、最低品质和部位条件统计已拥有英雄，三槽去重|

最后两类活跃时允许回落。库存是现有实例，不能推回制造总量。英雄购买经 ReservePurchase 和 CompletePurchase 后 sold 加一，预约、领店款、转售、锁定、分解、强化均不写 forged。历史复用 MW-077 round01 的 001–043、102–130 和 round03 的 142–192 及回购记录，详见对应 functional-review.md。复用限未改业务，旧 MP4 在当前 EquipmentSystem 目录不可用。未重做旧轮次。
