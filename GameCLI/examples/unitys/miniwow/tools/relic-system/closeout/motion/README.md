# MW-079 探索与图鉴动态对照

2026-12-30，开发自测。入口、抽取和图鉴对照表依据修补前样本。修后核查单列于文末。本次不替代独立验收。

## 样本与读法

从 examples/unitys/miniwow 执行 `python -B tools/relic-system/closeout/motion/motion.py`。已用 analyze-video 的 deep、ui-motion 全片扫描 31 段录像，逐张查看 34 张时间轴聚合图和 12 张局部聚合图。覆盖 14395 个录制帧，观察采用抽样，未逐帧人工判图。扫描只读取已有本地窗口录像。原版依据是提供的代码、FGUI 数据、视频与 Spine 素材，未取得原版游戏同操作录屏，无法给出两端同帧像素误差。

- [recordings.csv](recordings.csv) 逐段列出路径、帧数、最后一帧 PTS 及 SHA256，已对照录制 manifest 和两份时间戳行数。六位目录名为录制开始时间，每个目录含扫描索引、聚合图及同名时间文本。
- [events.csv](events.csv) 收录 162 条事件。普通按钮只统计完整点击，手势保留每步。以事件 UTC 减去录制 inputStartUnix 估算相对秒数，未补偿系统调度、显示刷新与编码偏移。下文秒数均相对于各自影片。时间范围表示可见样本，不代表动画源码时长。
- [keys.csv](keys.csv) 从 [原始组件解码](../../art/source.json) 逐项整理 13 个过渡、92 项动作，含位置、缩放、透明度、旋转、嵌套播放、起点及终点。原始自定义曲线保留在 source.json。控制器页与显隐条件另外核对，未把未触发的轨迹计作播放。
- 原版代码根为 research/code-study/managed/decompiled/HotUpdate/Zombie，本地页面根为 client/Assets/Scripts/Systems/Manor/UI。原始界面资源及素材提取见 [美术说明](../../art/README.md)。录像中的库存、点击命中与持有关系交叉参照 [收尾自测](../README.md)、[资源实测](../resources/README.md) 和 [早期账本](../../WINDOW-REVIEW.md)。

## 入口、地图和概率

| 原版触发及时间 | 本地机制 | 实录观察与差异 |
|---|---|---|
| 府邸 1024 入口，63213 已领并满足日期 | UIStatue → ManorSystem.OpenRelicAlbum。普通入口自动打开探索，引导进入图鉴等待搜索 | 133519 在 2.628 点锁定入口、7.322 点任务，[7.394～7.881](133519/event-atlas-0007200-0008700ms.jpg) 依次暗底、卷轴、标题、图标。133532 在 4.514 关闭说明、5.931 打开府邸、7.339 点藏品后进入探索。样本为第 17 天，未证明第 2 天自然开放 |
| 引导按主城、府邸、搜索、Map0、单抽的顺序 | 真实按钮与 Guide 遮罩。UIRelicExploreView 原类无实现，本地由 DrawCom 处理抽取 | [135106](135106/timeline-atlas-01.jpg) 5.227、6.617、8.044、9.458、10.891 依次命中。guide.json 的 395 帧手势坐标与目标重合，约 0.2 秒放行，见 replay_more.guide。引导打开独立地图，非普通抽取页 |
| UIRelicMapView.SetMap 依据解锁条件选择 MapCom.Open。Open=0 时 Icon、n10、n12 灰度，名称彩色，四项透明度均 0.7，点击父地图可提示条件 | 修前仅切换 n7 锁定文字与 n11 光圈。补丁补回灰度和透明度，锁定子图不拦截输入 | [135106 8.137～9.372](135106/event-atlas-0008000-0010100ms.jpg) 第二地图仍带颜色。9.509 已进入第一池。135141 在 22.738 关闭探索窗、24.172 点 Map1，仍留在地图，27.384 点标题说明打开帮助。135224 在 17.059、18.491、19.931 分层退回。第二池开放后的恢复待复录 |
| UIRelicCatalogueView.OnShow、UIRelicDrawCom.InitBGAnim 先启动 Spine 的 in 再循环 idle。父 in 及 t0 暂停 1 秒，随后 0.2 秒播放可见地图 in | UIRelicDraw.Enter、SampleEntrance 使用 unscaledTime。首次启用时关闭点击，1.2 秒放行。FGUI 按 24 帧/秒换算，主体 6 帧渐显，单抽十连 0.5→1，概率 0→0.8，条带 9 帧，标题第 3～9 帧，页签和底边 5 帧弹出，关闭按钮第 2～7 帧 | [135312 8～10.6](135312/event-atlas-0008000-0010600ms.jpg) 8.127 点藏品，8.341 已见暗色窗景，9.023 仍以背景为主，9.194 底栏出现，9.364 操作区可见，9.535 标题及标记已现。133532 7.339 点藏品、约 8.4～8.9 操作区出现。支持先后顺序，聚合帧精度不足以验证单帧曲线 |
| RelicSmallMapCell.in，n4 从 −38 落下，0→−2°→0，标题第 5～9 帧、选中光圈第 6～9 帧。未开放地图由 DrawCom.Refresh 隐藏 | DrawEntrance 读取 customEase，SampleEntrance 变换 Unity 纵轴和角度，最多 1.575 秒落位。普通地图仅展示开放项，锁图 n7 由条件隐藏 | 135312 约 9.706 后稳定。原版父标题 n1、n2、btnInfo 位于探索层后面，本地探索层仅实现可见标题及概率入口；未独立还原被遮挡的轨迹 |
| OnTabChanged 回探索仅 Refresh，SyncMapSelection 同步条带和标记 | UIRelicAlbum.explorationPool 保存当前页签池，重开 Draw 播 idle | [133727 36.650～37.558](133727/event-atlas-0036650-0037600ms.jpg) 36.786 点 Tab0，36.892 已出现完整探索页，无首进入场等待。本次仅第一池，不能证明第二池来回切换 |
| UIRelicPreviewView.OnShow 按品质、卡片、材料展示，infoBtn 打开说明。SetCell1 投影未持有碎片或已持有星级 | ShowPreview 使用精确联合概率和整池 10002 归一，区别于原客户端按每万值和子权重直接显示。材质按 SmallIcon。Map 标题帮助与预览帮助分开 | 133727 38.295 点 PreviewClick，38.4 样本进入列表。[133839](133839/timeline-atlas-01.jpg) 3.843、5.408 两次实际拖动，观察到品质变化并滚至材料，22.703 点说明。未持有卡图灰度问题另见 album 分工。短帮助文本未覆盖超长滚动 |

