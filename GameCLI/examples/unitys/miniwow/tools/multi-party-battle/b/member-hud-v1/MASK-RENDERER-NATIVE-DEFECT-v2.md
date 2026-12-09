# 原生遮罩依赖遗漏及M窄修复复核

B的v1自定义`BattleMemberMask : MaskableGraphic`遗漏了显式CanvasRenderer依赖。原生迁移虽保存了15个HUD绑定，实际在15个mask的OnEnable和OnDisable分别报错，共30条。离线编译、17项UI替身合同断言、15个绑定数均没有证明该原生依赖齐全；v1不构成UI验收通过。

已直接读取原始日志：`client/Library/GameCLI/MultiPartyBattle/member-hud-initial-native-errors.json`，SHA256=`bb535db5f58101479654742e3a8a59019160fe28c15a1af3ba85fc15493db70a`。实际为15个不同mask instance，每个各一次`Mask.OnEnable:78`、`Mask.OnDisable:99`的MissingComponentException。初次Build在`MiniwowBattleMemberHudSetup.Build:237`添加Mask时触发；原始JSON保留，不改写或删除。

## 当前目标框架事实

- 实际`com.unity.ugui@1.0.0/Runtime/UI/Core/Graphic.cs:18`只声明RequireComponent RectTransform；不能假定继承MaskableGraphic就有CanvasRenderer。
- 同包`Image.cs:17`另外声明`[RequireComponent(typeof(CanvasRenderer))]`；本次自定义Graphic必须采用同样的明确依赖。
- `Graphic.canvasRenderer:453`以ReferenceEquals检查缓存及GetComponent返回值。该CLR null兜底没有消除本次实际原生缺组件错误，不能拿该getter当作已满足依赖的证据。
- `Mask.OnEnable:78`直接写`graphic.canvasRenderer.hasPopInstruction`，OnDisable:99又写hasPopInstruction/popMaterialCount。两条真实生命周期都要求该组件已经存在。

## M实际修复与B只读核查

M为避免交接等待接管本次产品修复；B没有再写并行C#补丁，也没有操作Unity。已读取并核对M当前主工程源：

1. `BattleMemberMask`已有`[RequireComponent(typeof(CanvasRenderer))]`，保证后续新建时和Image一样显式声明依赖。
2. `MiniwowPartyBattleSetup.ConfigureMemberMaskRenderers`提供member-mask-preview/member-mask-repair。预览仅AssetDatabase读取现资产；修复核expectedPageSha256，Editable Prefab只选择该页BattleMemberMask，严格15且名为mask；仅对缺Renderer者AddComponent CanvasRenderer，保存原页，finally卸载。
3. 当前方法未调用原HUD Apply、未删除/复制15个HUD、未重建结构、未重导图片或改变其他页面。原native加载现缺组件可能再次记录既有生命周期错误，必须先封存；不加catch吞错，不把旧错误混成修后新Play结果。

实际源码、框架文件哈希、30条统计及四个只读检查结果见`mask-renderer-review-v2.json`。检查证明当前修复代码的范围和显式依赖，不能代替原生组件实例验证。

M下一步应以新预览/窄修复/新检查证据确认15个typed mask各恰有CanvasRenderer；保存前后原HUD对象身份、图片GUID和15项绑定保持，更新候选hash。只清理已记录的制作阶段错误后，重新加载、真实Play、进入/关闭详情、回城重开并停止，要求新生命周期Console0。R复核本缺陷的组件依赖和逐成员可见画面，再复验关联U1/U2/U3/U6；未实测前保留pending。
