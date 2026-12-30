# 藏品 UI 素材与动效

从 Miniwow 产品目录运行。仅使用已提供的本地 FGUI 归档和 `client/Library/GameCLI/Continuous/cache106`。不要清理这些输入。首次导入后由统一 Unity 操作者运行正式的藏品页面制作流程。

```powershell
python -B tools/relic-system/art/decode.py
python -B tools/prebattle-fidelity/collect-effects.py e_ui_chongwu_beiguang_1 e_ui_chongwu_beiguang_2 e_ui_chongwu_beiguang_3 --folder Assets/Data/Widgets/Relic/Effects --mesh-identity-paths --bundle-directory client/Library/GameCLI/Continuous/cache106 --evidence-prefix tools/relic-system/art/effects
python -B tools/relic-system/art/verify.py
```

正式页面生成后还应执行下列只读核查。检查 Unity 图片类型、九宫格、GUID、11 个奖励单元各三种品质特效、33 个独立投影坐标，以及原视频和骨骼的序列化引用。该步骤不代替实际画面和动态验收。

```powershell
python -B tools/relic-system/art/verify.py --prefab client/Assets/Data/Widgets/Relic/UIRelicDraw.prefab
```

## 来源与适配

- [source.json](source.json) 保存 81 个组件、13 个转场、289 条 URL 和 212 张图片的来源与目标。沿用 `tools/first-battle/fidelity/exact/decode_ui.py`、`tools/fairy_catalog.py`、`tools/opening/audit_original_ui.py`。补充 `tools/building-system/ui/prepare_repair_ui.py` 的实例覆盖值和 `tools/multi-party-battle/a/formation-design/prepare_deployment_ui.py` 的控制器状态读取，保留按钮、字体、显隐和尺寸变化。源坐标为 720 × 1560，页面制作使用现有 Arena 的 1.5 倍换算。
- 依照 `tools/battle-system/config/prepare_settlement_inputs.py` 的图集矩形、旋转和透明留边还原独立素材，未使用整屏截图。原始裁剪见 [icons.csv](../icons.csv)。藏品图标按原 200 × 200 尺寸还原，材料按原 154 × 157 尺寸还原。46 个藏品、46 个对应碎片、5 种基础材料、3 种升星碎片、金币与钻石共 102 个大图标键。素材保留原名称。既有 Common/Icons 复用 91 张，按预乘透明度核对可见像素，另有 121 张位于 Relic/Images。公共资源无写入。
- `UIRelicDrawCom.InitBGAnim` 使用 `e_ui_chouka_cangpin_1`。从 Spine 4.2.36 本地包的 SkeletonDataAsset 读取 scale 0.0064，保留原 PMA 图集与二进制。参照 `MiniwowFirstRechargeSetup` 和 `MiniwowExploreWorldSetup.ImportSkeleton`，用目标 Spine 包的 `SpineAtlasAsset.CreateRuntimeInstance(TextAsset, Material[], bool)` 与 `SkeletonDataAsset.CreateRuntimeInstance(TextAsset, AtlasAssetBase, bool, float)` 创建资产，检查 in 与 idle 两段。原 `relicDrawVideo` 按 SHA-256 直接复制，未重编码。
- `UIRelicRollReward.ShowRelicEffect` 的 Rare、Epic、Legendary 分别对应 `e_ui_chongwu_beiguang_3/1/2`，由 `UIUtils.ShowUIEffect` 以零偏移、单位缩放和非自动释放模式挂至中心图形。来源见 [effects-imports.json](effects-imports.json)，三个特效各 5 个发射器和 8 张共享纹理，序列化属性见 [effects-source.json](effects-source.json)。使用现有 `MiniwowOpeningEffectsSetup.CreateEffect`、`MiniwowArenaSetup.ManorEmitter` 和 `BuildingUpgradeEffect` 的隔离投影与 OnDisable 回收方式。品质特效关闭时释放投影。原生材质由项目现有粒子着色器承接，需要实际窗口核查混合和透明度。
- development 的 `GameCliUguiImporter` 在写入前核对资源，按预演和正式模式分别处理，使用 `PrefabUtility.SaveAsPrefabAsset` 持久化。Miniwow 继续使用同项目已有 `MiniwowArenaSetup` 分部类的请求队列和统一制作入口。仅在正式模式导入资源并创建持久化动效。2026-12-30 源码漂移检查为 stale，211 项，未刷新基线。仅核对本次需要的方法和重载。
- 核查范围仅包含所用包的静态控件、明确引用的动态图片、视频、背景及奖励品质发光。其他按包名匹配到的 19 个特效包仅见 [cache.csv](../cache.csv)，未将包名匹配当作已证明的调用或运行验收。

## 2026-12-30 生成记录

12:23 的首份成功 apply 对应 206 图版本。主会话统一操作生成，`client/Library/GameCLI/RelicSystem/UIRelicDraw-False.json` 记录 3/3 绑定，`UIRelicAlbum-False.json` 记录 6/6。使用上面的 `--prefab` 命令实测所有 206 张 Sprite 的 GUID、类型及九宫格，11 组品质资源、33 个独立投影坐标、视频及 Spine 引用均通过。三个粒子预制体各有五个原生发射器。Skeleton.asset 的 scale 为 0.0064，UIRelicDraw 中使用 PMA 顶点色，并设置 SkeletonGraphicAdditive 材质。以上只验证资源、序列化和生成结果。

后续补充 CommonItemBubble、CommonItemJump 与金币资源。新增图片共六张，其中三张复用公共图，三张归属 Relic。补充后的 212 图版本需重新执行 apply 和导入核查。

12:59 更新。212 张图的 apply 和 prefab 核验均已通过，见 [窗口验证](../WINDOW-REVIEW.md)。
