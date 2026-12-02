# 按原始导航和建筑资源恢复

这是当前有效版本。此前两个自设计场景是被用户否定的历史方案，不能继续作为原作还原依据。

## 打开

`miniwow-exact-source-navigation.blend` 包含两个新场景：

- `Miniwow_ExactSource`：原始建筑、地形、植被、网格、UV、层级、缩放、旋转和初始显隐状态。默认相机采用原作方向，放宽取景以查看主村；另保留原出生点的 GameplayCamera。
- `Miniwow_NavigationAudit`：原始导航与区域核对。绿色是 Unity 原生寻路从原出生点到三角形中心可达的区域，深色是其他原导航面。蓝线是可见建筑网格的水平投影包络；黄线/红线分别为原 trigger/non-trigger 盒投影，不能直接当成墙线。标注线只为审查上移显示，原模型与导航顶点没有上移。

原始碰撞体三维体积放在 `ORIGINAL_CollisionVolumes_optional` 集合，默认隐藏，可单独打开检查。

## 实际核对

- 原包导航 30 tiles，逐项核对原始字节和每项 16 字节哈希，与 Unity 原生资产回读一致。
- 使用 Unity `NavMesh.CalculateTriangulation()` 导出 1,973 个顶点、919 个三角形。未从模型重新烘焙导航。
- 使用原 agentTypeID 与出生点逐三角形中心调用 `NavMesh.CalculatePath`，其中 131 个中心为 PathComplete，788 个不是。此为原始静态导航检查，不包含游戏动态障碍或任务阶段。
- 场景 768 个源节点、398 个实际网格实例。4,154 个实例顶点逐点比较，世界坐标最大误差约 0.000024 单位。
- 原始位置使用统一轴转换 Unity `(x,y,z)` → Blender `(x,z,y-35)`，单位比例保持 1。没有按照美术感觉挪动建筑、拉大建筑或重画道路。
- 六处动态建筑的网格范围、投影包络和来源节点见 `exact-model-report.json`；52 个有效 BoxCollider 的尺寸、位置和 trigger 标志单独列出。

## 必须区分的数据

原 NavMesh 的角色半径是 0.5。导航排除边缘是角色中心可达范围的限制，通常含离障碍物的净距，不等于建筑墙线。导航也存在不同高度及孤立面，不能把所有三角形都画成“可从出生点到达”。

建筑可见网格范围、点击或交互区域、物理碰撞体、导航障碍区分别保留，不互相冒充。non-trigger 也不能仅凭标志就确定参与了原导航烘焙。

## 形状还原边界

这次直接保留源建筑网格和原贴图，没有把初始残破状态换成修复建筑，没有更改屋顶、门窗、帐篷或轮廓。原资源大量是 2.5D 绘制平面；本文件同样保留这种结构，不声称其已经变成四面完整的高精度立体建筑。无源数据支持的背面和厚度不擅自补造。

材质使用原纹理、UV、颜色和 alpha cutoff 重建；没有实现原 UberShader 的全部特效，因此不声称逐像素等价。未加入 NPC Spine 动画、粒子与玩法。

## 文件与复现

- `ExportOriginalNavigation.cs`：外部只读 Unity 导出器，编译 DLL 后通过 UnityCLI 加载。要求没有其他已注册导航；临时注册原资产，导出后在 finally 移除。无需加入 Assets、重编译项目或保存场景。
- `original-nav-triangulation.json`：原生三角网格与原生路径检查结果。
- `original-nav-asset-readback.json`：原导航资产序列化回读。
- `prepare_exact_source.py`：校验 30 个 tiles 与哈希，收集原碰撞组件。
- `import_exact_source.py`：导入源建筑与导航，逐点检查坐标。
- `finalize_exact_source.py`：可达性着色、图例、渲染与保存。
- `exact-source-validation.json`、`exact-model-report.json`：可审查的来源、哈希、维度和误差数据。

未修改 Unity 工程资产，导出后已退出此次启动的 Play Mode；没有提交或推送。
