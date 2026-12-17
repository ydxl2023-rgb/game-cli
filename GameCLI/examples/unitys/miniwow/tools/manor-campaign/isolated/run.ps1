param([string]$editor = 'D:/Program Files/Unity 2022.3.61f1/Editor/Data')
$ErrorActionPreference = 'Stop'
$client = (Resolve-Path "$PSScriptRoot/../../../client").Path
$prior = $env:MONO_PATH
Push-Location $client
try {
    $out = 'Library/GameCLI/ManorCampaign/isolated-R2'
    New-Item -ItemType Directory -Force -Path $out | Out-Null
    $response = Get-ChildItem 'Library/Bee/artifacts' -Filter '*.dag' -Directory |
        Where-Object { $_.Name.EndsWith('E.dag') -and (Test-Path "$($_.FullName)/Assembly-CSharp.rsp") } |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    $inputArgs = Get-Content "$($response.FullName)/Assembly-CSharp.rsp"
    $inputArgs | Where-Object { $_ -notmatch '^-(out:|refout:|target:)' } | Set-Content "$out/isolated.rsp"
    $checkpoints = 'Library/GameCLI/Continuous/Mystic-R3Entry/20261217-034552-cef66e36/checkpoints'
    $hash = (Get-FileHash "$checkpoints/00012.json").Hash
    if ($hash -ne '6bbb278ef8b36e821d902337d5be90402b985a413275e0440c533d563285a32e') {
        throw 'Historical source has changed'
    }
    & "$editor/NetCoreRuntime/dotnet.exe" "$editor/DotNetSdkRoslyn/csc.dll" -noconfig -nostdlib -target:exe "-out:$out/Check.exe" -main:CampaignLifecycle "@$out/isolated.rsp" "$PSScriptRoot/CampaignLifecycle.cs" > "$out/build.log"
    if ($LASTEXITCODE -ne 0) {
        Get-Content "$out/build.log" | Select-Object -First 12
        throw 'Isolation build failed'
    }
    $env:MONO_PATH="$client/Library/ScriptAssemblies;$client/Library/PackageCache/com.unity.nuget.newtonsoft-json@3.2.1/Runtime;$editor/Managed/UnityEngine;$editor/Managed"
    & "$editor/MonoBleedingEdge/bin/mono.exe" "$out/Check.exe" $checkpoints 2>&1 | Tee-Object "$out/result.log"
    if ($LASTEXITCODE -ne 0) { throw 'Lifecycle checks failed' }
} finally {
    $env:MONO_PATH = $prior
    Pop-Location
}
