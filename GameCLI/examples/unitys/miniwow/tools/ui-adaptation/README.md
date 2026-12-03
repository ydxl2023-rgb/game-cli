# Miniwow 统一竖屏适配

> 后续适配工作按2026-12-03用户确认的[验收规则](../../research/ui-adaptation/ACCEPTANCE-RULES.md)执行：验证锚点、伸缩、主要位置和真实可操作性；短屏/长屏代表性检查，中间尺寸快速几何核对。下文批量截图数量属于历史证据，不是后续每次修改的最低采集量。

> 2026-12-02 定向修复已完成应用和 Editor 检查：7 类已确认问题涉及 8 个预制。见[修复结果、截图及验证边界](LAYOUT-REPAIR.md)。整体产品视觉验收仍不标为通过。

> 2026-12-02 视觉复核更正：现有截图发现背景变形、控件遮挡与预览状态缺失，**撤回整体视觉验收通过的结论**。下文保留上轮实施及数值检查记录，其通过状态不代表完整视觉通过。见[逐组截图复核和问题清单](screenshot-review/VISUAL-REVIEW.md)。本次复核按用户要求仅查看旧图，未重新运行或修改客户端。

2026-12-02 工作区实施。用户授权范围为客户端统一适配和 Editor 验证；本轮没有构建 APK、使用 MuMu，或提交/推送本次变更。

## 已落实的规则

`1080×1920 / Scale With Screen Size / Match Width Or Height / Match=0`，覆盖 1920、2160、2340、2400 四档高度。全屏根随 Canvas 变化，顶部、底部和居中内容使用对应锚点，列表和间距吸收额外高度。保留原始美术资源，图片按比例覆盖视口；Launch 背景顶对齐，短屏不会切掉画面中的标题。

前景使用 `SafeAreaLayout`，将设备安全区映射到原有层级的锚点；嵌套固定尺寸弹窗先与父矩形相交，避免重复施加安全边距。Home 继续使用既有 `HomeSafeArea`。背景与世界投影不跟着前景安全区缩小。

地图派遣列表与任务动画层改为底边关系，以 pivot 补偿保持原动画坐标值和路径。地图返回键在左下安全区。集结操作贴底，移除旧 `bottomInset`；结算标题、三列卡片、奖励与操作区域使用原生 `VerticalLayoutGroup` 和弹性间隔，不缩小整页。最短安全高度下关卡详情的关闭键与集结键留出间距。旅店和医院生产区随剩余高度伸展，旅店休息操作另留一行，说明弹窗整体居中，商品详情不再覆盖材料操作区。

战斗三路按原作相机公式投影，Surface、渐变、Boss HUD 与每路提示共用矩形；房间相机 aspect 和 RenderTexture 高度随 Surface 一起变化。1920/2160/2340/2400 对应纹理高度 466/525/568/568，重新回到 1920 后为 466。世界角色遵循原相机投影；UI 字体与按钮不通过整页缩放改变大小。结算装饰标题为容纳最短高度单独调整，卡片和内容图标不随屏幕变高整体缩放。

## 资产范围

共审查 32 个正式预制，其中 18 个产生修改，14 个沿用原有局部尺寸或锚点。并非每个子组件都应该变成全屏。

| 类别 | 范围 |
| --- | --- |
| 15 个页面/弹窗 | Launch、UILogin、UIHome、UIHomeOpening、UIHomeSettlement、UIHomeHospital、UIInn、UIRecruit、UIBlacksmith、UIBlacksmithConfirm、UIShop、UIShopPurchase、UITaskFinish、UIBattleEntry、UIFight |
| 2 个世界入口 | UIHomeHospitalEntry、UIHomeRecruitEntry |
| 15 个子组件 | UIActorJoystick、UIBattlePassage、BattleCharacterAttr、5 个数字/效果预制、3 个 Common/Micros 卡片、UIClearOperation、UIHomeStory、UIHomeTaskBar、UITaskGuideFinger |

`GameCLISetup/Dialog` 和已禁用的旧 `HomeEnvironment` 不属于正式页面范围。`App` / `Home` 的 8 个 CanvasScaler 检查时均已符合 Width 设置；修正了 Launch 制作入口仍可能写入 Match=0.5 的问题。

## 参考机制与产品差异

| 参考方法/资料 | 沿用机制 | Miniwow 差异 |
| --- | --- | --- |
| 原作 `UIManager.Initialize`、`SetAdaptiveCom`、FGUI relations | 视口尺寸与内容关系分开处理，按顶/底/中心和伸缩关系布局 | 使用 UGUI 原生锚点及布局；用户明确选择 Width，不照搬 FairyGUI 的同名缩放模式 |
| 原作战斗相机、三路世界坐标投影 | `10.5 × max(1, (720/1560)/(W/H))`、路高 5.1、中心间隔 5.36 | 保留现有三个独立房间相机和资源生命周期，按同一投影结果调整各路 aspect/纹理 |
| `UIWidget.Ref/Bind/Unref`、`IWidget`、`Metadata` | 既有 VM 绑定、打开关闭及引用契约 | 没有新增 UI 管理框架，也未改变 VM 字段顺序；39 处原 Metadata 序列化内容不变 |
| Unity CanvasScaler / RectTransform / VerticalLayoutGroup | 宽度缩放、局部关系和弹性空白 | Android 安全区由产品公共布局组件补齐；Editor 用模拟安全区验证 |

