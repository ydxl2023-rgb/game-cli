# 候选04提示条运行时尺寸与层级修复

仅2份正式源码目标，`manifest.json` SHA256为 `becb3827ca2e24e44b4ebc216545052795ac90561e26e274d2404feb51c180ec`。所有正式目标base SHA已与候选04冻结清单核对；修改只放本目录candidate树，没有操作Unity、存档、Computer Use或共享产品源码。

## 事实与原因边界

- 独立205126运行的027/036几何及028/037原生截图显示：探索等级/号角的TransientFeedback实际宽0、高94.5，文字成为8/7行，无法形成原全宽提示条。正式prefab中的GrowthFeedback已经是0..1 Stretch、零offset/sizeDelta；重复写相同prefab数值不能补上实际全屏坐标来源。
- 独立210209运行保留了真实铁匠拒绝提示与2秒动画结束，文字和曲线可读，但active Canvas实际overrideSorting=false、order2；inactive还保留503并不能证明实际显示层正确。只读正式Forge prefab同样可见override0/order503，而Level/Horn为override1/order503。谁在具体引擎节点复位Canvas没有完整调用证据，本修复不臆造某个业务系统主动修改。
- `UISystem.CreateWidget<T>`及Type重载均先Instantiate，再SetParent，然后清根offset和localScale/localPosition；不递归为每个子Stretch树提供独立全屏尺寸。`BindWidget`的order仅处理Widget根Canvas；`NotifyOpenWidget`先激活再发业务回调。GameUILoader只委托现XRes，不另做坐标/排序装配。因此“作者曾设过某个子Canvas”不能代替实际激活后装配。

## 原方法 → 目标处理

原 `UIUtils.Tips` 顺序是ShowComponent后执行 `UIManager.SetAdaptiveCom`、`SetLayer(Top+499)`，再 `UITipsBar.SetContent` 播放内部TipsBar.in。SetAdaptiveCom明确以当前屏幕/UIContentScaler计算实际尺寸，SetLayer写实际显示组件；不是只依赖组件保存时的Stretch。原材质、字体、4条曲线和约2秒完成关闭均不变。

`GrowthFeedbackMotion.Play`现在在实际SetActive后，显式恢复自身0..1 Stretch与中心pivot，然后读取私有序列化Canvas的 `rootCanvas` 实际viewport，将viewport两个角经 `TransformPoint → parent.InverseTransformPoint` 转到本条容器父空间，再设置自身offsetMin/Max。沿产品现 `SafeAreaLayout` 的真实坐标映射，不直接跨localScale复制宽度，不除以可能为零的父Rect，不改共享UIRoot/UISystem。

Animator启用、Rebind、Play和初始Update之后，才给实际active Canvas设置 `overrideSorting=true` 与 `WidgetLayer.topmost+499`。这对应原显示实例上的SetLayer步骤；原0秒动作仍在同一帧完成、初始透明值不变，没有额外等待、费用或任务动作。关闭后的Canvas层属性不再作为通过依据，也不为了观察而强写inactive Canvas。

新增状态仅一个必须的序列化Canvas引用；没有增加计时器、代次、UI管理器或业务镜像。`MiniwowGrowthFeedbackSetup.Bind`仅多一行把自己实际创建的Canvas绑定给Motion。2秒结束仍按原Animator normalizedTime关闭；页树关闭/Destroy仍经现Widget/UISystem所有权触发OnDisable停实际Animator。无需另建清理通道或恢复外部Canvas状态，因为此Canvas属于被销毁的页内提示条。

## M集成顺序

1. 核manifest两个base SHA并只合并 `GrowthFeedbackMotion.cs`、`MiniwowGrowthFeedbackSetup.cs`，保留meta GUID。不要重应用旧14文件包或覆盖M对Backdrop的并行窄修。
2. 当前Unity编译、Console；没有新增VM字段，不需要生成器新接口。
3. 沿已存在的 `feedback-repair/author.py native --execute` 运行现显式 `scope=feedback` Preview(planSha)→Apply；作者为5页实际Motion绑定Canvas。不要在Stopped使用call或为制作进入Play。
4. 作者会替换自有Tips子树，所以沿 `author.py metadata --execute` 对5页重新正式dry-run/apply Metadata，重新绑现TransientFeedback目标。原VM字段顺序不变，不手改生成代码。
5. 原动画/控制器完全未改，不必重建；正式检查当前组件引用/Metadata、代码/架构、Unity编译及Console后冻结候选05，交独立R复验缺陷及影响范围。

R最小复验：等级/号角真实不足提示实际全宽、原背景/字体/曲线；铁匠/医院及制造确认同一组件复用的实际active排序503；约2秒自动关闭、同帧重复错误重播、页关/Return中断不留活动Animator/提示条。1080×1920/2400及代表safe-area真实点击，2160/2340核几何；可复用已有经济拒绝和正确原曲线证据，不重跑绿战/合法制造成功链。完整账本/用户档仍按本次现场保护恢复。

## 隔离检查

`code-raw.json`：当前规则零error，唯一OX015为原生Editor作者定位自身旧节点，非运行时查找。`patch-check.json`：git apply --check通过。`source-drift.json`仍stale，没有刷新基线。manifest列出原方法、目标消费者/清理方法及失败原始证据SHA；本目录静态检查不构成实际运行通过。
