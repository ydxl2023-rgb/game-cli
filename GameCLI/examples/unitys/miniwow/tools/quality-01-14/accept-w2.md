# qa2 独立验收 · 活动与装备

2026-12-15。client/Library/GameCLI/Continuous/qa2.json 的 core 为 6153e42d153f27aa5d607ce59273fa27dcf74864b384777bf5418e2baa1a3db8。只读静态核验后再查本轮封片，未操作产品、工具、Unity 或库。本轮不自签世界气泡。Quality 目录的 buildqa2 已完成，consoleqa2 错误 0，codeqa2 通过且仍列 11 条 review，architectureqa2 通过且 issues 空。原版类以下均相对 research/code-study/managed/decompiled/HotUpdate/Zombie。

## 分项静态复核

|项|依据与判定|
|---|---|
|Q01|UIDailyTask.ownsReward 在预订共享奖励时同步禁用 closeHint 并可恢复。需实看捕获背景、领奖和关闭。|
|Q02|独立解码 common_fui.bytes 的 CommonShowRewardListCom，n38_k27q 是 common_icon_5_8，40×22，pivot 0.5、1、true，RGBA 237、217、144、255。UIDailyTask 记录具体门槛，daily-surface/detail-verify-f369813dd4c44b27827b646f0176976a.json 的 arrowAfter 为 true。|
|Q03|原 UIExtensions.FlyToBag 取中心、源比例、0.6 秒，终点为原屏宽减 110、屏高减 400。BagImgCom 82×80 且中心为锚，原单图 expl_button_6。detail-verify 的 bagAfter 为 true。UIGrowthTrial 先采样行末格至右侧操作区之间的落点，再发起飞行与行重排，两件物品共用背包落点和光圈位置。为避开进度，实际终点会向左移动并限制在列表视口，本地位置差异须核实视觉效果。|
|Q04|原 UITaskActivityView 722、746 可点锁定解释，产品保留 LockBtn 回调，需查真实 90002 点击及未发奖。|
|Q08|UIEquipmentShopView 164–197 初始化后才隐藏主界面。BlacksmithSystem 163–245 依打开请求准备图集和当前推荐头像，OnBlacksmithOpened 只在有效请求收到真实窗口且刷新后才发布占用事件。切换前关闭旧请求。并发其他系统、失效后旧回调仍需单测。|
|Q10|UIForgeView 140–153 只提示缺料，材料钻石报价为本地特有。BlacksmithSystem 568 起须 Forge 返回缺料且 Quote 非空，UIBlacksmithConfirm 219 起 SupplyConfirm 只送 Supply，取消只退报价。预制 SHA256 330c6ebc09a4595ae118a01477c859441f68fe5b93fc0fd93a6d5eefd770d98f 与 Quality/quote-verify.json 吻合。普通配方确认框不能证明「确定购买」报价。|
|Q11|TaskConfig 80006 为条件 62、参数 -1、目标 1、奖 20005×10 和 70008×20。HomeVillageEntity.Daily 94 只将正建筑号映射到该类负一条件。BlacksmithSystem.OnAction 零款短路，BlacksmithEntity 634 正款转账、清零并上报。原服装备链未证实，按本地扩展核验。|
|Q15|原 UIEquipmentDealView 346–376 的休息、治疗、复活及金币不足分支已查。BlacksmithEntity 保留死亡或墓地拒绝，未放开复活预约。BlacksmithSystem 527–545 对成功预约的实际买家以同 HomeEquipmentPurchaseRuntime 130–132 的两个服务占用方法决定提示，失败透传。独立解码 CommonTextConfig 和 LanguageConfig，4200121→1138702692、4200122→1300820000 分别准确显示「英雄正在休息，稍后会自动前往」「英雄正在治疗，稍后会自动前往」。仍需真实占用及自动出发。|

## Q12 导入符合，实例未覆盖，交回开发

以 tools/opening/audit_original_ui.package 读取原 common、forge、consumable 的二进制包。逐一核实原 scale9Grid 经左右上下换算后与五份 .meta 的 spriteBorder、Quality/borders-verify.json 一致。遍历 Data/Widgets 的原生 Image，按 GUID 回溯 GameObject 和 RectTransform。36 处中 20 处 Sliced，16 处 Simple，所有 multiplier 均为 1。sprites.py 只对 type=1 检测边界，零新增边界警告不覆盖 Simple 仍整图拉伸。

