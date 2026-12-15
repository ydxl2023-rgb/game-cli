# 主城第一轮交接

以 Q0 工作树为基础。只提交代码给主控，未执行 Unity、编译、预制写入、数据库或验收。原始证据及判断见 [world.md](world.md) 追加核对。

## Q06

修改 client/Assets/Scripts/Systems/Home/Scene/HomeEquipmentPurchaseView.cs。沿用 LateUpdate 顺序、既有 HUD 矩形和原世界挂点。尝试原位置、障碍物侧边、角点，优先留边，必要时回退到完整安全区。无解不提交冲突热区，下一帧从原始投影重算。按钮命中区和可见子图文字整体测量，忽略子级已关闭分支，根节点本帧可从隐藏恢复。登记交易意向和金额图文，复用图形列表和完成列表。

等待提示仍按真实原因与原队列生命周期，保留头顶净空。局部避让限于横向四分之一框宽、上移两框高，作为本地密集显示限制，未声称来自原版。不能容纳时暂让，下一帧继续尝试。未改交易、金额、路线、等待、技能、AI 或身份。仍需检查极端密度下迟排提示长期无位、远离挂点、连续点击时移动及多笔成交并发。原动画飞币本体不作为阻挡矩形。

## Q07

修改 client/Assets/Editor/MiniwowFirstRechargeEntrySetup.cs。沿用编辑器原入口。主控在停止态按顺序将纯文本 title-preview、title-apply、title-verify 各一次交给 client/Library/FirstRechargeEntry.request。每次消费后读取本次新生成的 client/Library/FirstRechargeEntry.json，核 mode 一致、无 error、count=1、outlineWidth=3、label=Entry104Label。原 apply 会另处理其他目录，本次只用 title- 前缀。仅 title-apply 保存 Assets/Data/Widgets/Home/UIHome.prefab。白字描边按 720→1080 从 2 换算为 3，保持 Spine、字号、交互和入口顺序。验证实例原绑定、图形在标题前、原循环及材质表现。未改原始资源。

## 依据及独立复验

漂移检查 index_sources.py 返回 stale，559 文件，含 ShopVisualRepair，未改共享基线。复读 development/client/Assets/Editor/GameCLI/ShopVisualRepair.cs 27、96–100、113–115 的隔离预制加载、Outline、保存及 finally 卸载。目标 LocalPackages/com.oathx.widget.extension/Runtime/Scripts/UISystem.cs 820–833 的 TryGetWidget 从当前栈后向前检查存活实例，沿用原查询，无新绑定、缓存或接口。

主控安排代码、架构和编译。独立复验在长短屏保留进出商店、真实点击与活动响应，连续看首充整周期高亮、活动移位、建造价与右栏、成交前后、两店等待重叠、地图覆盖恢复及走动时挂点。留原始事件、录像与交易证据。不得仅凭预制或旧片判定本轮通过。
