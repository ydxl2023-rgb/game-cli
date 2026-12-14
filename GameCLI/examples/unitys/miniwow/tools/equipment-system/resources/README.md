# MW-077 资源准备

2026-12-14，基线 HEAD `6d5fa94c4e00bc2fb3bbd7042cfb357840e80553`。按用户本轮要求，完成资源准备后停止。实时查询 MW-077 为 `planned`，未修改工单状态，正式验收轮次为 0。

## 已准备内容

|范围|结果与入口|
|---|---|
|完整装备与配置依据|196 件装备（武器 140、防具 28、饰品 28），126 常驻／70 Paper；259 强化行、107 种制造／强化成本、42 属性与 104 装备任务观察的原规划清单均已核数量及文件哈希。14 张原解码表作为后续正式 Excel 制作的来源，未改配置。见 [manifest.json](manifest.json)。|
|原页面与递归依赖|54 个根组件，解码递归闭包 105 个组件，覆盖全部 Forge 组件、英雄三槽／强化、交易行、确认／说明、柜台飞币／收入与气泡。保留层级、几何、关系、控制器页、过渡、按钮与组合框覆盖值、gear 原始块，并暂存完整组件二进制和字符串表。见 [source-ui.json](source-ui.json)。|
|图片|511 个原 FGUI 图片身份，包含全部 196 个装备图标及图纸／材料大小图标。133 张按像素、尺寸、Sprite 类型、边框匹配复用并保留 GUID；378 张补回原裁剪偏移／画布后暂存。清单记录包 ID、itemID、资产 ID、来源／元数据／像素哈希及未来目标路径。|
|三店 NPC|铁匠／炼金／裁缝的 3 个制作 UI NPC 和 3 个场景 NPC，共 6 个同版原包，827,611 字节。复用既有恢复工具，从 `DefaultPackage_106.202611191278.bytes` 定位分包，逐包核长度、MD5、CRC；记录 CAB、PathID、对象哈希，备齐 skel、图集、贴图、原 prefab／SkeletonData／材质结构、PMA 与铁匠 additive 信息。见 [dependencies.json](dependencies.json)。|
|特效、字体与声音|已提取 `e_ui_wuping_huode_1` 入库粒子完整层级、4 份材质及 4 张纹理；记录原 Shader PathID 和既有对应 Shader。关联现有 2 个商店升级效果、两套中文字体、BattleFont 图集／字形、点击声、交易行背景与玩家骨骼。原粒子参数见 [item-arrival-source.json](item-arrival-source.json)。|
|原柜台和挂点|记录原场景 `Point_60002/60003/60016`、三店 NPC／建筑及父节点原局部变换与 PathID。见 [world-points.json](world-points.json)。|
|原代码资源引用|按资源用途索引原页面、制作完成飞物、柜台飞币／收入、NPC 初始化等调用及原文件哈希，见 [source-usage.json](source-usage.json)。该索引不代表完整源码审阅。|

## 完整性检查

[VERIFY.json](VERIFY.json) 核验 1,826 个被引用文件的存在与 SHA256，所有图片实际可解码且像素匹配；196 装备图标、三类数量、常驻／Paper 数量均对应；目标路径内容冲突 0，缺失或变更来源 0。

准备前后的 `client/Assets` 与 `config` 共 10,137 个文件逐一比较，内容及文件集合完全相同。本轮未启动 Unity、未读写玩家档、未创建预制／Metadata、未编译或执行玩法。当前用户规划改动保留，未提交、推送或发布。

本次只签资源文件完整性。原控制器动作和部分 gear 尚未全部语义化，完整原包、组件 raw 与字符串表保留用于实施时继续核对；不能把这里的数量或哈希当作原 UI 动态、三店路线、Shader 实际渲染或装备业务验收。

## 暂存与复用

二进制、NPC 下载／恢复缓存、原组件 raw 和保护基线位于本地忽略目录：

`client/Library/GameCLI/EquipmentSystem/resources/`

待导入图片与 NPC／特效输入位于其 `staging/client/Assets/` 下。清单的 `destination` 是后续原生导入／装配目标，`staged-not-imported` 表示尚无 Unity GUID。NPC 的 `.prefab.json`、`.mat.json` 是原结构证据，不能当作可直接导入的 Unity prefab／材质。正式来源清单、文本证据和三个准备／核验脚本位于本目录及父目录，可纳入版本控制；本地二进制不声称已随 Git 交付。

在 Miniwow 根目录可复现：

```powershell
python tools/equipment-system/prepare_resources.py
python tools/equipment-system/prepare_dependencies.py
python tools/equipment-system/verify_resources.py
```

`verify_resources.py` 使用本轮 `protected-before.json` 核对未改产品；后续正式开发开始后，该旧基线只保留为本轮准备记录，不应用它要求撤销后续修改。

## 后续实施边界

后续获授权实施时按 [完整计划](../../development-tasks/NEXT-EQUIPMENT-SYSTEM-PLAN.md) 继续：重新查实时状态和用户改动，执行框架源码漂移检查与实际方法／重载研究，先正式源 Excel，再官方导表、Unity 原生导入／装配与 Metadata，验证实际使用资源的渲染／动态，再按整体候选独立验收。

本次资源齐备不改变材料／图纸的玩家可达性。四种限定补给仍按已批准规则实施；高阶 Paper 奖励、未铺量副本资产及章节条件沿既有来源清单如实区分。未启动任务基础、挂机、英雄铺量或全副本资源铺量。