|图片 / PNG SHA256 前 12 位|左下右上|Sliced / Simple|Simple 的产品位置与原件，原件宽高乘 1.5 后完全对应|
|---|---|---|---|
|common_bg_13_2 / dcb8dfd48175|34 34 33 31|15 / 10|UIFirstRecharge、UIGrowthTrial、UISevenDaySign、UIChapterTask 的 HeroVisible、ItemVisible 各一，原 CommonShowHeroBubble bg1 501×544 和 CommonItemBubble bg0 496×280。UIInn BG、UIHospitalMaterial Bubble 是 BubbleLabel n0 108×54。|
|common_bg_6_6 / 736f6cf77885|30 32 15 15|1 / 3|UIHero 和 UIHospitalMaterialBubble SourceHeaderBack 对应 CommonShowHeroBubble n4 或 CommonItemBubble n14 452×50。UIHospitalProduct Frame 对应 Consumable n30 108×108。|
|common_bg_5 / bf416ccfe97e|51 0 38 0|1 / 1|UIHospitalProduct PriceBack，原 Consumable n33 129×37。|
|common_bg_11 / a5e99be93f4a|75 60 68 56|2 / 1|UIBlacksmithHero Card，原 Forge 的 ShopHeroDeal n30 653×153。|
|common_bg_6 / 420ea8848e38|27 32 35 29|1 / 1|UIBlacksmithHero EquipmentPanel，原 ShopHeroDeal n41 344×86。|

UIBlacksmith 实际引用 Common/Micros/UIBlacksmithHero.prefab 的 f9d7080e2ccd91d4c9b6acc59c54d7d4。MiniwowEquipmentSetup 84–90 原生成机制检查已有 border 后将行内图设为 Sliced 和 2/3 倍率。单改导入并未重设旧实例。在手写系统代码中仅见 UIExploreLevel 对概率条动态切换，未发现这 16 个目标的运行修正。建议按各自原图和画布倍率增量处理并复核有效引用、裁剪和原像素边框，不能把已预制未激活的节点签为动态失败。

## 录像与存档

仅在 duration.json 与完整 restoration.json 后对 capture.mp4 本地用 analyze-video 的 deep、ui-motion 检查。先读全片时序，再查选中区间时序和必要原帧，合图用本地 FFmpeg 裁除分栏黑边。缓存后缀均相对 .ai-debug/video-analysis/capture/deep/20261215-。以下为片内采样秒数。

- W，quality-qa2-world/20261215-105322-49e7b6f6，缓存 185617。0–13 登录，13.1–22.393 主城，22.6–42.674 地图，43.7–57.339 主城，57.379–59.887 医院，59.977 回城，62.2 进入登录。57.299、57.339 世界提示消失而 HUD 仍在。医院有护士、价格、空病床列表与下方药材，未展开材料提示及配方产品，未见医院追踪任务，不能签这三类九宫格。

原件再核。UIDailyTask 两个 60×33 Arrow 节点中阶段箭头 GUID 520802aa09094e846af65bd93e5bab3f 已为原乘色，普通物品箭头仍为白色。BagImgCom 123×120、BagEffect 480×480 均为中心 pivot。对照 Quality/Q15/backup 逐行检查工作表，CommonText 3614→3616 在末尾新增两条，Language 3559→3561 在 2019–2020 插入两行，剔除新增项后全部原行顺序和值相同。bytes 映射 3585→3587、3556→3558，无旧键值变化。两份生成 C# 与 Q15/output 一致。

### R · quality-qa2-readback/20261215-105539-c7c2f2b0

按 clip-000001、2、3 各自片内时间，缓存依次 190011、190014、190028。第一段 17.9 进入主城，19.8 转登录。第二段长时间登录及加载，83.3 登录可操作，93.4 重新到主城。第三段 4.151 起每日，8.2 主城，10.5 成长试炼，18.766 已回城。

