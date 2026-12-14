# 装备源表与隔离实体检查

本记录覆盖 2026-12-14 开发阶段的配置与实体检查。未进入独立验收，不占正式轮次。下列路径相对 Miniwow 根目录。

## 重跑

在正式源表已导出、客户端编译成功后，运行以下命令。脚本使用该 Unity 安装附带的独立 Mono 进程，直接引用已编译的产品 DLL，不启动编辑器。没有正在运行的 Unity 时，通过 -EditorData 指定该版 Editor/Data 目录。

```powershell
python -X utf8 tools/equipment-system/configure.py --verify client/Library/SceneConfigExport/output
pwsh.exe -NoProfile -File tools/equipment-system/isolated/run.ps1
```

[run.ps1](run.ps1) 将程序集、导出表、脚本与可执行文件的哈希写入 client/Library/GameCLI/EquipmentSystem/isolated/build.json，断言与程序集 MVID 写入同目录 result.log。最新一次重跑会更新这两个本地文件。编译、运行、断言任一失败会返回非零退出码。

[EquipmentCheck.cs](EquipmentCheck.cs) 通过 IConfigData.GetName 与 GetData 装配 Config.Excel 的 83 个静态只读表字段。为避开独立进程没有的 Editor 回调，直接在进程内的 XEntityManager 注册真实 ExploreEntity。通过反射调用产品内的 Forge、ReservePurchase、Change、Expire。CompletePurchase、Quote、ReadHealth 使用真实公开方法。

隔离输入包括英雄 125、实际 HP 100、个人金币 100000000、三店各 18 级、每种材料初值 10000000、每次制造所需的对应图纸、指定的地区开放集合、初始随机种子 2718281828、起始实例号 9007199254741031。补给用例单独设置 410401 图纸 3 张、76055 库存 1 和钻石 10000。配置覆盖用例与容量用例之间清空隔离货架，保留随机流与累计计数。没有读写 PlayerPrefs、任务收据、存档镜像或系统时钟。到期直接传入挂牌截至时间前后各一 tick。

## 配置映射与本地差异

[configure.py](../configure.py) 默认写入 client/Library/GameCLI/EquipmentSystem/working 的两份暂存 Excel。正式源为 config/propBlacksmith.xlsx 和 config/propCommonText.xlsx。正式导出沿用 tools/town/export-scene-config.ps1 及 e2cs 的 List<int> 语法，保留原始数字 ID、读取顺序和按表生成的类型。源表仅在核准安装后经统一导表进入客户端。校验模式不写表。

|原始依据|正式源表及消费点|约定与本次证据|
|---|---|---|
|ForgeProxy.GetEquipBuilding、GetFormulas、GetOnetimePapers，tbbuilding、tbbuildinglevel、tbglobal|BlacksmithShop、BlacksmithRecipe、HomeBuildingLevel，GetRecipes 与 CanProduce|三店 54 个等级直接核 NormalFormula，126 常驻。余下 70 个 Paper 必须同时在 TierFormula 且持有。Level 仅保留常驻首次开放等级信息。|
|tbheroequip.FormulaCost、InitLib、UpgradeLib、EquipmentDisassembly，tbequipmentenhancelevel|BlacksmithCost、BlacksmithEnhance、BlacksmithRecipe，Forge、Change|196 定义、616 成本、259 强化行。当前行扣费，下一行决定可达性。分解只叠加定义和当前强化行。未使用 QualityParam 发明品质算法。|
|tbequipmentaffixlib、tbequipmentaffixpack、tbglobal.EquipmentAffixRandomGrade|BlacksmithAffixLib、BlacksmithAffixPack、BlacksmithSetting.GradeWeights，Roll 与 Change|1125 库行，21 个可达库对应 525 库行、370 个包、3000 词条行。141201 至 141205 各有两套同档值相同的行。制造保留每行权重，升档按包内 UpgradeNeed 封顶。隔离检查用累计权重独立对照具体 ID、随机状态、原包和升档。|
|ForgeProxy.GetAttrNameAndValue、GetAffixInfo，tbattribute、tbtotalattribute|BlacksmithAttribute 与 CommonText，CaptureAttributes、UIShop.ShowDetails|42 种属性保留 TypeID、AdditionTypeID、单位与名称说明。AttributeVersion 提升至 2。实体检查只证明三槽装备投影及 HP 用例，42 属性战斗消费另验。|
|tbitem.BuyoutPrice、Jump|BlacksmithMaterial、BlacksmithSetting.DiamondID，Quote 与 Change|107 种币物仅授权 76055、76077、76078、76079 按源价 100 开启，其他价格栏置 0。钻石 ID 70008 与招募一致。跨系统共享四种旧材料 IconPath，FullIconPath 为还原裁边的完整画布。保留 76005 与 HomeBuildingItem 路径相同的既有断言。|
|tbfeatureunlock.Enhance 与 EquipmentAuction、tbglobal.EquipmentSoldInvalidTime、tbheroequip.AuctionPrice|BlacksmithSetting、BlacksmithRecipe、EquipmentListing，CompletePurchase、Expire、Change|地区 7 强化与地区 6 换下挂牌按真实开放集合读取。冻结期限 43200 秒、卖家与价格。未售到期无款回库，买回扣玩家金币、入原英雄钱包。|
|UITradeMarketView.SortEquipment、RefreshEquipments、OnRenderItem、OnClickBuyBtn、OnRefreshLeftTime，UIUtils.FormatTime3|UIShop、UIShopListing、MiniwowMarketSetup.BuildAuction，ReqEquipmentOperation.Buyback|按截止时间降序，上限 40 条，原 MarketItem 四列、卖家头像、装备等级、向上取整的剩余时间、只读详情及成交后飞物。复用现有交易行和 ShopFlight。详情没有服务器的单件 power 字段，未伪造战力。|

## 开发结果

- client/Library/GameCLI/EquipmentSystem/working/export4.log 中配置校验通过，含 10 张装备表、873 个语言项和 54 行建筑配方。旧检查中 76005 图标共享冲突已通过原路径与完整画布分列解决。
- client/Library/GameCLI/ShopMarket/views.response 的 resale 命令返回 UIShopListing 和 UIShop 两个预制的 dry-run 与 generated 均通过，文件 SHA256 为 `76B126466AE735A2E5C586F0CD0DE50B49F684826D6584FE727A8111D1A5D8C5`。
- 本次开发检查 Assembly-CSharp.dll 的 SHA256 为 `82B87F5E25EC6E22C0C8680A32EF307820DC182079C08AEFD57F49D7343BC6D3`。result.log 的 SHA256 为 `65717D9531CA91822E3CFA276D222FBF6B99DC6C8E12A6234882D786ECBB4745`。日志有 145 条 PASS，最后一行 COMPLETE。
- 断言覆盖全 196 定义制造与成本、图纸扣除、材料缺口、锁定与批量分解、职业拒绝、取消、本人钱包重验、按店记收入、三槽穿戴、三件装备各 9 级强化、缺下一行拒绝、死亡与不回血、挂牌、买回、到期、回拨、重复请求、300 容量与跨店隔离。Int64 与随机状态验证使用 JSON 往返。
- 以上没有验证自然材料交付、实际点击、移动及动态时间、手动领取、完整重启、用户档恢复或运行时 UI 呈现。需分别查阅主交付台账。
