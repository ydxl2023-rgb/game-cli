# qa1 独立复核 · 活动、地图、主城与资源

2026-12-15。未参与 Q01–07 实现，Q08–10 及零额收款由其他人独立验收。仅本机读取，无 Unity、业务、存档及数据库操作。以下以 miniwow 为根。原作代码均指 research/code-study/managed/decompiled/HotUpdate/Zombie 反编译文本。按项目要求先核静态，再看本轮新片整屏、局部及相邻画面。历史录像问题与前测时点见 [Q0](ISSUES.md)。

## 冻结与资源

- client/Library/GameCLI/Continuous/qa1-core.json SHA256 为 d3f25da5afde2d68c3a84a3b975e193da82e3987c91befdce3d397b9b748e20d，与 qa1.json 一致。独立逐件散列 12,885 个文件，差异 0。对 closeD-core.json 同路径比对改动 19，含 15 个 C# 和 4 个 prefab。Q01–07 仅变更 UIDailyTask、UIGrowthTrialRow、UIHome 三份预制，未变更图像、原动画或配置。Q10 的 UIBlacksmithConfirm 列入总数。
- 复跑 resources.py 的读取和断言，输出改在内存，独立追加 GUID 链与包哈希断言。招募池 41 人，123 份 PNG、骨骼和图集文件与 cache106/selected 来源比对，120 份字节相同，125、129、133 的 atlas.txt 文本按换行标准化后一致。逐人 PNG → Skeleton.mat → Atlas.asset → Skeleton.asset → UIRecruitCall 均能追到 GUID。18 包 582 个 FairyGUI 组件目录，18 个原始 fui.bytes 哈希一致。该检查证明引用存在和来源，不代签每个人物的动作、镜像、头顶、导入参数或实际抽取。
- 首充 e_ui_shouchong_icon_1 与 extracted-resources/assets/data/spines 同目录比对，PNG、skel.bytes、atlas.txt 字节哈希各自相同，前缀 abad698f4af4、d23ff16d663c、7d596eaed917。原 ActivityButton.title 的位置 18,52，48×32，字号 22、白色、黑描边 2。原图集绿头像蓝底同一动画。
- 重新解码原件。Fund/DailyRewardBox pzdz2c 两按钮 284×260，缩放 .25/.30。Activity/TaskCom xgzx19 的 LockBtn 209×111，缩放 .65，gray=true，touchable=true。Level/MapCell h3p949 为 158×248，Button 位于 9,32，140×122，Icon 位于 31,49，93×94 且不可点。Common/BagImgCom 的 expl_button_6 为 82×80。控件数据与视频中的可见边界分别记录。

## 逐项静态核对

