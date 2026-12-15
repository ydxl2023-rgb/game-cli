# qa1 独立复核 E1

2026-12-15。只读 Q05–11、饰品及交易，不签 Q01–04。尚待封片的项目不作运行结论。路径前缀按产品根目录，原版类位于 research/code-study/managed/decompiled/HotUpdate/Zombie，产品类在 client/Assets/Scripts/Systems。原始记录在 client/Library/GameCLI。

## 冻结及静态证据

Continuous/qa1-core.json 冻结于 10:32:00.762880 UTC。逐一计算 17 个文件 SHA256 均匹配。范围为 BattleRandomMapCellView、UIBattleEntry、BlacksmithEntity、BlacksmithSystem、UIBlacksmithConfirm、WidgetSpritePath、HomeEquipmentPurchaseView、UIHome、ShopSystem、UIMarketShop 的 C#，MiniwowBlacksmithConfirmationSetup、MiniwowFirstRechargeEntrySetup、MiniwowForgeCatalogSetup 三个编辑器文件及 UIBattleEntry、UIBlacksmithConfirm、UIHome、UIMarketShop 四个预制。未据此声称复核全部清单。

Quality/buildqa1.json 10:31:44 UTC 等待结束 isCompiling=false，consoleqa1.json 10:31:46 错误数 0，只查 error。codeqa1.json 全项目手写代码 oathx-code/13 通过，策略 SHA256 为 0979e1f14c74ead55bda1e76f33f27a12fc348094dd4d95a56c18f6bc1822c0b。architectureqa1.json 覆盖 518 文件、18 系统，issues 空，限源码符号分析。以下“静态符合”只判对应机制。

|项|静态判定、原作与产品交叉核对|待动态复核与风险|
|---|---|---|
|Q05|静态符合常规有解布局。UIExploreMapView 846–892 创建 MapCell，把 data.id 传给领奖和入口。BattleRandomMapCellView.Show/Select 保留 eventId，按 BattleID 去重引导。UIBattleEntry.LateUpdate 先登记 fixedGuide，逐个对实际 eventGuide 的世界矩形寻位，每帧重置原始位置，限制底部景物。|Place 无解时 best 仍等于钳制后的 face，可能重叠。未证实实际事件数与尺寸能触发此分支。按同定义不同实例、动效大缩放、横纵边界和首射线复验。|
|Q06|静态部分符合。BuildingHero.CreateChatBubble 使用 tipsPoint 上移 2.4，RestQueue/HealingQueue 的等待发言直到退出。HomeEquipmentPurchaseView.LateUpdate 先登记 HUD、成交反馈、行进图标和金额，招募、建筑、旅店和医院的执行顺序为 58、60、100、110。TryPlace 无解返回 false，不保留冲突热区。|无位会逐帧隐藏后排提示，TryReserveSpeech 限定横向四分之一框宽、上移两框高。未保证持续等待时始终可见。成交图文彼此仅登记，未相互避让，需现场查密集状态、连续恢复、真实点击。|
|Q07|预制读回符合。主城 ActivityButton 原标题描边 2 按 1.5 倍换算。MiniwowFirstRechargeEntrySetup 校验 Spine 来源、循环、层次、黑描边和文字不收输入。Quality/title-verify.json 回读 Entry104Label 一处、宽 3。|原版字号、位置未逐像素等同。看闪电高亮最强时及活动移位后的文字。|
|Q08|静态符合本次配方行。UIShopPaperCom 81–100 同轮更新名称、物品、推荐，UITradeMarketView.OnRenderItem 同步商品。BlacksmithSystem.CatalogSprites 对照 UIBlacksmith.CreateEntry 选择配方图或图纸图、品质框及推荐头像。WidgetSpritePath.Prepare 执行去重，UIResourceManager.BeginLoad/CompleteLoad 会通知命中缓存及合并请求。openingRequest 排除失效回调。|实际绑定前若库存或推荐人变化，预取集合可能不全。英雄页、职业筛选图、交易详情、转售切档未凭此一起签收。|
|Q09|静态符合切页。UIShopMainView.OnClickTabList 原作也有异步装载，UIMarketShopView.OnRenderGood 使用实际商品。ShopSystem 准备两组币图及模板，UIMarketShop 在同次切换释放旧页、Ref 并 Display，UIMarketList 比对 offerId，UIMarketOffer 按 FreeHornOfferID 导引、回传实际商品。|冷开准备期间 HomeFacilityPresentationChanged 尚未发出，不同系统入口快速连点是否并存待测。切换、滚动后检查第一可见帧、免费号角与实际消费。|
|Q10|静态和预制读回符合。原 UIForgeView 140–153 材料不足只提示，钻石报价为产品路径。Quality/quote-verify.json 回读 matched=true、确定购买，SHA256 为 330c6ebc09a4595ae118a01477c859441f68fe5b93fc0fd93a6d5eefd770d98f。UIBlacksmithConfirm 的 SupplyConfirm 发补给动作，SupplyCancel 只关报价。|实点取消、确认仅购买材料、另点打造时核钻石、材料、产物。|
|Q11|静态符合已明确本地差异。原 BuildingGameMode.TriggerEnterBuilding 看 StoreResCount，ConsumableProxy 232 有加钱，ForgeProxy.OnSellEquipment 无同链证据。产品 BlacksmithSystem.OnAction 拦零款，BlacksmithEntity.Execute 只在 Collect 收入为正时观察 ReceiveBuildingGold，HomeVillageEntity.ExecuteBlacksmith 同一候选提交。ObserveDaily 仅 Active 且参数命中时推进。|要有收款前该项未达的快照。售出、空收、连点、重启、领取后的立即再收分别核。|

