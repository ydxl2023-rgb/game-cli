# Miniwow UI、资源与渲染审计

本报告的页面数量、调用点、纹理设置和依赖图来自工作区文件实测。每帧耗时、显存、实际驻留和泄漏须结合总报告的隔离运行证据。所有源码行以 client 为起点，业务目录简写为 Assets/Scripts/Systems，框架包位于 LocalPackages。工作区基于 af6b07b93，并保留了用户的 Hero、Manor、DailyTask 等修改。未启动个人游戏、操作 Editor、改动项目或重写基线。

**最有区分度的三项验证**是对同一已热页面反复打开时同时跟踪实例数、缓存键数和引用计数总和，在同一每日任务窗口多次刷新后确认单击只处理一次，以及在 Player 打开不同页面后等待超过 60 秒观察依赖包是否回收。三组信号对应不同生命周期。

## 数据来源与边界

- [全页面](pages.csv) 对照 C# 的 Config 字面量、源文件行号、实例缓存策略与对应预制哈希。[预制与场景](prefabs.csv) 覆盖 543 个 prefab 及 App、Home 两个场景，其中 469 个 prefab 位于 Assets/Data/Widgets。共识别 60 个独立配置路径，全部存在且声明 cacheWidget 为 false。部分面板共用同一预制，另有内嵌组件和动态行，不能以 60 代表运行场景数。
- [纹理](textures.csv) 按原图像素排序，含导入参数、原文件大小及 SHA256。[依赖路径](texture-paths.csv) 按每个配置入口与场景展示最多五条通向最大像素纹理的最短 GUID 链，保留每一跳首个引用的行号。只沿 Assets 中的文本序列化 prefab、unity、mat、asset、anim、controller 递归去重，包含未激活、模板及编辑器字段，遗漏程序字符串、二进制依赖和运行时生成物。静态可达数不能转为加载量、常驻量或显存。不同入口间有大量共享。
- [调用点](source-sites.csv) 提供 Assets/Scripts 的逐行正则索引，含实例化、销毁、纹理、文本、监听、布局等。只作定位，命中可能是声明或非 UI 表达式，遗漏绑定生成和多行语句。[汇总](summary.json) 列出分布。[英雄预取](hero-requests.csv) 按源配置及序列化数组复算精确路径集，未计同页其他请求。
- [历史包](old-bundles.csv) 和 [旧包依赖](graph-legacy.json) 来自原工程磁盘中 12 月 16 日 Android 构建遗留文件，包括被 Git 忽略的文件。当前 Editor 使用 Local，不以旧包推断现行 Player。development 的 index_sources.py 返回 stale。核对了 development 的 UIResourceManager.LoadAsync 两个重载、XBundleManager.LoadDependenciesAsync 和 ReleaseBundle，以及目标项目对应方法。目标复用框架的按路径加载与包管理，在 BeginLoad 合并等待者，LoadResource 还观察无回调的协程结束。没有刷新共享哈希。
- 同目录用 PowerShell 7 运行下列命令。scan.py 需要 Python 3.11+、Pillow 以及已导入的 Library/PackageCache 中唯一的 UGUI 和 TMP 版本。可附加不同输出目录保留旧证据。bundles.py 使用本目录的 pages.csv 作为业务路径基准，最后一个参数指定新的输出文件。

~~~powershell
python ./scan.py ./new-run
python ./bundles.py ../../../../client/Assets/Resources/xbundlesheet.bytes ./new-run/legacy.json
python ./bundles.py D:/mwperf22/client/Assets/Resources/xbundlesheet.bytes ./new-run/win.json
~~~

## UI 层级与更新

以下为各文件直接序列化的组件，含禁用节点，未展开嵌套预制。深度从文件内根节点算起。Canvas 为本体数量，零表示通常继承外层 Canvas。Mask 一列依次为 Mask 和 RectMask2D。最后两列为沿 GUID 静态可达的不同文件数。

