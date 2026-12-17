# 领地抢夺、助威与日志 UI 绑定

## UIManor

沿用原有 pages、panels、shades 顺序，追加 14 Loot、15 CollectHelp、16 Check、17 PowerCard、18 Log。新页关闭和所有交互走下列数组。main 的 backBtn 仍用 LeaveClick，访问时回家。下标从 0 开始。

|字段|索引与实际控件|
|---|---|
|Button[] plunderButtons|0 lootBtn，1 抢夺关闭，2 对手刷新，3 attackBtn，4 attackAskBtn，5 defendAskBtn，6 attackHelpBtn，7 defendHelpBtn，8 kickBtn，9 insertBtn，10 powerCardBtn，11 助威取消，12 助威确认，13 Check关闭，14 Check使用，15 PowerCard关闭，16 减，17 加，18 使用，19 消息入口，20 消息关闭|
|Text[] plunderLabels|0 刷新剩余，1 仇人置顶数，2 助威确认文案，3 进攻按钮标题，4 详情攻击名，5 攻战力，6 守名，7 守战力，8 保护标题，9 插队标题，10 派工助威标题，11 派工进攻名，12 攻总战力，13 Check名称，14 Check描述，15 PowerCard战力，16 数量，17 费用，18 地图lvCom/name，19 地图viewHead/name，20 Check标题，21 Check使用按钮文字，22 Check现有数量，23 派工守名，24～26 派工攻 workerPower/helpPower/addPower，27～29 派工守 workerPower/helpPower/addPower，30～31 攻助威人数/总战力，32～33 守助威人数/总战力，34 攻助威保护标题，35 详情高等级加成说明，36～41 地图六路攻击战力|
|GameObject[] plunderObjects|0 lootBtn/n27 锁，1 backBtn/n44 回家，2 viewHead，3 详情攻击玩家，4 详情守方玩家，5 攻空，6 守空，7 保护提示，8 攻助威气泡，9 守助威气泡，10 派工攻方，11 派工守方，12 派工 n51，13 派工 n52，14～16 详情高等级 n42～n44，17～22 六路 attackerHead，23～28 六路 attackerHead/protect，29 攻助威气泡激活盾，30 未激活盾，31 攻助威按钮激活盾，32 未激活盾，33 主界面 n3 领主，34 派工一键按钮，35 详情 defendBtn|
|Image[] plunderIcons|0 Check/resCom/icon，1 PowerCard/itemCom/icon，2 PowerCard/costIcon。后两项已配战力卡|
|SkeletonGraphic[] attackers|0～5 对应地图六路进攻方工人。使用与 carriers 一样的 models 资产，动画名 walk_b，初始隐藏|

## 列表

VMManor 新增 [Binding(typeof(SyncScrollRect))] 的 neighbors、enemies、logs、attackHelpers 和 defendHelpers，UIManor.Bind 内用一次 new VList<T>() 初始化。清空旧行再按快照原序 Add。行内字段为创建时传入。

- VMManorRival 使用 long uid、int sourceIndex（邻居从 0 开始，仇人传 -1）、string DisplayName、int[] resources（按原序传资源定义 ID）、bool starred、bool looting、bool invited、ButtonClick GoClick、TopClick、InviteClick。回调绑定 UID，行号仅用于引导。
- VMManorHelper 使用 string DisplayName、string Power。按助威力量降序添加。
- VMManorLog 使用 string DisplayName、string TitleText、string Description、string Elapsed、bool jump、ButtonClick JumpClick、int resourceId（资源定义 ID，展示玩家时给 0）。按打开时的时间格式化。

## 原件及制作复现

2026-12-17 开发记录。只读本机参考快照和既有解码结果。当前由主开发者独占 Unity，生成、编译及实跑情况应按交接后的 CLI 原件另记。这里列出的数值来自原包与静态检查。

