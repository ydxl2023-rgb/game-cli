# 七日签到原件与原生制作

## 证据边界

本页只记录制作和静态核对。没有通过修改存档、启动页面或跳过前置拍摄画面。原工程 research、wxecf0e106809a477d 目录未发现对应运行原片。界面依据为本机原包控件、图集、反编译调用及粒子模块。实际打开、可点击区域、指引到达、日切刷新、动效节奏、遮挡与回收须待自然开放后观察，静态尺寸不代签。

[原始组件与图片清单](original.json)保留 5 个 FGUI 包 SHA256、11 个组件、20 张消费图片的原包 ID、源路径、透明裁边、九宫格及目标路径。[原生索引](native-index.json)记录制作后的 Sprite、特效、页面 GUID 及 SHA256。对每张目标 PNG 按原 offset 取区域比对 RGBA，并复核 original_size，20/20 一致。Main_hub_button_29 沿用已还原透明边的首页图。原工程已装部分同名图的 RGB 有差异，未覆盖旧引用，按包名前缀保留原图。Function_7 使用已导出 HomeFeatureConfig 指定的 Home/Unlock 路径。图标 30145、头像遮罩、解锁图按原 offset 补透明边。

## 页面及输入

- Activity 包 g8lmuvcn，SignSevenDayPage m4070，原始舞台 720×1560。UGUI 按宽乘 1.5，背景贴当前 viewport，内容居中放入 SafeAreaLayout。原图来自 sevenday_bg_1、3、2、card_5_0 和 hub_bg_1_0。UISignSevenDayView.Refresh 固定 Type 0，未使用 Type 1 的 sevenday_bg_3_0。英雄名与职业来自第 2 项。IsShowDay7 仅影响详情检查，第 2 项已领时查看第 7 项，原表第 7 项 70021 非英雄，不生成英雄气泡。
- DayComs 在 (70,587)，FlowHorizontal 的 columnGap 4、lineGap 5，三列两行，槽位 139×189。第 2 个槽位为 sevenday_bg_5，其他小槽为 sevenday_bg_4。Day7Com 位于 (498,578)，153×391，使用 sevenday_bg_6。原版列表与独立大槽在产品中合为 SyncGroup 七个直接子节点，各自绑定 Metadata。这样保留固定索引和大槽实际尺寸。SyncGroup.Sync 逐个 Ref，UnSync 逐个 Unref，未使用滚动虚拟化。原 State 3 的 GearLook 对底板、头像或物品、标题统一使用 0.7 Alpha，保留查看。State 1 的透明 GetBtn 在查看区域上方。State 2 使用 sevenday_bg_7 和 common_icon_4_0。普通物品按 UICommonItem.Show(int,long) 带数量，飞行按 Show(int) 无数量。UIHeroHead.SetHero 取头图与品质，HeroHeadMask 使用原裁切图。
- 原 GetBtn 指向 CommonButtonBig，额外解析组件第 4 段得到 color 页 7，对应 common_button_5、描边 (77,108,8)。原 n20、n24 和按钮字取已导表公共文本。BlurBG 与 CloseBtn 分别对应 BlurClick 和 CloseClick，Block 在弹窗内部阻断透传。复用 GrowthPopupBackdrop、UIFirstRecharge 已授权的 PreviewVisible、BubbleVisible、LinkVisible 展示分支，未复制支付、价格及角色购买脚本。原 FGUI 文本、阴影、压按、气泡、手指和特效转换为现有 Unity 组件，未取得逐帧等价证明。
- UIMainView.OnShow 调 PopupSignSevenDay，UIMainActivitiesCom.AddActivityButton 以绑定的 activityCfg 调 OpenActivity，红点 112001。1018 对应 61420，61421 的 JumpType=1055001，接 1055002。TaskProxy 启动引导，UIUtils.GetChildCom 对数字执行 GList.ScrollToView 和 ItemIndexToChildIndex。原表 /Activities/2 仅作初始身份。正式 Home 按 SevenDayLogin 路由定位现有按钮，未添加新入口。初始 TaskGuideTarget 禁用，UIHome 按可见列表当前索引 BindKey。红点使用 ActivityButton 的 (57,2,27,28) 相对 84×84 锚点。GetClick 挂 Activity/SignSevenDayPage/GetBtn。手指使用 UITaskGuideFinger，不接收射线。
- development 的 SevenDayLogin 示例 UISevenDayLoginSlot 依赖 FancyViewCell，示例奖励链不完整。源码漂移检查为 stale，未写基线。目标 WidgetMetadataPrefabGenerator.GenerateAt 支持 prefab 相对子路径，GetFields 搜索包含子树，故嵌套 VM 名错开。正式生成先 dry-run 再保存。UIWidget.Ref/Unref、MetadataSyncFactory.SyncGroup 原生复用。项目通过 MiniwowFirstRechargeSetup 同类预览场景、PrefabUtility、AssetDatabase 制作，关闭预览场景并释放 prefab contents。

## 动态源

[包及依赖](effects-imports.json)与本地粒子节点文件 `effects-source.json`保留原始 CAB、GameObject PathID、模块和依赖文件 SHA。原始缓存仅保留 resources.csv，find_resource.py 在此工作区缺 SQLite。通过原工具 recover-assets.py 从 DefaultPackage_106.202611191278.bytes 所属 CDN 恢复 3 个 qiri 特效。manifest SHA256 为 eaa96b988119465bf172a0527f3317897e44348f53c03c4461aefb1d831996c7。校验长度、MD5、CRC 和本地快照 resources.csv 的 SHA256 均通过。获物特效和材质、模型、贴图复用 research/downloaded-bundles 的同版依赖。未写原有原包目录。

