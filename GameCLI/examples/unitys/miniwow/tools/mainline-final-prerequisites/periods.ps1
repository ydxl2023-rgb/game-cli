$ErrorActionPreference='Stop'
$base=Resolve-Path "$PSScriptRoot/../mainline-history-closure/search"
$client=Resolve-Path "$PSScriptRoot/../../client"
$folder=New-Item -ItemType Directory -Force "$PSScriptRoot/raw/b/periods"
$code=Get-Content "$base/SearchRejection.cs" -Raw
$periods=Get-Content "$PSScriptRoot/ArenaPeriods.cs" -Raw

$code=$code.Insert($code.LastIndexOf('}'),$periods)
$code.Replace('ExploreSearchStatus.Insufficient);',"ExploreSearchStatus.Insufficient);`n        Periods(original);") | Set-Content "$folder/SearchRejection.cs"
$runner=(Get-Content "$base/isolated.ps1" -Raw).Replace('$PSScriptRoot/../../../client',"$client")
$runner.Replace('"Assets/Data/Jsons/Excels/HomeFeatureConfig.bytes"',@"
"Assets/Data/Jsons/Excels/HomeFeatureConfig.bytes","Assets/Data/Jsons/Excels/ArenaSettingConfig.bytes",
        "Assets/Data/Jsons/Excels/ArenaRankRewardConfig.bytes","Assets/Data/Jsons/Excels/ArenaShopConfig.bytes",
        "Assets/Scripts/Systems/Home/HomeVillageEntity.Arena.cs"
"@) | Set-Content "$folder/run.ps1"
& "$folder/run.ps1" | Tee-Object "$folder/log.txt"