- 在产品根执行 `python tools/manor-resource-system/ui/decode.py --plunder`。原脚本无参时仍走既有分支。带参复用 UnityPy、fairy_catalog、opening.audit_original_ui、decode_ui、原实例标题/控制器解码与图集坐标读取，写入 [增量清单](ui/source.json)，不覆盖已验 [基础清单](../manor-resource-system/ui/source.json)。本次实读 119 个组件、324 个图片输入、6 个资源路径、22 个 Spine 输入，增量为 13 个组件、15 张图、28 个 URL、35 对资源图片映射。增量图片均检查过未旋转和本地源文件存在。图集切分与九宫格由既有 Import 在 Unity Editor 内处理。无整屏截图替代。
- 增量清单 SHA256 为 `189e88c33d6935838baa2b9aaaa97e57d3a6f33e3dd93b4c4f1d037639be388e`。基础清单为 `8a19e4a7c414f1b2cd8b1d4d572c5cbb0bb503fe13653fd5e0a0bff53c8354b6`。Manor、Lord 原图集及 21 个工人模型的版本见基础清单 bundle。新增打飞卡原包为 `assets_data_spines_lingdi_dafeika_1_7e9049965a09bb20359598efcf03224e.bundle`，SHA256 为 `28118a579788b5a6b3a23a09f852d569411283044e809e592f10880aa04766de`。检查原 SkeletonData 的偏移 80 为约 0.01，atlas 为单页 PMA，二进制含 cam_a、cam_b。默认佣兵 merc_10001 已核 walk_b。解码缓存放在原有本机忽略目录。
- 两份清单由 [PollManor](../../client/Assets/Editor/MiniwowArenaSetup.Manor.cs) 合并，另复用秘境入口资源。在 Unity Edit Mode 向 `client/Library/GameCLI/ManorSystem/ui.request` 依次单独写入 dry-run 和 apply，检查本次各自的 `ui-*.json`。除原有 Worker、主页面、Home 入口与解锁页，新 [制作分支](../../client/Assets/Editor/MiniwowArenaSetup.Plunder.cs) 增加 Rival、Log、Helper 子预制、攻方 Spine、助威进入动画、打飞及插队反馈。apply 通过 PrefabUtility 保存，WidgetMetadataPrefabGenerator.Generate 逐一预检、正式生成。需核 Metadata 目标和原生引用，再看实际运行。
- 漂移检查返回 stale，未刷新共享基线。开发工程 UISevenDayLogin.Bind/Invalidate 以页面处理点击，列表数据存真实业务 ID。实看目标 UIWidget.Ref/Unref、SyncScrollRect 的视口原型、Added/Remove 和 Remove 内按 VM 引用释放、SyncGroup 固定子项、Fancy 滚动组件与 WidgetMetadataPrefabGenerator.Generate/GenerateAt。沿用已有 UIManorWorker 的 SyncScrollRect 方案，原型置于 viewport 下，实例由框架挂载在 content。可变列表按当前绑定数据清空与重建。UIDealItem.Bind/Unref 通过 TaskGuideTarget.BindKey 回收引导身份，UIManorRival 仅绑定当前首个邻居，移除时主动清空。引导的射线与滚动复用 TaskGuideTarget.TryShow/RevealRow。不会为仇人或空行创建首个邻居目标。

## 视觉和动态来源

下述组件 ID 均来自 FGUI 的 Manor 包。行为来自 `research/code-study/managed/decompiled/HotUpdate/Zombie` 下的同名反编译类型。代码及动画曲线足以核对触发时点和输入，不构成产品动态验收。

|原件|已核机制及转换|
|---|---|
|ManorMainPage mix03f，ManorResourceCom|UIManorMainView.Refresh 与 OnClickLootBtn 依据领地等级设置 lock 控制器。lootBtn 位于 (603,1419)，89×114，图标来自实例覆盖。OnClickBackBtn 在访问时回本人，否则退出。消息用 ManorFunction 1。原场景包 SHA256 为 284e595003a27fdf84855389b0f29e4ebe1c18f6210725110ffa962f18239c58，实查六个 attack 根的位置均为 (0,0.6,0.1)，defend 为 (0,-1.5,-0.1)，局部缩放均为 1。ManorResourceEntity.LoadWorker 以 walk_b 和 walk_f 区分。UIManorResourceCom 显示双方头像、总战力和攻击方保护。|
|ManorLootPage yrqm7d，LootListCom yrqm7j，ResCom yrqm7f|UIManorLootView.OnShow 先按非刷新请求读取目标。RefreshNeighbor 保留 metas 原序，RefreshEnemy 依 star、time 降序。OnSecond 比较 freeRefreshTime 并刷新可点击状态。OnHide 停表及清空 ack。两种列表原宽 588，行 584×146，间隔 7。每行资源预览 46×73，间隔 5，按 Quality 控制器选边框。实核全部 481 行 tbmanorresource，只有 big_djcard 和 big_yrcard 各自替换为 big_dj 和 big_yr，其他保留原 Icon。|
|ManorCollectHelpPage vj4z8v，ManorCollectHelpBubble vj4z8w，HelpPlayerCom vj4z91|UIManorCollectHelpView.OnShow、JumpToHelp 先检查分享是否可用，确认时复查，访问后 ManorProxy.OpenCollectHelpPage 按资源实例 ID 进入 Help 派工。UIManorResWorkerView.OnShow 与 OnClickSureBtn 的助威操作最多选一人。气泡按 helpPower 降序显示列表，横向 169×189，间隔 7。原弹窗 in 的 group 初始 y 584，过渡 591→541，用 0.5 秒 BackOut，透明度 0→1 用 0.25 秒 QuadOut。按原动作生成 AnimationClip，保留遮罩固定。|
|ManorCheckPage l2h55n，ManorPowerCardPage ihsh79，ManorCardAnimPage 8wwl8q|UIManorCheckView 根据卡种显示库存、名称和描述。UIManorPowerCardView 区分已经生效和本次增量。ManorProxy.OnManorInsertNotice、OnManorKickNotice 分别向 UIManorCardAnimView 传 0、1，使用 cam_a、cam_b。graph 为 (360,869)。原背景在 0 和 2 秒均可见，播放完成关闭，点击早于或等于 1 秒无效。遮罩不发交易请求。|
|QueueCom j3e97a，ManorLogPage ihsh77，LogCell ihsh78|UIManorQueueView.OnRenderList 切换空位、方向和本人/他人领地，当前领地不显示 goBtn。新增攻防配对、方向和原始丝带。通过 owner 和 id 核验当前目标。UIManorLogView.OnShow 逆序显示消息，按是否可访问显示跳转。实际日志来源与排序见 UIManor.RefreshLogs。|

