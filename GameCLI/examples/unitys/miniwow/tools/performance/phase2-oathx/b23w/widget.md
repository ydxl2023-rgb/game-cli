# B1 Widget 资源归属与离线验证

本记录覆盖两套正式源码和离线分支验证。真实 Player 的逐键变化、性能、自然回收、画面和登录切换以本轮主报告及对应运行目录为准。离线测试无法确认实际图片是否闪烁，也不能据此认定 100 轮通过。

## 基线和参考实现

两端读取各自 client/LocalPackages 直连的 com.oathx.widget 1.12.0 和 com.oathx.widget.extension 1.14.0。按 development 研究索引执行 index_sources.py，发现 560 项漂移，涉及 UILoader、UIResourceManager 和元数据编辑代码，未重写索引。以现场方法和改前镜像为准。两端均已有并发合并、会话隔离和预热幂等改动，保留这些工作。逐文件前后 SHA-256 和增删行在 [widget_files.csv](widget_files.csv)，由 widget_inventory.py 对本批镜像生成。两端各 8 个框架文件，另有 Miniwow 6 个调用文件。

从 WidgetGenerator 生成的 Set(index) 到 UIWidget.Ref、DelayInitialize、MetadataSyncFactory 同步器，再沿 Unref、ReleaseBinding 和 UnSync 逆查。原同步器能够阻止旧回调绘图，成功加载增加的计数却没有随取消和解绑归还。原 Unload(Object) 无法由对象短名还原目录、扩展名及别名。再查 UISystem 的泛型及 Type 重载、loadingMap、实例创建、激活、关闭动画和缓存移除，发现原异步页面没有记录模板取得凭据。Miniwow 保留空 Sprite 初载的可见性控制，development 保留自身显示方式、日志和列表几何设置。两端统一实例失败处理与失效回调检查。未修改生成器、第三方滚动库、资源文件或 Bundle 策略。

## 取得及归还规则

|入口|合法持有者|结束或失败|
|---|---|---|
|PreloadAsync、空回调 LoadAsync|完整地址只保留 1 份预热。带通知的预热观察者借用结果|普通释放保护预热下限，会话退出清缓存。失败可重试|
|普通 LoadAsync，泛型及 Type|每个成功消费者 1 份。PendingLoad 分开记录回调及实际 owners，同键共享一次底层加载|失败无新持有。成功后用原地址及回调对象取得 UIAsset，取消或迟到也要归还。回调期间退出阻止继续交付旧会话结果|
|同步 LoadWidget 及直接传入的 Sprite|Resources.Load 路径不增加 UIResourceManager 计数，传入对象由外部持有|页面只销毁自建实例，同步器不归还借用对象|
|SyncSprite、SyncImage、SyncRawImage|每个 Graphic 的当前 Property 管理一份成功取得的 UIAsset，记录 pending 与请求序号|同地址复用。替换成功再归还旧图，失败保留原图并允许重试。空值、解绑、组件销毁与会话退出清理。旧 Property 无权解绑新持有者，A→B→A 的迟到成功仍逐请求归还|
|LoadAsyncWidget 与 OpenWidget|泛型及 Type 共用加载流程。同一在途页面共享等待者集合，成功实例独立持有一份模板，多个页面可共用同一模板|取消使旧集合失效，重开有新集合。创建、绑定、激活失败或异常走清理。已取消等待者不再收到成功，首个回调关页后其余等待者无法取得已关闭的页面|
|非缓存页、缓存页、子页面|非缓存页到最终关闭为止。缓存页隐藏仍持有模板与绑定，再显示不重复取得|FinalizeCloseWidget、最终逐出、父对象销毁或 Clearup 回收实例对应凭据。延迟关闭检查代次。非栈顶页面也移出。Unity 2022.2 起使用 destroyCancellationToken 兜底，较旧版本仍需显式解绑与正常关闭|
|普通 ScrollRect 及 FancyGrid|普通列表仅跟踪自己创建的行，按模型绑定。FancyGrid 可视单元格持有模型|换源、解绑时移除集合与点击订阅，释放旧行。已初始化的网格清空分组源，隐藏整组或缩短末组时归还单元格绑定。UIWidget.OnDestroy 兜底|
|Miniwow 动态资源|WidgetSpritePath 预热完成仅通知。UIManorCampaign 记录动态图。ShopSystem 持有市场列表。HomeRewardView 按奖励批次记录。HomeEquipmentPurchaseView 按税收图标记录，HomeTaxRuntime 交付|关闭、清空或取消阶段各归还本次成功取得的凭据。过期回调当场归还。未改业务数值和存档协议|
|XRes、XBundle 和 Unity 原生资源|UIAsset 是 UI 层缓存项，实例、场景、其他入口和依赖可能仍引用同一原生对象|Release 核对缓存项身份和下限，零时移除 UI 缓存强引用。未对模板、共享贴图或 Bundle 强制卸载，物理回收时间由原有资源链与 Unity 决定|

地址沿用各端加载规则，Miniwow 使用 ToLowerInvariant，development 使用 ToLower。保留目录和扩展名，不合并不同拼写的后缀，不自行解读图集或子资源。Sprite 与 Texture 沿用缓存类型检查，不兼容请求不取得引用。每个合法地址独立核算。保留 Unload(Object) 签名，默认缓存只有对象唯一匹配时才归还。多地址别名和不能枚举的自定义 UICacher 需要原路径或准确条目。UIAsset 是共享条目，调用方仍须一份取得对应一次归还，不能依靠总数下限抵御另一个消费者误调两次。离线同对象多地址覆盖别名安全，未验证真实图集的所有导入配置。