## 封片复核与结论

先核交易账本，再以 analyze-video deep / ui-motion 分片全屏 scan → 局部 inspect → 关键相邻帧聚合。帧位以各自 window-video/video-timestamps.tsv 为准，以下均为本地 PTS 秒，缩略图采样点不代替瞬时帧。三个文件均位于 Continuous/quality-qa1-场次/运行号/recordings-000001/clip-000001/window-video/capture.mp4，录像均为 444×790、约 24 fps。Application 帧与录像序号分开记。

|项|结论|本次证据与未覆盖范围|
|---|---|---|
|Q05|部分通过，交回开发|map 20261215-103708-abec5241，005 快照有区域 1 同定义 3 个未处理实例，坐标 (503,818)、(87,789)、(182,898)。008–016 有 2400、2340、2160、1920 及安全区变更。21.01171、23.00602、25.00104、27.00627 三个蓝标彼此分开。但 **27.00627、27.29958、28.13377 左侧掉落栏压在最左蓝标的“副”字上**，23.00602 已局部侵入。当前只登记固定关卡标记，建议也纳入实际可见掉落控件及侧栏。操作日志是 StageClick 和返回，缺三个事件逐一实际命中，不能签选中身份。|
|Q06|部分通过，交回开发|主城两店入口实际到达，饰品金额无遮挡，但下述交易回城图文压 HUD。map 42.75843 进入标与裁缝分离。未覆盖两队同屏等待、无位恢复和持续隐藏，不能签整个密集场景。|
|Q07|本次描边样本通过，另有外层遮挡|payment 9.88762–13.50788 活动图标，map 35.01210–39.25503 循环，36.50492 强亮时首充二字仍完整。白蓝闪电和绿兽是单个图标动画。不能把下述交易遮挡计为标题本身修复失败。未覆盖所有活动排列。|
|Q08|两店首卡通过，切换另有单帧异常|payment 19.50945 饰品首个可见列表已有三图三框、推荐人、265/185/113，33.908 附近重进有图。map 42.83653 防具首卡三图三框、推荐人和名价均齐。019 至 029 导航前后 heroGoldById、items、blacksmith、daily、receipts 全等。未验武器、转售、切档、资源失败和快速打断。|
|Q09|本次页签通过，滚动与真实购买缺证|activity 20261215-103523-7cad3be2。28.83433 主城，28.87895 金币商店三卡。30.37925 金币商店，紧邻 30.42551 集市首帧三种币图与 116301、22、2540，六卡、免费次数同时出现，首格副本号角 1 免费，第二格永恒晶钻 200 免费。32.67436 集市，32.72037 回城。008、010 的 shop、items、shopPurchases、daily、receipts 全等。未点商品或滚动，不能据此签交易或 61418 引导。|
|Q10|仅静态通过|三片无钻石不足报价路径。保留取消、购买、另点打造缺证。|
|Q11|本场饰品正收、售出不报、双击通过，重启未通过|payment 20261215-103210-dfa7aa21。具体见下。未验另两店独立起始未达条件。|

