# 成长试炼 UI 机制、输入和资源

## 2026-12-15 试炼页宝箱和底板校正

旧辅助录像 `071511-5a02107a` 第一段 F368（15.340 秒）中，宝箱遮住积分刻度和日期，倒计时为浅黄字压白底。核对本地 Activity、Common 的 FUI 哈希与 `original.json` 一致。原作 `UITaskActivityView.OnInitialize` 绑定 `ScoreBoxBtn` 与 `Time`，`RefreshScoreProgress` 切换普通和可领态，`RefreshTime` 刷新文本。产品保留 `UIGrowthTrial.RefreshScore` 和现有时间绑定。

原版坐标中，积分条横向范围为 40～565，按钮左边为 569。原 `ScoreBox.n22` 和 `n15` 同时包含 0.5 倍缩放和水平镜像。此前制作器用负单位缩放覆盖原比例，图像从左上角向左展开。现用右上轴心和负半倍横向缩放，左边界保持 569，右边界为 711。普通、可领两态的下边界分别为 618、630，日期按钮起点为 634。换算到产品坐标仍统一乘 1.5。倒计时底板 `TaskActivityPage.n7` 与积分底板 `ScoreBox.n16` 使用原黑色和 0.5、0.7 透明度。

制作沿用 development 的 `ShopVisualRepair.Apply` 所用 `PrefabUtility.LoadPrefabContents`、`SaveAsPrefabAsset` 和 `finally` 卸载机制。源码漂移检查显示 `stale`，已重读该参考方法，未刷新共享基线。产品在现有 `GrowthTrialSetup` 加入 `header-dry-run` 与 `header-apply` 两个请求值，仍从 `client/Library/GrowthTrial.request` 读取，检查同目录 `GrowthTrial.json` 的 `ok`、`mode` 和 `images=4`。仅处理现有页面这四个图层，沿用原点击区域、资源和绑定。常规整页制作也使用相同换算。静态尺寸检查不能替代运行验收，需核对两个宝箱状态及倒计时实拍。

## 版本和来源

原包版本以研究目录 DefaultPackage_106.202611191278.bytes 为准。开发输入 [original.json](original.json) 由 [layout.py](layout.py) 调用既有 decode_ui 与 opening.audit_original_ui，从 Activity、Common 等原包解出控件、控制器、覆盖、坐标、列表、文字和九宫格。Activity FUI 的 SHA256 为 d963b8f9b829adea96da0b20e0eadbee7e8f9752d24f323b3cea6308a52ee4c5。TaskActivityPage 为 g8lmuvcn/xgzxf，TaskCom 为 xgzx19，ActivityScorePage 为 ic9l1d，ActivityScoreRewardCell 为 ic9l1f。21 个直接涉及的组件均未读到自定义过渡。按钮输入、定时刷新、飞行和特效另有实际代码。

- [effects.py](effects.py) 调用产品 recover-assets.py 和 collect-effects.py，从 WeChat_106_Release 同版清单下载宝箱光效、普通和额外扫光。校验条目大小、MD5 和 CRC，并复用已有入包特效。三个包没有出现在本地 resources.csv，故没有把 CSV 缺行当作既存哈希匹配。原始包和依赖的实际 SHA256、CAB、PathID、导入目标见 [effects-imports.json](effects-imports.json)。大体积原件和重建输入按现有忽略约定留在本机。
- [GrowthTrialSetup.cs](../../../client/Assets/Editor/GrowthTrialSetup.cs) 通过 Unity 停止态请求、AssetDatabase、PrefabUtility 和 WidgetMetadataPrefabGenerator 制作页面和任务行。请求文件为 client/Library/GrowthTrial.request，内容先 dry-run 再 apply。校验输出为 Library/GrowthTrial.json，两个 Widget 的 Metadata 另存于 Library/UIGrowthTrial[Row]-True/False.json。沿用签到制作流程，SevenDaySignSetup 增加试炼入口和解锁目录绑定模式，未重制签到页面。
- 背景来自 Background/act_bg_1、Activity/act_bg_2。活动页与碎片泡中的 act_button_1 来自不同包，各自保留原引用。CommonIcon/small_time 已有原裁片 44×48，原位偏移 2×0。其余新增裁片按原始大小、透明边和九宫格通过 Unity 还原。物品图标见 [icons.json](../icons.json)。头像 156 读取 GrowthTrialSetting.HeadIconPath。原英雄立绘用 BlacksmithHero.BodyIconPath。
- 宝箱材质 1Add_mat 的原始 _MainTex 引用为空。flares (1) 发射器使用启用的 TextureSheetAnimation 和 Sprite 模式，引用 CAB-7c247c3dc8d48ad883b1c298171a3944、PathID -6198399653629565551。校验以原始粒子表和预制实际绑定的 sprite_flare01 为准。只检查本页面实际依赖的材质。粒子由现有 MiniwowOpeningEffectsSetup 和 BuildingUpgradeEffect 恢复，透过 RenderTexture 叠加，原渲染器与本地 Shader 的动态一致性待实拍。

## 原方法和页面投影

下列方法位于 research/code-study/managed/decompiled/HotUpdate/Zombie。协议位于同级 zfoocs，相关 cfg 来自 research/config-study/tables。

