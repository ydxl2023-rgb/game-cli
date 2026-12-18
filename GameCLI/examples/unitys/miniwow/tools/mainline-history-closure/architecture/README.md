# 架构检查复核

2026-12-18 16:54 本机复跑。[代码检查](code.json) 退出 0，517 文件通过，26 条历史 review 保留。[架构检查](architecture.json) 退出 2，662 文件 22 系统，正式状态仍为 incomplete。9 条全部是 OXA_CONDITIONAL，未发现 OXA001、动态调用或未解析项。两个报告与 MW-053 R2 仅 evidenceDirectory 不同，代码提示处理沿用[既有复核](../../mainline-preflight-mw053/REVIEW.md)。

[分析器](../../../../../../clis/code-verify/ArchitectureAnalyzer.cs) 的 ParseText 没有传入构建符号。第 88～89 行对含 DisabledTextTrivia 的系统源码按文件报告一次，报告位置取语法树根，未必是条件所在行。[命令实现](../../../../../../integrations/codex/server/verify-architecture.mjs) 遇到这类覆盖缺口即标 incomplete，无符号参数。Home 的 GM 入口、账本操作、首充测试发放及 Recruit 的首充英雄转换均受 UNITY_EDITOR || DEVELOPMENT_BUILD 保护。FirstRechargeSystem.cs 第 107～129 行正式版转 ShowPending。删除这些隔离会改变发布行为，故保留。

[逐项核验](comparison.json) 记录实际 9 文件 16 处条件行号、当前源码和分析器 SHA256。核对 [R2 符号报告](../../mainline-preflight-mw053/raw/R2-symbols.json) 时，按[原投影方法](../../mainline-preflight-mw053/symbols.mjs) 在内存重新计算每份投影摘要，三组各 153 文件均匹配，沿用各组 662 文件 22 系统零发现。全范围 162 个条件仅有 UNITY_EDITOR 和 UNITY_EDITOR || DEVELOPMENT_BUILD 两种表达式。两符号都关、仅编辑器、仅开发版覆盖了全部分支，双开与仅编辑器等价。当前源码条件分支的补查已完成。正式命令要合并多符号结果需分析器支持，未改通用工具。静态结果不覆盖完整反射、接口中转、生成代码或实际平台运行。

从 GameCLI 根目录复现。首次运行发现本机仅安装 .NET 10，以下设置仅在当前 PowerShell 进程允许现有 net8.0 工具跨主版本运行。留存报告后再次执行请指定新输出文件。

~~~powershell
$env:DOTNET_ROLL_FORWARD = "Major"
$env:GAMECLI_CODE_VERIFY_DLL = (Resolve-Path clis/code-verify/bin/Release/net8.0/CodeVerify.dll).Path
$project = (Get-Content examples/unitys/miniwow/client/ProjectSettings/GameCLIProject.json -Raw | ConvertFrom-Json).projectId
node integrations/codex/cli/gamecli.mjs verify architecture --project $project --output architecture-new.json
node integrations/codex/cli/gamecli.mjs verify code --project $project --output code-new.json
~~~
