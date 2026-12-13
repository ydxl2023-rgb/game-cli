# 铁匠铺完整模型

2026-12-11，按用户附图制作开放式铁匠作坊。对应红圈内 forgebase_building-60002-39e3cc643c9f9b0e5f63，保留原破损资源、场景Transform和水平占地；完整高度独立恢复。

主体为拱形石炉、上收炉罩与中空高烟囱，左侧木围栏、梯架、旗帜和武器架，右侧铁砧及工作台，包含木桶、锤子、刀剑和头盔。背面为新补实体几何，不宣称旧图提供了不可见面的原始数据。部分盾牌等小装饰简化。炉火及顶端余烬为静态几何，未接动态火焰、音效或修复玩法。

交付：

- art/repaired-buildings/Forge-Repaired.blend，可编辑模型，Ranch_Forge_ROOT。
- Assets/Models/Miniwow/Repaired/forge_building-60002-39e3cc643c9f9b0e5f63_repaired.fbx、.asset、.prefab。
- 2620三角形，生产prefab单材质，复用RepairedShared调色板，UV2共5210顶点。
- tools/repaired-buildings/build_forge.py、ForgeModelImport.cs为生成/导入工具；临时Editor脚本已移除。

验证：runs/20261211-forge-model，正背面渲染、models.json、unity-import.json、placement.json。Unity合并前后包围盒误差0；根位置/旋转0、缩放1；原场景节点矩阵下的水平包围盒验证通过。原占地约4.705×4.705，完整高度约4.889 Unity单位。Console零错误。独立视觉/脚本验收通过。当前Home和设施5任务配置保持原状态，本轮只新增修复模型。