原作和 development 源码学习依据见[研究记录](../../research/ui-adaptation/README.md)。`source-drift-implementation.json` 位于该研究目录，结果为 stale；没有刷新公共源码基线，也不宣称对全部漂移文件作了逐行审查。实际使用的 Widget 生命周期和目标包重载已单独核对。

## Editor 证据与边界

- `after/renders.json`：35 个页面状态 × 4 高度，共 140 张原生预览。
- `after-safe/renders.json`：同样 140 张，模拟顶部 96 px、底部 64 px 安全边距。两个报告中的活动 Button 边界均在屏幕和安全区内。此检查只证明边界，不证明所有控件都已真实点击。
- `native-validation.json`：32 个预制缺失脚本、缺失引用、无效 Metadata 目标均为 0；另在隔离房间实例中调用实际 `ResizeViewport`，验证纹理重建、相机绑定及返回短屏。
- `asset-preservation.json`：32 个 GUID、所有原对象 ID、39 处 Metadata 均保留；`idempotence.json`：重复应用布局后 32 个预制哈希不变。
- `verify-code-final.json`：通过，0 error、7 review；`verify-architecture-final.json`：通过。静态检查不包含完整 Unity 类型解析及所有预处理分支，不能替代编译和运行。
- `editor-errors-final.json`：最终 Console error 为 0。早期预览工具的 null SerializedObject 和纹理释放问题已修正；旧 `error.txt`、`editor-errors-before-final.json` 是保留的历史诊断，不能当作本轮最终错误。
- `play/`：真实登录按钮点击、开场对话跳过按钮点击、四档 Game View 分辨率及运行态 CanvasScaler 观察；Play Mode Console error 为 0。截图工具输出的是缩放后的 Game View 窗口，不是 1080 像素原始帧。

预览实例不创建 VM，也不修改 Entity、存档或奖励。动态图标、列表和文字可能为空，世界投影预览没有实际战斗角色；这些图用于资产布局检查。当前真实 Editor 存档进入开场流程，未修改存档来解锁战斗，也未领取任务奖励。因此**真实集结→战斗/Boss→胜负结算→回城业务流程未在本轮完整验证**；不要把 280 张预览当作 280 次真实运行或已完成 Android 验收。

7 条静态 review 均为既有代码：GamePlugin 配置资源加载失败、Actor/Home 初始化输入校验、HomeScene 必需引用校验、Task 缺少奖励接收方结果、UIHome 的“万”单位格式，以及 GamePlugin 的非活动预处理分支。前五类有明确现有失败/拒绝结果，未在布局任务中修改；“万”的本地化归属保留为历史问题，非活动 Player 分支不由本次 Editor 验证覆盖。

## 后续制作与复核

打开目标 `client`，等待 Editor 空闲、退出 Play Mode。项目身份必须保持 Studio `p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3` / Unity `83c29c9f-21c1-4597-9691-6707ca146fa7`。资产修改全部由 Unity 原生 API 保存，没有手写 YAML。

1. 在仓库根运行 `python examples/unitys/miniwow/tools/ui-adaptation/build_rules.py`，从冻结的 `native-audit.json` 生成明确布局计划。
2. 将 `dry-run` 写入 `client/Library/miniwow-ui-adaptation.request`，等待 `dry-run.json` 时间更新且没有新错误。
3. 写入 `apply`，等待 `applied.json` 更新。旧生成器可能重建原布局，重新生成页面后必须补此步骤；它们尚未全部自动接入后处理。
4. 按改动范围选择运行态检查、局部预览及引用验证。历史 `after` / `after-safe` 会批量采集页面，仅在全局布局改动或确需全量复核时使用；调用时每次等对应报告更新后再写下一个请求，不覆盖仍待处理的请求。
5. 按当前改动范围复查引用、Console和原资源保留，最短/最长屏含安全区做代表性运行与交互检查，中间高度快速核对几何；不要求每次重新采集全部历史页面或逐像素比较。原始 `native-audit.json` 不覆盖；后续页面结构有变化时先人工更新规则，不能用重审结果替换原坐标基线掩盖变化。

`verify_reports.py` 只读 Unity 资产并汇总证据，输出 `validation-summary.json` 和联系图。它还核对现有代码/架构和 Play Mode 报告；后续源码变化后须重新采集相应证据，不能复用本轮通过状态。

`before/client` 是本次实施前快照，包含当时已有的其他工作区修改，供差异对照；不能用它整体覆盖工作区。当前仓库还存在其他未提交工作，交付时需继续区分本次布局改动与这些已有修改。
