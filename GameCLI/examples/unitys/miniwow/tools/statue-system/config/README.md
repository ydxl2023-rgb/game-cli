# MW-044、MW-045 正式配表与第 15 章入口

2026-12-16 的核对基于产品目录下 `research/config-study/tables` 与 `research/code-study/managed/decompiled/HotUpdate/Zombie`。原表、源表及安装文件的哈希见 [evidence.json](evidence.json)。本记录仅覆盖配置和静态调用依据，页面、真实交易、历史存档恢复及战斗见系统整体验收。

## 复核

从产品目录执行。正式导表和资源安装由共享 Unity 工程的唯一操作者串行完成。

```powershell
python -X utf8 tools/statue-system/config/statue.py --dry-run
python -X utf8 tools/statue-system/config/statue.py --build
$env:DOTNET_ROLL_FORWARD = 'Major'
pwsh.exe -File tools/town/export-scene-config.ps1
python -X utf8 tools/statue-system/config/statue.py --verify client/Library/SceneConfigExport/output --installed
python -X utf8 tools/tower-system/config/tower.py --verify client/Library/SceneConfigExport/output --installed
```

- 漂移检查返回 stale，559 个文件，未覆盖基线。实读 development 与 Miniwow 的 GamePlugin.ReadConfigFiles 和 TryGetExcelFields。沿用 cfgBundle 加载、生成的 IConfigData.GetName/GetData 和 Excel 公共静态只读字段，Miniwow 拒绝缺表、类型冲突与重复装配。e2cs.ExcelInfo.TryParseRowDataInfos 从第 4 行起读数字 ID，LanguageUtils.ConvertLanguageText 仅为含中文的字段生成语言键，已存在相同文案时复用键。导表前原 propLanguage 外语列为空。
- 沿用塔的 [Excel 服务离线流程](../../tower-system/config/PROVIDER.md)。prepare.py 按原表生成计划，复用 prepare_regions.encode 编码，openpyxl 用于表头和读回。Provider.cs 在 .NET 10 离线宿主中直接调用当前项目 UnityCliExcelService.Execute，每行先 dry-run 后 apply。服务只支持单行插入和单格修改，批量页采用 32 行分片，保留原服务写出的完整行，合并时使用同一服务的 LoadWorkbook 和 SaveSheet。共享表只追加缺项，第 15 章只改 TaskIDs，回写前检查既有源表哈希。已有数据与原表冲突时中止，避免静默覆盖人工维护。
- 局部记录 `client/Library/GameCLI/StatueSystem/config/20261216-182035-398900/` 的 plan.json、原始 jsonl 和 summary.json 记录 3,940 组预检与写入，全部返回符合预期。预检阶段发现 CommonText 有历史空行，已在读取索引时跳过并原样保留。服务追加行不刷新工作表声明尺寸，流式读取需调用 reset_dimensions，正式 e2cs 按实际单元格读入。写后再次 dry-run，无待写数据。
- 主操作者的 `client/Library/GameCLI/StatueSystem/export.log` 记录正式导表成功。原表逐行对照已过，回读 11 份 bytes 及 10 份 C# 与安装文件逐字节一致。首次带 --installed 检查时 UI 资源制作尚未完成，Function_8、Function_22、Statue_Item_1 需在制作后再核，以最终资源证据为准。全局任务校验保留既有缺引导等遗留引用清单，见 [validation.json](../../task-config/validation.json)。

## 数据契约与差异