|入口|GameObject|深度|Canvas|Image|Text|Mask|ContentSizeFitter|SkeletonGraphic|纹理|材质|
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
|UIManorDungeonDialogs|2121|15|0|1050|554|0/60|23|0|1409|929|
|UIManor|1779|10|0|866|354|0/11|9|13|368|23|
|UIArena|1004|11|0|542|204|0/18|7|15|626|382|
|UITower|736|10|0|404|134|0/3|2|15|698|370|
|UIFight|688|5|0|313|181|15/0|0|0|1092|929|
|UIBattleEntry|667|9|0|329|47|0/3|4|223|504|186|
|UIHero|585|12|1|339|123|0/9|8|2|161|71|
|UIBlacksmith|441|9|1|263|94|0/6|6|3|89|12|
|UIManorCampaign|434|9|0|244|73|0/3|2|5|1205|934|
|UIGrowthTrial|391|11|2|210|71|0/6|6|0|80|12|
|UIHome|284|10|0|130|72|0/0|0|1|65|3|
|UIDailyTask|41|5|1|24|12|0/1|1|0|28|0|
|Home.unity|1124|8|5|38|10|0/0|2|0|355|125|

60 个入口合计 13,606 个本地 GameObject、10,222 个 CanvasRenderer、15 个 Canvas、107 个 ScrollRect、22 个 Mask、183 个 RectMask2D、177 个 ContentSizeFitter、10/28/68 个纵向/横向/网格 LayoutGroup。找到 2,830 个 UGUI Text，直接序列化的 TextMeshProUGUI 为 0。脚本明确指定 SyncText 的绑定有 616 处。先查 UGUI TextGenerator、Graphic.Rebuild、布局与图集切换。TMP 包存在不足以证明它是热点。文本同值赋值在 UGUI 1.0.0 Runtime/UI/Core/Text.cs 第 200–221 行有比较，但生成格式化字符串的成本已经发生。WidgetGenerator~/WidgetGenerator/WidgetGenerator.cs 第 448–465 行常规属性对首写及变更值通知，UIWidget.cs 第 418–443 行需区分值类型 Boxed 包装、引用类型与延迟通知。

### 生命周期与引用所有权

1. GamePlugin.cs 第 221–224、450–468 行注入 GameUILoader、UIDefaultCacher。UISystem.cs 第 477–553 行用 loadingMap 限制完成回调所有权，384、431 行 Instantiate。第 1001–1046 行检查代际，非缓存对象 Unref 后 Destroy，缓存对象 Deactive。关闭事件、动画结束、Destroy 真正生效和资源释放是不同时间点。
2. UIWidget.cs 第 118–179、198–220、260–278 行解绑属性事件并执行 UnSync。SyncClick 在 MetadataSyncFactory.cs 第 863–896 行每次 Sync 添加监听，解除时调用 RemoveAllListeners。XEventModule 的注册总数不含 UnityEvent 或 VList 的订阅。不能以模块总数不变断言每个按钮正确。
3. UIResourceManager.cs 第 151–196、238–252 行使用小写地址。首次完成通过 UILoader.cs 第 146–165 行把资源放进 Dictionary<string,UIAsset>，初始 refcount 为 1。并发请求合并后只 Add 一次，已缓存每次 Ref，包括预加载空回调。计数与真实持有人并非一一对应。SyncSprite 第 301–369 行在换图或解绑时撤销 pending 归属并清图，未对应 Unload。SyncImage 等走对象重载，按 obj.name 查找与完整小写地址可能不匹配。字符串重载第 110–118 行减为零后调用 Resources.UnloadAsset，但没有移除字典项。Manor/UI/UIManorCampaign.cs 第 282、400–405 行存在显式卸载，须验证随后重新请求和共享图仍有效。Shutdown 第 93–104 行清理缓存。计数增长和占用增加要分别验证。
4. MetadataSyncFactory.cs 第 1129–1137、1398–1518 行的 VList.Clear 逐条派发移除，SyncScrollRect.Remove 按绑定模型扫描子节点，Unref 后 Destroy，Add 会 Instantiate。UnSync 检查 IWidget，但绑定目标通常是 ScrollRect；containerChange 的匿名订阅需要检查旧容器是否仍有外部根。自成环且整体不可达可被回收。扫描到 78 处显式 SyncScrollRect、13 处 SyncGroup、2 处 SyncFancyView、1 处 SyncFancyGridScrollView。不能按 ScrollRect 总数推断虚拟化覆盖。
5. Editor 的 XRes.cs 第 532–534、583–600 行抓取 StackTrace、通过 AssetDatabase 读资源并等待 WaitForEndOfFrame。XBundleManager.cs 第 185–271 行 BundleAnalysis 把首次路径的调用栈信息存入静态 loadInfos，重复路径仍构造列表。计时包含这个异步等待，Editor 下的开页成本不可直接移植到 Player。运行指标须把采样探针的 FindObjectsOfTypeAll、反射与写文件窗口单独标注。

