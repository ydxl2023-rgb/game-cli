# 珠宝店与裁缝店完整模型

2026-12-11。用户确认：截图上方为珠宝店，下方为裁缝店。本轮只交付模型，不更改任务、NPC、导航或 Home 场景。

|用途|原始废墟挂点|修复模型|三角形|
|---|---|---|---|
|珠宝店|building-60016-6034b8473a1e7dfc69d3|jeweler_building-60016-6034b8473a1e7dfc69d3_repaired|2332|
|裁缝店|building-60003-83a4ac9a4dcd4df8bae3|tailor_building-60003-83a4ac9a4dcd4df8bae3_repaired|2972|

依据当前 Home 的木石结构、蓝色瓦顶和现有调色板设计完整店面。完整建筑外观为新设计，不宣称恢复了旧工程未提供的完整原模型。珠宝店有宝石招牌、展示柜、烟囱和金色遮阳棚；裁缝店有剪刀招牌、布卷、人台和紫色遮阳棚。屋顶、墙体、门、窗及装饰均为实体网格。

模型保持各自主体废墟的本地 pivot 和水平包围盒。倒塌后的高度不作为完整建筑高度：珠宝店约4.19、裁缝店约4.91 Unity单位。周边独立木桶/杂物未覆盖或删除；正式接入修复状态时需按场景确定其保留或隐藏关系。

交付：

- art/repaired-buildings/Jeweler-Tailor-Repaired.blend：可编辑双模型，Ranch_Jeweler_ROOT、Ranch_Tailor_ROOT 为检查排布，导出 FBX 不包含排布偏移。
- client/Assets/Models/Miniwow/Repaired：同名 FBX、单材质 mesh.asset、prefab。
- 复用现有 RepairedShared 材质/调色板，无新增材质负担。FBX 保留编辑材质槽，生产使用 prefab。
- tools/repaired-buildings/build_craft_shops.py 和 CraftShopImport.cs：重建和导入工具；临时 Editor 导入脚本完成后删除。

验证：runs/20261211-craft-shops/models.json、unity-import.json；水平占地误差0，Unity合并包围盒误差0，根位置/旋转0、缩放1，单材质、UV2齐全，Console零错误。正背面渲染见 front.png/back.png。Home场景 SHA256 仍为 0B1351A8F94CDB262F3ED1CE7C04873A266C0CB3852D01152425429DE22C85DB。没有更改现有破损模型或先前修复模型。

独立只读视觉/脚本复核 task_source_review 通过，无阻断项；水平误差记录已覆盖 min/max 两端。Unity 导入报告确认每个预制单材质。