- OnShow 的 e_ui_qiri_daiji_1 以原 GGraph (360,780) 为中心。小槽 e_ui_qiri_kelingqu_1 与大槽 e_ui_qiri_kelingqu_2 分别使用 (68,93)、(75,184)。UIExtensions.FlyToBag 指向 Common/BagImgCom，位置为右侧 110、底部 400，冲击 e_ui_wuping_huode_1 独立单次释放。页面无自身 authored transition。
- 复用 MiniwowOpeningEffectsSetup.CreateEffect 原生导入和 BuildingUpgradeEffect 隔离相机。UIUtils.ShowUIEffect 使用 1/unitsPerPixel，产品沿用每原单位 156×1.5 像素。原作常驻后按 GearDisplay 隐藏的领取特效在本地按可领取状态激活，重新激活会从头播放。表面跟随停用回收相机和 RenderTexture。原 FairyGUI GoWrapper 与产品 RenderTexture 合成的混合、裁边、排序、空闲阶段相位仍需原片实测。
- mat_qiri_04 原始 MAINUVCUSTOM，顶点流 0,1,3,4,34，包含单 alpha mask。通用 RecoveredOpeningParticle 仅提供 MAINUVANI，制作脚本针对该材质改用项目现有 SourceBuildingParticle 的 uv.zw 和 alpha 遮罩实现，保留 mat_qiri_05 的 MAINUVANI。仅检本页和获物效果用到的 11 个材质，编译结果以主操作者保存的 materials 回读为准。编译不代表原画面已验。

## 重建与复核

1. 在 miniwow 根目录以 pwsh.exe 运行 python tools/seven-day-sign/art/layout.py 和 python tools/seven-day-sign/art/effects.py。需要项目现有原资源、UnityPy、Pillow、同版本清单及依赖包。重复生成 original.json 的哈希一致。original/ 是拉取缓存，client/ 是本目录原生导入的暂存输入，这两个目录和粒子解包产物 `effects-source.json` 均忽略提交，可按以上脚本重建。正式粒子预制、模型、材质和纹理随 client/Assets 提交。
2. 统一 Unity 操作者只在目标 client 停止时操作。先完成正式配置导出、运行时代码编译。向 client/Library/SevenDaySign.request 写 dry-run，读取 client/Library/SevenDaySign.json；保存结果后写 apply。apply 导入并制作页面，按路径依次执行页面加七个槽位的 Metadata 预检和正式生成，更新 UIHome 与 UIFeatureUnlock。单独运行 materials 只做材质映射与所用 pass 编译，不重建预制。仅当同名结果中的 mode 与当前请求一致时采用。
3. 首次 apply 的页面 Metadata 52/52，每个槽位 13/13。报告在 client/Library/SevenDaySignMetadata-{0..7}-{True,False}.json。原生索引按实际 prefab 的 RectTransform 父链计算 12 个控件的左上角和尺寸，1080×1920、2160、2340、2400 均在画幅内。此项按无安全区偏移计算，未取得安全区或实际射线证据。不得据此签署主线、任务或视觉验收。

[原生材质回读](materials.json) 的 materials 操作成功。11 个实际材质共 15 个 pass，RecoveredOpeningParticle 9 个、SourceBuildingParticle 1 个、Particles/Standard Unlit 5 个。重读 mat_qiri_04 的 MAINUVCUSTOM、_MASKCOUNT_ONE、_RIMLIGHT_NONE 均有效，InvalidKeywords 为空。

## 第一轮退回后的集中修复

原 UICommonItem.OnClick 以 ShowType 区分普通物品和英雄详情。结果弹层复用 UIChapterReward 的 InspectVisible/InspectClick，原模板的透明点击区 231×235.5 已有 Graphic、Button 和 Metadata。在 UISevenDaySign 的 Presentation/SafeArea 下增设全尺寸 DetailLayer，将既有 PreviewVisible、BubbleVisible 和 LinkVisible 按原顺序归组，序列化为 detailLayer。点击实领条目后 UISevenDaySign.InspectReward 暂时将该层挂到奖励页顶部。UIChapterReward.Close、Deactive 通过 ReleasePresentation 归还层级并释放遮罩，签到页 Deactive 也负责归还。仅签到批次借用此层，未修改 UIChapterReward 预制及其他奖励来源的点击策略。

已有候选通过 SevenDaySign.request 的 details-dry-run 再 details 仅更新签到页面。重建整页时 apply 也会调用 BindDetails。此变更不修订原版来源，不新增图集、动画或着色器。实际点击、切换不同结果项和重开后的清理仍待自然可达时联验。

details-dry-run、details 均已回读成功。原生索引的 detailsRevision 留有第一轮旧哈希和差异。对照原生保存前后的序列化对象，918 个原对象保留，913 个内容未变。仅 SafeArea 子列表、三个气泡根 RectTransform、UISevenDaySign 绑定引用改变，新增 DetailLayer 的 GameObject 与 RectTransform 共 2 个。该容器全伸展、零偏移，未接触原有 12 个几何目标及其坐标，沿用四档静态尺寸证据。
