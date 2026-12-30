param([string]$Output = "$PSScriptRoot/ChapterTerminalAuthor.dll")
$ErrorActionPreference = "Stop"
& python -B -X utf8 "$PSScriptRoot/source.py"
if ($LASTEXITCODE) { throw "Original caption verification failed" }
$runtime = "D:/Program Files/Unity 2022.3.61f1/Editor/Data/MonoBleedingEdge"
& "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /target:library "/out:$Output" "@$PSScriptRoot/../../../client/Library/GameCLI/RelicSystem/probe.rsp" "$PSScriptRoot/ChapterTerminalAuthor.cs"
if ($LASTEXITCODE) { throw "Terminal author compilation failed" }
