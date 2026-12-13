# 设施 NPC 名称（2026-12-11）

Facility.NpcName 使用 Language 本地化键：1旅店老板、2医师、3商人、4驯兽师、5铁匠、6村民、7珠宝商、8裁缝。

CONST_FACILITY_NPC_NAME_WIDGET=90007 指向 Assets/Data/Widgets/FacilityNpcName/FacilityNpcName.prefab。复用 Home HUD Canvas；30号绿色 #55EE66、深色细描边、禁用 RaycastTarget。名称跟随 NPC 头顶并保持屏幕字号，未激活或屏幕外隐藏，不改变 NPC 挂点。Canvas.willRenderCanvases 在摄像机 LateUpdate 后投屏，Dispose 解绑并销毁实例。

验证：隔离 LocalServer 数据库解锁全部八设施，八名称/颜色/描边/头顶位置/隐藏检查通过；退出销毁、重登恰好八个无重复通过。截图 npc-1..8.png 已修正测试摄像机和帧末捕获时序；测试脚本归档 tools/facility-repair/NpcNamesProbe.cs，未改用户存档。证据 runs/20261211-npc-names/result.txt（PASS ALL）及配置核验 runs/20261211-npc-names-config。未执行 Player 构建。

独立验收逐张核对八张截图、名称及生命周期实现通过。最终 Unity 编译通过。