### 饰品收款与交易轨迹

- 005、028 及 checkpoints/00001、00002、00003 均按完整 village 复核。初始 143 佩戴 31，货架 20，私金 500036，60003 店余 0，玩家金币 115931。售后佩戴 20、原 31 回架，私金 499851，店余 185，玩家金币不动。两次快照每日只有 80001、80005。实收后玩家 116116、店余 0、私金不动，新增 80006=1，主线收据数量均 87。00004 的批领含三项。只认当前本地正额业务链，未反推原服。
- trade-60003-counter.jsonl 连续 F900–1299 共 400 样本，无帧号断档。015、016 双击仅一次命中。F910 出现购买 e0918e3d8b1f4c17aea81f69ef4bfcbd，F1138 到达，F1167 仍未付，F1168 到达后 0.50537 秒提交，F1284 距提交 2.01302 秒释放。对应原 BuildingHeroStateBuyEquipment.BuyEquipmentProcess 起飞币、0.5 秒成交、BuyEquipmentWait。024、025 显示收款两次命中同为 F1377，结果仅一笔。未由最终余额推断 PlayerPrefs.Save 精确次数。
- 30.66680 有飞币，31.01344–32.01536 左侧 +185 与蓝色进入标间有空隙，右侧三行属性能读，33.75446 独立成功短句与戒指可见。**旧饰品金额重叠在本场通过**。observation-error.json 记录请求取消，后段登录停留，不能以已还原输入代替重启通过。

### 交回开发的可见问题

1. **回城后戒指和短句盖住 HUD。** payment 35.08510 仍在店，35.13120 戒指遮村级徽章并紧贴“初级村庄”，黑框压首充和七日签到。35.17912–36.67243 戒指压开服冲刺，黑框间歇盖住成长试炼文字；36.76435 已消失。HomeEquipmentPurchaseView.LateUpdate 先收 HUD，成交反馈却直接 Place 然后 ReserveArtwork，仅避让后续对象。对成交图文整体先检查 HUD 与其他结果，保持发言人、尖角和生存时间，HUD 要算入外伸标题及徽章。
2. **地图出现前红蓝标浮在主城。** map 19.58659 仍有原 HUD，19.63259 尚未铺图，19.67857–19.97172 三蓝标与红标叠在城镇城门，20.00268 才见地图。32.697 附近关地图，32.746 已回主城。原 UIExploreMapView 先设组件不可见。产品 UIBattleEntry.InvalidateArea 设 MapBackground，LateUpdate 等图再报区域浏览，但未同步隐藏事件层。建议以实际地图资源就绪统一控制首帧与点击。
3. **开装备店露空地。** payment 19.43151 主城，19.46250 HUD 已撤且镜头已抬，画面下半空地，19.50945 才有饰品页。map 42.75843 主城，42.80553 同样露底，42.83653 出防具页。两店各复现一个录像帧。BlacksmithSystem.OnPrepared 在 OpenWidget 之前发可见事件，建议核实际首帧与相机交接。当前证据不支持声称漏单或持久空列表。

## 25 个无边界引用独立只读复核

读取 sprites.csv、原始 PNG、TextureImporter、预制中的 RectTransform 与 Image。用 audit_original_ui.package 只读解 common、building 等原始 FUI，按 tools/ui-polish/borders.py 公式将 [x,y,w,h] 换为 Unity [x,H-y-h,W-x-w,y]，未执行带写入的脚本。共 25 个引用、9 个路径、8 个原名。以下是静态形变风险，未用运行录像签收。