## 独立 Windows x64 包图与释放路径

[Windows 全量依赖](graph-win.json) 的输入哈希为 6fcb5f0619cd123129769460d3e12cee6ed969d06d4e7afc9bdeb6de1ed4d714。新建 Oathx 包 36 个，8,347 个去重路径。索引声明大小与同目录体系下 StreamingAssets 文件大小全部相符，60 页均被索引。原工作区旧索引有 29 个包，15 个尺寸不符，10 个 Config 页面未登记，当前 .meta 有 33 个页面找不到向上继承的包标签。Android 的 MiniwowAndroidBuildProcessor.cs 第 30–48 行只在 Android 切换配置，GamePlugin.cs 第 310–325 行在非 Editor 遇到 Local 时拒绝启动。隔离构建重新分组并使用 Bundle，原工作区仍保持 Local。文件尺寸一致只证明长度，不能代替校验内容或完整运行。

[直接依赖](direct-win.json) 记录了 36 份 manifest 的 SHA256、185 条直接有向边及 27 对双向边。逐包计算传递闭包，结果与 Oathx 索引的 511 条边全部匹配。BundleBuilderEditor.cs 第 245–278 行调用 GetAllDependencies 后剔除自身。18 包构成一个强连通分量，每个包的依赖列表都含另外 17 包，合计 153 对双向边。

[逐文件引用](cross-guid.csv) 对应 181 条直接包边的可读 GUID 证据。按源文件、目标文件及字段聚合，记录首行与引用次数。其余 4 条以 manifest 为准。重复序列化记录如预制覆盖字段不代表额外加载。

- Login 的 manifest 直接依赖只有 Common。UILogin.prefab 第 105 行起三次引用 Common/Fonts/fangzhenglanting.ttf。Common/Micros/UIBlacksmithHero.prefab 第 297 行反引 Hero/Images/common_icon_10.png，而 Hero/UIHero.prefab 第 145 行又引用该字体。Common/Micros/UIBuildingRepairBubble.prefab 第 377 行引入 Home，Home/UIHome.prefab 第 407 行引用该字体。Common/Micros/UIBlacksmithEntry.prefab 第 822 行还引入 Task/UITaskGuideFinger.prefab。Common 直连 8 个业务包。
- 因此冷加载 Login 时，XBundleManager.cs 第 493–513、522–548 行会请求 Login 及其 18 项已展开依赖。对应文件共 279,290,090 B，不能按此值记读盘量、进程内存或纹理内存。仅从属方式 LoadAssetBundleAsync(bundle, false) 的依赖不会再次登记自己的全部传递依赖。解析包头也不意味着每个资源都已反序列化。
- XApp.cs 第 271、346–349 行推进 XRes，XAppConfigure.asset 第 18 行配置 60 秒。XBundleManager 第 594–620 行对已加载包取新资产时也会重新检查依赖并登记本包名，XBundle.cs 第 41、164–187 行用 HashSet 去重。操作 IncRef 和 DecRef 是短时保护。Unused 还需闲置超过阈值且 refCount 不大于零。ReleaseBundle 第 418–455 行要求反向登记数等于零，实际 Unload(false) 后才移去本包在依赖方的登记。其作用边界是包，不会清除 UIAsset 等对象根。
- [模型](bundles.py) 按指定列表依次请求每个根包的一项未缓存资源，假设成功，无新加载且所有短时引用归零，登记只在卸载时解除。单独 Login 打开 19 包，理论上最终均可卸载。再取 Home 仍可逐步卸载。若自动回收前又从 Hero 取资产，则 Home 和 Hero 已相互登记，对 18 包均有阻挡，闲置再久也不能依靠这条移除路径打破环。这个固定点演算不覆盖加载失败、并发、Shutdown、缓存命中绕开 XRes 或其他外部卸载。只有运行时同时观察到具体登记、无活动引用、阈值已过和阻挡持续，才能签收实机归因。即使固定保留也可能有界，不能直接宣称内存无限增长。

