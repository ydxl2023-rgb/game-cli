# 旅店与医院的原作列表对齐修复

2026-12-10。用户要求按原作对齐单物品及整排内容；本轮只调整共享消耗品页面的成品/原料原生布局，不改业务、VM、配方、库存或用户存档。其他会话的探索规划文件保持原样，不开始完整探索实现。

当前已完成，独立10/10、30个实际布局用例通过，今天最新原档恢复并最终只读复核通过；见[交付记录](DELIVERY.md)和[最终验收](acceptance/FINAL-ACCEPTANCE-R.md)。

## 原包与目标机制

只读重新解析原`Consumable`包（SHA256 `4ce52d6174ebe09a754fd14cd8fdd4763c3df2b0a0934d61d75a73be61621106`）中`ConsumableShopPage/n36_nl42`与`n49_nl42`的block5。成品是SingleRow/Center/Top、columnGap5；原料是SingleRow/Center/Middle、columnGap10；两者无margin、autoResizeItem=false、overflow=Visible。`UIConsumableShopView`只设置数量、选择和渲染，没有在业务刷新中改为靠左。已有FairyGUI `GList.HandleAlign`参考实现只在内容小于可见区时按差值的一半偏移，与原包Center配置一致；不将公开框架辅助代码称为原包原生方法逐指令恢复。

旧UGUI的Content固定左上，ContentSizeFitter将它缩为卡片总宽，遗漏不足一排时的居中。新布局复用实际UGUI 1.0.0的`HorizontalOrVerticalLayoutGroup.CalcAlongAxis/SetChildrenAlongAxis`：Viewport布局控制Content尺寸至少等于可见区和内层最小尺寸；内层按固定卡尺寸排列，成品UpperCenter/间距7.5，原料MiddleCenter/间距15，padding0。超宽时Content扩展、外层UpperLeft保持起点，原ScrollRect继续横拖。内容较高时原料不产生负居中偏移。

`MiniwowConsumableListLayout`仅是Editor原生制作工具，两原作者的横向Scroll创建复用Configure；未新增自有运行时脚本、Update适配器、VM字段或数据账本，新增组件为现有UGUI原生布局组件。窄Install只改两现主Prefab的四个列表，不重建模板/Metadata/Room/安全区。原型仍为Viewport直接inactive IWidget，实际SyncScrollRect.Add激活后挂Content，未加会被复制到实例的ignoreLayout。当前源码漂移检查仍stale559，未刷新原来源基线。

## 正式制作与复验

确认当前脚本实际编译且Console0后，在停止态执行：

```powershell
pwsh.exe -NoProfile -File tools/consumable-alignment/install.ps1 -Label alignment01
```

沿已有Hospital原生请求队列执行`recipe-alignment`的dry/write，只使用AssetDatabase/PrefabUtility保存并保留GUID，不手写YAML/meta。两旧作者和两主Prefab/meta的本轮实际before字节保留在`client/Library/GameCLI/ConsumableAlignment/before/source-copies.json`。独立R按两系统专项规范复验1/2/6项、两端尺寸/安全区、超宽末项制作与位置、原料泡/飞料及关闭；测试前重新保护当时最新原档，不沿用历史医院保护值。

此前医院candidate09及旅店final03的完整系统签字保留其原候选含义；本轮为布局增量，变更后不声称旧候选hash仍与当前完全相同，也不声称重跑所有历史经济链。实际制作、输入性质、旧Inn显示边界及独立复验结果见本轮交付和报告。
