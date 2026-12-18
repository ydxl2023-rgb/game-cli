param([string]$Label='offline')
$ErrorActionPreference='Stop'
$base=Resolve-Path "$PSScriptRoot/../equipment-system/isolated/task"
$client=Resolve-Path "$PSScriptRoot/../../client"
$folder=New-Item -ItemType Directory "$client/Library/GameCLI/MW051/$Label"
$code=Get-Content "$base/TaskCheck.cs" -Raw
$insert=Get-Content "$PSScriptRoot/Cases.cs" -Raw
$code=$code.Replace('    private static void Main',"$insert`n    private static void Main")
$code=$code.Replace('        shop.forged[110001] = 17;', '        if (args.Length == 2) { CheckForge(active); return; }')
$code|Set-Content "$folder/TaskCheck.cs"
$runner=(Get-Content "$base/run.ps1" -Raw).Replace('$PSScriptRoot/../../../../client',"$client").Replace('EquipmentSystem/isolated/task',"MW051/$Label")
$runner|Set-Content "$folder/test.ps1"
& "$folder/test.ps1"
Copy-Item "$base/TaskCheck.cs" "$folder/TaskCheck.cs"
$runner.Replace('result.log','legacy.log')|Set-Content "$folder/legacy.ps1"
& "$folder/legacy.ps1"
