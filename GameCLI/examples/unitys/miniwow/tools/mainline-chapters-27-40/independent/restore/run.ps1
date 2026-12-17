param([string]$editor = 'D:/Program Files/Unity 2022.3.61f1/Editor/Data', [switch]$BuildOnly, [switch]$TowerSample)
$ErrorActionPreference = 'Stop'
$client = (Resolve-Path "$PSScriptRoot/../../../../client").Path
$prior = $env:MONO_PATH
Push-Location $client
try {
    $out = Join-Path $PSScriptRoot 'local'
    New-Item -ItemType Directory -Force -Path $out | Out-Null
    $response = Get-ChildItem 'Library/Bee/artifacts' -Filter '*.dag' -Directory |
        Where-Object { $_.Name.EndsWith('E.dag') -and (Test-Path "$($_.FullName)/Assembly-CSharp.rsp") } |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    $inputArgs = Get-Content "$($response.FullName)/Assembly-CSharp.rsp"
    $inputArgs | Where-Object { $_ -notmatch '^-(out:|refout:|target:)' } | Set-Content "$out/isolated.rsp"
    $checkpoints = 'Library/GameCLI/Continuous/Plunder-R5Main/20261217-085710-a7bf465a/checkpoints'
    $hash = (Get-FileHash "$checkpoints/00283.json").Hash
    if ($hash -ne 'caa0e63ab090dc34386acbe8817dd87c454e0b9aa91810169b2fb5f1ba33c8a9') {
        throw 'Historical source has changed'
    }
    & "$editor/NetCoreRuntime/dotnet.exe" "$editor/DotNetSdkRoslyn/csc.dll" -noconfig -nostdlib -target:exe "-out:$out/Check.exe" -main:ChapterRecovery "@$out/isolated.rsp" "$PSScriptRoot/../../../manor-campaign/isolated/CampaignLifecycle.cs" "$PSScriptRoot/ChapterRecovery.cs" > "$out/build.log"
    if ($LASTEXITCODE -ne 0) {
        Get-Content "$out/build.log" | Select-Object -First 12
        throw 'Isolation build failed'
    }
    if ($BuildOnly) { return }
    if ($TowerSample) {
        $checkpoints = 'Library/GameCLI/Continuous/MW056-R2/20261217-114645-e2912b16/sample-10145/preferences.json'
        $delta = Get-Content (Join-Path (Split-Path $checkpoints) 'delta.json') -Raw | ConvertFrom-Json
        if ((Get-FileHash $checkpoints).Hash -ne $delta.output) { throw 'Changed sample' }
    }
    $env:MONO_PATH="$client/Library/ScriptAssemblies;$client/Library/PackageCache/com.unity.nuget.newtonsoft-json@3.2.1/Runtime;$editor/Managed/UnityEngine;$editor/Managed"
    & "$editor/MonoBleedingEdge/bin/mono.exe" "$out/Check.exe" $checkpoints 2>&1 | Tee-Object "$out/result.log"
    if ($LASTEXITCODE -ne 0) { throw 'Lifecycle checks failed' }
} finally {
    $env:MONO_PATH = $prior
    Pop-Location
}