复测直接图、音频与 Spine 的命令如下。trace.py 读取隔离项目构建后的 .manifest、同项目 GUID 与 xbundlesheet，仅向输出目录写报告。

~~~powershell
python ./trace.py D:/mwperf22/client ./new-run
python ./media.py ./new-run
~~~

## 资源与渲染

- Unity 2022.3.61f1。GraphicsSettings.asset 第 29–48 行和 QualitySettings.asset 各档没有自定义管线，使用内置渲染。默认 Standalone 5 Ultra，像素灯 4、阴影 2、MSAA 2、LOD Bias 2、vSyncCount 1。Android 2 Medium 分别为 1、1、0、0.7、1。ProjectSettings.asset 第 45–46、83 行默认 1080×1920、runInBackground 关闭。XApp.cs 第 173 行设置 targetFrameRate 60。实际窗口、刷新率、聚焦、探针后台设置和采样值以运行记录为准，不能从目标值推断实际帧间隔。
- 4,573 个 TextureImporter 均关闭 Read/Write，641 个开启 mipmap，3,528 个 textureType 为 8。DefaultTexturePlatform 的 textureFormat 全为 -1，textureCompression 为 0 的有 2,611 个，为 1 的有 1,962 个。Standalone 与 Android 各有 4,569 条 overridden=0，另 4 个未声明该平台。不能将未生效的平台字段当作生效压缩格式，也不能据此判定 GPU 格式相同。112 张源图至少 1,048,576 像素，其中 84 张默认压缩码为 0。唯一未读取宽高的是 App/ReflectionProbe-0.exr，表中 0 为未知。未发现独立 .spriteatlas 文件，不能排除导入产物图集。
- 原文件 SHA256 相同的纹理有 406 组，多出 688 个路径。例为 Battle/Images/map_1_0.png、Explore/Maps/map_1_0.png、Home/HomeAssets/map.png 和 Home/UIHomeAssets/preview_map.png。重复文件可能有不同 pivot、边框、Sprite、平台参数或发布要求。在运行快照通过实例 ID、引用链和尺寸确认同时存在，方可计算可节省内存。
- [媒体和模型](media.csv) 中 134 个 obj 均关闭 isReadable，meshCompression 为 0。35 个 wav 的 loadType、loadInBackground 均为 0，只有 Scenes/Home/BuildingGrowth/sfx_upgrade.wav 的 preloadAudioData 为 1。两个 mp4 均开启音轨导入。Opening/UI/UIHomeOpening.cs 第 86–94、299–312 行和 Recruit/UI/UIRecruit.cs 第 107–112、162–165、266–269 行解除视频事件并 Stop。此举不能保证预制、视频资产、音频解码缓存随之卸载。
- 资产目录有 1,240 个 mat、72 个 shader、54 个 anim、17 个 controller、4 个 ttf。shader 中有 111 条 shader_feature 和 43 条 shader_feature_local，其他 pragma 分布见 summary.json。源码指令数无法折算构建实际变体。Battle/BattlePassageView.cs 第 120–121、212–214、286–289 行的运行材质有 Close 与 Destroy，Graveyard/HomeGraveyardGhost.cs 第 45、67–69 行替换材质后移除并销毁。不能仅凭名称后缀断定材质泄漏。
- [Spine 层级](spine.csv) 中 296 个 SkeletonGraphic 均来自页面预制。UIBattleEntry 的 223 个在预制默认层级全部非激活，虽都设 updateWhenInvisible=3、freeze=0，也不能视作 223 个同时更新。Spine 的 ISkeletonAnimation.cs 第 31–38 行将 3 定义为 FullUpdate，SkeletonGraphic.cs 第 481–508 行在有效且未冻结时按模式更新网格。运行中须区分停用、被 Canvas 裁剪和屏外但仍激活。BattleMapRosterView.cs 第 140–167 行按实际角色控制显示，BattleMapExplorerView.cs 第 32–44、140–144 行仍按当前片段逐帧求持续时长、选图。不要为测试关闭角色、动画或特效。
- FightRuntime.cs 第 357–374 行按 formation.Count 创建房间、模型数组和相机，BattleLaneView.cs 第 467–471 行每路创建 1080×570、深度参数 16 的 RenderTexture，第 506–510 行还可能调整。BattleLaneEffects.cs 第 547–567 行推进存活效果，BattleEffectView.cs 第 49–63 行按激活状态 Simulate。FightRuntime 第 168–195 行逐路 Close 后异步卸场，BattleLaneView 第 1674–1682 行清理纹理。应分别观察结算、异步卸载完成、主城稳定和 60 秒后四个时点，避免把过渡帧当泄漏。
- ExploreBigMapView.cs 第 201–213、349–354 行及 ExploreEventDetailView.cs 第 288–304、354–359 行有重建和释放。RecruitCallingView.cs 第 207、240、263、465–468、510–535 行操作多张 1080 宽、深度参数 24 的 ARGB32 表面。RecruitWhistleView.cs 第 94、126–134 行操作 768 方形表面，ShopFlight.cs 第 70、96–110 行操作 384 方形表面。按真实分辨率和生命周期量测，不按默认格式推算常驻。
- UIFight.prefab 第 22428–22500 行串联房间，UIManorDungeonDialogs.prefab 第 120816 行和 UIManorCampaign.prefab 第 6711 行又直接引用 UIFight。后者经 map_39.prefab 第 4927 行、技能特效预制第 2312 行和材质第 29 行到达 nova_3x3.png。UIArena 也经 ArenaBattleScene 指向同一图。首次场景加载和页面关闭后优先核对这组共享引用。
- 真实 Overdraw 需在同一帧同一分辨率捕获透明层叠或像素调用，控件数和 Draw Calls 都不能替代。对照主城、UIHome、全屏遮罩、半透明对话框、战斗多相机、招募 RenderTexture，观察 UI 批次断点、纹理/材质身份、裁剪和 Canvas.BuildBatch、Graphic.Rebuild、LayoutRebuilder。GPU 计时不支持或返回零时保留缺测；呈现等待不能直接归因为 GPU。

