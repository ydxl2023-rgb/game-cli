# 领地运动与原粒子

2026-12-16。以产品根为工作目录，运行 `python -B -Xutf8 tools/manor-resource-system/ui/effects.py`，复用 prebattle-fidelity/collect-effects.py 读取本机 Library/GameCLI/Continuous/cache106 原包及已有材料、模型、贴图依赖。生成输入位于 client/Library/GameCLI/ManorSystem。独占 Editor 操作者随后通过原来的 ui.request 进行 dry-run 和 apply，由 [MiniwowArenaSetup.ManorEffects.cs](../../client/Assets/Editor/MiniwowArenaSetup.ManorEffects.cs) 调用既有 MiniwowOpeningEffectsSetup.CreateEffect、PrefabUtility、AssetDatabase 和 AnimationClip.SetCurve。维护者不需要手改 prefab、anim、材质、meta 或其他 YAML。

|本地原件索引|SHA-256|内容|
|---|---|---|
|motion.json|7a5b265852a5f298e189e26503db6ba480e1261bd4a5c5dae27fd97ecd7b533f|4 个源 bundle 的身份、逐片段 PathID 与 SHA-256、原始发光点、10 组曲线|
|fx-source.json|4255f4fa3907afbca46876e5cc05788a3f63a5387cbcca475fd2c424bd63f79d|原生发射器参数、材质、层级与原件身份|
|fx-imports.json|930113aefc1043d59459988f5a74678157e7d2cf328e9dcd822a5c0755f1cd7c|4 个预制及共享依赖包的路径、哈希与 29 个输入资源|

## 实际方法与转换

原始方法均位于 research/code-study/managed/decompiled/HotUpdate/Zombie。表现代码见 [UIManor.Effects.cs](../../client/Assets/Scripts/Systems/Manor/UI/UIManor.Effects.cs)。工人步行及插值仍由主界面 Refresh 和 Tick 处理。

- ManorResourceEntity.OnAdd 的 show 和默认状态分别链接 a_manor_res_1 与 a_manor_res_idle，时长 1.033333 和 2.333333 秒。两段沿用 res 与 case 的原始位置及缩放。首次加载已有点直接进入 idle，新增实例才播放 show 与 e_scene_manor_ziyuanshuaxin_1 的 6 个发射器。
- ManorResourceEntity.Refresh 依速度方向切换 xian_i 子节点。零速度用 dian，原服走向 position=0 的负方向用 hong。本地业务正数表示朝己方移动的速度大小，界面按在途状态选用后者。六条路径各保留两个灯组，每组 7 点，使用原版 Sprite、原始缩放、位置、旋转和 a_manor_dian_1、a_manor_dian_3。未引入他人领地的反方向采集业务。
- ManorResourceEntity.OnFinish 在 position=0 时用 path_i。已追到场景 anim 的 Animator 外部引用 8、PathID 420733423499933127。来自 share_assets_data_effects_anim_e_scene_manor_ziyuanxiru_1_b8e6022e7fd912c8d7737adeab8f9842.bundle 的控制器把 path_0 到 path_5 依序绑定原始 01 到 06，各 3.333333 秒，速度均为 1。按原根节点 XY、缩放和 1 到 0.1 的线性透明度重放。仅在前一快照在途实例已到期且已采集数上升时播放。飞入使用独立无射线图层，原点击区随点消失。重入不重播历史奖励，反馈不发业务请求。原 ManorProxy 在领地收到奖励即显示 ManorRewardPage，界面不等待动画完成。
- UIAuraCom.HandleNotification 在升级前已满星数量对应的 icon_i/effect 处重新播放 e_ui_zhufu_shengji_1 的 11 个发射器。跨 31 的升阶段使用 stageGraph 和既有 Statue/Effects/e_ui_xianzudiaoxiang_shengpin_1.prefab。UIManorUpLvView 的 RequestUpManorLv 成功后按实际增长的行分别播放 e_ui_lingdishengji_1 和 e_ui_lingdishengji_long_1，各 6 个发射器。复用 BuildingUpgradeEffect 在独立透明舞台上呈现，退出释放原生发射器、相机和 RenderTexture。
- 参考 tools/prebattle-fidelity/recruit-animation.py 的压缩轨道读取方式。对实际使用的 XY 曲线按原始三次多项式的值、起始导数、前段末导数生成 Hermite 键。共读取 1,000 个曲线键，无重复时间。镜头投影按 source.json 的正交尺寸 8.39 和画布比例换算，舞台动画的 Z 及非资源占位物体未映射。采集点自身的移动沿用传入位置与时钟，未以动画时长改变结算。

## 证据边界

此记录覆盖原件查找、输入解码、绑定及表现代码。Unity 编译与实际原生制作、画面、运行中的生命周期及 PTS 对照由主验收记录单列。没有原服场景整段录屏可对照。将场景投影为 UGUI 并使用工程现有材质恢复器，未由此证明场景全部 Sprite、原服 Shader、环境粒子或投影视觉已通过。未扩展秘境、战役、抢夺或助威。
