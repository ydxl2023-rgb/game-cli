# MW-059 UI 独立复核

R，2026-12-04；仅059候选01，SHA `fafb424adfab2ba8a251bf7007e2f0bdd99887b8239fa3f81786ddb04db91ebc`。业务6项索引见SUMMARY-059.json；本页细化UI，不增加功能通过计数。

|页面/状态|U1来源与结构|U2编队|U3多人战斗|U4真实输入|U5适配|U6动态/生命周期|
|---|---|---|---|---|---|---|
|原常规招募主页面、三候选|passed：原HeroCallMainView/CallingView及既有Hero包FGUI结构与独立素材；三位143/127/139保留；当前任务/库存为实际状态|059不涉及编队，此子范围不适用；不得豁免最终063|059不涉及战斗；最终060必验|passed：原Horn射线打开，DrawClick/CloseClick实际命中；入口在世界视角外时明确使用位置专项夹具，不算自然导航|passed：1920/2400 full及top96/bottom64模拟safe真实关页/重开；2160/2340快速几何。Draw/Close在安全区，无关键遮挡或背景断带|passed：关页恢复HUD与输入，多次打开不额外扣费，不因刷新重抽|
|Calling轮转|passed：原Calling资源与source light/gray顺序，未用静态屏代替|同上|同上|passed：真实Draw提交后启动；表现期间新请求不结算|沿用同一正式页面的锚点方案；本次不逐尺寸重跑所有动画|passed：自然约12.11秒、27次原生状态变化，三张连续帧及读取；未注入结束事件|
|新英雄127/143结果|passed：实际对应肖像、职业标记、个人碎片图标和名称，不再固定139；结果独立图块组成|同上|同上|passed：ResultCloseClick真实射线确认，仅清本次pending；回原主页面允许下一次合法抽取|passed：1920full/2400safe当前实际结果截图与射线；人物等比，正文与进度可见|passed：动画自然结束后才可点结果，收据与结果不因表现重放改变|
|重复139结果、+10碎片|passed：原139肖像和Mage标记、31139图标；画面10/15和+10与实际保存31139×10一致|同上|同上|passed：结果确认不再扣费；不足Draw有实际反馈|passed：正常范围内文字/图标可辨认；无关键遮挡|passed：未确认完整Stop/Play、Return重开均保相同结果；确认一次后旧ack不能清新pending|

证据等级：本次对照原客户端实际方法与FGUI/资源身份，并看当前候选实际画面；未声称对原作同阶段账号进行新的线上实测。既有素材恢复有同版本manifest与对象身份记录。任务状态、库存、拥有英雄及后续本地池与参考状态差异均明确；不据此重新设计页面。

关键当前画面/状态位于 `client/Library/GameCLI/MultiPartyBattle/acceptance/`：

- `20261204-111125-s2-two-calls/`：原主页面、127/143真实结果、对应扣费和收据。
- `20261204-112129-059-boundaries/duplicate139-result.png`、`duplicate-visible-ui.json`：真实重复139、10/15及+10；pending重启和不足反馈。
- `20261204-112324-059-free-ui/`：1920/2400 full/safe四张主页面、两张结果、各尺寸geometry、真实close/reopen及免费事务。
- `20261204-113139-059-legacy-pending-dynamic/native-frame-transitions.json`、`dynamic-sample-0..2.png`：原生动态读取与连续关键帧；该轮Console原生GC域消息如实保留，Console通过使用下一项干净复查。
- `20261204-114011-059-clean-domain-recheck/`：无外部观察程序集的新Play，三张实际动画帧、自然结果、未确认Return/重开、最终关页；Console在新Play、运行后与Stop后均0。

世界Horn初始投影x1796超出1080屏幕，最初点击拒绝被记录为视角前置。现有PlaceAtResident60004仅定位测试玩家，随后原按钮投影约x683/y1046且最上射线handler=HornClick，实际点击；没有用该夹具解锁任何能力。最终I01必须通过真实移动/导航到入口，不复用该位置夹具来宣称自然全链。

多人与战斗页U2/U3、其余系统的U1/U4/U5/U6仍待最终候选验收。本报告不是全批UI六门槛已通过的结论。