|项|本次实证和限制|
|---|---|
|Q11 重启读回通过|actual-input 指向 qa1-payment 的 00007.json。独立计算 SHA256 d0f63f98667166ab3b1b76f6b956f8cfa1e2fe150e22288b673d4cc7c0273f57。对源档与 R 的 00001–00004 逐项比较 items、blacksmith、heroGoldById、daily、receipts、growthTrial 全同。重启前后 006、007 控制台错误均 0。英雄 143 装备 20，金币 499851，60003 和 60016 收入 0，村金 116116，80006 进度 1，已领 80001、80005、80006 和阶段 1。预览不再发奖。本次是从已成交实档复进再重启，补足 qa1 的读档缺证。|
|Q01 本轮仅回访|日常点击下方一条说明，未重领。嵌套奖励弹层仅有 qa1-payment 的动态通过，R 不重复计入。|
|Q02 门槛、颜色通过，首次出现空图交回|actions.jsonl F284、397 各命中一次 Box0、Box1，F379、498 收起。4.302 原帧暖黄尖角下接底板，30 完整。6.455 原帧 60 完整，右距约 13 像素，号角 10、钥匙 5。首次弹出 4.250 尚未出现，4.289 和 4.302 都有两块紫框、名称和各 x5，框内无号角和钥匙，4.329 才同见两图。第二次未见空图。UIDailyTask.ShowStage 288–318 先开父级再逐格 Ref，文字立即替换。建议按实际阶段的两项资源准备后同帧显示，失效或退出不再激活。|
|Q03 本次通过|F637 探测，F713 真实 GetBtn 90001。12.413 仍为三格绿色领取，12.455 第一张可见飞行动画已经离开起点，重排后飞图与下行奖励短时交叉，12.621 收束。12.744 原帧袋与环中心约 (257,558)，未盖「登陆2天」、1/2 和灰钮，13.136 消退。未取得位移为零的首帧，不能仅凭录屏量化初始比例。00004→00005 的 83001、70008、81001 依次 0→2、2500→2600、31→41，growthTrial.tasks 仅 90001，对应三项一致。|
|Q04 本次通过|F886 LockBtn 90002 命中一次 accepted 和 dispatched 均真，15.907 原帧显示「任务目标尚未达成!」，17.858 已消退，按钮维持灰色。00005 与 00006 村庄全字段一致。无滚动复用和四档试炼录屏，不扩签。|

### S · quality-qa2-store/20261215-110000-0d947a23

clip-000001，缓存 190251。0–14.46 登录，15.6 起主城，27.464 饰品店，29.967 英雄列表，31.5–35.541 交易，36.081 回城，43.141 重开，45.1 回城，56.039 防具店，58.776 打造确认，61.229 回店，61.572 主城，63.5 登录。

|项|本次实证和限制|
|---|---|
|Q08 首屏通过，确认框首帧交回|饰品首开 27.427 HUD→27.464 三卡，重开 43.129 HUD→43.169 三卡，防具 55.999 HUD→56.039 三卡，未见中间空景，图框价齐。35.927→36.081 和 61.515→61.572 返回均见完整 HUD。新发现 F2224 选择 110111 后，58.732 仍为三卡，58.776 原帧上方图纸、下方三材料均空，已见亚麻外衣、108/18、0/8、11.5万/67，58.819 四图补齐。CatalogSprites 对 PaperID=0 只准备成品图，UIBlacksmithConfirm 96、130 还需要 PaperIconPath 和 FullIconPath。BlacksmithCostConfig 1101111–3 的 ItemID 依次为 76001、76006、70001。按该配方补准备，保留失效检查。|
|Q10 未触发|F2258 CancelClick 探测，F2372 实点关闭打造确认，00004 和 00005 村庄全字段一致。虽第二材料不足，未点打造，故未进购买报价，不计报价取消或购买通过。|
|Q11 成交及同帧收款通过|原生 015、016 双点仅一笔实际 DealButton，trade-60003-counter 的 c7ab3bb1… 从 F1124 未提交到 F1354 提交。00001→00002 英雄 143 金币 500036→499851、戒指 31→20，店 60003 收入 0→185，村金仍 115505，未新增 80006。43.141 原帧右上 185。024、025 同帧 F1580 两次 CollectClick 命中并接受。00003 店收入归零、村金 115690、80006=1，至 00005 不再变化。|
|Q12 部分覆盖，保留退回|29.967 原帧英雄卡横边和卷角随整卡拉长，35.695 交易重排后同样可见，关联两个 Simple。43.141 右上收款及 58.776–61.172 材料底板所在区域可见，未发现明显破边。其他公共图分支未逐一实测，不将导入成功当作所有实例都修好。|
|Q15 普通预约提示受遮挡，服务分支缺证|35.6–35.948 留在交易列表，35.695 原帧底部文字「英雄正在前往柜台购买装备」穿过末张卡片下沿并紧邻下一行上沿。444×789 画面约 y=700–710。UIBlacksmith.ShowFeedback 289–292 直接写 vm.Feedback，预制 Feedback 左下锚、顶部 pivot、位置 (100,230)、大小 880×55，与 Heroes 可滚区相交。建议复用已绑定 GrowthFeedbackMotion 和 TransientFeedback 的原 TipsBar，保留购买者和返回码。英雄 143 的旅店及医院均为等待，paidGold、startTicks 为零。IsServing 仅在去服务、服务中或离开阶段为真，故本次默认语义正确，不能签休息和治疗两句及结束后自动出发。|

本轮资料不含原版同帧录像。动态缺口与可复现偏差已分开，未操作 Unity、存档、工具或产品。