|原始依据|投影及边界|
|---|---|
|UIMainView.OnShow、OnClickTaskBtn，UIMainActivitiesCom.IsOpened、OpenActivity|活动类型 5、tbactivitybase 1003、tbmainactivity 6。主城先按开放状态筛选。领取 61422 后才有 TrialOfGrowth 的功能资格。61423 的弱指引按 1055003 和 1055004 从实际第 4 个可见活动到 Tasks/0/GetBtn。未从签到和首充自动弹窗推导本活动自动打开。|
|UITaskActivityView.OnInitialize、OnShow、HandleNotification、OnHide|成长分支 IsGrowth=1、Tabs=0，隐藏模板页签、礼包和遗物。ActivityProxy.RequestTrialOfGrowthInit 回包有 int day、mainId、long endTime、dailyTasks、progress。当地页面用已开放的快照刷新，Tick 用剩余秒。HeroIcon 原控件 touchable=false，绑定 HeroInfoBtn 打开英雄详情泡。说明页按 UICommonInfoView 显示本期原文并回到首行。|
|SelectDay、OnClickDayTab、SelectTaskTab、TaskProxy.OrderTasks|优先选择最后一个可领日和最后一个可领组，回退到已开放末日和首组。原表 5 天 15 组，85 条由 TaskField 明列，跳过 90055。以 TaskName 分组，领取、进行、已领依次排列，组内按原表顺序。切换未来日期展示积分合计和按品质降序的汇总道具。红点只统计可领行。|
|SetTaskCom、OnClickGetBtn、OnClickGoBtn、OnClickLockBtn、TaskProxy.TaskReceiveRequest|任务按钮只传当前配置身份和期次，前往由原 JumpType 派发，未达标且没有导航时播放 GrowthFeedbackMotion。Backpack 成功后的 ReceiveActivityTaskRewards 才触发 Fly，首槽沿 UIExtensions.FlyItemToTarget 在 0.6 秒内到积分条并缩至 0.3，其余按 FlyToBag 到右下角并缩至 0，背包随后脉冲和淡出。|
|RefreshScoreProgress、UIActivityScoreView.Refresh、ActivityProxy.RequestTrialOfGrowthReceive|积分条按各 ProgressValue/最大值定位，普通和额外状态分别由领取记录决定，额外锁取自 HightCondition。两个真实覆盖按钮分别携带 progressID 与 isEx，对应请求 id 和 highReward。到分后显示覆盖按钮与扫光，额外资格仍由业务侧拒绝。已领取行按 GearLook 透明度 0.3。阶段成功后才走公共奖励层。|
|UICommonItem.OnClick、UICommonItemBubble.Refresh、OnClickHeroInfoBtn、OnClickJumpBtn|普通物品读取库存、描述和图标。31145 和 31156 可查看碎片对应英雄 145、156 的展示属性和技能。只有积分列表中 jump=true 才显示获取途径，对应 9003001。公共结果页临时接管同一详情层，退出后还原。|

## 目标框架和验证边界

development 的 UISevenDayLoginSlot 使用 FancyViewCell，适用于虚拟列表。目标包 SyncGroup 固定直接子节点，FancyView 与 FancyGridScrollView 需要自己的 Cell 和滚动容器。本页按产品 UIDailyTask、UIChapterTask 的 SyncScrollRect 和 VList 实现可变行及嵌套奖励。Viewport 的直接子节点包含禁用原型，列表增删由框架绑定和解绑。进度更新复用当前行，排序或状态改变时重新建行，BindKey 根据实际索引绑定，Unref 立即释放旧目标。固定的日期、组、阶段通过原生序列化控件刷新，数量按导出的配置生成，改变结构需要重新制作预制。

UISystem.OpenWidget 通过 loadingMap 处理关闭后加载，TryGetWidget 查当前非缓存页面，CloseWidget(Type[]) 取消未完成请求。页面 Deactive 停止飞行动画和快照等待，Unref 解除固定监听、详情回调及阶段控件。弹窗沿用 GrowthPopupBackdrop 捕获实际下层帧。原版 720×1560 映射到产品宽 1080，按 1.5 倍转换。任务区域随安全区高度拉伸，底栏贴底，预览和弹窗由 HomePopupFit 限制上界。

当前第 11～14 章未开放。本记录只描述静态原件与实现，不签署合法开放、实点、引导层级、任务领取、动效、四种尺寸、重开、重启或迟到回调。上述项目需在自然取得 61422 收据后按实际活动入口顺序重新核验。

## 原生制作取证

原始日志位于 client/Library/GameCLI/MW040。首次特效提取时本地 CSV 没有该三包，随后用同版清单验证。早期 compile1 有 VList 非 IEnumerable 的编译失败，改为下标读取。ui2.json 在制作时错误地要求原 1Add_mat 有主纹理，核 UVModule 后纠正校验。dry4.json 和 apply4.json 已完成 51 个图片输入、两份原生预制和 11 个材质共 15 个 pass 的制作检查。代码检查以主集成最新记录为准。

[原生索引](native-index.json) 将资源键、目标路径、GUID 和 SHA256 关联。基于此版预制只读检查，页面 54 项和任务行 10 项 Metadata 名称与 VM 声明顺序相同，各项指向唯一且存在的本地组件，所检序列化本地引用可解析。额外的 Inspector 和玩家交互验证未计入该检查。上述证据只针对索引内哈希。