|编号|原作、候选与复核边界|
|---|---|
|Q01|DailyTaskSystem.OnClaim 在成功收到奖励后设置 ownsReward，早于 Invalidate 和打开奖励窗。UIDailyTask.cs 105 关闭的是 closeHint 文本，未禁用 dismiss 背景按钮。CloseReward 还原，弹窗加载失败也走此路径。Quality/activity-verify.json 的 hintAfter=true。待核静态截底后有无残字、关闭是否恢复。|
|Q02|原 UIDailyTaskType2View 196–200 各箱单独调 OpenShowRewardListBubble。UIDailyTask 178–195 使用 .375/.45 对应宽度换算，并在回调保留当前 threshold。ShowStage 286 起先走原 PlacePreview，横向给半箭头留边并反移尖角，向下展开用 threshold 下缘和箭头高度计算。仍需看首箱、次箱、边缘与切高重排。|
|Q03|原 UIExtensions.FlyToBag、FlyItemToTarget 取物品中心和原始缩放，0.6 秒，积分终值 .3，其他 0。UIGrowthTrial.Fly 在重排前捕获图框，MoveReward 768 起复制，锚点枢轴归中，从 frame 的世界中心及换算到父级的单位向量求初始缩放。另见原背包 TweenScale(1.1, .1).SetRepeat(2,true)，产品 .4 秒内仅在最初 .2 秒做一次三角脉冲，属于已有不同实现，需另看收尾。|
|Q04|原 UITaskActivityView 722、746 把锁定按钮绑定解释提示。产品 LockBtn=Explain，使用现有灰度材质，activity-verify.json 的 lockAfter=true。要分开检查滚动裁剪、实际未达标和领取态。|
|Q05|原 UIExploreMapView 846–892 以 data.id 区分事件，原点来自 x/y。UIBattleEntry.LateUpdate 590–597 先登记固定引导，再排各事件。BattleRandomMapCellView.Show 与 Select 仍按 eventId，Place 用原点和已占按钮边缘的候选组合。静态风险：若所有候选都失败，distance 仍是无穷大，函数末尾仍提交初始 best，故不能证明极端密集场景无冲突。边界取页面及 LandscapeTop，未额外排除顶部操作区。|
|Q06|HomeEquipmentPurchaseView.PlaceEntry 和 TryPlace 先试带余量区域后试 Screen.safeArea，比较整组可见图形，逐轴和角点尝试，无解返回 false。TryReserveSpeech 限制横向四分之一宽和纵向两倍框高。HomeInnWorldView 197、HomeHospitalWorldView 228 仍用 waiting 判定。无解会暂时不显示，未有公平轮转保证，连续无位时不能凭代码签入口可达、等待全程发言。|
|Q07|MiniwowFirstRechargeEntrySetup 147–179 校验 SkeletonGraphic 唯一、循环、标签同层且排序在图后，Outline 3/-3、黑色、标签不拦输入。Quality/title-verify.json 单一 Entry104Label、宽度 3，符合 1.5 倍换算。仍需闪电亮帧、重入和其他活动移位。|

## 新录像独立结论

在本机按 analyze-video deep / ui-motion 先扫整片，再检查事件聚合、关键原帧及相邻区域。路径从 client/Library/GameCLI/Continuous 起，三片均在各场 recordings-000001/clip-000001/window-video/capture.mp4，SHA256 均逐片重算与 video-index.json 一致。P 为 quality-qa1-payment/20261215-103210-dfa7aa21，A 为 quality-qa1-activity/20261215-103523-7cad3be2，M 为 quality-qa1-map/20261215-103708-abec5241。各片 444×790，默认逻辑 1080×1920。六位小数为对应原帧 PTS，其他为采样点，F 为 actions.jsonl 派发帧，二者不可互换。P 重启视口重连超限，后半登录画面不算重启通过。