|正式表|字段及消费依据|
|---|---|
|propTower / Totem、TowerItem|复用塔的 1,600 条定义和全部 GiveTotemEffect。20 阶 × 5 部位 × 16 级品质。StatueProxy.GetQualityByQualityLevel 使用整数除 2，奇数为 +1。新增 NextID、MaxQuality、PromotionItemID、PromotionAmount、DisassemblyItemID、DisassemblyAmount。保留原塔池、权重、固定首通及旧物品行次序，目录末尾补 70044，合计 1,718 行。原 SmallIcon 为 ui://Common/Statue_Item_1，该包未找到同名图，大小路径共用 EquipmentIcon 同名图。|
|propStatue / StatuePart|5 个部位各 400 级。UIStatueStrengthenCom.SelectStatue 读当前 defId 对应的 Cost、Lv、Attribute 和 defId+1。逐行验证相邻 ID 同部位且等级连续，末级 NextID 置 0。全部只耗 70043，头两级分别耗 20、40，末级 400 仍保留源 Cost 20500，不能继续购买。部位 1、2 初始生命/攻击/护甲 400/100/50，二级 420/105/53，三级 440/110/55。70043 的 Desc 说明强化随部位继承。|
|propStatue / StatueAttribute|按 tbattribute.AttributeType 对 tbtotalattribute.ID，UIStatueDetailCom.SetAttrCom 取后者 Name 与 DataType。15 项均 Absolute。Trade 0 盾战、1 盗贼、2 猎人、3 法师、4 牧师。Part 1 至 5 对应 Trade 0、1、3、2、4。按属性类型后缀映射原通用攻 4100、生命 4101、护甲 4107。不能从部位序号直接推导 Trade。|
|propStatue / StatueAttributeLib|300 个属性与阶级组合。UIStatueDetailCom.Refresh 预览累加截至当前品质的 AddNum，实例显示 attrList，UIStatueUpgradeCom.SelectStatue 只增加下一定义的 AddNum。品质 4、6、8 各增加 1，其余 0。每次从 15 项权重各 100 的原 AttrRandom 选，QualityParam 对齐 0～4、权重 500/300/150/100/60。数值为本次获批本地规则，同阶同属性白色圣印基础值乘 10/15/20/25/30% 向下取整，存入 QualityValues。库 1 的 4300 一阶白值 111，对应 11、16、22、27、33。原协议只返回结果，无法从客户端证明原服数值公式。|
|propHomeBuilding / HomeFeature 与 propFunctionSystem|原 tbfeatureunlock 的 1020 Estate 与 1021 Statue 同为 ChapterTask 61507、ShowPopup 真，图标 Function_8、Function_22。1040 RunesTower 仍要求 61506。StatueSystem 10021 沿用塔的非启动激活方式。propCommonText 追加 18 条界面文案和两条开放名称。|

原 UIStatueUpgradeCom 选中已装配实例，检查当前 PromotionCost 并传实例 ID 给 RequestTotemUpGrade。原 UIStatueMainCom.ChangeTab 仅调用装配和强化两页的 OnShow，初始化升品组件本身不能证明原入口开放。全部 PromotionCost 只引用 70044。UIDecomposeStatueView 的上限为 100，累计 Disassembly[0].Num，RefreshDecomposeRes 取 tbglobal.TotemDecomposReward。两者全表均指 70043，与 70044 文案所述来源冲突。原 tbtask 90311～90316、tbturfwarpersonbox 10014 有 70044 奖励，现有第 15 章无相应自然来源。未添加奖励、商店或其他补给。

tbtotemrune 有 1,600 行，tbtotemenergyattribute 有 350 行。Totem.Slot 全为 5，StatuePart.Slot 为 1～5，tbglobal.RuneSlotUnlock1 至 5 均为 [1,15,25,110,130]。StatueProxy 的符文装卸、合成、能量请求独立，本批保留槽字段，未增加符文和能量系统。

## 主线与 MW-055 联验

原 tbchaptertask[15] 与正式 TaskChapter 均为 61501 → 61502 → 61506 → 61507 → 61505，NextChapterID 为 0。tbtaskunlock 无下列五项的单独规则。以下奖励均为 70001 × 10，后四项仅保留原定义与引导，未派发。参数通过 tbtask 90050～90054 和 90311～90316 交叉核对。其中 90311 为二阶绿色品质以上，参数 2、1，90316 为五阶紫色品质以上，参数 5、3。原文直接证明品质下限，未单独说明更高阶是否计入。

|位置|条件与目标值|引导|
|---|---|---|
|15-5 61505|HaveStatueNumber(1,1) × 1|1031001～1031005|
|18-2 61802|CumulativeStatueUpGrade × 1|1027001～1027005|
|20-2 62002|HaveStatueNumber(1,1) × 2|1031001～1031005|
|22-2 62202|HaveStatueNumber(1,1) × 3|1026001～1026004，保留原冲突|
|24-2 62402|CumulativeStatueUpGrade × 2|1027001～1027005|

装配与强化均从 Main/MainPage/Tabs/1 → MansionFuncBtnsPanel/MansionFuncBtnList/0 → Lord/LordMainPage/pageList/0 起步。装配继续 StatueMainCom/StatueEquipAndRuneCom/Bags/0 → Lord/StatueChangePage/NextStatueCom/ChangeBtn。UIStatueEquipAndRuneCom 按阶降序、定义品质降序、部位升序排，首层随机白印在固定绿印之后，同色同部位按原列表稳定顺序选。强化继续 StatueMainCom/ComponentTabs/1 → StatueStrengthenCom/FastStrengthenBtn。62202 原引导从 ShowMain 到 Tabs/1、MansionFuncBtnList/2、Pet/PetGachaPage/DrawTenBtn，原数据未改绑。

61507 → 610102 → 10102、62001 → 620102 → 20102、62201 → 630102 → 30102 均 AutoUse × 1、显示品质 1。10102 属于盾战部位，定义品质 2、Slot 5、AddNum 0，原攻/甲/生命为 128/64/514，升品耗 70044 × 5，分解返 70043 × 54。后续联验需从第 15 章全领旧档接续，分别检查真实装配数量、历史强化计数、任务手领和完整重启。
