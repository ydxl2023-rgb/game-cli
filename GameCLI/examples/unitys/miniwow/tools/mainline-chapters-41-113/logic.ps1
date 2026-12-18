# Reuse the D-PRE Mono runner and the equipment task observer bootstrap in a private Library directory.
$ErrorActionPreference='Stop'
$base=Resolve-Path "$PSScriptRoot/../equipment-system/isolated/task"
$client=Resolve-Path "$PSScriptRoot/../../client"
$label=Get-Date -Format 'yyyyMMdd-HHmmss-ffff'
$folder=New-Item -ItemType Directory "$client/Library/GameCLI/ChapterLogic/$label"
$code=Get-Content "$base/TaskCheck.cs" -Raw
$code.Substring(0,$code.IndexOf('    private static void Report()')) + (Get-Content "$PSScriptRoot/logic.cs" -Raw) | Set-Content "$folder/TaskCheck.cs"
$runner=(Get-Content "$base/run.ps1" -Raw).Replace('$PSScriptRoot/../../../../client',"$client").Replace('EquipmentSystem/isolated/task',"ChapterLogic/$label")
$runner=$runner.Replace('equipment-mainline-source.csv','chapter-task-capabilities.csv')
$runner|Set-Content "$folder/test.ps1"
Write-Host "Library/GameCLI/ChapterLogic/$label"
& "$folder/test.ps1"
