# C0 独立媒体复核

候选 `client/Library/GameCLI/MW078/c0.json` 实算 SHA256 `ce3f4e98c115ee02100fc3ed8bda84d04515e8e625a5f92c752447828c69cbfd`。仅审查已采集证据，未操作 Unity、修改工具或产品。时间为片内秒，输入取最近视频 PTS。片名对应运行目录下 `<片名>-window-video/capture.mp4` 与 `<片名>-manifest.json`（完整 SHA256）、`-selection.json`、`-pts.json`。以下短哈希均为 MP4 SHA256 前 12 位。analyze-video quick / ui-motion 缓存为 `client/Library/GameCLI/MW078/c0-media/`，按片名索引，60114 省略 task-，旧片以片号、horn、hero 索引。抽样不能排除单帧异常。

## 原件及旧问题

- 本地包 wxecf0e106809a477d。实核 research/config-study/tables 原表，tbtask 的 60114 为 ReceiveFreeHero，奖励 70001 × 100，60107 目标为建筑 60017 一级。tbconversation 3030001 指向 FullBody/Conversation_hero_20033，实看 extracted-resources/assets/data/ui/fullbody/conversation_hero_20033.png 的蓝盔枪手和 fairygui/CommonIcon/big_gold.png。未找到独立同名 hub_bg_29 图，不签右侧插图逐像素一致。Zombie 反编译 ConversationManager.StartConversation、UIConversationView 76–98 先补全再下一句，UIMainView 约 557–699 按章数组取任务，TaskProxy 138–176 分奖励渠道。tbguidetask 指定 1055005 Activities/0、1055006 FunctionBtns/0、1055003 Activities/3、1055004 Tasks/0/GetBtn，仅列待对照目标。
- 原片 extracted-resources/videos/heroDrawVideo_34aeceff07f6c349f270a3b7f9211481.mp4（35dfe233271b）约 0–0.2 白场转城景，1.1–2.0 穿过暗影，5.2–6.7 角色入画、7.29 转暗。原 Hero/HeroCallResultPage 和 NewHeroPage 组件 y07xbk34h0、k25zbk34ey 均 720×1560。UIHeroCallingView 111–112 先打开结果再允许弹新英雄，UINewHeroView 89–105 消化队列并关页，UIHeroCallResultView 44–75 有独立关闭和结果刷新。没有原作两页同屏动态依据，按可读性及关闭顺序判定。
- Common/Components/ChatCom 为 q2mybk3419、88×69。BuildingHeroStateRestQueue 58–70、BuildingHeroStateHealingQueue 62–74 同为持续补货提示，离开时清除。BuildingHeroStateBuyEquipment 119 起飞币，0.5 秒后成交并转等待。画面不能单独证明成交时刻。
- 重扫 MW054/20261214-105718-late 的四个旧片，结合 r3-media 同片既有原尺寸图。0006（bd5b3a4e5639）0–1.258，inspect #07 0.503 多个补货框互遮、左侧残框。0280（02ee0280f9bc）16.7–18.758，#10 17.935 两个人像、双姓名和双关闭提示。0491（bcb94393f66d）21.651–25.156，#07 23.403 裁缝成交末字被盖。0882（3ab573b536fc）23.791–27.568，时间轴 02 #11 25.267 首饰同类遮挡。旧片只定位复验条件。MW054/natural-r2/20261214-105502/task-60114（7680e316f0e0）约 2.9 切对白，片尾 3.263 未见完成。

## 自然链 MW078/natural/20261215-031331

|片名及短哈希|可见过程与结论|
|---|---|
|task-60114 3c3f0f06ed21|通过该对白与自动领取反馈。2.298 TaskClick，移动至招募处，6.1 已见蓝盔枪手、右插图及逐字对白。8.628 ContinueClick，两次均命中受理，inspect #11 8.639 仍有对白，#12 8.725 返回。时间轴 #23 原尺寸 9.834 上方“招募快枪托比”完成条、人物上“金币+100”、左下 1-14 旅店任务。未重复发 HornClick。|
|task-60107 a3fd9d1e82ca|工具选错目标。2.461 RepairClick 命中，2.7–153.256 一直是复活页。control-0016.png 证实 0 级灵魂圣所、1100、暂无英雄，与旅店无关。|
|control-0016-manual 05a25475e8fd、control-0020-manual dd336894ab86|2.008 Close 后回村，下一片 2.016 TaskClick，人物与镜头移动至片尾 3.667。control-0024.png 途中，0025、0027 已到旅店，头顶修复 280，下方红键同价。抵达至开页未连续录到。|
|control-0027-manual c88f2817ae4d|026 仅有 blocked-ray 名称，不能算点击。正式片 2.010 ConfirmClick 命中，2.1 返回 HUD，3.1 见烟尘及完成条。control-0031.png 有 1 秒施工条、旅店老板和 1/1。033 中 60107 Completed 待领。natural0.log 报再次开 task-60107-window-video 同名目录失败，未验手领和后续。|

自然链 5 段均为逻辑 1080×1920，实采 438×778。50 个 manifest 文件项大小及 SHA256 一致，4098 帧（前四片）加 90 帧，共 4188 帧的 PTS 逐片严格递增，帧数和末 PTS 符合摘要。

## 历史档 MW078/history/20261215-031914-late

failure.json 在等待 actual Home input 时超时，未生成运行 MP4。005-initial-interruption.json 显示 61195 Active、11-1、累计招募次数 (8/9)、input=false，同时存在 ChargeClick、InspectClick 和 Day7 等前景入口。仅能确认观察器状态与预期不同，不据此认定页面已正确呈现、无法点击或迁移体验已通过。

## 自然续档 MW078/natural/20261215-032133

缓存为 resume-60107 和 resume-60108。

|片名及短哈希|可见过程与结论|
|---|---|
|task-60107 3f8a872cdbad|续跑可见待领对白与手领。1.2 旅店老板及文本框出现，文字分段增加，2.292、3.211、4.177、5.135 四次 ContinueClick 均命中，5.2 回村，6.210 TaskClick 受理。018、019 和 claims.jsonl 记录金币 10 一次、接 60108。片尾 7.259，未据缩图断言飘字数值。|
|task-60108 7633295aacf7|2.251 TaskClick 命中，2.3–4.744 移动，4.9–5.218 已进交易行。interruption.png 显示 1 级交易行、三列美味小鱼／宁神花／铜锭，手指对准左列 10 金币按钮，目标 0/1，与 tbtask 60108、77011 相符。023 有 3 个 OfferTemplate(Clone) 下的 SelectClick；022 UIShopOffer--6006 为 null，PTS 无第二次受理，未见数量页。工具断言中断，商品点击及购买未验，不能据此认定产品拒绝输入。|

## C0 结论

**整体未通过。** 两段续档亦为 1080×1920、438×778 实采。两次自然运行合计 7 段均实看时间轴，70 项大小、SHA256 及 4491 帧分片 PTS 顺序、帧数、末 PTS 一致。通过 60114 对白及自动领反馈、60107 旅店确认反馈与续档手领节点，60108 只见到店和商品指引。两段之间不推断无缝录制。

新片未复现旧片 0006、0280、0491、0882 对应的等待密集场景、新英雄与结果分层关闭、两店成交反馈，四项均缺对应 C0 实跑证据。两店负向、首充及后续活动、11–14 章操作、2400 安全区实点与 2160/2340 几何均未签收。旧片有效的无关节点仍按 [R3 记录](../../mainline-chapters-01-10/independent/r3-media.md) 限定使用，不据此推断已修复。
