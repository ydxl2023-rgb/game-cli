# 上轮验收截图视觉复核

2026-12-02。按用户要求，仅检查上轮现有截图；本次未重新运行 Unity、未重新截图、未修改客户端代码或预制。此目录的比较图只是原截图的等比缩略拼接，原图未覆盖。

复核范围：`after/renders.json` 与 `after-safe/renders.json` 中 35 个状态 × 4 档高度 × 2 组，共 280 张；另检查验收单引用的 5 张现有 Play Mode 截图。`before` 属于实施前历史基线，不纳入本轮交付截图数量。

**撤回上一轮整体视觉验收通过的结论。** 原报告的按钮边界、编译、引用检查结果只能证明各自指标，不足以证明背景比例、图层连续性、元素互不遮挡，以及真实内容状态正确。

## 从现有截图确认的问题

| 编号 | 页面/状态 | 图中可见的问题 | 证据 |
| --- | --- | --- | --- |
| V01 | 登录、回城加载 | 人物、盾牌和门洞明显瘦长；回城加载也使用了同样变形的画面。四档高度、普通/安全区图均可见。属于背景美术比例问题，不是按钮边界问题。 | [登录对照](02-Login-UILogin-main.png)、[回城加载对照](35-BattleEntry-UIBattlePassage-loading.png) |
| V02 | 开场招募展示 | 从 1920 到 2400，人物和技能图标尺寸基本不变，背后的彩窗、墙面与圆台却随画面高度纵向拉长，背景与前景比例不一致。安全区版本又将整幅背景内缩，顶部和底部露出底色。 | [四比例对照](05-Home-UIHomeOpening-recruit.png) |
| V03 | 地图 | “回城休息中”牌子与头像栏、地区切换操作发生交叠。2160 普通图头像横穿牌子；2340/2400 安全区图中，牌子与头像栏也重叠。1920 的地区切换按钮压在牌子前方。按钮在屏内仍然会遮挡别的内容。 | [地图对照](26-BattleEntry-UIBattleEntry-map.png)、[2400 安全区原图](../after-safe/BattleEntry-UIBattleEntry-map-2400.png) |
| V04 | 集结，含 UIFight 和独立 UIBattlePassage | 短屏队伍圈和文字互相压叠，部分落入底部卡牌面板下面；1920 安全区图最明显，中央“队伍1”被面板遮住。独立子组件还显示传送门与第三队标记交叠。当前验收图本身不合格；没有据此断言运行时的动态世界投影一定相同。 | [整页集结](29-BattleEntry-UIFight-gather.png)、[子组件集结](32-BattleEntry-UIBattlePassage-gather.png) |
| V05 | 医院商品详情 | 1920 普通及安全区图中，详情底板直接盖住药瓶图标；2160 安全区图也遮住药瓶上部。长屏上详情底板和药瓶相对位置又不同。文字为空不影响对这个几何遮挡的判断。 | [详情对照](10-Hospital-UIHomeHospital-details.png)、[1920 安全区原图](../after-safe/Hospital-UIHomeHospital-details-1920.png) |
| V06 | 安全区下的背景/遮罩及结算图层 | 医院、旅店说明弹窗的暗遮罩没有连续覆盖全屏，底部露出未变暗的浅色横带；招募展示的背景也随安全区内缩。整页结算在安全区顶底露出棕色底层，长屏标题与卡片之间出现明显黑棕硬边色带。背景和遮罩的范围没有与内容安全区正确分开。结算色带应作为待修视觉问题，不能继续标为观感通过。 | [医院说明](11-Hospital-UIHomeHospital-information.png)、[旅店说明](17-Inn-UIInn-information.png)、[整页结算](30-BattleEntry-UIFight-result.png) |
| V07 | 铁匠铺安全区版 | 页面标题和内容向下移动后，背景上沿没有同步对应，标题上方多出一条金色面板横带；底部操作栏下也露出面板底色。普通版与安全区版的拼接边界不一致。截图能够确认边界错位，不能从空白图判断实际货架内容。 | [目录对照](20-Blacksmith-UIBlacksmith-catalog.png)、[英雄对照](21-Blacksmith-UIBlacksmith-heroes.png) |

## 验收证据缺口

