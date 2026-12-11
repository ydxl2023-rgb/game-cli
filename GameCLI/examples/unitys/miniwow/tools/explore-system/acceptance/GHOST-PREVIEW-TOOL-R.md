# Ghost 与 Preview 子项的只读证据入口

R `/root/reviewer`，2026-12-10。此轮只修改外部验收观察器并在新 Library 目录编译；未调用 Unity、未写产品或用户档。实际死亡、可见效果、子项Ref和点击尚未独立运行签收。

## Ghost 逐实例投影

`ExploreState.nativeSanctuary[].ghosts` 沿实际 `HomeGraveyardWorldView.ghosts` 序列化数组读取七个 `HomeGraveyardGhost` 的 `heroId/skeleton/ghostShader/replacements`。没有按Actor实例号猜配置，也没有另查一组模糊同名renderer。

每条包含实际HP/max、ghost/skeleton/renderer实例ID、层级路径、active/enabled、当前renderer.sharedMaterials及其shader/实例ID、CustomMaterialOverride映射和数量、该ghost自有replacement映射和数量、从实际renderer读取的MaterialPropertyBlock `_Ghost` 与isEmpty。

观察器只持有一个自身scratch MaterialPropertyBlock，通过 `renderer.GetPropertyBlock` 复制读取；从不向renderer安装该块，不读会隐式克隆的Renderer.material/materials，不创建Material，不设置shader或HP。仅记录共享引用与当前override，便于独立验死者、活者、跨hero实例隔离和清理。隐藏/disabled的renderer不能单凭字段替代实际可见Ghost画面。

## Preview 子项

`PreviewCells()` 与 `ExploreState.rewardPreview` 记录当前实际Popup prototype/clone的VM/itemId、Icon/Frame/Tier、SelectClick是否绑定、UIWidget实际Ref生成的propertys数量、各自Metadata.className/classGuid及四字段的真实component类型/层级/实例ID，另记录渲染Text与Sprite资产路径。页面记录实际areaId、列表数、tip可见/名称/库存内容。inactive prototype、未Ref实例和当前可交互clone分别保留，不混计为通过。

`BoundControl("preview", itemId, true)` 沿当前active `UIExplorePreviewItem.vm.itemId` 找真实按钮，复用既有Pointer最上层射线验证后发送一次原生down/up/click；返回完整同帧前后Snapshot。最终还须实际打开Popup、逐当前三区物品点击、核Tip/库存不领取以及关闭后的Ref/Metadata与资源回基线。

已独立只读核CLI定位限制：`WidgetMetadataUnityCLICommand` 对 `validateExisting` 直接委托 `UnityCliWidgetMetadataValidationService.Execute`；后者LoadPrefabContents后只以root执行ValidateLoadedPrefab，实际取root.GetComponents的Metadata，未消费request.objectPath。普通GenerateAt才接收objectPath。因此已有 `--path --validate-existing` 的子项定位轮无效；父页11项/地图根36项不能代子项4项。未修改CLI框架以绕过验收。

## 本次工具冻结点

新外部DLL：`client/Library/GameCLI/ExploreSystem/development/observer-ghost-preview-r04/ExploreIndependentReview.dll`。Roslyn exit0；source-at-compile、引用和用途均在同目录compile.json。没有由R装载或运行该DLL。

| 文件 | SHA256 |
| --- | --- |
| DLL | `7a565e277d701af9ba0173f027b476b8404065c69a41e56f5ec1408ad433f347` |
| compile.json | `80c6b1a0db1915b8638c9f780d52866adbb1fe5c8dcbe74f8a6115af64b797f4` |
| ExploreReviewObserver.cs | `2475b399b3ee6b612d86bdd57e4de38eb83d01305c35b0bb377f3b4068f5cd75` |
| ExploreRulesReview.cs | `c2e34c0a1b511305b3aa65e775b1f05510dcef0a2fb93626b690855370fe6161` |
| compile_observer.py | `db4b758c87b980347efa289c7f3360cc2c25e1fef15416c8c3e00bb4def098c6` |
| run_explore.py | `a22bd7a63b27e45c7ad392d3f999c06986ac1a3fbde69e1541ad1bc6ac6ab9fd` |

此刻停止修改可执行工具源。下一实际执行期间工具源与DLL一并冻结；如需修改，先结束运行并保原件及完整恢复，再由M明确解除工具freeze。以上是工具准备，不是产品候选或独立运行通过。
