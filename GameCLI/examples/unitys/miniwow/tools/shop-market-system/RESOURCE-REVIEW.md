# Shop 资源准备独立只读复核

2026-12-14。结论：**最终资源准备候选可收尾**；本次发现的两项缺口均已由制作方修复并复核。此结论仅覆盖资源文件、来源和依赖证据，不是 MW-075 系统验收，不证明页面已装配、业务已完成或动态表现已还原。复核者未操作 Unity，未修改产品代码或资产，只写本文件。

## 候选与结果

最终 `resources/manifest.json` 为151图片引用：93新增、58复用；`source-ui.json` 为50组件。实际读到 `client/Library/GameCLI/ShopMarket/resources/native-final.json`：ok=true、dryRun=false、151图片、4粒子节点、11复用根、systemAcceptance=false。最终落点特效 GUID 为 `9733b07b0a604744a88618c1d9485901`。

|核对项|独立只读结果|
|---|---|
|原页面/公共组件|直接读取原 shop/common 包，核六个Shop页面、CommonCheckBox/CommonInfoPage/CommonItem/BagImgCom及递归组件；最终所有已解码ui:// URL在图片、组件或声明外部项中均有身份落点，未发现未闭合URL|
|79商品与两页签|直接从原tbshop提取AuctionHouse/Material/GoldShop共79行，再取Goods、全部Price、tbglobal免费刷新币、tbshopshow资源栏；37物品的Icon/SmallIcon及两页签共76 URL均在manifest；未见商品Tag或Star引入额外图依赖|
|实际图片与裁切|151张实际PNG逐张读取；以原提取图按sprite.original_size/offset补透明边后，尺寸及全部RGBA字节与产品PNG一致；不是只比文件名或PNG编码hash|
|导入与GUID|151张meta均存在且为Sprite(textureType8)，spriteBorder与清单一致；meta GUID逐项匹配native-final中的GUID。初始149候选另逐项校验过sourceSha256/pixelSha256，新增两图也纳入最终像素/meta检查|
|Label/Button实例|读取原raw block6，extension11 Label实例未发现额外icon override；最终buttonOverrides进入依赖遍历。下拉组件与模板缺口已补，见下文|
|粒子纹理/材质|4纹理和音频、11复用根实际文件hash均匹配dependencies；原4材质除_MainTex外其余序列化TexEnv引用均为空，_MainTex四个pathID对应已准备纹理；新特效prefab及mat中所有非零GUID均能在Assets的meta解析|
|复用依赖|native-final列出的11根及其Assets依赖文件均存在，覆盖交易行Spine、role_01、字体/位图字体atlas、升级特效、粒子shader；没有因只列根资产而遗漏已声明依赖文件|
|音频/字体|ui_short为实际可读PCM WAV，mono/44100Hz/16bit/7168采样，约0.16254秒；AAC→PCM差异已记录。BattleFont记录18glyph并复用现有atlas；两个TTF根和meta存在|
|原机制范围|原六Shop页面自身无transition；公共确认in、CommonItem/HeroStar等动画记录、按钮sound/downEffect、默认ui_short声、飞物和落点特效资料已覆盖。未将有JSON记录描述成可运行页面|

原调用依据沿用 [SOURCE-AUDIT.md](SOURCE-AUDIT.md) 中实际方法定位：`UIShopMainView`的页签/说明，`UIMarketShopView`的免费/刷新确认，`UIExtensions.cs:143–211`的CommonItem→BagImgCom→e_ui_wuping_huode_1，`StartGame.cs:65–66`默认点击声，`UITradeMarketView.cs:164,490–521`的交易行背景与role_01，`UIBuildingPanel.cs:58,113`升级特效。

## 本轮发现与修复复核

1. **下拉组件遗漏，已修复。** 初始48组件只遍历TierBox children，未读extension13的dropdown。原TierBox block6是`ui://nshnf8kwh9cgbk340e`，对应TierBox_popup；其list模板指向`ui://nshnf8kwh9cgbk340d`，对应TierBox_item。最终source-ui增加这两个组件；shop_button_4_1新增导入、shop_button_3_1复用；总量变为50组件151图片。最终原引用、图片像素/meta/native结果复核通过。
2. **gear原始证据截断，已修复。** 初版在seek(child,2)后漏读gearCount，把count当length。TierBox/n0实际gear字节`0000000001000c00`原记为`00`。制作方补读并assert数量后重新生成。独立遍历最终50组件的85个gear，逐块与原包长度/字节比较，全部一致。

未发现新的资源准备阻断项。上述修复属于同一次资源准备复核，不构成正式系统验收轮次。

## 证据局限与停止边界

source-ui保留作者层级/relations/controllers/transitions，但现解码器只解释gear0/4/7；其余gear虽完整保留原始块，仍未解释成运行语义。几何、控制器切换、动画缓动、屏幕适配、按钮射线、音量/听感及特效实际渲染均未在本复核运行验证。shader是已安装原程序移植的复用，不据原program/hash宣称像素一致。

资源清单覆盖当前指定的Shop与公共依赖；装备分支的静态依赖准备不代表装备交易、其他商城或完整装备基础系统交付。页面Prefab/Metadata装配、购买/刷新/限购/存档/消费者接入仍属后续获授权实施。本阶段按用户要求资源完成即停，不启动第二系统、不签MW-075完成。

最终证据文件SHA256：

|文件|SHA256|
|---|---|
|resources/manifest.json|edfdc7b86c4eb2cdf348eb43a39881c9d11fbdba46f76fb5c33afdf9cc0d2f5a|
|resources/source-ui.json|4961db627c865c4e2ce9fac1829b5ded79e8e89e7df367b7a34763acb6e002a7|
|resources/dependencies.json|8e64f3626e8292b5815c2570246803c775f4e6863595aa79d0bb6cd59f85d7b7|
|resources/arrival-effect-source.json|5a0e26ad56fc2cc983412a0ff81f2b70e16782db1f6e1bd2d468b04f8ccdf469|
|resources/bitmap-font.json|266e03430a8cd23623b5fd8a90c87c59594f4ed13a11392d3f071621cbeea7e0|