1. **旅店详情未被展示。** 对普通/安全区四种高度分别比对 PNG 解码像素，`Inn-UIInn-details-*` 与对应 `Inn-UIInn-main-*` 全部完全相同，共 8 对。不能因为文件名叫 details 就算验证了详情状态。
2. **招募对话与电影缺少主体。** 对话图的立绘位置是白块；电影图没有视频画面。只能观察对话框或按钮的静态位置，不能确认立绘/视频比例。
3. **战斗和集结缺少实际战场。** 战斗图没有三路场景、人物和 Boss，集结图没有营地及真实行军人物；无法据此验收角色比例、血条、Boss HUD、飘字与世界投影的归属。集结中已可见的队伍标记遮挡仍须记为问题。
4. **数据与文字大量缺失。** 营地升级、打造确认、购买、统计、任务提示等图中有白色占位或空文字；铁匠铺、商城没有实际条目。不能确认真实名称、数值、长文本和列表内容的适配。白块不直接认定为运行态资源丢失，因为这些是未绑定数据的预览。
5. **独立子组件不等于完整页面。** 独立 UIBattlePassage 结算没有整页卡牌底板、头像和返回按钮，这些图片无法独自证明完整结算通过；不据此直接认定游戏中缺少这些对象。
6. **Play Mode 截图覆盖不足。** 5 张文件均为 384×633 的窗口截图。`home-1920.png` 实际是开场对话，另外四张是取水引导画面；没有四档登录背景或战斗/结算运行图。它们也不能作为四种 1080 像素原始画幅的直接对照。

## 35 个状态逐组记录

每行都检查了 1920、2160、2340、2400 的普通及安全区图，共 8 张。以下“未见明显问题”仅指图中已显示内容的几何观感，不表示完整产品状态通过。