|产品路径（相对 Data/Widgets）|引用数|原尺寸、FGUI、Unity|可见影响|
|---|---:|---|---|
|Hospital/Resources/common_bg_13_2.png|15|70×70，[34,31,3,5] → [34,34,33,31]|优先恢复。四套属性、技能、术语提示，英雄配料、医院材料和任务。四角卷纹和棕边目前整图拉到 540×240、745.5×726、660×360、744×540、467.925×89.25，纹饰变大或扁长。|
|Blacksmith/Images/common_bg_6.png|1|68×68，[27,29,6,7] → [27,32,35,29]|MaterialBack 888×378，边缘缺口与纹理非等比放大，建议复拍报价前材料面板。|
|Hospital/Resources/common_bg_5.png|1|93×37，[51,0,4,37] → [51,0,38,0]|ProductPriceBack 135.45×38.85，端部形状有轻度横拉。|
|Hospital/Resources/common_bg_6_6.png|1|50×50，[30,15,5,3] → [30,32,15,15]|ProductFrame 113.4×113.4，近纯色，主要差异是角部透明边缘，低影响。|
|Blacksmith/Images/common_bg_11.png|2|168×127，[75,56,25,11] → [75,60,68,56]|RepairClick 860×100 会拉伸边饰，但 0 级通常分流建筑修复；CollectClick 190×55 的 Image alpha=0，不是可见缺陷。|

余下五处为 common_button_3/4 三个按钮（420×166.5，原 280×111）和 Building 的 hub_bg_4_1 两个墓地气泡。原件均无 scale9Grid，排除该类告警，不推导边界。现有 tools/ui-polish/slice-borders.json 的 60 项中五个路径及值完全吻合；MiniwowUiPolishSetup.Poll 会同时 ImportBorders 全量重导并 RestoreHome，不宜直接运行。建议只对这五张做定点原生导入和读回，复核共享引用以及实际显示时的边缘。

### interrupt 原生交易账本与重启

Continuous/quality-qa1-interrupt/20261215-103906-097cd2f5，独立复核原生输入、逐帧观察与存档，未用此场签画面。**防具未付款中断、真实重启、取消重选、成交及 80006 正额收款本场通过。** 与 payment 分属不同副本，不能相加。

- source 与 actual-input 哈希均以 83fd4e78 开头。004、012、016、026、032、040 所指六个 checkpoints 文件逐个重算 SHA256 匹配，parent 接续正确。013 和 interrupt-counter.jsonl 记录 F777 选 15，订单 66abf583…，F782–783 仍行进、未到达、未提交。F784 runtimePhase 已空，预订释放，先发生业务中断，随后完整重启，不能声称 Stop 瞬间仍在途中。
- unity.jsonl UTC 10:40:40 发 Stop，10:40:41.141 读 isPlaying=false，同秒 .292 请求 Play。native.jsonl 两次 ClickStart，重入后 progress.jsonl 回到 F50，10:42:23 读 isPlaying=true。014、015、final-console 错误数均 0。00002→00003→00004 的村庄差异限 hospital、idle、shop，私金 500036、玩家 115931、60016 店余 0、英雄 143 佩戴 28、架上 15、每日与主线 87 张收据未变。025 验证关选人，027–029 重新选同英雄与 15。
- trade-60016-counter.jsonl 新订单 ed13b0a5… 在 F820 出现，F989 到达，F1018 距到达 0.5171 秒成交，F1126 释放。00005 装 15、28 回架，私金 499851，店余 185，80006 仍未报。037–038 于 F1273 两次命中收款，00006 玩家 116116、店余 0、80006=1，未新增主线收据。未证明收款后的再次重启。
- native-before、native-cache-match 的 archiveSha256 相同。typed-backup.fingerprint 解码后与 typed-restored 三个键完全一致，restoration 的 exactNamespace、exactTyped 均真，backupActive=false、errors 为空，10:42:27 停播。payment 的重启超时仍单列，不改历史结论。
