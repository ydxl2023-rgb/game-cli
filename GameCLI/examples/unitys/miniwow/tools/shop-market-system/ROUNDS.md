# MW-075 执行记录

## 2026-12-14 用户收敛：资源准备后停止

本会话读取完整请求后，用户明确要求先准备缺失资源，并在资源准备完成后停止。交付见[RESOURCE-DELIVERY.md](RESOURCE-DELIVERY.md)。仅新增资源与编辑器导入工具，未实施业务、改源Excel/页面绑定、运行用户档或启动正式系统验收。正式轮次仍0/3，不以资源检查签MW-075 done。

资源原生preview→apply→只读inspect在03:15—03:18 UTC进行（北京时间11:15—11:18，CLI精确时刻见原始结果）；前置阅读和资源研究未统一启动计时，不补造总耗时。首次apply保存后报告Vector4序列化异常，已保留原失败并修复报告标量，随后只读inspect通过；补核实例覆盖增加4项复用引用。没有正式业务预检、工具链整链或MP4，不把它们记为通过。原片/恢复耗时均不适用（全程Stopped）。

后续独立只读资源复核发现ComboBox dropdown遗漏及gearCount原始证据解析错误，集中补齐2组件、2图引用（1张新增/1张复用）并修正记录；追加资源导入后完整读回通过。最终151图片引用/50组件/4粒子4材质4纹理/原点击声，像素与GUID检查通过；344文件代码0error/架构0error、新工具0issue、最终Console error0、Stopped/unpaused。开工时已有用户差异保留，未提交/推送/发布。以下是此前局部检查的历史记录。

正式候选未冻结，正式轮次 0/3。没有独立签字。没有启动 Play Mode、录制或用户存档操作。没有恢复证明。

|范围|结果|
|---|---|
|编译准备|dotnet build --no-restore 缺 Temp/obj 的 project.assets.json。改用当前编辑器 Bee 响应文件，重定向输出至 Library/MW075。|
|隔离检查|首次约 5.8 秒，补测约 5.1 秒（含静态表检查）。pwsh.exe -NoProfile -File tools/shop-market-system/check.ps1 使用 Unity 自带 Roslyn 和 Mono。通过旧 purchases 回读、双字段防重计、缺币、每单上限、到账和旧计数溢出、Never、取消后迟到事件、收据 JSON 往返、北京时间午夜前一 tick 与零点。未调用 HomeVillageEntity.Commit 或启动游戏。编译有既有 RecruitCallingView.light CS0108 警告。|
|静态检查|CodeVerify 343 个代码文件，0 error，10 review 全在未改文件。架构 343 和命名 766 均无问题。输出在 client/Library/MW075 下。|
|未验|完整预检、合法链、保存重启、分辨率与动态 MP4、功能/UI/规范三签均未进行。隔离检查不计正式验收。|

## 恢复开发和工具准备

以下覆盖此前资源阶段的停止位置。UTC 2026-12-14。原始目录均在 client/Library/GameCLI/ShopMarket/runs，编译与隔离检查在 client/Library/MW075。脚本、原始预制、源表和导出结果一并冻结。原来的两项工单保持独立。

|开发阶段|已测耗时|证据、缺陷及处置|
|---|---|---|
|导表与装配|首次导表约 3.2 秒失败，编译单次约 8～14 秒，隔离检查约 5.4 秒|本机 .NET 10，Major 前滚运行项目 .NET 8 导表器。全表安装与复核通过。首次集成发现三个旧调用和旧编辑器探针签名，已接真实参数。7 个 Widget 共 89 项绑定，原生 apply-114147 和更新后 apply-114651。早期离线源码和工具编写没有单独秒表。|
|预检 034304-609270|42.398 秒|真实 6001 两份、60 金币，重启前后草药 55→56，探索事件类型 4 计数 11→12 对应事件 2 产出 1。工具未计后台采集。原片发现右下锚点偏移方向错误。原档双核通过。|
|预检 034513-926375|28.621 秒|首个检查修正后发现飞行中也可采集，提交同帧草药 52→54，落地 55，采集计数 10→11。取消跨帧重复比对，保留成交同帧全部余额、钱款、来源、限购与独立采集守恒。Console 旧域 GC handle 无堆栈，保留原始错误。两份原档精确恢复。|
|修复及预检 034659-725902|两段预检间隔分别约 87 和 77 秒，含诊断、工具与坐标修复和重编。运行 41.774 秒，封片/解码 0.585 秒|通过。购买、落地、关闭、完整重启、切页和取消确认，原 MP4 画面变化，记录真实 PTS 和指针。落地期间采集 1，重启无额外采集。两份镜像完全匹配，无 backup/录制，Stopped、unpaused、Console 0。|

## 正式第 1 轮