## 本地差异及待核

本地邀请在邻居行显式提供入口，画面采用 Button_0 的原求助图标。共用资源详情选择受助方时，为避免原来互斥的 attackAskBtn 与 insertBtn 重叠，将 insertBtn 右移 96 个原版单位。原 UIManorResDetailView.OnClickAskBtn 有支付状态检查和微信分享路径，当前产品没有对应真人资料或外部消息发送。头像暂沿用产品已有本地头像。原版滚动区使用外层 LootScrollCom，当前实现两个独立 ScrollRect。原助威气泡的 playerList 使用虚拟横向复用，产品使用现有 SyncScrollRect 和独立水平网格。初版六行队列已在第三轮前改成完整动态列表。消息时间、匿名头像、区域触控、由父级层叠触发的弹窗、邀请按钮标题、活动按钮可读性、打飞卡尺度、宽屏/安全区实际几何与运动尚需实测。没有据此宣称视觉一致或获得差异豁免。

## 开发预检

2026-12-17 13:55:50，主操作者的 ManorSystem/ui-dry-run.json 报告 325 张图（含秘境入口）、19 套 pages/panels/shades、21 个 plunderButtons、42 个 plunderLabels、36 个 plunderObjects、3 个 plunderIcons、6 个 attackers 及 1 个 cardEffect。13:56:01 第一次 apply 的 Worker 6/6、Rival 4/4、Log 5/5，Helper 在 Metadata 预检失败。实核 WidgetMetadataPrefabGenerator 的匹配忽略大小写且要求节点名唯一，原 power 容器与重命名后的 Power 文本冲突。修正制作脚本，父级使用 PowerLabel，保留 Power 文本，未修改生成文件或框架匹配规则。

## 第一次集中修复后的机制

用 manor-resource-system/ui/effects.py 的 animation 重读场景和动画。原 ManorResourceEntity.Refresh 的 way 三态按速度选择。xian_0～5 的子节点 0 dian 用 a_manor_dian_1，1 lv 和 2 hong 均用 a_manor_dian_3，直接从各自节点提取 Sprite、位置、旋转和七个点。新增 s_ld_01_dian_4 原图。产品坐标方向相反，负速去进攻端显示 lv，正速去防守端显示 hong，平局显示 dian。交付特效只响应到期本人单独采集或当前实例本人胜利。地图头条抬高和仇人列表裁切见 ROUNDS.md。队列改用原生隐藏模板按需复用，释放时解除监听，显示时按当前所有在途任务重绑，保留工人身份及原页跳转。

原 UIManorRewardView.ResizeList 以 148 格、四列、最大 666×650 动态计算可见范围，itemList 中心为 (360,805)。原 RewardPanel 内底图 n15 有父高关系，产品按实例高度展开。正负倍率使用共用的带符号收益文字，未完全复刻两套角标。第二轮奖励页仍为 24 组，第三轮已去掉固定容量。交易入库和展示分开。攻击条位置、时长宽度和布局实测见独立复核。


## 第二次集中修复后的绑定

原生 QueueCom、RewardItem 独立生成为 UIManorQueue、UIManorGrant。队列和奖励列表复用当前 Worker 的 SyncScrollRect、VList 和非激活模板，取消手工克隆。队列按实际任务展示并在时钟 Tick 更新 Remaining，访问和召回重新核对 owner 和 resourceId。奖励逐组传递 MaterialIcon、Amount 和 Ratio，超过四行沿用纵向滚动。解绑定时清列表。对攻方战力条加深色描边，略放大邻居行助威标题，并提高点击空白处关闭的文字对比度。不同领主暂用同一头像，按本地领主 UID 区分。
