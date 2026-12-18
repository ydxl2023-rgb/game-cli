param([Parameter(Mandatory)][string]$Label)
$ErrorActionPreference='Stop'
if ($Label -notmatch '^[a-zA-Z0-9]+$') {throw 'Invalid label'}
$base=Resolve-Path "$PSScriptRoot/../equipment-system/isolated/task"
$client=Resolve-Path "$PSScriptRoot/../../client"
$folder=New-Item -ItemType Directory "$client/Library/GameCLI/MainlinePreflight/$Label"
$code=Get-Content "$base/TaskCheck.cs" -Raw
$code.Substring(0,$code.IndexOf('    private static void Report()')) + (Get-Content "$PSScriptRoot/CounterChecks.cs" -Raw) | Set-Content "$folder/TaskCheck.cs"
$runner=(Get-Content "$base/run.ps1" -Raw).Replace('$PSScriptRoot/../../../../client',"$client").Replace('EquipmentSystem/isolated/task',"MainlinePreflight/$Label")
$runner|Set-Content "$folder/test.ps1"
& "$folder/test.ps1"
