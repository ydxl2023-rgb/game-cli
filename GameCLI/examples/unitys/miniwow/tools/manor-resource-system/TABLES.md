# 领地及祝福配置、属性与隔离验证

2026-12-16。在产品根执行以下命令。正式源表为 [propManor.xlsx](../../config/propManor.xlsx)。以 [tables.py](tables.py) 从 research/config-study/tables 解码表投影，复用 statue-system/config/prepare.py 的 UnityCLI 离线 Excel 服务逐行 dry-run/apply 后回读。首版生成原件在 client/Library/GameCLI/ManorTablesbhktyrdf，追加木材分档后的最终版本在同级 ManorTablesko5kxh1r。集成方统一导表。已核对导出 9 张表全部字段、语言解析、生成字段与安装文件，未由脚本修改 C# 或 bytes。

~~~powershell
python -B -Xutf8 tools/manor-resource-system/tables.py --dry-run
python -B -Xutf8 tools/manor-resource-system/tables.py --build
pwsh.exe -File tools/town/export-scene-config.ps1
python -B -Xutf8 tools/manor-resource-system/tables.py --verify client/Library/SceneConfigExport/output --installed
dotnet run --project tools/manor-resource-system/isolated/Transactions.csproj --artifacts-path client/Library/GameCLI/ManorCases
~~~

沿用 development 与本工程 GamePlugin.ReadConfigFiles、TryGetExcelFields 按 TextAsset 名、IConfigData.GetName/GetData 及 Excel 公开静态只读字段装配。漂移检查 stale，未刷新基线。采用本工程 e2cs 数字 ID、List<int> 同序列，原索引 0 可用。原作源码均指 research/code-study/managed/decompiled/HotUpdate/Zombie。

|表及行数|依据与边界|
|---|---|
|ManorGlobal 1|tbmanorglobal 第 1 行、tbglobal 祝福显示顺序、tbfeatureunlock 1058 和 1022 都要求 62701，只有 1058 ShowPopup。原 InitManorResource.ID、Postion 同序拆分。六点依次 12001、19001、96001、97001、12001、19001，位置 4320、4200、6320、5500、8000、6000。InitWorkerNum 6、DefaultWorkerTemplate 110100001。|
|ManorLevel 100|tbmanorlv 以当前等级 NeedItem 和 NeedItem2 扣费，UIManorUpLvView 及 ManorProxy.IsUnlockUpgrade 同时查下一行与战役门槛。首个战役限制为 8 级升 9 级前的 60。ResourceLimitLevel 按类型枚举值、MaxLv、Weight 对齐。木材卡取 SuperCard 和对应加权列表。|
|ManorResource 481|tbmanorresource 的 Type、Level、Quality、原图标、SpeedWeight、MaxWorkerCount、DropItemNum 三列逐项对应。特种占位资源不由 ID 推等级。UIManorResWorkerView.OnSecond 以毫秒差除千换秒，位置按 speed/10000 每秒推进至 0 或 10000。RequestSetWorkersTest 请求原服预估，RequestCarryResource 的防守分支发 ManorCollectRequest。原服速度、抽取概率和结算公式无法由这些字段证明。|
|ManorWorker 21、ManorWorkerQuality 7、ManorWorkerFetter 10|tbmanorworkers 原模型、偏移、人才区间、PersonNum 等，缺失偏移用空列表保留。tbmanorworkerquality 按 Quality.value 取值，tbmanorworkerfetter 以 WorkerId 列表关联。ManorProxy.GetWorkerPopulationNum 对实例逐一加 PersonNum，BuyWokerLimit 限购买次数。UIManorQueueView 的疲劳为队列返回值，阈值 0/10/20/40，对应速度百分比 120/100/50/5。全表映射不代表已获得每名工人或触发全部羁绊。|
|ManorFunction 5、ManorItem 64|tbmanorfunction 保留不连续 ID、位置与本人限制，tbitem 及 tblanguage 提供引用物品名称与原图标标识。未据此开放无关系统。UIManorResRefreshView 使用服务端 freeRefreshTime、normalNum，0 免费、2 普通、3 木材，1 为广告。|
|ManorAura 8991|tbaura 原 0～8990，升级取下一行全部 UpgradeNeed、UnlockNeed 和 AddAttribute。682 首次限制领地 8 级。AuraProxy.GetStage 为整数除 31，UIAuraCom.Refresh 每星 5 级共 6 星，满级显示前一阶段的满星。ManorGlobal.AuraAttrs 与各级 Totals 同序；后者是对原增量的逐级累计，避免每次读取英雄遍历全表。|

UIManorMainView 的 Aura 进入 Lord/AuraMainPage，UIAuraCom.OnClickUpgradeBtn 检查下一项资格与每项余额，AuraProxy.Upgrade 成功响应才累加 attrs，按阶段发 AuraStageUp 或 AuraLevelUp。BlessProxy 的 RankId、AttrsLv 及 UIBlessCom 的三类独立升级使用 tbblesslv 165 行、tbblessrank 5 行，1003 门槛为 60101。该分支未合并。客户端响应不能证明 63302 服务器计数。

材料 83038～83049、83056～83058、83116～83118 全部存在于资源点掉落。UIAuraResourceBubble 按 AuraTotalResources 展示有货项，AuraShowResources 的 6 种基础材料零库存也展示。初始六点没有枫叶，刷新可获 91001 枫叶点，另有 90001 随机资源。70001 来自税收等既有经济，未列入采集掉落。前两次各耗金币 200、枫叶 2。

## 属性实效与证据级别

原 tbattribute 的 10 个属性全部为 Common 999。按本地约定把累计值放入 BlacksmithEntity.CaptureAttributes 新建的 modifiers，铁匠简化快照同时携带祝福等级。HeroEntity.ReadBase 在星级与装备百分比前计入 4101、4100、4107，当前血量不会因此自动加满。HeroCard、HeroStat 复用同一结果。FightRuleSnapshot 复制当次输入，FreezeLearnedSkills 对基础属性跳过二次累加，4727～4730、4111、4124、4120 按 BlacksmithAttribute.TypeID 映射暴击值、抗暴、命中、闪避、暴伤、连击伤害和反击伤害，供 FightResolver.Mechanics 使用。未修改已冻结战报。

静态算例取英雄 125、1 级 1 星、无其他加成，HeroLevel 125001 与 HeroStar 1001。生命/攻击/护甲在 0、1、2 级依次 576/60/48、580/61/49、586/63/50。按 FightResolver.NormalizeHero 和 FightRule 101004 分别得 100/20/8、101/20/8、102/21/8，战力 128、129、131。该算例不作为玩家实测。

[离线事务测试](isolated/Program.cs) 链接产品 HomeVillageEntity.Manor*.cs、ManorSave.cs 和安装的配置类及数据。Fixture.cs 代替村庄持久化、任务管理器、余额接口及页面请求，使用内存对象、合成库存和函数入参时间。首版 65 项断言通过，补木材实收、四档、升级重置与换卡后共 76 项通过，最终增加事务关联断言合计 77 项通过，涵盖创建、派工、取消、回拨、迟到、并发刷新、在途重载、写入失败、跨日、任务筛选、反馈防重、祝福及各类消耗。此处没有 Unity、玩家存档、系统时钟修改或真实重启，独立整体验收另计。
