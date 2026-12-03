# Launch 竖屏适配（2026-12-02）

目标：修复用户截图中长竖屏启动插画底部的棕色留白。产品基准仍为 1080×1920，只验证竖屏，不扩展登录或游戏业务。

工程绑定已通过 `gamecli_ui_unity_binding(requireVerified: true)` 核验：项目 `p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3`，Unity 身份 `83c29c9f-21c1-4597-9691-6707ca146fa7`。目标为 `../../../client`。

## 依据与机制

- 阅读 development 的 FRAMEWORK、CONFIGURATION、实际 `XLauncher.ShowLoading/ShowUpdate/UpdateProgress/ShowBackground` 和目标包对应实现。原接口及全部序列化引用保持不变。本轮不修改运行时 C#。
- `source-drift.json` 为本轮原始漂移检查：参考源码已过期（196 个路径变化），仅核对本任务实际依赖的方法；未声称全量审阅，未刷新全局哈希基线。
- 检查目标 UGUI `AspectRatioFitter.UpdateRect` 的 EnvelopeParent 实现：驱动全 Stretch、零位移，并按父尺寸扩展单轴。采用原生组件，无另写运行时缩放机制。
- 产品差异：采用现有原始 720×1560 插画的完整 UV、6:13 原图比例和顶部居中 pivot。宽竖屏裁底部，长竖屏必要时裁两侧；图像始终等比铺满。原先固定的顶部 720×1280 UV 裁片取消。
- Loading / Update 保留 1080×1920 内部设计坐标，整体改为底部居中锚定；Launch 根保持全屏 Stretch。进度仍由原接口提供。

## 修改与复现

`../adapt-layout.ps1` 通过正式 UnityCLI 的 components/modify 接口原位更新已有 prefab，不重建 UI，不手写资源 YAML，不替换节点或引用。脚本核对身份、Edit Mode 和 Console，并保留首次修改前的 prefab 文本备份与原始 JSON 证据。场景已有实例同步比例，防止新增 fitter 时的 Edit Mode 临时比例形成覆盖。

`../build_design.py --layout-only` 显式复用并校验已有缓存 PNG 的 SHA256，保留原始来源台账，刷新 `launch-payload.json` 的完整 UV 与底部锚点。当前机器缺少原先提取目录，普通的重新提取模式仍需要原始材料；没有伪造该目录。正式生成后的 `bind-launch.ps1` 调用同一适配脚本安装原生 fitter。

预览工具原先固定使用 `GetGroup(0)`，但当前 Unity 为 Android 平台，对应尺寸索引可能选择到别的比例。已按 Unity 2022.3 官方 `GameViewSizes.currentGroup` 实际实现修正 `MiniwowHomeProbe.SetResolution` 与 `MiniwowLaunchSetup.SetGameView`。独立 `portrait-preview.request` 仅在编译、更新、播放及 Player Build 均结束后选择当前平台的 1080×1920，不重装场景。此为编辑器工具修复，不改变移动端运行时方向。

## 证据与边界

- `layout-evidence.json`：原位变更、组件与引用读取、保存的原始 CLI 返回。
- `code.json`、`architecture.json`：全项目手写运行时代码检查均 passed；规则 oathx-code/9。运行环境只有 .NET 10，本轮命令显式采用 DOTNET_ROLL_FORWARD=Major。自动范围不包含这两个 Editor 工具，另作独立静态复核和实际编辑器验证。
- `capture.ps1`：仅捕获 1080×1920 与 720×1600 两种竖屏的真实完整渲染帧，并恢复 1080×1920；38% 是显式接口测试输入，不代表真实下载进度。
- 原始 CLI GameView 窗口截图可能被编辑器缩放/滚动裁切，不能用来证明完整画幅；以 ScreenCapture 的完整渲染帧为准。
- 真机安全区和完整业务流程不属于此次桌面布局验证；不将静态检查描述为真机验收。

独立审查已确认根 Stretch、XLauncher 引用和原生等比机制；具体运行结果随完成后的截图与 JSON 归档。
