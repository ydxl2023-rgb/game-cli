# 主城 R5 开发交接

2026-12-15。仅开发移交，未动 Unity、数据库、提交或手改 YAML。主控另行执行原生入口、冻结和独立验收。

## 共用依据与边界

沿用 world-r3、world-r4 的原件核对。原 BuildingHeroStateHealingQueue、RestQueue 对当前符合条件的各自角色 Say(-1)，退出时关闭。BuildingHero 924–943 及 UIMountCom 83–88 保留发言与直接世界投影。MainPage 的 BubbleLayer 在 EntranceBubbleLayer 下方，ActivityButtonListCom 在入口上方。R4 调整排序保持不变。本轮针对可读性增加的局部避让是产品差异，原件未给出这些排版算法。

源漂移 index_sources.py 仍报 559 项，未刷新基准。已核参考 development/client/Assets/Editor/GameCLI/ShopVisualRepair.cs 的读取、原生保存与 finally 释放，产品沿用本项目停机增量入口和 Home 场景关闭再打开复查。目标 client/LocalPackages/com.oathx.widget.extension/Runtime/Scripts/UISystem.cs 820 TryGetWidget<T>(out T widget) 从已开栈返回活 Widget，关闭后返回 false。IWidget 是 MonoBehaviour。HomeScene.PlaceBuildingRepair 209–216 用屏幕空间的 TransformPoint 检查可见性，本轮用同空间读取真实矩形。没有新增资源、场景搜索、额外挂点或经济状态。

## Q06

QA4 见 accept-t4。F929 观察九挂点 x478–592、y931–1011，包括几乎重合的 125/137。ChatCom 根仅 132×103.5，BG 400.5×88.5，n32 48×27，content 366×43.5；按根宽判断会漏交叠。

HomeInnWorldView 和 HomeHospitalWorldView 用各自的真实 waiting、原 2.4 挂点，复用同一列表。HomeEquipmentPurchaseCaption 按首次等待时相机轴方向下的世界横向和深度定序，保持同一等待期相机平移时的相对次序。密集组以中间两名的投影横坐标分列，纵向按原高 103.5 递进。以 UIHomeBuildingEntries 的活入口、人数及收益矩形逐行让位，活动按钮区相交时从上向下回排。ClearMarkers 逐步单调并至多检查九次，浮点无进展立即退出。孤立且无碰撞的行使用原图位置。原 root 的 Place 不变，BG、label 与 n32 每次取静态模板重算，尾巴横向在背景内向本人原尾部位置靠近。未改发言人数、原因、文案、时长、比例、队列、资格或支付。没有拉回离屏人、生成连线或姓名。

停机请求沿用 Library/GameCLI/InnSystem/setup.request，字段 operation、resultPath；顺序 waiting-preview、waiting-apply（带预览 planSha256）、waiting-verify。只对 OriginalHospitalChat、OriginalInnChat 的 caption 设置 waitingBackground 和 waitingPointer，预期 ID 分别 1730399383/1692936569 与 1185389977/1277267027。apply 关闭并重开场景比对；核 diff 需区分其他同型组件自动序列化的空字段，不能混入其他参数修改。原生执行前不能验等待效果。

验收需同时测挂点误差、可见 label、BG、指针与本人距离，录制开门前、退出后、密集等待和队列人数变化。局部排版不保证极度密集时每个发言者都能仅凭尾巴辨认。两个设施分别排版，未做跨组全屏统筹。屏外裁切、多个设施同时靠近、角色加入离开变化及活动边界处需要实测。

## Q13

60003 的原金额挂点与入口世界高度仅差 0.1。R4 层序正确仍会遮字。HomeEquipmentPurchaseView 在入口投影后读金额、戒指和赞词实际直属可视矩形及入口活动状态，原曲线采样前撤销上次临时偏移，原根和相对控件关系保持不变。购买金额选择入口侧面，赞词优先向上，同笔碰撞方向锁定，解除后按 0.2 秒一个原根宽高连续回位。HUD 活动区使用各可见活动格和已绑定 OpenClick 的实际投影，非整屏吸附。未改前置行走、属性、金币曲线、入账和交易时序。

复测 +185 等真实金额从出现至消失，戒指及赞词首尾、入口触发解除、移动及屏幕分辨率变化。留意首次碰撞立即让位、同侧与活动区同时重合、动态装饰范围和解除后的回位。未给静态代码签动态通过。

## Q22

原 BuildingInteractiveModule 294 的 Graveyard 仅有触发，60005 建造牌为本地功能。QA4c 门口 121.9–123.0 秒出现标题与活动白字相交。UIGraveyardEntry 每帧先按真实屏幕投影作可见性判断，未建造时仅相交才向下让位，解除后按每 0.2 秒一个牌高收回。RepairClick、标题、金币和 1100 全部同根。复测进入、停留、回移、重开、完整牌面及点击目标，勿用静态层序作为通过证据。

## 开发检查

七个运行时文件 CodeVerify 0 issue，324/324 成员有文档，git diff --check 返回 0。另扫 Editor/MiniwowInnSystemSetup.cs 全文件有历史 OX007、OX018、OX019 及 OX015 review；新增 WaitingLayout 返回 JSON 第 1040 行 123 列也命中 OX019。主控已导入、统一 code 和 architecture 报通过，依主控要求未在导入中重写该文件。
