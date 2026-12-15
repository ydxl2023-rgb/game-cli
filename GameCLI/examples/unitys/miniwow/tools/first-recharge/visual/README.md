# 首充查看页面原件与制作

本文只记录页面制作和静态核对。运行与签收结论以本单独立证据为准。文内路径相对产品目录。

## 可复现输入

- 本机 tools/find_resource.py 依赖的 research/resource-catalog/catalog.sqlite 不在恢复目录。改用 extracted-resources/path-manifest.json、FairyGUI 单件索引、原包 _fui.bytes、已安装精灵 SHA256 和同版清单查找。
- 在产品目录运行 python tools/first-recharge/visual/recover.py。它调用 tools/prebattle-fidelity/recover-assets.py 和 collect-effects.py。首次 Python HTTPS 握手及首次 curl Lord 请求未成功，后续同版请求已成功。四包由 DefaultPackage_106.202611191278.bytes 确认长度、MD5 和 CRC，逐件 PathID、URL、SHA256 见 research/downloaded-bundles/*.provenance.json。原始 bundle 和临时子对象在本机缓存。
- Lord 包 MD5 6d062d7be1e2b2846fe8762da7d6c8fd，品质扫光 664a21c25ab591199119544608cdef06，入口特效 bdf7b22b5dea8eeb63b007dc1bb9036c，角色 Spine 814d61041d12bc0e81e7778bacb23b18。重新解出的角色 PNG、skel.bytes、atlas.txt 与产品既有原件逐字节一致。角色及入口 SkeletonAnimation 的 _animationName 都为 animation，loop 都为 1。两个骨骼的原始 scale 分别约 0.00641 和 0.0065。
- python tools/first-recharge/visual/layout.py 使用既有 decode_ui、fairy_catalog、audit_original_ui 解出 layout.json。源包 Activity g8lmuvcn、Common g1d8o2bx、Lord h7lzbbau 的哈希、原控件、控制器、动效、列表和精灵裁边均在该文件。角色和入口使用原始 PMA 图集，UIUtils.ShowSpine / ShowUIEffect 的相机单位换算为 156 × 1.5 / 100。高品质奖励使用原 e_ui_daoju_saoguang_1，原粒子、网格、材质字段及依赖见 shine-source.json、shine-imports.json。
- 配置和图标准备好之后，在唯一目标 Unity 停止状态通过 MiniwowFirstRechargeSetup.Install(true) 和 Install(false) 依次预检、应用，或逐次写 client/Library/FirstRecharge.request 为 dry-run 与 apply 并回读同目录 FirstRecharge.json。编辑器使用 AssetDatabase、PrefabUtility、WidgetMetadataPrefabGenerator。入口制作后置。原生页生成后运行 python tools/first-recharge/visual/index.py，输出 resources.csv，64 条关联映射到 55 个不同路径，包含实际预制、原件、奖励和技能图标的 GUID 与 SHA256。
- 首次预检把 CommonText.Context 的语言 ID 1332835743 当作格式串而拒绝。随后经 LanguageConfig 解析并校验全部七个第 n 天原始标题。已回读干跑和应用成功。该制作结果不证明画面和玩家点击通过。

## 对应关系

|原始调用和配置|本地处理|
|---|---|
|UIFirstChargeView.OnInitialize、OnShow、HandleNotification；ActivityProxy.RequestFirstRechargeInit；FirstRechargeInitResponse|UIFirstRecharge.Bind、Active、Invalidate。用户批准的未购、资格日 1、无到期时间、价格 ￥6 由源表和活动侧提供。无充值升级页签、无发放和领取红点。未触发任何支付 API。|
|UIView.OnShow 的 in；FirstChargePage 720×1560；BlurBlackBG 与 Block|GrowthPopupBackdrop 捕获上一帧并显示 0.8 黑层。主体按 1.5 倍居中。原 720×662 Block 覆盖 y522～1184。底图其余可点击区域由 CloseClick 发出关闭请求。ApplyEntrance 还原 24 fps 的 0～12 帧，标题 11 帧、主体 9 帧、角色第 4 帧起 6 帧、角色名第 7 帧起 5 帧、价格第 6 帧起 6 帧。|
|SetDaysAndRedDot、SetCharge6；tbfirstrecharge.Reward|Day1 到 Day7 共七个原位置按钮。未购第 2～7 天锁定外观允许预览，选中图在按钮上层且不挡射线。按天读取正式配置的 Id 和 long Num，SyncGroup 绑定四个可复用的 UIChapterTaskReward，三项日关闭第四个。始终不消费 ExtReward。|
|GlobalTable.FirstChargeHighLevelRewards、CreateHighLevelEffect、DestroyHighLevelEffects|当前未购奖励中只有 30153 命中，沿用 MiniwowOpeningEffectsSetup.CreateEffect 和现有 BuildingUpgradeEffect 透明相机。切走及关闭时释放原粒子和渲染表面。原生重建材质使用产品现有粒子 Shader，需单独验证实际渲染。|
|UICommonItem.Init、OnClick；UICommonItemBubble.Refresh；ItemProxy.GetItemNum|普通道具与六星宠物蛋展示真实持有量，零持有为 0。PetEgg 用 EggStar 的数字 6 和 common_icon_10。复用章节页普通物品和英雄气泡，关闭只收起预览。|
|OnShowHeroBubble；UICommonShowHeroBubble.Refresh；UICommonSkill.OnClick；UISkillDetailCom.Refresh|InfoClick 与英雄激活物品打开 153 毁灭先知，原最高三项 1928、1119、6834。满星 24 对应 1530401、1530302、1530303。复用英雄页技能气泡、两段滚动文本和术语层，依实际星级展示未解锁门槛。|
|UIStatuePreviewView.OnShow、UIStatueDetailCom.Refresh、StatueProxy.GetQualityByQualityLevel|第 3 日 630408 原 GiveTotemEffect 指向 30408。Lord 独立遮罩、品阶 4、品质 8 / 2、法师攻击 1299、护甲 650、生命 5196，30400～30408 的 AddNum 合计 3。未获得时附加属性仅展示三个 ???，不创建实例。当前模板几何只覆盖本活动实际的这个圣印。|
|UIFirstChargeView.OnHide 与 UIView.Dispose|非缓存页面，Deactive 与 Unref 停止过渡、释放背景和监听器，框架 UnSync 解除子项与待返回图片。上层观察由 FirstRechargeSystem 持有，页内仅报告 IsPresented。|

原版首充页面的独立运行实录尚未找到。动效基准来自原版代码、FGUI 过渡与实际取回的骨骼和粒子。development 的 UISevenDayLogin.Invalidate 提供固定天列表参考，产品沿用本地 UIChapterTaskReward、UIHero 和 GrowthPopupBackdrop，目标包的 SyncGroup 只在绑定时按直接子节点顺序绑定，数据切换更新原模型。SyncScrollRect 通过新增和删除实例维护列表，Fancy 适合滚动窗口，此页最多四个并无滚动窗口。UIWidget.Ref 先关联 VM、执行 DelayInitialize 和 Bind，UISystem 打开之后才初始化业务展示，关闭时不再依赖传入一次性 VM。未刷新共享源码漂移基线。