## 问题与回归条件

优先级用于安排诊断和后续工程顺序。没有从静态证据认定 P0。下表收益写可消除的工作或需验证的预期方向，未测到的字节与耗时不填数。每项先满足合法检查点、原画质、原动画与相同视口及输入，保留冷开与热开两套对照。

|编号和系统|表现、原因及证据|性能影响和后续建议|预计收益、难度和风险|依赖与验收|
|---|---|---|---|---|
|RES-01 P1 发布资源|Windows 的 Login 通过 Common 字体把冷开包集合扩大至 19，业务反向引用形成 18 包强连通分量。上文包图、Common/Micros/UIBlacksmithHero.prefab 第 297 行、XBundleManager 第 441–455 行|首开和闲置回收耦合。先以共用字体单独成叶子包作受控试验，再移除 Common 对业务内容的反向依赖，避免破坏跨包控制器。不要直接强制卸包|若 Login 不再引入其余包，可仅触发 Login 与字体包。对后续主城不保证等量收益。难度高，风险为引用丢失、重载和首次进入主城的成本转移|重建 Windows 包，复核首开到主城总耗时、全部 60 页依赖、动画和资源缺失，记录操作结束后 65/130 秒的包名、反向登记、Ref、峰值和实际载入字节。保留 Android 构建验证，不执行真机|
|RES-02 P1 UI 缓存|非缓存页仍通过 UIDefaultCacher 持有原资产。UIResourceManager 第 110–140、171–194、238–252 行，SyncSprite 第 356 行，UISystem 第 1023 行。缺少可证明一致的成对引用|可能保留已关闭页资源或在字典中留下失效对象。先按路径记录 owner、inflight、hit、release、缓存引用和最后使用时点。明确预取与业务持有，再考虑修正框架|可消除没有持有人的计数及多余常驻，量待测。难度高，风险为随意释放共享图、复用后失图、迟到回调|依赖当前包的成功和失败两种回调。预取、并发、关闭中重开、换图和卸载后再加载逐项检查。30 次后热缓存键数、有效对象与引用应符合逐路径所有权，退出清空|
|UI-01 P1 每日任务|UIDailyTask.cs 第 163–173 行每次 Invalidate 生成捕获 item 的 ScoreClick，预制第 1475 行绑定 SyncClick。DailyTaskSystem 第 105–134、169、236 行能在同一页多次调用，SyncClick 第 873 行追加监听到解绑才清理|同页反复刷新可能累积闭包和点击调用。PreparePreview 第 273 行有门控，不能据此声称重复领奖。建议在 Bind 一次接入，点击读取最新展示 ID|预期同页一个按钮始终一个预览监听。低难度，风险为跨日预览取旧 ID|合法领取、进度变化和跨日分别记录同一实例的运行时 UnityEvent 监听个数及单击回调次数。普通开关 30 次不能代替同页连续刷新。验证奖品、单击和关闭重开|
|UI-02 P2 英雄|UIHero.cs 第 435–444 行每次 Bind 遍历 570 个技能和 15 个序列化输入，去重后 133 条加载调用。详见 hero-requests.csv。UIHero.prefab 第 22877、22895、22901 行|热开也重复遍历和命中缓存。先分离预取请求和资源所有权，按配置生命周期复用路径集，对缺项预取|如果全部已热且仍可用，单次 Bind 最多可省这 133 次预取调用。难度中，风险为详情翻页闪图、退出后复用无效缓存|依赖 RES-02。用同一存档冷开一次再热开 30 次，对照首次翻页图齐、技能滚动、重登及 Bind 分配、请求数和首帧耗时|
|UI-03 P2 庄园计时|UIManor.cs 第 595–599、1168–1171、1212–1236 行，UIManor.Plunder.cs 第 597–631 行。持续移动同时按帧对队列、争夺与预览做秒级格式化|保留位置、动画、可点击到期判定的每帧精度，只对展示整数秒或状态切换做格式化。VisiblePoints 第 247 行通常返回已有集合，访问对手使用捕获谓词，不能视作复制全表|稳定期每标签每秒至多一次新的同类计时字符串。难度中，风险为边界差一秒、换页少刷|活跃任务、保护结束、收回、对手切换、倒计时归零和切后台返回分别核对显示与事务，统计 Duration、Format 频次和业务 GC|
|UI-04 P2 行项目重建|UIDailyTask.cs 第 206–234 行清表重建，VM/VMDailyTask.cs 第 23 行接 SyncScrollRect。MetadataSyncFactory 第 1129、1470、1501–1517 行逐项扫描和销毁。GrowthTrial/UI/UIGrowthTrial.cs 第 657–707 行已有按变更分支|对稳定身份行局部更新，次序或类型变化时才走重建。布阵 VMBattleDeployment.cs 第 51–60 行为虚拟网格，UIBattleDeployment.cs 第 205–239 行筛选仍构造字典排序和投影，须单独测|无变化刷新期望行新增与销毁为零。难度中，风险为排序、点击 ID、滚动复位、旧模型拖挂|逐行记录 Instantiate、Destroy、订阅、筛选排序和点击身份。30 次后对照未领取、已领取、跨期、名单变化和关闭时未完成异步图片|
|UI-05 P2 战斗与庄园副本|UIManorDungeonDialogs.prefab 第 120816 行的 fightTemplate 通向 UIFight。首个预制本体有 2,121 节点，可达 1,409 个纹理路径。FightRuntime 第 357 行按路实例化|在首页、非战斗弹窗、开战、结算和返城逐段查共享引用，确认实际加载后再评估按当前房间按需加载，保留现有 Oathx 路径与首帧表现|有机会缩小首次依赖集合。难度高，风险为战前延迟、乱序回调、重播缺资源|依赖 RES-01/02。区分模板与实例，真实多路、随机事件、回放、中断和重复返城后核对 RenderTexture、Mesh、粒子、材质与相机|
|UI-06 P2 地图和高塔|UIBattleEntry.cs 第 665–675 行逐帧重排，BattleRandomMapCellView.cs 第 121–176 行每点最多考察 (2n+1)² 个边界候选并逐项查重，n 为已占区域数。UITower.cs 第 660–692 行每帧写锚点和面板缩放|仅在输入确实稳定时跳过重复布局。可参考 UIArena.cs 第 883–910 行的安全区判断和 UIFight.cs 第 415–429 行的视口判断。位置和动画变化仍要跟随|稳定时减少 RectTransform 调用，不能推断每次同值写均触发 Canvas 重建。难度中，风险为按钮遮挡和动态追踪滞后|验证 1920/2400 两端高度、滚动、镜头、安全区变化、地图事件密集、奖励与指引重叠及热切换，比较 Layout、BuildBatch 与输入次数|
|UI-07 P3 强制布局|RecruitCallingView 第 236、461 行，UIBattleBuffDetails 第 66–67 行，UIBattleEntry 第 643 行，UIShop 第 228 行，UIMarketShop 第 261 行，UIManorCampaign 第 354 行，UIManorDungeonSelectStage 第 74 行均有强制刷新或立即布局|定位同帧重复调用和读取几何的依赖，只有几何已正确并可共用时才合并。技能浮窗和开场动画保留原始显示时点|预期减少重复同步布局。难度中，风险为首次尺寸错误或点击区域偏移|逐窗口记录冷开、热开和尺寸变化的强制调用次数、LayoutRebuilder、Graphic.Rebuild、Canvas.BuildBatch 及结果截图|
|RES-03 P3 同源纹理|textures.csv 的 406 组 SHA256 重复原图，例见前述四张地图。静态文件重复无法证明运行时冗余|按热场景检查同图多实例，只有导入设置、Sprite 子对象、使用语义一致才考虑复用已有资源与 GUID 迁移|收益上限由同屏且可移除的真实实例决定。难度中，风险为九宫格、图集和跨包依赖变化|依赖重建包图、图片路径发布、主城和地图截图，审查 PC 与 Android 实际导入格式。不通过降低精度或画质换数据|
|RES-04 P3 编辑器测量|XRes.cs 第 532–534、583–600 行及 BundleAnalysis 第 185–271 行产生 Editor 专属栈与统计结构|同一输入分开分析 Editor 首开、热开与 Player，报告抓栈和协程等待。仅在另行授权诊断时比较栈记录开关|提高归因准确度。难度低，风险为把测量变化算成业务收益|保持发布代码不变。按不同路径数对齐抓栈和缓存，在相同焦点、窗口及工具负载下复测|

## 运行验收口径

实际运行轮数和成功率以总报告每一场景的日志为准，此表不授予通过。每个代表页首进后关闭，确认关闭动画、Widget 退出栈和延迟 Destroy 完成，再重复至少 30 个成功周期。区分普通页面、一次性开场、需业务条件的弹窗和战斗。失败、被锁和等待超时另计。建议在第 1、5、10、20、30 个周期及最后操作 65、130 秒后各记录对象、引用、事件、GC、工作集和资源 ID，窗口末尾做一次冷重启对照。快照自身所在帧及紧随的异步回收窗口保留在原始日志，单列其开销。对照期间不强制 GC 或 UnloadUnusedAssets。

热开期间若引用计数上升但键数、对象和驻留稳定，先报告计数语义缺陷。若稳定输入下旧实例仍由更新、订阅、闭包、缓存或依赖根持续持有，重复独立轮次并展示根链后再定性。CPU 线程计时、GPU 时间和实际帧间隔分别报告，不能相加。进程工作集、Unity 已分配、图形驱动、纹理、原生对象和托管量有重叠，不按列相加。
