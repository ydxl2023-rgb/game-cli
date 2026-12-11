$ErrorActionPreference = 'Stop'
$exploreProject = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../client'))
$exploreCLI = Join-Path $exploreProject 'Library/UnityCLI/UnityCLI.exe'
$exploreEvidence = Join-Path $exploreProject 'Library/GameCLI/GrowthCapability/metadata-evidence.jsonl'
New-Item -ItemType Directory -Force ([IO.Path]::GetDirectoryName($exploreEvidence)) | Out-Null
function Invoke-ExploreMetadata([string]$type, [string]$prefab, [string]$path) {
    foreach ($preview in @($true, $false)) {
        $arguments = @('widget-metadata', $type, '--vm', $type.Replace('UI', 'VM'), '--prefab', $prefab, '--path', $path)
        if ($preview) { $arguments += '--dry-run' }
        $raw = & $exploreCLI --project $exploreProject --format json @arguments
        $result = ($raw -join "`n") | ConvertFrom-Json
        @{ arguments=$arguments; result=$result } | ConvertTo-Json -Depth 30 -Compress | Add-Content $exploreEvidence
        if (!$result.ok) { throw ($raw -join "`n") }
    }
}
$level = 'Assets/Data/Widgets/Explore/UIExploreLevel.prefab'
foreach ($quality in 0..4) {
    Invoke-ExploreMetadata 'UIExploreProbability' $level "UIExploreLevel/SafeArea/SourceCanvas/Probabilities/Quality$quality"
}
Invoke-ExploreMetadata 'UIExploreLevel' $level 'UIExploreLevel'
$tips = 'Assets/Data/Widgets/Explore/UIExploreLevelTips.prefab'
Invoke-ExploreMetadata 'UIExploreQuality' $tips 'UIExploreLevelTips/SafeArea/SourceCanvas/Qualities/QualityViewport/QualityTemplate'
Invoke-ExploreMetadata 'UIExploreReward' $tips 'UIExploreLevelTips/SafeArea/SourceCanvas/Rewards/Viewport/RewardTemplate'
Invoke-ExploreMetadata 'UIExploreLevelTips' $tips 'UIExploreLevelTips'
Invoke-ExploreMetadata 'UIExploreHorn' 'Assets/Data/Widgets/Explore/UIExploreHorn.prefab' 'UIExploreHorn'
$reward = 'Assets/Data/Widgets/Explore/UIExploreHornReward.prefab'
Invoke-ExploreMetadata 'UIExploreReward' $reward 'UIExploreHornReward/SafeArea/SourceCanvas/Rewards/Viewport/RewardTemplate'
Invoke-ExploreMetadata 'UIExploreHornReward' $reward 'UIExploreHornReward'