## 抽取、影片及结果

| 原版触发及时间 | 本地机制 | 实录观察与差异 |
|---|---|---|
| DrawCom.OnClickDraw 免费仅单抽，库存不足直接提示，未勾跳过时播放全屏短片，回调后请求 | OnRelicDraw 起播前检查价格，Prepare 后绑定 texture，loopPointReached 再校验版本和库存并提交。错误中止，关闭解绑。播放中再次触摸由影片拦截 | [134103](134103/timeline-atlas-01.jpg) 2.638 首抽，2.704 和 2.770 均命中 Video 并拒绝，约 2.7～6.7 经暗场、室内、门外山景，再进入结果。135312 的 cache-7 确认 isPrepared、isPlaying、bound 都为真。中断后未扣费见 133951、134038 的外部账本验证，未模拟真实崩溃 |
| 跳过选项由 JumpDrawAnim 保存。ForceEndBtn 把后续 rollOnceTime 置 0，已排定项保留原延迟 | 村庄保存跳过状态，切换后免影片，结果层 fast 只改变后续队列等待，不绕过新藏品确认 | [134915 5.450～6.508](134915/event-atlas-0005450-0006550ms.jpg) 2.617 勾跳过，5.816 十连，5.883 和 5.949 命中 ForceEndBtn，5.873 可见首项，6.085 已进入整件确认，6.438 标题稳定。券 11→1，累计 10→20；只产生一批 |
| RollView.ShowAnimation 每项间隔 0.2 秒。CommonItem.anim 每段约 0.133 秒，宽 0.56→1.35→0.9→1，数量横移 112→163→134→140 | Reveal 逐件启用，ItemEntry 与下一项并行。整件使用单独藏品图，数量和标签仅用于物品，重复整件转碎片 | [135312 14.300～16.458](135312/event-atlas-0014300-0016500ms.jpg) 14.876 仍为影片尾，15.019 首格，15.163、15.307、15.595、15.739、16.027 陆续增加，16.171 整件弹层。符合逐个揭示与动画重叠，不能由画面采样反推出每项精确等待值 |
| UIRelicRollReward.ShowRelicEffect 品质对应背光 3、1、2，UINewRelicView 阻塞后续展示，点背景发 CheckNewRelicFinish | 每格三个品质特效，整件按定义选取，显示名称、初始属性、品质底图。确认后继续，一次只显示一个新藏品层 | [135349 2.500～4.158](135349/event-atlas-0002500-0004200ms.jpg) 2.633 点背景，2.721 恢复格子，3.606 又弹出一件。6.149 再确认，10.883 关闭结果，14.109 关闭探索。cache-4 有 2 个活动特效，cache-9 无特效、相机或目标残留。未分别拍到三种品质的完整循环 |
| UIView.OnShow 播 in，RelicRollPage.n9、NewRelicPage.n19、RelicUpStarOnePage.n1、RelicUpStarPage.n11 均嵌套 RewardPanel.in | RewardBanner 与 Promotion 先等背景捕获完成。横幅第 0～7 帧 0.1→1，底图 2～8 帧渐显，标题 5～10 帧跳动渐显、5～13 帧回弹缩放，总长约 0.542 秒 | 134915 6.085～6.508 可见横幅、底图、标题顺序。[135513 7.2～8.2](135513/event-atlas-0007200-0008200ms.jpg) 7.278 点升星，7.392 已见暗底卡片，约 7.519 横条、7.711 标题、7.903 稳定。截图准备会额外引入渲染帧延迟 |
| 结果结束开放再次单抽和十连，直接请求，不重播视频。点空白关闭 | 仅在按钮恢复后确认上批，重新报价再执行。原作检查队列数，本地在最后一次回调后才放行，防止提前结束 | [124012](124012/timeline-atlas-01.jpg) 2.629 结果页点 TenExploreBtn，2.8 回底层，3.0 已见下一批，未出现长过场。[124230](124230/timeline-atlas-01.jpg) 重启 6.003 进藏品后再现待确认批次，12.416、13.927 确认整件。[124258](124258/timeline-atlas-01.jpg) 2.618 清结果，5.907 可进入概率。重启收据为本地事务扩展 |
| UIUtils.Tips → UITipsBar.SetContent 播嵌套 TipsBar.in，3 帧进入、41～48 帧退出。外层 TipsBarCom.in 无自动播放 | ArenaNotice.Animate 使用 24 帧二次缓动，底条最高透明度 0.7，2 秒结束。未重复叠加外层轨迹 | [124639](124639/timeline-atlas-01.jpg) 5.623 单抽、8.644 十连时均为零券，提示出现再回落，未开结果、未改账。仅证明两次不足处理，未量测每帧透明度 |

