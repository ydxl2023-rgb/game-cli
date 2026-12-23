# 资源审计

2026-12-17，主清单 106.202611191278。资源可取、提取落盘、Unity 有文件、序列化引用、玩家可见分开计算。以 [assets.csv](assets.csv) 的 unit 列筛选，原包、原UI项、Unity文件互相包含或多对多，禁止相加。编号映射取 catalog.txt，跨系统资源只在一个主归属计数，consumers 给出使用方或候选关联。专用资源尚未确定的系统保留核查提示。没有修改美术替换文档。

## 原件和版本

- research/resource-inventory.json 的 175 个 Bundle 属初始快照。extracted-resources/path-manifest.json 有 49,543 行映射，去重 49,518 个文件路径，含备份。extracted-resources/fairygui 的 25 个包目录只是首批提取结果。tools/find_resource.py hotel --limit 1 在本机因 research/resource-catalog/catalog.sqlite 缺失无法打开。改查 PostgreSQL 只读事务，累计 206 来源、25,537 资源、49,885 导出、0 人工标注，[索引](asset-index.json)另含 380 个 scene_imports。4 条 Home/Opening 旧路径现有同名文件在 Widgets/Opening/Opening，npc_auction_2 贴图有大小写差异。未以旧路径判丢件。
- [两版清单](asset-bundles.csv)按项目 recover-assets.py 的 YooAsset 长度与 MD5 解析。两版各 1,427 个同名包，仅 config 和 hotupdate 的 MD5 有变化，不能混用逻辑。主清单 **1,427/1,427** 在 client/Library/GameCLI/Continuous/cache106 核大小及 MD5 成功，无需下载。此缓存可清理，异机需另核。4 个加密 wxapkg、残缺 br 与未见原服不在包可用率内。
- UnityPy 内存读取全部主清单包。[对象表](asset-objects.csv)共 53,304 个序列化对象，包括 856 个特效包所属对象、19 个场景包、24 个模型包、2 个字体包、5 个音频包、5 个视频包等。对象含 GameObject 和 Transform 等，不等于美术件。数据面还有内置 FirstPackage，独立读取。

## 入口与图集

[资源 URL](asset-fgui.csv)与[组件](asset-components.csv)由 62 个图集包和 FirstPackage 实读，bossbattle、font、president 的 FGUI 项表为空，60 个非空包合计 5,641 项，其中图块 4,079、组件 1,445、图集 81、MovieClip 31、字体 5。解析 1,091 个控制器与 189 个转场声明。children 为名称、类型、初始坐标和直接引用，references 含跨包引用、Loader、字体和列表模板，未模拟 gear、曲线、动态换图。Main/MainPage 有 FuncButton_Open、FuncButton_Close、Tabs_In、Tabs_Out 等十个转场，Book/BookMainPage 含 in。Pet 的抽取、派遣、批量升星及分解均有组件。可用资源不证明页面开放。LuckyWheelMainCom、MagicGranPrizePage、MagicTipsPreviewPage、PushGiftHeroCom 各一个内部链接未命中，实施前核套包与动态赋值。

[逐字段引用](asset-config-links.csv)扫描原表所有以 ui:// 起始的值。38,360 次中 1,051 次未直接命中，去重 126 个字符串。tbtask 占 889 次，单个 Common/shichao_icon_01 就有 840 次。需追 UI 实际读取、默认图和别名，不能把全表未命中计作主线阻断。tbheropool 1 的 RadioGacha/cyx_title_01 无同名包。tbconversation 3030001、3033001 的 Guide/hub_bg_29、30 在当前包内确无项，印证 tools/task-dialogue-guide-foundation/DEFERRED.md；若相关流程启用需补原件或明确产品决定。

## Unity 绑定与铺量

[Unity 文件](asset-unity.csv)覆盖 Assets/Data、Shaders、Scenes、TextMesh Pro、Plugins/Spine 下有 meta GUID 的非代码文件，含插件资源与文档。7,611 文件，6,102 有其他范围内 YAML GUID 引用，4,807 被现有 StreamingAssets 清单列出，2,623 有初始提取哈希、Spine 原包文本载荷或主场景登记路径同哈希线索。origin 中“索引”仅为历史登记路径对应现文件的哈希，不能证明当前文件和原物一致。noInbound 含动态加载、根预制和配置，不能判废弃。清单不证明当前版本运行。

- [Spine 骨架](asset-spines.csv)在 340 包中筛出 337 个非图集 TextAsset 候选，另三包是 all_bahe_hero_head、attrbar、common。221 个 SHA256 与 Unity 的 251 份 .skel.bytes 去重后相同。hero_ 为 57/57，moster_ 为 137/166，pet_ 为 0/23，npc_ 为 12/21。宠物缺整套接入，怪物按后续实际关卡关联补，不以差额认定全需。骨架命中不代表贴图、挂点、技能事件齐全。
- 原包 AudioClip 为 4 首音乐和 73 个音效。Unity 范围仅 5 份 WAV，见 Opening、Shop、Tower、Home、Battle，需核战斗、主城循环、设置及音效事件，不能直接减出缺失曲数。原包 165 个 Shader 对本地 70 个 shader 文件，含插件和共用实现。单看数量不能判断兼容。
- 历史证据按实际场景复用。tools/mainline-chapters-27-40/battle/README.md 的 81 场、10 间地图与 112 个文件哈希属于静态回读；tools/manor-mystic-realm/TABLES.md 的 2,800 怪物引用、126 表现和 31 效果同理。运行范围查 tools/mainline-chapters-27-40/R5.md、tools/arena-system/FINAL-REVIEW.md 及本次历史工单索引。没有给未逐件核验的资产签运行通过。

## 复现

在产品目录使用 pwsh 7、Python 3、UnityPy、rg 及项目 Node 环境。保留本机 cache106 与 catalog.txt，按序执行。脚本不下载、不解包落地、不写数据库。若本机包缓存不全，应保留原结果另定版本后重算。

~~~powershell
node tools/resource-db.mjs --check
node tools/full-game-gap-audit/asset-index.mjs
python -B -X utf8 tools/full-game-gap-audit/asset_sources.py
python -B -X utf8 tools/full-game-gap-audit/asset_unity.py
python -B -X utf8 tools/full-game-gap-audit/asset_report.py
~~~


## 后续战斗交叉核实

先运行 chapters.py 和 asset_unity.py，再运行 `python -B -X utf8 tools/full-game-gap-audit/asset_chapter_link.py`。[模型对照](asset-battle-models.csv)将 chapter-battles.csv 的 682 条固定和 198 条随机配置按模型目录去重为 121 种，原包均有，100 种骨架已同哈希导入，21 种尚无同字节证据。675 条固定、0 条随机引用至少一种未匹配模型。这是战斗配置数，不是主线位置数。固定首个未匹配为 106016 的 moster_178_huoyanlingzhu，客户端目录也未命中该名称。106009～106015 仍须补关卡与怪物身份映射，不能因骨架相同推断已配置或可通过。主线实际阻断顺序以章节矩阵为准。
