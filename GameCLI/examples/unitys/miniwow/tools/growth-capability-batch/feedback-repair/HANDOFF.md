# 原 TipsBar 窄修复交接

本目录由独立开发角色准备；没有操作共享 Unity、导表、Play、存档或 Computer Use，没有 Git 提交。所有正式 `client/` 写入、资源生成与验收由 M/R 串行执行。

## 冻结与范围

`manifest.json` SHA256：`5db7eb923f34dece1d50e7c26cab41b504dfb3edf94a010c7e03defa3ce2988e`。

14 个源码目标逐项列出 base/new SHA。只新增纯展示 `GrowthFeedbackMotion`、一个限定原生作者及现显式请求桥反馈分支；探索等级/号角、铁匠/医院升级拒绝和制造确认页各加一个 `SyncText transientFeedback` 与私有序列化引用。铁匠 `OnBuildingUpgradeRejected` 改用专门的 `ShowUpgradeRejected`。制造确认仅 `action == Forge && TEXT_BLACKSMITH_NO_MATERIAL` 走原 Tips，原其他制造、交易、生产进度的 Feedback 不改。

`feedback.patch` 可作逐块审查，直接覆盖只适用于每个 base SHA 仍相同的目标。共享 `MiniwowGrowthBattleSetup` 只加 `scope == "feedback"` 的两行派发及两处原 Editor OX018 空行；M 若又修改该文件，按这三个窄 hunk 合并并保留其他 scope，不能用隔离完整副本覆盖 M 的新内容。

## 原机制 → 目标沿用

|原作事实|本次目标机制|
|---|---|
|`UIUtils.Tips` 创建 Common/TipsBarCom，SetAdaptiveCom，Top + 499，SetContent|在现 Widget 内追加非交互 Canvas，目标 topmost + 499；不建另一套 UI 加载或生命周期。原全宽/垂直中心关系继续随1080×1920～2400画布伸展。|
|`UITipsBar.ConstructFromXML` 获取内部 TipsBar、content、`TipsBar.in`；SetContent 播放并在完成时 CloseComponent|现 VM 的独立 `TransientFeedback` 经已有 SyncText 绑定；纯展示 Motion 播放正式原生 Animator 状态，实际 normalizedTime 到1时关闭其展示根；页面关闭时 OnDisable 停实际 Animator，无计时回调或业务逻辑。|
|内部 TipsBar.in：0→0.125秒文字0→1、背景0→0.7，二者y38→0；1.708333373→2.000000060秒淡出，y0→−90，全部ease5|4条原生曲线使用 QuadOut 的精确 Hermite 端点导数，不猜时长。FGUI y转目标负y且乘1.5。中间两关键帧保持0速度/原值。总长由源曲线决定。|
|外层 TipsBarCom 也有名为in的1.75秒transition，但原方法没有播放它|明确不用外层动画，避免混淆原实际调用。|
|原TipsBar默认455×63；在TipsBarCom实例720×63，y749；两子项Width/Height关系，外层Width/Middle关系|原生条根全宽、94.5高，画布中心y−0.75。子文字与背景全Stretch，源素材保留原九宫格。|
|原content字号22、白、居中、黑描边2；font=null，StartGame.InitializeUI将defaultFont设FangZhengLanTing|目标现精确字体fangzhenglanting、33号/描边3，沿产品1.5换算，不新增字体替代。|
|`UIForgeView.OnClickForgeBtn` 逐项 FormulaCost×数量不足时 `UIUtils.Tips("材料不足")` 后返回，成功才ForgeEquipment|只改变现确认页真实材料不足的可见载体；原Entity验证、数量、成本和事务不变。6爪不足8爪可正常真实点击验证，不发材料。|

资源：原 `Common/g1d8o2bx`，TipsBar `foui33dc`、TipsBarCom `foui33de`，背景 `ui://g1d8o2bx10fy41geiux8` / common_title_25_1，396×63，原scale9 `[198,30,9,7]`，目标border `[198,26,189,30]`；原PNG逐字节复制至 `assets/`，SHA在manifest。

