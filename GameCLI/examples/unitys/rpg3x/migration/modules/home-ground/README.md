# Home 地表道路与干泥地

2026-12-11：在既有1024×1024平地上绘制连接八个设施NPC入口的土路，中央火堆周围3.3米核心/5.3米渐变边缘的干泥地。道路沿HomeGrid查询路径串联最近入口，宽约2–4米，边缘少量噪声变化。门前增加小块踩踏泥地，草地添加低比例纹理变化。

资源复用旧工程 Assets/Art/Terrain/Terrain/SandTrodden_Albedo.tif、GrassBushyThick_Albedo.tif；复制到本工程 Assets/Data/Terrain/HomeDryEarth.tif 与 HomeGrassDetail.tif，未改旧资源。UnityCLI创建TerrainLayer，Editor API仅绘制alphamap。原HomeGrass保留，新增两层；土质使用暖棕色remap，所有层无新增法线或mask。

控制图512升至2048（0.5米/像素），三层仍在一张RGBA控制图内；新增两张512限制、Repeat/MipMap的贴图。增加纹理采样和控制图显存，没有运行时绘制代码、额外网格、碰撞或寻路计算；未测GPU帧时，不能宣称零性能开销。TerrainData磁盘大小约22.4MB。

没有改变高度、建筑/NPC挂点、Home场景、导航数据。scene/nav SHA256前后相同。编辑截图ground-0/1和路径证据位于runs/20261211-home-ground，独立视觉复核通过。

作者脚本归档于tools/home-ground，需显式请求执行；不保留进游戏时自动重画。后续可直接用Unity Terrain Paint Texture手动调整，重跑脚本会重新绘制全部地表权重。

Play验证：实际登录进入Home，terrainLayers=3，全部高度值仍0；运行截图play.png，Console无error。截图时临时隐藏导航格线，随后恢复，未改正式格线设置。未做Player构建或GPU性能实测。

## 最新纯色修正

用户要求去掉所有地表细节。三层改为共用HomeSolidColor.asset（1×1白色纹理），依靠TerrainLayer.diffuseRemapMax设置纯绿色/纯棕色，两个草层颜色完全相同，消除草地噪声变化。原细节贴图保留但不再引用。道路和火堆地表权重完全保留；TerrainData、Home场景和导航SHA256与修改前相同。编辑截图及独立验收通过：runs/20261211-home-ground-solid。无需运行时脚本。

最新颜色修正：用户要求泥地更偏白。HomeDryEarth纯色改为(0.72,0.70,0.64)浅米白，草地和绘制权重不变。截图runs/20261211-home-ground-light/ground-0.png已检查。

最新微调：用户认为米白过亮，改为浅米褐色(0.61,0.52,0.39)，处于最初土棕与米白之间。截图runs/20261211-home-ground-beige/ground-0.png，布局、纯色及过渡保持。

## 火堆后方草地衬色

用户指出火焰与浅色泥地混在一起。沿Home摄像机水平前向，在火堆后方恢复连通草地，保留半径1.5米内泥地，柔和过渡到周围道路；仅更新局部119个控制像素。未改火焰颜色、灯光、模型、地形高度或导航。证据runs/20261211-campfire-ground。作者脚本tools/home-ground/CampfireGroundAuthoring.cs。

## 夜晚地表高光修复

HomeSolidColor.asset原为RGBA32且Alpha=1，URP TerrainLit将diffuse alpha作为smoothness，覆盖层smoothness=0，造成点光/补光的镜面亮斑。改为RGB24白色纹理，保留GUID/RGB及全部层颜色，三层smoothness=0生效。作者脚本同步RGB24防止复发。实际Home夜晚测试亮斑消失、火堆照明保留；证据runs/20261211-terrain-matte/play.png和play.txt。无地形高度/导航/灯光变更，Console无error。
