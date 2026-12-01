---
name: analyze-video
description: 分析视频时自动触发，无需用户显式指定技能。适用于视频内容、画面变化、运动过程、状态切换、UI 动效和大致实现方式的分析。
---

# 视频分析

## 自动触发与工具准备

当任务需要分析视频时，自动使用本技能，无需用户提及 `analyze-video`。视频需要先有可访问的本地文件，再运行下面的分析流程。

helper 兼容 Windows PowerShell 5.1（`powershell.exe`）和 PowerShell 7（`pwsh.exe`）。有 PowerShell 7 时优先使用；未安装时直接使用 Windows 自带的 5.1，无需额外安装。首次使用时，helper 会将技能 `bin/ffmpeg.zip` 和 `bin/ffprobe.zip` 中的可执行文件自动解压到同一目录；之后仅补齐缺失的 EXE，不重复解压已有文件。ZIP 和许可证随技能提交，解压出的 `ffmpeg.exe`、`ffprobe.exe` 由技能的 `.gitignore` 忽略。显式传入有效的 `-FfmpegDir` 时优先使用指定工具。

脚本保留 UTF-8 BOM，确保 Windows PowerShell 5.1 正确读取中文字符串；编辑时不要移除 BOM。

清理临时文件、缓存或分析产物时，`Remove-Item` 不得传入 `-Force` 参数。

## 核心原则

先用聚合图压缩视频证据，再按实际缺口升级。不要预先生成或逐张读取完整帧，也不要把快速分析扩张成项目调查。

FFmpeg 在本地处理源视频。只有实际交给 Codex 阅读的聚合图，以及按需提取的完整帧，会进入当前模型上下文；源视频本身不直接交给模型。

## 选择范围

- 默认使用 `quick`：给出相关且有代表性的结论，不承诺穷尽所有片段。
- 用户明确要求深入、逐帧、完整覆盖或精查指定区间时，使用 `deep`。
- 只有用户明确要求结合、对照或修改当前项目时，才读取项目源码。工作区类型不能视为授权。
- 用户指定技术栈时，可以给独立示例；没有 `code-aware` 意图时不要搜索现有实现。
- 忽略音频，只分析可见画面。

## Quick 工作流

从当前 Git 根目录确定项目；不在 Git 中时使用当前目录。从已加载技能位置推导 `$skillDir`，不要写死路径。

每个新的用户分析都必须先运行 `scan`，即使 quick 目录已经存在证据；不要直接读取遗留图片。缓存复用和上一轮细查证据清理由 helper 处理。

先设置 `$mode = 'general'`；用户关注 UI 动效、界面过渡或控件状态变化时，改为 `$mode = 'ui-motion'`。

1. 只发送一次简短开始状态，然后运行全片扫描：

```powershell
$helper = Join-Path $skillDir 'scripts\analyze-video.ps1'
$scan = & $helper -Action scan -Depth quick -Mode $mode `
  -Video $video -ProjectRoot $projectRoot | ConvertFrom-Json
```

2. 同批读取 `timeline_atlases` 中的图片及对应 `.txt` 索引。全片图混合均匀采样与变化峰值；编号按从左到右、从上到下对应文本时间戳。

3. 根据用户问题选择直接相关的候选区间。不要细查所有候选；相似过程只取代表。先生成全部选中区间的聚合图，再同批阅读：

```powershell
$event = & $helper -Action inspect -Depth quick -Mode $mode `
  -Video $video -ProjectRoot $projectRoot -OutputDir $scan.output_dir `
  -StartSeconds $start -EndSeconds $end | ConvertFrom-Json
```

quick 通常读取 3–6 张聚合图，最多 8 张。超过预算时保留与问题最相关且变化模式不同的区间，并在结果中说明未精查范围；不要自行升级到 deep。

4. 聚合证据不足以支撑会影响最终结论的判断时，才允许提取完整帧。升级前必须指出关联编号、未决问题和用途，只取最少证据：

```powershell
$frame = & $helper -Action frame -Depth quick -Mode $mode `
  -Video $video -ProjectRoot $projectRoot -OutputDir $scan.output_dir `
  -TimestampSeconds $timestamp -FrameReason $reason | ConvertFrom-Json
```

quick 默认完整帧为 0，最多 2 张。不得以“多看一些更保险”为理由升级；需要更多时建议 deep。

5. 正常情况下直接给出一次最终答案，不逐区间播报，不创建 `report.md`。只有用户明确要求文件报告时才写报告。

## Deep 与项目对照

deep 使用同样的聚合图优先原则，但可以覆盖更多区间，并把 `scan.output_dir` 传给后续命令以保持同一次运行。完整帧仍须由明确证据缺口驱动。

项目对照与分析深度相互独立。启用项目对照后，只读取回答当前问题所需的现有实现；除非用户要求应用效果，否则不修改业务代码。

## 输出与缓存

- quick 写入 `<项目>/.ai-debug/video-analysis/<视频名>/quick/`，新扫描只替换 helper 管理的当前证据。
- deep 写入 `<视频名>/deep/<运行时间>/`，按次保留。
- 同一源文件路径、大小、修改时间和采样设置不变时，quick 复用聚合图；用 `-Refresh` 强制刷新。
- 每张聚合图都有同名 `.txt`，记录编号、绝对时间戳和采样来源。
- 分析运行时不修改 `.gitignore`；分析产物不写到源视频旁边或技能目录，工具首次解压只写入技能的 `bin/`。

## 最终回答

按用户问题组织答案，至少说明：可见过程、关键时序、主要变化关系、大致实现机制，以及证据不足处。使用“约”“看起来”“可能”等自然表述，不从压缩视频伪造精确源码参数。

## 禁止扩张

- 不从文件名猜内容，不把画面变化分数当成语义结论。
- 不逐个打开缩略帧；聚合图是默认视觉输入。
- 不自动分析所有候选、搜索项目、写报告或进入验证长流程。
- 不因当前项目存在某种框架，就默认给出项目级改法。