03:49:25 UTC 开始，278.746 秒。candidate01.json，10837 项，407523b407a28108d0f9513eacbcf3b0ed736bd5593301c74ed81a9a6df32217，观察器 preview03。前后验证一致。执行 material、gold、bazaar、clock、levels、ticket、whistle、real-window。详见 acceptance 下 CODE01、FUNCTION01、UI01 和 EVIDENCE.md。

- 规范通过。交易 6001 两份、取消、日报、重复提交、409 及重启、集市免费和主动补货、三个自动边界与离线回拨、分档与等级、413 购券搜索、405 哨子招募、关页真实短窗口均留有记录。声明输入见 CONTRACTS。材料组 Console 留 4 条 previous domain invalid GC handle，无栈，后续七组和最终 0。
- 工具失败、业务未验。居民路线无法定位医院独立碰撞体，制作和后续还档核账中断。产品失败。金币说明绑定有值但宽高为 0。证据缺失。过期刷新确认和额度耗尽再点需补。
- 批末至下轮约 130 秒，含归类、修复、编译约 8.4 秒、原生 preview-115501、apply-115505、观察器离线构建与冻结。说明布局改为控制子项宽高，按原医院导航选择 hospitalCollider 和 CalculateHospitalRoute，补正文及滚轮观察、过期和无额度同帧检查。取消、日志及重复提交不重跑。原批次失败记录保留。

## 正式第 2 轮

03:56:14 UTC 开始，87.222 秒。candidate02.json，10837 项，95c013b73dc58c7da1fbbd29e685782ed46c9d1e7d3714042930a2efd7da5a40，观察器 review02。前后验证一致。material、information、refusal。六个预制重新装配，字段与引用独立检查见 CODE02。商店交易逻辑、源表及素材未变，复用首轮其余七组中不涉及说明及拒绝反馈的证据。

- 功能和规范通过。自然购买宁神花 2、小鱼 1、医院制作 1、返回和完整重启均有原始记录。工具末项误断言小鱼不变，执行器返回 1。027 到 028 地区 1 事件 3 从 15 到 16，鱼 53 到 54。FUNCTION02 对全部 18 项库存独立复算，无业务未验项。三个组和最终 Console 均为 0。原档精确恢复。
- 两种说明已可读，原文高度 115 和 191 均小于 885 的视口。过期确认和无额度再点均正确拒绝。但 UI02 原片发现过期后再次确认成功仍显示上一次错误。拒绝片 6.720–6.959 秒可同时看到 0 次和旧反馈。该项产品失败，须清理提示并复验。

## 正式第 3 轮与停止

前一批末至本轮约 122 秒，含独立归类、集中修复、编译约 7.2 秒、规范复核约 8 秒及冻结。ShopSystem.OnRefresh 在广播前提交成功反馈，UIMarketShop.ShowRefreshConfirmation 清除旧反馈。工具核新弹窗、成功即时及 1.2 秒后状态。小鱼复用地区事件核账函数，原 027/028 脱机复算通过，见 client/Library/MW075/fish-review.json。保留原第二轮失败结果。

03:59:44 UTC 开始，25.563 秒。candidate03.json，10837 项，7a13ef20568e2c7eb435a81eb952c389200e1ee373e05adff148658838c031bf，观察器 review03。前后校验一致。仅复验受影响的 refusal。沿用第一轮交易、档位、周期和消费者，第二轮生产、重启、说明、绑定和余额。声明世代跨界，过期拒绝，重新确认，成功清除旧反馈，无额度拒绝，返回和恢复均执行。第三轮原片 238 帧。详见 acceptance/CODE03.md、FUNCTION03.md、UI03.md。

最终 Console 不合格。refusal 业务组已执行，runner 在 finally 核最终 Console 时退出 1。024 和终态是同一组 4 条 previous domain invalid GC handle，非 8 条。CLI 无脚本栈。进程 66688 指向 client/Library/GameCLI/MultiPartyBattle/acceptance/20261213-144432-party-hero-completion-batch/editor-restarted-user-request.log。最近四条同类 native callstack 见 client/Library/MW075/domain-stacks.txt，均有 EnterPlayMode、RestoreSceneBackups、UnityWebRequestAsyncOperation，分别两条经 Coroutine::CleanupCoroutine 和 UploadHandlerRaw 析构。原生记录无请求发起者，不能判定归属。未清 Console，未改验收断言。停止于 3/3。所有运行的保护与媒体索引见 EVIDENCE.md。未操作任务库状态。

## 三轮后的用户决定

2026-12-14 用户确认按[旧域 GC 单项例外](GC-EXCEPTION.md)收口。保留第三轮 runner 退出 1、Console 四条及所有原签字。功能、动态 UI、代码与架构审查通过。未重新进入 Play、补录或修改冻结候选。MW-075 按例外完成，MW-018、MW-038 按[各自定义](DELIVERY.md)核定。不启动下一系统。