`tips-ui-source.json`保存原关系、样式、曲线及包SHA；`TipsBar-animation-source.json`、`TipsBarCom-animation-source.json`是另一现有reader的交叉输出。`sourceHashes`记录本次实际读过的方法、目标UIWidget/UISystem/SyncText、正式动画工具、生成器与公开FairyGUI辅助源的精确SHA。漂移仍stale559/196，未刷新基线。公开 `Transition.reference.cs.txt` 默认 ignoreEngineTimeScale=true，目标 Animator.UpdateMode=UnscaledTime；公开EaseType/EaseManager核定5=QuadOut，不用名字推导其它效果。

原全局临时组件在目标由实际页面持有；重复拒绝重新播放同一条消息，不堆叠多个同页实例。这个实现差异仅涉及展示所有权，完成/关页均不留下回调或多余资源，不改变条件、付款或收据。

## 正式执行顺序

1. M 独占Unity，确认Stopped/unpaused、身份仍是Miniwow；按manifest核各目标base SHA，合并14源码。保留现所有meta GUID；新增源码的meta由Unity正式导入产生。
2. 正式 `compile --wait`，然后Console。现 `Assets/WidgetGenerator.dll` 已有 RoslynAnalyzer 标签且平台兼容关闭；其 `FileOutputBindingGenerator.Execute` 用 `context.AddSource` 生成VM属性。5个源VM字段随这次Unity编译生成，不另写或复制 `.g.cs`，不需要另发编译器之外的伪生成步骤。Metadata要等当前带新字段的程序集编译完成后再生成。
3. 从产品目录运行 `python tools/growth-capability-batch/feedback-repair/author.py animation --execute`。它核Stopped，正式asset import原PNG；`animator clip import-json`、controller create、state add各自dry-run→apply，保存全部原CLI输出。默认状态名 `GrowthFeedbackIn` 与 `GrowthFeedbackAnimationNames.entrance` 相同。
4. `python tools/growth-capability-batch/feedback-repair/author.py native --execute`。沿现 `Library/GameCLI/GrowthCapability/battle-ui.request.json` 显式桥排队：`scope=feedback,dryRun=true`得planSha；再带原planSha apply。Apply只在EditMode、身份匹配、5页/源证据/PNG/动画/控制器SHA仍相同时写5页。**不在Stopped用call，不为制作进入Play**。
5. `python tools/growth-capability-batch/feedback-repair/author.py metadata --execute`。5页各自 `widget-metadata --dry-run`→apply，根路径与UI类型一致；每个现有VM只追加一个SyncText字段。随后正式验证existing Metadata、资源组件与引用、完整代码/架构、Unity编译/Console。
6. 冻结新候选，由独立R实际点击不足分支、录屏、核临时状态与账本不变；媒体角色只读封闭录制。不能以本目录静态检查代替原可见过程或资源清理通过。

三个命令只由M显式执行，输出目录均为本产品Library下新目录。支持 `--output <新的Library子目录>` 固定证据位置；不得并行操作其他原生桥请求。动画制作与4条曲线均由已安装正式CLI完成，没有手写YAML，也没有改生成代码。

## 已做与待验

- 隔离14源码通过当前 `oathx-code/12`、policySHA `b10a561f263ea04626872d863e123a62b394218ac9812cbd0c1803405dff6902`，零error。唯一OX015位于Editor作者：仅在LoadPrefabContents后定位自身旧GrowthFeedback节点以幂等替换；运行时组件不查路径，引用全部序列化。原输出见code-raw.json。
- `git apply --check`通过，原输出见patch-check.json。没有正式Unity编译或运行，未宣称产品已验收。
- R重点：实际资源不足后原色/背景/入场/停留/约2秒消失；五页和端点安全区主要位置/真实点击；连续同帧点击只重播展示、不重入经济；结束和关闭/Return时Animator停止、无活跃tip；探索等级阶段限制仍按原配置单独显示；生产成功/交易进度的旧Feedback保持。确认页不足输入必须来自真实6爪检查点，不补2爪冒充成功。