## 图鉴、套装和养成

| 原作机制 | 当前对应及实录 |
|---|---|
| CatalogueView.SelectPack、FilterRelics、RefreshRelics 和 UIRelicGroup.Fold。首次选已拥有，品级降序，可切全部、可合成或升星 | UIRelicAlbum 切换筛选和列表状态。[133649](133649/timeline-atlas-01.jpg) 4.548 点图鉴、5.957 切可升星、7.391 选卡转详情。该档由辅助碎片完成首次合成，133705 账本显示 30 碎片用尽，30003 零级零星、累计抽数为零。未单独实录所有组的折叠恢复与无可选项状态 |
| UIRelicSetCom、SetDetail、SetUnlockDesc 与 SetCell1/2 投影持有、星级和套装效果 | [133727 上段](133727/timeline-atlas-01.jpg) 16.814 关闭详情、18.231 切套装、19.650 打开说明。[下段](133727/timeline-atlas-02.jpg) 35.316 退回列表。未覆盖所有套装达标、降级和每个选项的手势 |
| UIRelicDetailView.OnRenderStarItem 和 SetCell1.OnRenderStar 只切 light 控制页。HeroStar.anim 的 0.5 秒往复缩放为非自动轨迹 | UIRelicAlbumSlot 直接切亮星，未额外循环。134737 5.762 点共鸣，5.8 后操作区切到满级，按钮隐藏，20011 从 29 升至 30。实测使用辅助材料。未将未触发的 HeroStar 动画计为缺失 |
| UIRelicResetLevelTipView.OnClickOkBtn 和 RefreshCoolDown 检查余额，剩余时间结束后启用确认 | UIRelicAlbum.Exchange.Cooldown 每秒按 UTC 截止时间更新。[134754](134754/timeline-atlas-01.jpg) 2.621 打开重置、18.238 取消，原账不变。[124524](124524/timeline-atlas-01.jpg) 2.622 取消、5.745 再打开、7.242 确认，早期账本扣 100 钻返还 50 石。未连续观察整个冷却到零 |
| 单件与批量升星分别走两个奖励页，继续沿用 RewardPanel.in | [135513](135513/timeline-atlas-01.jpg) 7.278、10.194、13.062 三次单件升星，每次单独确认。[124817](124817/timeline-atlas-01.jpg) 5.311 切可升星、6.680 点批量，约 6.8 起同时展示三项，7.611 已稳定。两段分别使用补充材料，不能推证自然经济 |
| ConvertView.OnShow 筛满星有余量的同品质来源并按持有数降序。原版 onChangedEnd 做取整和需求上限 | UIRelicAlbumSource.onValueChanged 拖动时即时刷新，使用 SetValueWithoutNotify 避免递归，两端订阅点有差异，未找到原 GSlider 实现来确认派发时点。135513 15.966 点消耗品、17.416 进入转换、20.608～20.787 起手加 10 次移动。数量 25/33，需求 25/97。135734 16.959 关闭，物品、收据、任务未变。本段只验证取消；实际确认需另对账 |

