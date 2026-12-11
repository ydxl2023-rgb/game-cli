# 独立验收缺陷与修复

最终状态（候选07）：全部已确认产品缺陷均修复并经独立影响复验关闭，开放缺陷零。以下按发现时点保留原失败、待验及安全停止历史；当前最终判定以末尾收口表和acceptance/ACCEPTANCE-SUMMARY.json为准。

## R01：铁匠升级按钮继承禁用状态

候选01，R从未改动的真实60756检查点正常进入，探索1→2扣83003×1、奖励50钻，60757实际手领后金币22871、铁匠1、passed101004、村庄3。实际走到60002打开铁匠，UpgradeClick可见并独占射线，却持续interactable=false，阻断升级；未发送升级业务请求。

原始run：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261207-173959-party-growth-first-weapon-hero139`。页面`019-actual-blacksmith-before-upgrade.json`，原始录制`018-natural-blacksmith-generic-upgrade-raw-manifest.json`，失败、真实业务状态及租约归还`r-candidate01-return.json`全部保留。R收尾6725文件无漂移、完整本次namespace7逐值相同、Stopped/unpaused、无活动backup。

根因：原生作者复制医院UpgradeClick时保留了prefab中的禁用属性。医院原目标ConsumerPagePresentation.InvalidateUpgrade在实际展示时显式将upgradeButton.interactable=true；铁匠复用该外观而不含该医院投影，因此不会恢复。原作费用不足仍可点击并显示拒绝，实际前置控制由已有区域显隐/事务校验承担，不应以禁用按钮代替。

M窄修MiniwowBuildingGrowthSetup：制作时为UpgradeClick和UpgradeGo设置常态interactable=true；没有修改经济、开放条件、VM、Metadata或点击提交时点。仅重新应用ApplyForgeCost。候选02 SHA44d61040069a51f7bc66572eaf0985807de2e73358bf75c398d1883829d74401；delta-from01.json仅作者和铁匠prefab两文件，无增删。静态/架构检查、正式Metadata验证及Console0通过。原生源按钮raw属性的只读证据保留candidate02/button-source-evidence.json，R01旧快照字段为IsInteractable有效值，不能将它单独解读为raw。独立复验仍待结果；探索有效原始证据按精确依赖保留，不重复制造升级道具或奖励。

R已在候选02正常点击、提交铁匠1→2、手领60860，两个职业各自合法首把全链通过：139 run175625、125 run181906；分别206/211真实帧审计成交首帧约0.545/0.523秒，后续反馈及完整重启、原档恢复有效。具体媒体与业务结论以R报告及独立媒体索引为准；本项阻断已完成当前02复验。

## 条件说明：内部关卡ID代替原场景/关卡名称

M/B只读原源码与冻结输入确认：新铁匠未达PassedBoss时直接显示101004。原PlayerProxy.GetConditionDesc读取SceneName+BattleName+通关，应为“霍尔山4.林间岔路通关”。当前BattleEntry.TitleTextID与NameTextID逐项对应原字段；AreaTitleTextID是另一处“新生平原”地区名，不能误用。

B已在condition-description-patch独立目录准备代码与源Excel文本契约，尚未写入候选02；R当前仍在其余真实链验收，实际条件页拒绝/可读性待核。该补丁不改原条件判定、权威passedStages、费用或提交。

后续：M已按正式Excel编辑/导出流程集成候选03，原TitleTextID/NameTextID投影正确。195318封闭run的`003-current-original-named-condition.json`含完整“升级条件: <color=#FD2B2B>霍尔山4.林间岔路通关</color>”，但`004-current-original-named-condition.png`原生1080画面只可见“升级条件:”，条件名完全不可见。独立媒体另核rect417×48、preferred438×76，换行/裁切为待查原因，不作为已确认根因。此项仍失败，不能以正确字符串或原条件拒绝成功宣称可见修复通过。物理Esc后未继续桌面操作；待用户答复恢复验收后修复并独立复验。

## 成功背景：静态捕获、0.8黑层及原栈可见性缺失

独立媒体与R实际查看C01截图009及升级scan/inspect：成功页底层2→3、升级、地区切换和任务条仍明显叠读。当前探索作者和铁匠结果统一0.65黑层、live底；原Common BlurBlackBG的BlackBack为0.8，并由原UIManager截取720宽静态RT。

按实际原方法修订结论：Graphics.Blit没有传blurMat，不依据“BlurPage”名称宣称原有Gaussian或其他材质卷积。探索Popup与已有Popup同栈时隐藏原顶页，不OnHide/销毁，关页恢复；Level/Horn与Screen地图不同栈不隐藏地图。铁匠原BuildingProxy使用UIType.Top，刻意不HideTopView，但仍捕获静态RT和0.8黑层。

A正在新目录准备仅本批五页的产品表现组件和窄原生补丁，保留现UISystem加载/关闭/取消、Widget/VM/Metadata。当前未修改候选02，尚不能签收原UI/动态；最终修复需独立核捕获、显隐、返回及RT/协程清理，按精确依赖保留无关已通过经济链。

后续：候选03已集成`GrowthPopupBackdrop`及正式原生预制补丁。当前源码/架构/编译、Console和Metadata/引用检查通过；实际五页捕获、父页精确恢复、延后动画、取消和RT清理尚未完成独立验收，不因修复已集成而解除。195318最终UIrun因物理Esc取消；`escape-safety/r01`确认本次原用户namespace7精确恢复、Stopped/unpaused、无活动backup，候选03的6764文件无漂移。该安全恢复仅关闭测试，不替代功能或UI通过。

## MEDIA-04：原Tips条运行时零宽与排序丢失

候选04已经按原`TipsBar.in`正式制作两秒动画和素材，但独立运行205126的等级/号角不足提示仍失败：028/037原生PNG为逐字竖排，027/036文本实际rect为0×94.5、屏幕xMin=xMax=540，生成8/7行，背景不具备原全宽形态。独立媒体先scan/inspect，再为明确几何疑点取3.6/14.0秒完整帧，复核同样事实。不能以alpha、Animator进度或正确文本声称原UI通过。

210209铁匠不足提示水平可读且两秒后真实隐藏，账本不变，但active Canvas.overrideSorting=false、sortingOrder2，未达到目标原Top层+499的503。inactive后的属性不代表实际渲染排序，不用于虚构已渲染缺陷；active期间的错误已由R独立确认。205126末尾另一项“90帧即应隐藏”的观察断言仅是工具在Animator更新后、下一次Mono.Update隐藏前读取，R已改为等实际owner结束；与本产品布局/排序缺陷分别保留。

已读目标UISystem两种CreateWidget均在父节点中清offset，不提供子控件全屏尺寸契约；BindWidget排序只处理Widget根Canvas。原`UIManager.SetAdaptiveCom`则明确按Screen/UIContentScaler设宽高，`UIUtils.Tips`随后调用SetLayer。原生prefab已写Stretch/503仍不足以证明运行时有效；没有证据宣称框架主动遍历并重写所有子Canvas。候选05拟在真实显示阶段沿现Canvas viewport映射明确适配Tip及层级，不改共享UISystem/场景，不增加管理框架或经济状态。

M同时补五个原截图/黑层的实际viewport尺寸映射，避免零尺寸父根使Stretch背景失效；沿已有SafeAreaLayout坐标转换机制，仍由原Widget持有RT/取消/父页借用。此处为相关风险修复，五页最终实际bounds、截图像素、遮罩、父恢复及释放尚待05独立验收，不提前解除MEDIA-01。

05独立复验已证实四页不足及六爪绿制造拒绝的全宽原Tips、active503层级、两秒自动隐藏、关页/Return清理。215039补足六视口五Popup完整bounds、父页精确恢复/Top祖先组件不变、静态像素/重复Capture、五pending关闭、正式9预制与资源释放；214636真实CustomEditor Layout/Repaint及stale-hash共42例通过。213331要求Forge根本身必须有Canvas/Raycaster的断言是工具假设错误：两根均null而沿实际layer祖先正常渲染，已用同一祖先组件ID/状态before/after确认，不列产品缺陷。

## UI05-01：静态截图背景上下倒置

05真实全屏背景首次可见后，213331/008与017原生截图以及独立媒体确认：前景面板正向，“地区切换”等底部背景搬到顶部且文字倒置。215039实际GPU为WindowsEditor/Direct3D11、graphicsUVStartsAtTop=true，snapshot UV为[0,0,1,1]、scale1，RT720×1280已创建；不是Rect或父页隐藏问题。

已核原UIManager是Camera.Render→RT→plain Blit→NTexture/GLoader，目标采用已渲染backbuffer的ScreenCaptureIntoRenderTexture；目标RawImage.OnPopulateMesh按uvRect直接取样，实际URP Blitter/RenderingUtils按graphicsUVStartsAtTop处理该图形API方向。06仅在本组件提交截图时按API约定设置snapshot.uvRect，不改纹理字节、尺寸、0.8黑层、原曲线或资源/父页生命周期，不修改全局RawImage及相机粒子纹理。来源和当前GPU证据见m/backdrop-uv-source.json。必须等待06当前独立画面复验才解除，05其它精确不变证据保留。

## UI06-01 / MEDIA-05：号角Fill固定尺寸叠加

R在C06 run220759只读frame171确证真实4/20、Slider value .2，轨709.5×36，Fill851.4×72且越右端。原StaminaBar满条473×24，不是超库存；目标Slider只改anchor而固定sizeDelta未清。C07只改作者和现有预制Fill sizeDelta/anchoredPosition为0，正式CLI收据horn-fill07/01..07证明其它节点、引用及meta不变。原来源m/horn-fill-source.json，候选SHA dce61a68450a2c68904eedc6bcfee838793d6b87982c792a8a5b5937082033a0。独立实际4/20及0/full展示边界复验待R，不以编译或组件值代替可见通过。

C06五页背景方向、实际UV/API、关闭/Return/reopen/资源清理已由R run220759通过，原用户namespace7精确恢复。独立媒体最终方向结论待增量报告；旧05倒置和06号角失败证据保留，不以07补丁抹除。

## 最终独立收口（C07）

|缺陷|修复与独立复验|状态|
|---|---|---|
|R01升级按钮禁用|C02；175625/181906两职业真实升级、制造交易|关闭|
|MEDIA-03条件名裁切/原关名|C04；205126六原生视图及射线|关闭|
|MEDIA-02/04原Tips零宽/排序|C05；213331四拒绝及215039六爪不足、两秒过程|关闭|
|MEDIA-01 / UI05-01截图/父层/方向|C05几何/资源清理+C06方向；215039/220759，独立scan/inspect|关闭|
|MEDIA-05 / UI06-01号角Fill|C07；222214真实4/20六视图、声明UI0/.2/1及四端点片|关闭|

R与R2最终分别签功能、UI动态、代码规范通过。38段9741原始帧、440引用文件哈希零不一致；原用户完整namespace7逐值恢复、双备份核验、Stopped/unpaused、无activebackup、6790候选文件未变。历史工具早读Animator/误要求Top根Canvas的断言不是产品缺陷；历史Esc安全恢复仍保留，不算未执行UI通过。最终独立摘要、REPORT/MATRIX及运行/媒体索引是当前签收依据。