| # | 状态 | 复核记录 |
| --- | --- | --- |
| [01](01-Launch-Launch-main.png) | Launch/main | 标题、背景人物与进度条未见登录页那种明显瘦长变形；四高度能观察到底部位置变化。 |
| [02](02-Login-UILogin-main.png) | UILogin/main | V01：背景美术比例明显错误。 |
| [03](03-Home-UIHome-main.png) | UIHome/main | HUD 上下锚点变化可见；中间无营地场景，动态资源/资料为空，不能验收完整 Home。 |
| [04](04-Home-UIHomeOpening-dialogue.png) | UIHomeOpening/dialogue | 已显示立绘、对话框和跳过控件未见明显新增几何问题；缺实际对话文字和场景。 |
| [05](05-Home-UIHomeOpening-recruit.png) | UIHomeOpening/recruit | V02、V06：背景纵向变形，安全区版背景内缩露底。 |
| [06](06-Home-UIHomeOpening-confirmation.png) | UIHomeOpening/confirmation | 弹窗整体居中，未见明显新增几何问题；正文和两个按钮文字为空。 |
| [07](07-Home-UIHomeSettlement-main.png) | UIHomeSettlement/main | 未见明显整页非等比变化；白色图标占位和文字缺失，不能确认真实升级内容。1920 安全区的关闭键与面板下边贴近，保留为观感复查点，未判定越界。 |
| [08](08-Hospital-UIHomeHospital-main.png) | UIHomeHospital/main | 房间图和人物未见明显随高度拉长；生产面板伸展可见，但缺实际库存与文字。 |
| [09](09-Hospital-UIHomeHospital-empty.png) | UIHomeHospital/empty | 空态提示可见，未见明显新增遮挡；缺实际业务标题/数值。 |
| [10](10-Hospital-UIHomeHospital-details.png) | UIHomeHospital/details | V05：短屏详情底板遮住药瓶。 |
| [11](11-Hospital-UIHomeHospital-information.png) | UIHomeHospital/information | V06：安全区外漏出未变暗的底边；说明正文为空。 |
| [12](12-Inn-UIInn-main.png) | UIInn/main | 房间和人物未见明显纵向形变；产品和材料分区可见，缺实际数据。 |
| [13](13-Inn-UIInn-empty.png) | UIInn/empty | 空态提示可见，未见明显新增几何问题。 |
| [14](14-Inn-UIInn-details.png) | UIInn/details | 8 张均与 main 对应图完全相同，详情没有实际展示，证据无效。 |
| [15](15-Inn-UIInn-rest.png) | UIInn/rest | 休息按钮显示；四高度未见按钮与食物/材料图标直接交叠，文字与数值仍不完整。 |
| [16](16-Inn-UIInn-repair.png) | UIInn/repair | 修复提示和按钮框显示，未见明显新增几何问题；按钮文字为空。 |
| [17](17-Inn-UIInn-information.png) | UIInn/information | V06：安全区外漏出未变暗的底边；说明正文为空。 |
| [18](18-Recruit-UIRecruit-dialogue.png) | UIRecruit/dialogue | 立绘为白块、无对话正文，无法验收主体比例。 |
| [19](19-Recruit-UIRecruit-movie.png) | UIRecruit/movie | 无电影画面，只剩跳过/重试文字，无法验收视频适配。 |
| [20](20-Blacksmith-UIBlacksmith-catalog.png) | UIBlacksmith/catalog | V07：安全区背景拼接边界错位；目录和上方场景缺失。 |
| [21](21-Blacksmith-UIBlacksmith-heroes.png) | UIBlacksmith/heroes | V07：同样的背景边界问题；英雄列表为空。 |
| [22](22-Blacksmith-UIBlacksmithConfirm-main.png) | UIBlacksmithConfirm/main | 面板、滑条、关闭键未见明显新增几何问题；物品为白块、实际费用/按钮文字缺失。 |
| [23](23-Shop-UIShop-main.png) | UIShop/main | 房间和人物未见明显纵向拉长，列表区域随高度增加；没有商品条目，不能验收列表内容。 |
| [24](24-Shop-UIShopPurchase-main.png) | UIShopPurchase/main | 弹窗和数量控件未见明显新增几何问题；商品图白块、名称和价格缺失。 |
| [25](25-Task-UITaskFinish-main.png) | UITaskFinish/main | 提示卷轴保持顶部位置，未见明显形变；任务正文为空。 |
| [26](26-BattleEntry-UIBattleEntry-map.png) | UIBattleEntry/map | V03：状态牌与头像栏/地区操作遮挡。地图美术的画幅变化本身未据图判定为拉伸，不能把正常裁切或等比放大误报为形变。 |
| [27](27-BattleEntry-UIBattleEntry-stage.png) | UIBattleEntry/stage | 列表、奖励与集结操作可见，未见当前图中的明显按钮重叠；标题/描述等为空，短屏关闭键较贴近面板。 |
| [28](28-BattleEntry-UIFight-battle.png) | UIFight/battle | 没有三路场景、人物、Boss；只能观察空 HUD，不能判为战斗视觉通过。 |
| [29](29-BattleEntry-UIFight-gather.png) | UIFight/gather | V04：队伍标记压叠/被面板遮住；场景和行军人物未显示。 |
| [30](30-BattleEntry-UIFight-result.png) | UIFight/result | V06：安全区露底及长屏背景色带；卡牌主要信息、按钮文字和真实结果数据缺失。 |
| [31](31-BattleEntry-UIFight-statistics.png) | UIFight/statistics | 只有空面板和关闭键，无统计条目，不具备内容验收依据。 |
| [32](32-BattleEntry-UIBattlePassage-gather.png) | UIBattlePassage/gather | V04：队伍标记压叠及传送门交叠；独立子组件预览缺场景。 |
| [33](33-BattleEntry-UIBattlePassage-result.png) | UIBattlePassage/result | 缺整页卡牌底板/头像/返回，不能作为完整结算证据；已显示图标未见明显新增形变。 |
| [34](34-BattleEntry-UIBattlePassage-statistics.png) | UIBattlePassage/statistics | 空统计面板，无法验收数据内容。 |
| [35](35-BattleEntry-UIBattlePassage-loading.png) | UIBattlePassage/loading | V01：回城加载背景同样明显瘦长变形。 |

`manifest.json` 记录 280 张原图路径和 SHA256；35 张比较图一行普通、一行安全区，列顺序固定为 1920 / 2160 / 2340 / 2400。复核没有把颜色面板的正常伸展都当成美术变形，也没有将预览缺失内容直接推断成运行态丢失资源。

本次只完成截图复核，以上问题尚未在本轮修复。
