# 原作 UI 对照与修复（2026-11-27）

本目录记录现有页面的视觉和交互修复，不代表原作全部系统、全部状态已经实现。原作截图、提取的 FGUI 包、反编译客户端和配置为依据；不得为匹配截图修改玩家等级、库存或任务。

## 证据与实现

|页面|本轮处理|原始依据|
|---|---|---|
|Home|右侧功能和招募入口恢复完整原图，移除重复文本覆盖和 DEMO 标记；保留已有事件和场景引用|`home-icons.json` 保存资源 ID、来源和哈希；`home-ui/build_uihome.py`|
|交易行购买|恢复数量滑块、重置、+1、+10、原弹窗结构和底板色；数量与实体同步|`shop-components.json` 的 ShopBuyPage；首区域 QuickBuyNum|
|医院、旅店|原成品卡、售价、数量、详情、生产进度、说明弹窗、原料区；升级位置显示下一等级真实费用和属性增量|ConsumableShopPage、Consumable、CommonInfoContent；`consumable-components.json`、`info-layout.json`；HomeBuildingLevel/Cost|
|铁匠|四列配方卡、原底部图标、打造材料列表、数量滑块和最大数量；修正九宫格、材料子预制锚点|EquipmentShopPage、ShopPaper、ForgePage、ForgeMaterial；`forge-*-layout.json`|
|招募|对话逐字显示，首次点击补全文字，再次推进；跳过走现有完成逻辑；关闭释放逐字协程|ConversationPage；原角色方向及逐字间隔配置|
|首次关卡|首区域 12 个原关卡名称、可滚动列表、锁图标、选中框和原配置奖励|原 tbbattlearea、tbbattle；现有 BattleEntry 仅开放首关入口|

原作 `StartGame` 将 `UIConfig.defaultFont` 设置为 `FangZhengLanTing`。FGUI 的空 font 字段表示使用默认方正字体，不能统一替换成汉仪。标题等显式 HanYiJingKai 字段使用汉仪。解析器新增字体、字号、颜色、文本、图片染色和列表默认项读取；基础坐标仍不等于控制器和关系约束全部运行结果。

特别修正：ForgePage.panel 使用 CommonPopupBig/common_bg_9；CommonPopupMiddle 才使用 common_bg_9_1 和独立标题条。二者不能互换。材料子预制须使用固定尺寸，不能保留正式整页导入器的全屏拉伸锚点。切片参数按完整资源路径匹配。

## 资源与正式重建

布局输入和资源清单分别保存在现有 `shop-ui`、`hospital-ui`、`inn-ui`、`blacksmith-ui`、`recruit` 目录。本目录 `design.py` 修改正式 UGUI 输入，不修改 Unity YAML；各目录 imports.json 记录源资源、原资源 ID、SHA256 和用途。新增资源来自原包，不使用生成图片替代。

1. 停止 Play，确保 Unity 编译完成。使用 PowerShell 7，Python 设置 `PYTHONUTF8=1`。
2. `python tools/ui-polish/design.py`，再执行 `python tools/inn-ui/design.py`，最后 `python tools/ui-polish/borders.py`。Inn 派生必须在 Hospital 更新之后。
3. 按需运行原目录 install.ps1：Hospital 使用 `-PageOnly`，其余使用 Shop、Inn、Blacksmith、Recruit 的正式 UGUI dry-run/write 与 Metadata 流程。不得在导入过程中编辑 C# 引发域重载。
4. 等待每个 `bind.request` 被消费，检查对应 bind-result 是否成功；不能只凭请求文件消失断言成功。Recruit 使用 `client/Library/OpeningQA/recruit-setup.request`。
5. 写入 `tools/ui-polish/bind.request` 应用完整原始九宫格及 Home 图标。完成后重新请求受影响页面的 native bind，让 Image.type 对应切片。该请求本身不负责重新绑定所有页面。
6. 列表创建完毕后，对 UIShop、UIBlacksmith、UIBlacksmithConfirm 再执行正式 `widget-metadata --dry-run` 和 write。材料和商品子 Widget 的 Metadata 也必须保留。
7. 检查 Unity Console，然后进入真实页面验证交互和截图。仅导入成功不算验收。

语言源表是 `config/propCommonText.xlsx`。`build-language.mjs` 使用 artifact-tool 写入 `languages.json` 定义的语言项；执行 `town/export-scene-config.ps1` 走 e2cs 正式导表，不能直接修改生成的 C# 和 bytes。

## 测试数据保护

每轮测试先通过 PrepareReplay 创建带时间戳的当前用户检查点 `client/Library/OpeningQA/video-pages-user-*.json`。测试夹具另存为 `ui-polish-fixture.json`，只用于打开已实现页面。通过 MiniwowUiPolishProbe.UseFixture 加载，finally 中 ReturnToLogin，等待 Home 卸载，再 RestoreUser 恢复本轮检查点并停止 Play。旧 `ui-polish-user-checkpoint.json` 仅保留为历史证据，禁止拿历史备份覆盖现在的用户进度。

真实点击使用 GraphicRaycaster 和 ExecuteEvents 检查遮挡；滑块通过实际 PointerDown/Up。截图要等待页面与资源加载完成，不能以过早截图或程序直接修改 VM 代替交互验收。详细结果见 [ACCEPTANCE.md](ACCEPTANCE.md)。

## 明确未完成的原作范围

- 铁匠的推荐英雄区域、完整交易人物卡、储存扩容及拆解窗口尚未恢复为原作完整状态。
- 旅店完整多英雄自动消费队列、医院和旅店高等级全部状态未覆盖。
- 完整探索地图、后续关卡胜利状态和战斗不属于本轮已验证实现。
- Home 各运营活动状态、红点和后续商业化页面未完整还原。
- 原作公告依赖在线服务，本轮未调用原作线上接口。

因此本轮验收是上述明确页面和状态的修复验收，不得标为“全部 UI 已逐像素一致”。

## 2026-11-30 设施任务牌与村庄晋升

详细状态见 [录像核查](VIDEO-AUDIT-20261130.md)。医院与旅店按原 BuildingLevel 条件显示升级费用或“前往”，读取原 JumpType 启动上下文指引；商店/医院/旅店的任务牌使用现有任务实体。

村庄配置重建依次执行 `prepare-settlement.py`、`build-settlement.mjs`、`../town/export-scene-config.ps1`、`verify-settlement.py`；39 级配置、400 个建筑引导引用均与原始数据对照，费用保留 int。页面通过 `settlement-layout.py` 和 `install-settlement.ps1` 的正式 UGUI dry-run/write、原生绑定、Metadata 生成。外部关闭按钮计入 HomePopupFit 的设计包围范围，宽屏竖向比例下整体等比缩放。

回归使用 `verify-video-pages.ps1 -FacilityTasks -SettlementGuide`，同时设置 `-Width 720 -Height 1600` 和 `-Width 1080 -Height 1920`。包括实际点击“前往”→领地牌→晋升、条件未满足不扣费、关闭后取消等待指引、重新打开不复活旧指引，以及购买滑块、制作与返回。导表、代码检查和运行截图分别保存，不能互相替代。