|编号|结论|真实点击与相邻画面|
|---|---|---|
|Q01|1920 两次领奖显示通过|P 39.864 领取前，F1573 实领，40.028 遮罩进入，40.553850 卷轴 30、钻石 60，底部仅有一行「点击下方空白区域关闭界面」。F1702 关闭，42.158 恢复每日页。F1779 点首箱，43.942 进入，45.007717 号角与钥匙各 5，同样仅一条关闭提示。F1906 关闭，46.258 恢复原提示。|
|Q02|1920 两箱通过|P F1988 已领首箱预览，48.263274 勾、30、尖角和号角/钥匙各 5 可辨，F2066 关闭。F2083 次箱未达标，49.882701 门槛 60 在尖角之上，号角 10、钥匙 5，框右侧仍留约 12 录像像素。F2160 关预览，F2177 关每日。|
|Q03|原放大与偏心现象未复现，转场可读性仍有保留|A 15.233 登录 1 天 1/1，0/120，绿色领取。F368 实点，16.60–17.40 以 25Hz 看相邻行，17.013993 三件图框与图同心、接近原槽大小，已重排为登录 2 天和 2/120。17.141 缩小飞行，17.386924 袋子和光效仍在，17.801510 退净。最早可见飞图已离原位，无法量化第一逻辑帧的等比值。17.014–17.39 背包短盖新行 1/2，积分飞经新行标题，不能签「全程无遮挡」。未见放大倍数错误或持久残像。原作也在飞行同时重排，避免延后结算。|
|Q04|灰态显示通过，解释点击缺证|A 17.801510 至 19.438 最上行可完整看到 1/2 与灰色领取，下一行由视口下沿裁剪，未见按钮露出底栏。实点只有绿色领取；无 LockBtn 操作、无滚动录制，不代签解释或列表全行。|
|Q05|蓝标之间本样本分离，整体失败|M 27.2–28.6 的 14 张 10Hz 局部里，左边第一个蓝标的左半字一直在掉落栏鱼图右缘后方。28.010602 最明显，文字「副」部分受遮。LateUpdate 只加固定点和此前随机事件，缺掉落栏实际图形/按钮边界。将可见掉落栏纳入障碍，保留原 eventId、无冲突时的坐标及点击链。F948 点击的是固定 StageClick，未点蓝标，无三实例身份实证。|
|Q06|失败|M positions.jsonl 以 video-index.origin 对齐 13.76、14.29、14.82、15.36、15.90，三、四、六、七、七人，共 27 条 hospitalWaitPoint 全部 waiting=true 且 visible=false。WaitingCaptionProbe 44 读实际 activeInHierarchy。15.938551 左上可见七人密集停留，活动图标下方无一句等待发言。13.50–17.558 均未见恢复。另 P 31.597552 饰品 +185 与进入按钮分开，属性三行可读；32.8–33.7 成交发言时蓝色进入标记移动到角色头部，33.460385 「这才是像样的装备！」尖角下买家被箭头挡住。先按真实说话人及头部留位，允许近邻气泡在安全区内重新排布并维持尖角指向，保留入口和队列身份；同场复测等待开始、连续等待、队首退出及金额/发言切换。|
|Q07|1920 标题通过|P 10–14 逐 0.1 秒核左上 40 个局部，10.2–10.4 与 12.6–12.9 蓝白亮帧后「首充」仍有黑边可辨，31.597552 和 A 23.681960 仍可见。标题和图层不再互遮。未实际点击首充或切换活动排列，不扩大到活动业务。|

### 新发现与四档

- **地图打开时露出主城场景，需修复。** M 19.55–20.25 以 20Hz 复核，19.645 仍有 HUD，19.706–20.012 标记、光柱、前景和「回城休息中」先出现，19.847889 主城帐篷、玩家、井和城门清晰在其后。20.073 地图底图才出现，20.2 后元素补齐。UIBattleEntry.InvalidateArea 在设置 vm.MapBackground 时已激活标记；LateUpdate 602 只等待底图和前景就绪后发送已查看事件。沿用真实资源加载，准备对应地图底图及控件后同帧切换，不用遮罩或固定等待代替资源就绪。需复验冷开、换区及快速关闭。
- **公告插窗样本通过。** A F515 关试炼，19.67–20.49 主城横幅可见。F574 进每日，20.800185 至 23.482 未见横幅压每日，F758 关闭，23.681960 主城恢复横幅，25.188 消退。未测公告在领奖背板形成中途新到达。
- M 的 008–016 号观察文件核实 1080 宽，依次 2400 安全区、2340、2160、1920 安全区、恢复。EquipmentReviewObserver.ApplySafeArea 的 Rect 第四项是高度，故模拟顶 96、底 64，并非顶部 160，也不改变系统 Screen.safeArea。21.633797、23.800340、25.963915、28.010602 逐屏核顶部标题、探索等级、云层与前景、六槽、底部返回和地区切换。主体随高度变化，未见全页非等比拉伸，1920 存在上述左标遮挡。F451 是探测，F948 在最后的 1920 安全区实际进入关卡；29.549469 第 8–12 关和「新」标签、首通奖励、推荐 3878、前往集结、关闭均可见。F1043 返回，F1169 关闭。2400 未点按钮，不能签长屏点击；其他活动、主城等待及试炼没有同轮四档、安全区实录。
- **补充资源核对。** 每日页与行对应 UIDailyTask.assets.json、UIDailyTaskRow.assets.json 的 16+5 项源图与产品 PNG 逐件字节一致。试炼 ui/native-index.json 中 52 项图片 SHA256 与 GUID 均匹配。icons.json 中 8 项奖励图源文件与客户端文件字节不同，产品统一补透明边至 154×157，分别按 alpha 非空区域裁到最小框后 RGBA 像素逐件相同；这项不证明枢轴、落点或全局缩放。
