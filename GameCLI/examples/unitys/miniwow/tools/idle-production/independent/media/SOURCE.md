# MW-074 原始 UI 核查

本页只记录候选前的原始参考研究，无产品运行及正式验收结论。原作动态依据限恢复代码和组件，未据原作运行视频比对。

以 tools/first-battle/fidelity/exact/decode_ui.py 的 load_package、component 读取 extracted-resources/assets/data/ui/atlas 下原始包。TaxMainPage 的 infoBtn 额外按 FairyGUI Reader 定位子项段 6 的类型、标题、选中标题及图标，字符串表索引 42。校验 SHA256 如下。

|包|SHA256|
|---|---|
|Tax|81d4a638f3ef99552cd49676862f10e40819fcc6ba9ba087815b2f62192f81c5|
|Main|af11117d9e7d9e92566ae7724989bba9e5c92fed569cbd751dd3026526c6cf5d|
|Common|0224d5e27c5834aa0f0c72c6d5aeb031e75a800137bfc93734bae16229838202|

下列为 720×1560 原组件左上坐标及宽高。弹窗在 1080 宽下按 1.5 倍等比放大、居中，底栏随底部安全区。

|原组件|位置与大小|原件及内容|
|---|---|---|
|TaxMainPage.infoBtn|622,347,36,38|CommonButton 图标 ui://g1d8o2bxbwitbk343a 即 Common/images/common_button_10.png|
|n22、n26|64,390,593,309 及 156,511,406,69|Tax guaji_bg_3、Common common_bg_26_3|
|n7、timeTxt|250,466,108,34 及 360,466,112,34|累计时间与 HH:mm:ss，字号24，#602706 与 #206100|
|n31、n29、idleTxt|197,515,175,54 及 376,521,48,48 及 429,515,93,54|主线收益、small_gold、数量，字号40，#FFF5E4 与 #4FEC18|
|upTxt|179,592,361,32|居中，字号22，#602706，横向自动宽，中心 359.5|
|CommonInfoPage|21,353,677,812|BlurBlackBG 加 CommonPopupMiddle，common_bg_6 在 112,449,495,617|
|content、closeBtn|132,463,466,590 及 320,1164,80,85|CommonInfoContent 顶部对齐，字号22，#1F180D 行距13，CloseButton|
|MainPage.ExploreBtn|−5,1426,144,135|MainBigTab 内 RedDot 局部 95,2,27,28，ui://g1d8o2bxppaebk343r 即 Common/images/common_icon_12.png|

上述文本的原始尺寸不限制自动扩宽。TaxMainPage、TaxReportPage、IdlePage、CommonInfoPage、CommonButton、CommonButtonBig、CommonPopupMiddle、CommonPopupBig 的组件 transitions 均为空，不能据此排除页面管理器或代码驱动的动画。

恢复源码基于 research/code-study/managed/decompiled/HotUpdate/Zombie。BuildingInteractiveModule.cs 的 BuildingType.Tax 打开 Tax/TaxMainPage。全 HotUpdate 检索 Main/IdlePage 和 UIIdleView 仅返回 UIIdleView 类以及 ViewDefines 字符串与创建工厂，未见实际打开调用。LevelProxy.AfterRequestData 绑定 107009 到累计满仓，tbreddot 的 Parent 为 107001，UIMainTabsCom 绑定此父项到 ExploreBtn.RedDot。

UITaxMainView.OnShow、Init 等待税和挂机两源，OnSecond 按上限截断后交给 UIUtils.FormatTime(ms,3)，OnMinute 每60秒更新挂机量，OnHide 清响应并停计时。Refresh 取当前行 UpTxt 或产出速度已达上限，UIExtensions.FormatNum(long) 调 UIUtils.FormatNum，满万按千截断后显示一位小数，tblanguage.Res_wan 为 {0}万。OnClickReceiveBtn 等两响应后刷新并调用一次 ShowRewards。OnClickReportBtn 打开 TaxReportPage，OnClickInfoBtn 传入 Tax_Title 和 Tax_Info，UICommonInfoView.OnShow 把滚动位置复原到顶部。10秒门槛及两来源本地事务按用户批准规则独立核查。
