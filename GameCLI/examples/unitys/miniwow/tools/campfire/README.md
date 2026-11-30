# Home 营火恢复

问题：静态场景导出保留了 `e_scene_gouhuo_1` 挂点，却没有导入原粒子子节点，所以画面只有炭盆。

## 来源与用途

`source.json` 保存原始 Transform、粒子模块、材质属性、源路径与 SHA256。

- Flame：原 Transform 6346207643897988570，ParticleSystem 8333347291485778698；`fire_03.png`，6×3 火焰序列，寿命 1 秒、尺寸 2.3×4、循环并预热。
- Sparks：原 Transform 3022278595345735121，ParticleSystem 1666761557688699401；`t_shapes03.png`，3×3 火星序列，保留尺寸/旋转曲线与颜色透明度渐变。
- 导入位置：`client/Assets/Data/Scenes/Home/Campfire/`。
- 场景：沿用 SceneConfig 的 Home 路径和原有营火挂点 TRS；只补充两个特效节点。

## 实现与复现

沿用主场景 `MiniwowMainSceneSetup` 的原生 AssetDatabase / EditorSceneManager 资产恢复机制，无运行时业务脚本，不接管任务或建筑状态。原包粒子 JSON 无法直接用于当前版本的 EditorJsonUtility；使用 ParticleSystem 原生模块 API 转换参数，非手写场景 YAML。

Unity 编译完成且退出 Play 后，在本目录写入 `install.request`；`MiniwowCampfireSetup` 消费请求并保存场景、材质和 `result.json`。重复执行复用同名节点与材质，不重复叠加效果。完整重建静态 Home 场景后应再次执行此步骤。

材质复用项目现有 `Miniwow/RecoveredScene` 兼容 shader，使用原贴图、`_AddColor`、SrcAlpha/OneMinusSrcAlpha 混合、关闭剔除与深度写入。原 UberShader 的软粒子深度淡出尚未恢复，因此不宣称所有边缘像素完全一致。

## 验证

`result.json` 为编辑器读取回来的模块值；`code-report.json` 为本地正式 CodeVerify 规则结果。运行态验收见 `runtime.json` 和 Unity 截图（如存在）。此修改不重置任务、资产库存或玩家位置存档。

2026-11-27 验收：编辑器原生渲染 `native-preview.png` 确认火焰位于炭盆中心；运行态 Flame/Sparks 均 active、playing、loop，粒子数分别为 1 和 4。CodeVerify 0 issue，Unity Console 0 error。两张贴图与提取原图 SHA256 完全一致。专用渲染临时调整相机后在 finally 中恢复，没有保存镜头变动。