## 离线结果和边界

[widget-checks.csv](widget-checks.csv) 列出逐项结果及日志摘要。原始记录在本机本目录 raw 下。两套脚本均载入当次实际源码，使用 audit22/widget-test 的加载器与 Unity 替身，运行时启用 UNITY_2022_2_OR_NEWER。

|验证|Miniwow|development|证据|
|---|---|---|---|
|资源管理和三个图片同步器，含原 9 项预热复验、1000 次热预热、两个消费者 3→2→1、乱序、销毁和跨会话|33/33|33/33|widget_tests.py、widget-tests1.log|
|UISystem 关闭重开、等待者、共享模板、缓存、父对象、创建及激活失败、迟到和退出|21/21|21/21|widget_pages.py、widget-pages3.log|
|Unity 2022.3.61f1 Roslyn，Widget 与 Extension|2/2|2/2|widget_compile.py、widget3.log。两端均有原 FancyGridScrollViewCell.mathType 的 CS0414|
|GameCLI 手写代码检查|通过|未运行|widget-code.json。widget-architecture.json 保留与第一阶段基线同文件、规则及行号的 11 项问题|

页面测试前两次先补齐替身，再修正把派生缓存页识别为基类的断言，原日志 widget-pages1.log 和 widget-pages2.log 留档。第三次页面测试的 UISystem 哈希与清单一致。图片测试后补充列表生命周期，重新抽取的三类同步器测试程序 SHA-256 与日志一致，UIResourceManager 后续差异仅一处换行，复原该换行后两端哈希均与测试日志一致。最终两端完整包另行编译通过。列表复用、实际 Unity 延迟销毁和外部组件的动态表现仍需 Player 验证。22 个文件执行 git diff --check 无空白错误，有 Git 行尾转换提示。

widget_probe.inc 供隔离 Player 注入，配合 widget.tsv、widgeterror.tsv。首次固定等待的 cancel-reopen-two-waiters 检查仍在加载时即取样，结果为 FAIL。已改为按回调及 pending 有界等待，记录耗时和各分支。首次异常场景虽三个断言成功，结束时仍有 132 个在途请求，不能当作稳定样本。最终结论须使用重新构建后实际结果。

## 复验与回退

从仓库根目录可分别用 python 执行本目录 widget_tests.py、widget_pages.py。widget_compile.py 参数依次为隔离客户端目录、Unity Editor/Data 目录、新的输出子目录名。运行需要已有 Bee 响应文件。避免与性能采样并发。

如需单独撤回 B1，先按 widget_files.csv 核对当前文件和 after 哈希。Miniwow 用 raw/mirror/project，development 用 raw/mirror/maintenance，按相对路径核对 before 后逐文件恢复。已发生其他修改的文件需合并保留后续工作。应用端和框架端依赖新增的条目及预热接口，须一起回退后再编译。未执行回退。

## 独立复核修订

退出时 UIResourceManager.Shutdown 直接调用 ImageBinding.Clear()，不再依赖已注册的 SyncSprite 类型。保留 SyncSprite.ClearPending 公开入口。即使应用注销或覆盖同步器，仍会撤销当前会话的绑定和销毁监听。页面替身独立补齐该内部接口，图片测试使用真实实现。审查后重跑日志以 raw 下 exit 前缀为准。

底层 LoadAsyncWidget 允许直接取得尚未 Open 的实例。非缓存直载成功后尚未进入 currents，调用者应按实例关闭或按父级生命周期销毁，按类型关闭只搜索已打开或缓存的页面。保留现有契约，避免按类型猜测并销毁其他调用者的实例。产品使用 OpenWidget。未在产品复现 VList.Set 的 Modify 后再移除旧行的处理缺口，此类用法不计入覆盖。

## 最终产品补丁

[首次动态审片](visual-game.md) 在 J 系列对应的 VB 录像中发现滚动、筛选时个别头像短暂为空，回登录还出现一帧纯背景。原有同步器在回收时已经归还成功取得的引用。重新显示同一图仍可能等待新的异步加载。不能靠取消归还来掩盖这个窗口。

- UIBattleDeployment.Bind 为本次名单建独立字典。Refresh 首次填行时 HoldCardAsset 按完整路径、不区分大小写去重，每个地址至多一份额外持有。可见卡片仍有自己的引用。筛选不会清掉名单。Unref 只接受当前模型，逐一归还后撤销字典。加载失败去掉占位，迟到结果按字典实例识别，立即归还。没有把布阵页面改为常驻。
- LoginSystem 只在成功取得登录实例后预热该页模板。创建或激活失败回调先判空。页面关闭时原实例及其模板持有照常释放，另留一份会话预热，直到管理器关闭。比首版闭页样本多一个明确的 GameObject 键。回登录期间不能据此推断全部物理对象都已回收。
- [初版文件表](widget_files.csv) 只统计首轮双端 16 个框架文件与 6 个产品调用文件。[最终清单](sources.csv) 的 B1 另含上述两个文件。回退使用最终补丁。独立审片和闭页复验以批次首页为准。

## G6 首次绑定

首次路径请求只在 Miniwow 的 SyncSprite 管理可见性时清掉预制体预览图，之后再走原有等待和显示逻辑。借用 Sprite、已绑定替换、SyncImage 和 RawImage 行为不变。development 原始路径不管理可见性，继续沿用该端约定。最后一次双端同步器测试各通过 34 项，含新增首次显示用例。原 widget-checks.csv 对应本次更正之前的同步器及页面用例。以 sources.csv 对应的补丁为回退依据。
