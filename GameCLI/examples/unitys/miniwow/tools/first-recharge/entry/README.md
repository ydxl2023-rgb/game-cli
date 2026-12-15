# 首充活动入口与解锁页

## 原版依据和产品对应

UIMainView.OnShow 先刷新活动，再请求弹窗。ActivityProxy.RequestInitData 读取服务端列表，OnActivityStatusUpdate 分别处理 show 和 open。UIMainActivitiesCom.IsOpened 对首充读 open。Refresh 按 tbmainactivity 原顺序过滤，竞技冲刺去重，追加推送礼包，超过 8 个才收起到 7 个加抽屉。当前产品最多 5 个预制活动，首充排序在商城之后、七日签到之前。保留其他入口原有顺序。AddActivityButton 绑定 Type、Name、Icon、Effect、红点与真实按钮，OnSecond 的不足一天轮转在本次无期限状态不触发。FirstRecharge 活动类型 2，主城表 ID 2，红点 118001。未购买没有可领日，不伪造红点。

原版 GuideManager.GuideFinger → UIUtils.GetComByPath → GetChildCom 对数字参数调用 GList.ScrollToView、ItemIndexToChildIndex，再 GetChildAt。1055005 是 Weak、NeedSave=false，参数 Main/MainPage/ActivityButtonListCom/Activities/0。若商城开放，原表首充实际显示索引为 1，索引 0 是商城。产品按本单要求保留原引导键，在预制制作时用 HomeEntryRoute.FirstPurchase 查 Home.xlsx 已有 ID 104，将键与原 UITaskGuideFinger 绑定在该条目 Metadata 的 openClick 按钮上，不依赖当前显示序号。隐藏时按钮子树停用，TaskGuideTarget.OnDisable 注销，重新可见再注册。未修改其他活动的引导。引导点击成功和页面实际呈现分开处理。

development 源码漂移检查 stale，涉及 HomeEvents.cs 的历史事件枚举不能覆盖当前产品。复核 development/UIHome 初始化活动列表和 Invalidate、UIActivityEntry.Ref/Unref，以及目标 MetadataSyncFactory.SyncGroup、SyncVisible、SyncClick。延用目标 UIHome.Invalidate 的 VList、一次 Ref 和可见项重排。SyncGroup 按直接子节点顺序绑定，需要同步 Home.json、Entries 层级与 entryOrder。绑定只改预制顺序，不改变 VM 元数据。UIHomeEntry.Bind 传稳定 ID，HomeEntity.RequestEntry 在发布 HomeEntryRequested 前复核。Entry104 在已有 120×135 热区内，三列水平步长 132、竖直 142。入口关闭时其他四项保留原位置。当前 HUD 根由 SafeArea 处理，几何推算不能替代实点。

## 原件与制作

原 FGUI Main/ActivityButtonListCom 为 ui://1pyb9685m672bk34en，按钮 ui://1pyb9685m672bk34eq，84×84，effect 挂点 (42,42)，见 tools/home-ui/COMPONENTS.md。适配到原有 Home 热区，图标中心对齐，纵向 63。原始特效来自同版 DefaultPackage_106.202611191278，见相邻 visual/recover.py 和 visual/extracted-resources/_subassets/assets_data_effects_prefabs_e_ui_shouchong_icon_1.bundle。MonoBehaviour 1910767135080591718 指向 SkeletonData 442844540316971788，动画 animation，loop 1，timeScale 1。Transform 8357015540655733050 为单位变换。原始 extracted-resources/assets/data/spines/e_ui_shouchong_icon_1 文件 SHA256 如下。

|文件|SHA256|
|---|---|
|skel.bytes|D23FF16D663CA83A64ED3AF34AC00FD0C15EEF494C7841DD8F7FA401E058A66F|
|atlas.txt|7D596EAED9170872325AB5F2BCFA0515A72D67EB275FA3EAC07371B01FEC2DA1|
|png|ABAD698F4AF4A7BB6BB9A17A1C838C8B68F2CEE5ED390D78DD830A6C5C8A2D21|

沿用原 SkeletonData.scale 0.0065、StageCamera 比例和宽度适配，SkeletonGraphic 倍率为 156 × 1.5 / 100，使用 PMA 普通和叠加材质。入口图形和手指禁用射线，点击由原按钮接收。

仅在完成 Home.xlsx 官方编辑、tools/home-ui/export_config.py、HomeFeature 正式导表和 visual 原件制作后，在停止状态通过 UnityCLI 调用 MiniwowFirstRechargeEntrySetup.Install，先 true 后 false。跨页同步仅更新 UIFeatureUnlock 两组平行引用。1043 与 1028 共用 Function_1.png，GUID 59c260c09bdb7b647a45c9d3bebc4054。解锁标题 CommonText 17001043 → Language 1151860202。旧单历史 configure.py 仅覆盖最初 6 行，不用其重写当前导表。解锁制作工具按配置行映射图标，允许多个身份引用同一原件。

## 验证边界

离线 Roslyn 以当前 Bee editor 引用、两个修改脚本及 MiniwowBattleMapSetup.cs 编译通过。单独引用旧 Editor 程序集无法读取 internal Ease，扩大为全部 Editor 源时 GameCliUguiImporter.cs:109 在此离线参数下出现 CS1579。正式编译、原生保存、动态状态与独立验收以主交付记录为准。本说明不代表运行通过。
