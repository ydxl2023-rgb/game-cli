# 木材资源 · 原木

资源 70002 仍使用 UIHome 绑定的 Firewood.prefab。地面拾取、村长砍伐掉落、库存和顾客搬运沿用原预制、PickupSpark 与材质。旧几何保存在 Props/FirewoodBoards.asset 和 Repaired/LogBundleBoards.asset，不在场景或预制体引用中。救援横梁、建筑结构、堆场地板和道具图标独立保留。

## 木捆比例与摆放

- 地面与堆场沿用同一份 Firewood，三根一捆。原木加长 25%、直径增加 40%。游戏网格约 1.758 × 0.515 × 0.559 个 Unity 单位，底面为原点，796 个三角面。
- LumberMill 预制中的 Intact/Lumberjack/LogBundle 改用独立的 LumberjackCarry，背负两根竖排绑扎的原木，616 个三角面。关卡使用的 Repaired/LogBundle 仍保留原有尺寸和引用。背负根数只影响表现。
- SetTimberStock 复用现有库存实例，堆场比例仍为 0.76。每层三捆，列距 0.43，层距 0.365，最多显示四层。顾客已订但尚未取走的木材仍显示在这堆库存中，取走后才显示背货。工人卸货以当前堆顶为基准。场景和寻路网格保持不变。

## 重建与验证

1. 使用 Blender 5.2 后台执行 tools/repaired-buildings/build_roundwood.py。Roundwood 和 RoundwoodCarry 各有一份 2,000 个三角面的可编辑源文件、静态 GLB 和网格 JSON。游戏版分别导出为对应的 _Game.fbx 和 _Game.json。
2. 将 tools/repaired-buildings/RoundwoodImport.cs 临时放入 client/Assets/Editor，执行 Rpg3x → Art → Import Roundwood，然后从 Unity 删除临时脚本。RoundwoodImport.Install 沿用 RepairedBuildingImport.Build 的调色板 UV 和单材质方式，分别读取两份游戏网格，工人背负网格以中心为挂点。保留已有木板备份。
3. 查看 [调整前的堆场](../../../runs/20261229-migration-roundwood-scale/previous-stock.png)、[调整后的堆场](../../../runs/20261229-migration-roundwood-scale/stock.png)、[伐木工背负](../../../runs/20261229-migration-roundwood-scale/threequarter.png) 和 [隔离存档实测记录](../../../runs/20261229-migration-roundwood-scale/play.txt)。顾客环节按订单各状态检查展示，工人环节跑完实际搬运和卸货。
