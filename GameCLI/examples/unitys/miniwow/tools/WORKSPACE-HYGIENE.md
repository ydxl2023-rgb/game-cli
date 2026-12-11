# Miniwow 工作区文件管理

2026-12-02 清理记录。本次整理文件归属与版本控制，不执行历史制作、存档准备、领奖或验收脚本，不改变历史报告的通过/失败结论。

## 提交到版本库

- 产品源码、Unity 正式资产与 `.meta`、配置源表、制作工具。
- 首关此前遗漏的制作数据、独立观察器源码、复核脚本、人工报告和紧凑的汇总/哈希清单。历史脚本记录当时的工具与环境要求，收录不表示已在当前布局版本重新运行。
- 原生素材恢复所需的小型输入、来源清单，以及 UI 适配联系图和结构化检查结果。

## 保留本地并忽略

- `client/Android`、自动生成的 `xbundlesheet.bytes`、StreamingAssets 中的 Miniwow AssetBundle 及版本清单。手工制作的其他 StreamingAssets 文件不在这组忽略范围内。
- Unity 原始窗口截图、全分辨率 UI 预览、实施前资产/源码快照、诊断日志及运行请求结果；已提交的联系图和报告继续保留版本控制。
- Android 诊断的 APK、logcat、存档 XML、截图及修复前快照。
- 首关历次验收的录屏、逐帧 JSON、原始帧压缩包、运行存档快照、反编译工具缓存和恢复候选。`fidelity/acceptance/.gitignore` 保留人工报告、Python/PowerShell/JavaScript 检查器、C# 观察器和紧凑汇总；`fidelity/exact/.gitignore` 保留制作输入而忽略预览及机器恢复快照。
- 仓库根 `.ai-debug` 为视频分析产生的本地帧和联系图。

首关未跟踪的本地证据和工具缓存约 46 GB；本次没有删除这些原始证据。历史报告链接可能指向上述本地文件，克隆仓库不会自动取得它们。需要独立重放时按对应报告准备源素材和运行环境，不将缺少本地证据视为验收已通过。

## 已还原

`UIClearOperation`、`UIHome`、`UIHomeHospitalEntry`、`UIHomeRecruitEntry`、`UITaskGuideFinger` 五个预制及 `XAppConfigure.asset` 与 HEAD 在 CRLF/LF 归一化后逐字节一致，已还原这些仅换行格式的工作区差异。没有还原产品逻辑或有效资产改动。

忽略规则针对生成物和本地证据；已有跟踪文件不因加入规则而取消版本控制。
