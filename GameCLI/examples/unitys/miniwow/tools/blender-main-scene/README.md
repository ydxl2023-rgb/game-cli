# Miniwow 主场景低模方案

打开 `miniwow-main-lowpoly.blend`，选择 `Miniwow_LowPoly` 场景。原 Blender 启动场景保留。

## 依据与范围

- 读取 `../main-scene/scene.json` 的 Building_sdc 层级、建筑挂点、网格世界坐标，以及源贴图和主场景截图。
- 保留主城中央水井、东侧商店区、南侧旅店/医院、拍卖行、西侧墓园、双塔入口和桥梁的相对布局。
- Unity X/Z 对应 Blender X/Y，原地面高度约 35 转换为 Z=0。空间单位未统一缩小。
- 六处设施以简化的完整建筑表达功能；并非原初始废墟、解锁状态或贴图的逐像素复刻。
- 道路宽度、建筑体积、营地和边缘地形为低模设计性调整；桥下增加简化水带帮助识别桥梁。
- 只建核心可游玩村庄。远处的酒馆、庄园等占位挂点、地下矿区和其他独立玩法背景不纳入该模型。

## 交付

- `miniwow-main-lowpoly.blend`：可编辑模型，按地形、道路、设施、入口桥梁、墓园、营地、植被分集合。
- `miniwow-lowpoly-preview.png`：斜俯视预览。
- `miniwow-lowpoly-top.png`：正俯视布局。
- `build_scene.py`：在 Blender Python 中运行可生成一个新的独立场景；重复执行会新建场景，不删除已有作品。
- `source-layout.json` 与 source 图片：读取原资产时生成的空间与视觉参考。
- `model-stats.json`：基础及求值后的模型面数。

不含角色、动画、交互、碰撞、导航或 Unity 接入。本次没有修改 Unity 主场景，也没有提交或推送。