## 源码修补及复查

1. 公共 Oathx 开发规范与 development 源码索引复查结果 stale，未刷新基线。参考 UIShopTab 的序列化元数据和当前 MiniwowArenaSetup.Build、Add、At、Label、Click、WidgetMetadataPrefabGenerator.Generate。沿用编辑器生成和 Widget 内刷新，不新增运行时查找。灰度按 MiniwowRecruitCompletionSetup 及 UIRecruitCall.freeRefreshSurface 的既有 ExploreLevelGrayscale.mat 切换。此材质由 miniwow_ui_rewards 提供，之前无该引用的 Android 包报告仅代表修前分组。
2. 修复已合入 UIRelicDraw.cs 与 MiniwowArenaSetup.RelicDraw.cs。除了恢复锁定地图三图和名称的四项状态，独立引导地图隐藏普通探索的 Spine，避免隐藏背景继续运算。结果页过早关闭时 StopAllCoroutines 可能打断尚未完成的地图入场，HideRewards 现将普通页精确采样到 0.575 秒末键。未声称重现该极短窗口。
3. 离线用编辑器的 1300b0aE.dag 编译参数分别编译 runtime 与 editor。均成功，[4 条既有警告](compile.log) 位于未修改文件。[二进制路径与 SHA256](compile.json) 已记档，清理本次临时 dll、pdb 和响应文件共 7287589 字节，保留原日志。正式源码与暂存源码按行比较相同。正式生成和 Unity 运行由主会话调度。

### 修后锁定地图

运行 python -B tools/relic-system/closeout/motion/postfix.py，见 [postfix.log](postfix.log)。真实 prefab 含 8 个不同且非空的地图图层引用，材质 GUID 对应 ExploreLevelGrayscale.mat。

- [修前 135106](135106/event-atlas-0008000-0010100ms.jpg) 下方第二地图为彩色。[修后 152550](152550/event-atlas-0012300-0014200ms.jpg) 在 12.486 进入地图，12.548～13.911 第一地图仍彩色，第二地图已灰，未发现普通探索背景透出。点击第一地图，14.034 已见弹窗。15.360 点单抽，[19.6 起](152550/timeline-atlas-01.jpg) 由影片切回结果。材质透明度 0.7 来源于选中分支和原始 gear，未从压缩视频反算。
- 修后引导五段 87、80、80、79、81 帧，共 407 帧。目标、手指位置、遮罩先阻止再放行、各步唯一操作已核对。Map0 开启时子图标可触，物理命中 Icon，实际事件由 Map0 处理，符合原始触摸配置。其他四步直接命中目标。
- [152637](152637/timeline-atlas-01.jpg) 2.646 确认整件，4.112 确认结果，7.391 返回地图。[8.840 点第二地图](152637/event-atlas-0008600-0011000ms.jpg)，命中和处理者均为 Map1，提示约 8.914～10.644 可见，10.801 消失。ledger-2 和 ledger-5 的物品、抽取、收据、试炼和每日相同。该段仅证明锁态和拒绝路径。


### 隔离日期补样

日期条件来自 [隔离准备](../time_stage.py) 及同批 day1、day2 样本，均非自然等待。python -B tools/relic-system/closeout/replay_time.py 在本次复核中通过两个分支。录制时间和游戏服龄单独记录。

- [152235](152235/timeline-atlas-01.jpg) 第 1 天，16.519 点藏品未开放，19.388 点任务领取，保留延后开放标识。第 2 天 [152459](152459/event-atlas-0003800-0004700ms.jpg) 3.914 显示主城，3.972 卷轴、4.086 标题、4.315 图标、4.658 操作提示。152518 在 2.627 关闭，5.881 经府邸重开，7.317 进入探索。修后 152550、152637 的引导及锁态也来自这一隔离路径。
- 修前第 22 天 [152007](152007/timeline-atlas-01.jpg) 4.079 点藏品，约 5.4 起可见两个入口。[152028](152028/event-atlas-0005620-0007800ms.jpg) 2.624 选择 MapButton1，第 5.763 秒右项高亮，5.815 选 MapButton0、5.905 左项高亮，7.268 回 MapButton1、7.331 右项高亮，地图标记与条带联动。8.683 首抽后播放影片，约 13.128 展示结果。账本 poolId=2，免费，余 11 券。[152051](152051/timeline-atlas-01.jpg) 2.632 确认，5.777 点十连，约 9.7 出首项，10.5 前进入新藏品确认，15.109 点背景后继续。账本 poolId=2，十项花费 10 券，剩 1 券。这组不覆盖修后第二池或自然跨日。
