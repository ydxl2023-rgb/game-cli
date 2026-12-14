# MW-075 资源准备交付

2026-12-14。用户最新要求为“优先把缺失的资源准备好”“资源准备完就先停下来”。本次仅完成资源准备并停止，未继续商店业务、源Excel商品配置、页面装配/Metadata绑定、系统集成或正式整体验收。MW-075未改done；正式候选未冻结，轮次仍0/3。未提交、推送或发布。

## 已准备

- 六个原页面：ShopMainPage、MarketShopPage、ShopCommonComponent、ShopBuyPage、TradeMarketPage、TradeMarketLogPage，及其公共商品卡、确认、说明、资源栏和背包反馈依赖。实际递归解码50个组件的层级、基础几何、关系、控制器页和过渡轨道，另保留按钮/Label/ComboBox实例覆盖、按压反馈、各gear原始块及TierBox独立下拉组件/列表模板。不是用提取条目元数据代替层级研究。
- 79行原商品涉及的商品/价格币种、70049主动刷新物品、两页签及资源栏的Icon/SmallIcon。最终151项独立图片引用：93项新增、58项复用；均有原包ID/itemID、来源资产ID、源PNG/像素SHA256、消费位置、Unity路径、GUID和原scale9Grid映射。新增图像包含原裁切图透明边恢复；已有同名但不同画布的图保留，以原itemID后缀区分，未覆盖用户原图或更改旧引用。
- 到账落点`e_ui_wuping_huode_1`：按同版DefaultPackage_106.202611191278 manifest取得28880字节原bundle，MD5/CRC/大小通过；沿既有collector与原生粒子构建器恢复4个粒子、4材质、4纹理及原Transform/模块/vertex streams。复用已安装的精确UberParticle program 1移植Shader，无新近似Shader。
- 默认按钮声：原`ui_short.0.m4a`解码为PCM WAV，Unity实际读回0.162539676秒。未新增声音内容。
- 复用并读回11个根依赖：交易行Spine Skeleton/Atlas/Material、role_01 Skeleton/Atlas、两个既有升级粒子prefab、两款字体、BattleFont图集和既有粒子Shader。BattleFont的18个原glyph及数据来源另留记录。

## 资源验证

正式源与映射见[资源清单](resources/manifest.json)、[实际组件解码](resources/source-ui.json)、[非图片依赖](resources/dependencies.json)、[到账粒子源](resources/arrival-effect-source.json)、[位图字体](resources/bitmap-font.json)。原方法与使用位置见[SOURCE-AUDIT](SOURCE-AUDIT.md)，框架及源码漂移边界见[DEVELOPMENT-REFERENCE](DEVELOPMENT-REFERENCE.md)。

唯一Unity的原生preview通过后执行apply；原生读回检查151个Sprite的实际尺寸、九宫格、GUID，四粒子材质/Shader/纹理和上述复用依赖。151张图片逐项RGBA像素SHA相符，meta齐全，GUID唯一。工具编译通过；当前规则oathx-code/13对344个文件检查0error，新工具0issue，架构0error；最终Console error0、Stopped/unpaused。原始结果在`client/Library/GameCLI/ShopMarket/resources/`，正式哈希索引见[EVIDENCE](resources/EVIDENCE.json)。

首次原生apply已保存资源，但结果序列化Vector4触发normalized自引用异常。原始失败保留为`native-first-apply.json`；将报告改为四个标量后，仅执行inspect验证已保存资源。补核按钮实例覆盖增加4项已有资源引用；独立只读复核又发现TierBox的ComboBox独立dropdown未递归，以及rawHex漏读gearCount。补齐dropdown/popup/item及两张图引用（其中一张缺失），修正计数解析，并按GComboBox/GLabel实际读取格式核对实例覆盖，追加导入缺失背景后151项读回通过。上述是资源制作及记录修正，不是系统验收轮次或通过证据；没有借此启动业务实跑。

## 停止位置与继续条件

不同于制作方的自检，另一位Agent完成了[独立只读资源复核](RESOURCE-REVIEW.md)：151张图片、50组件/85个gear原始块、79商品的76条图标/页签URL、下拉菜单依赖、材质纹理与GUID均闭合，结论可在资源准备阶段收尾。该报告明确不是系统功能/UI动态/规范三签。

资源素材、源组件/动画证据和独立粒子资产已就位；金币/集市等交互页面的UGUI组装、VM/Metadata绑定、动画接线、业务时钟/事务/任务及动态实跑尚未开始，不能把本交付称为完整商店或UI还原完成。现有UIShop及购买弹窗未重建，未触发会牵连医院迁移的旧ShopSetup。

既有解码器语义解析gear 0/4/7，其他类型保留rawHex，后续页面装配须按实际用到的类型补读解释；未执行FGUI控制器、布局或过渡，不宣称动画播放已验。完整源码索引仍stale，未刷新baseline；后续业务实施前须补实查对应方法和原表，不能以本轮包索引或研究摘要代替。

本轮一直保持编辑态，未进入Play、录屏、换档或读取/写入PlayerPrefs，因此没有玩家档恢复操作。开工时HomeVillageEntity/ShopEntity等用户未提交修改原样保留。未启动装备、挂机、英雄或副本资源铺量。

## 复现入口

`prepare_resources.py`默认只写Library预演；`--apply`准备缺失独立PNG及文本证据。`prepare_resource_dependencies.py`沿既有恢复结果准备纹理、音频与非图片依赖；原bundle恢复和collector命令为：

```powershell
python -X utf8 tools/prebattle-fidelity/recover-assets.py --manifest research/chapter-two-original/DefaultPackage_106.202611191278.bytes --base-url https://res-xqsccc.hy11g.com/WeChat_106_Release assets_data_effects_prefabs_e_ui_wuping_huode_1.bundle
python -X utf8 tools/prebattle-fidelity/collect-effects.py e_ui_wuping_huode_1 --folder Assets/Data/Widgets/Shop/Resources/Effects --evidence-prefix tools/shop-market-system/resources/arrival-effect --output-root client/Library/GameCLI/ShopMarket/resources/staging
```

原生导入器`MiniwowShopResourcesSetup`只在本产品client停止编辑态消费`Library/GameCLI/ShopMarket/resources/native.request`的`preview`、`apply`或`inspect`；结果为同目录`native.response`。先preview，成功才apply；复核已有资源用inspect。保持初次清单的import/reuse历史和原失败证据，不用重跑覆盖历史。本轮正式源码、PNG/WAV、原生资产及meta、文本记录保留；原bundle/解码缓存/原始CLI沿既有忽略规则留本机。
