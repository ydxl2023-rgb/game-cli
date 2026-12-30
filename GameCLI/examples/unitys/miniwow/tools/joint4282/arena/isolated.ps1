param([string]$EditorData = 'D:/Program Files/Unity 2022.3.61f1/Editor/Data')
$ErrorActionPreference = 'Stop'
$original = $env:MONO_PATH
Push-Location "$PSScriptRoot/../../../client"
try {
    $assembly = "$PWD/Library/ScriptAssemblies"
    $mono = "$EditorData/MonoBleedingEdge"
    $engine = "$EditorData/Managed/UnityEngine"
    $json = @(Get-ChildItem "Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime/Newtonsoft.Json.dll")
    if ($json.Count -ne 1) { throw "Ambiguous Newtonsoft.Json" }
    $env:MONO_PATH = "$assembly;$($json[0].DirectoryName);$engine;$EditorData/Managed;$mono/lib/mono/4.5/Facades"
    $references = @("$assembly/Assembly-CSharp.dll","$assembly/Oathx.Entity.dll","$assembly/Oathx.Core.dll",
        "$assembly/Oathx.Widget.dll",$json[0].FullName,"$engine/UnityEngine.CoreModule.dll","$mono/lib/mono/4.5/Facades/netstandard.dll")
    $options = $references | ForEach-Object { "-r:$_" }
    $archive = "Library/GameCLI/Joint4282/original.json"
    $expected = "7ca1b0071c681e95d7a79cfb157aabdeecdb8f8a103ca5706cc3f7e4698cdf55"
    if ((Get-FileHash $archive).Hash -ne $expected) { throw "Unexpected input" }
    $work = New-Item -ItemType Directory -Path ("Library/GameCLI/Joint4282/ledger-" + [guid]::NewGuid().ToString("N"))
    $src = "$PSScriptRoot/ArenaLedger.cs"
    $files = @($archive,$src,$PSCommandPath,"Assets/Scripts/Systems/Home/HomeVillageEntity.Arena.cs",
        "Assets/Scripts/Systems/Arena/ArenaSave.cs","Assets/Data/Jsons/Excels/ArenaSettingConfig.bytes",
        "Assets/Data/Jsons/Excels/ArenaShopConfig.bytes","Assets/Data/Jsons/Excels/ArenaRankRewardConfig.bytes") + $references
    $before = Get-FileHash -LiteralPath $files | Select-Object Path,Hash | ConvertTo-Json
    & "$mono/bin/mono.exe" "$mono/lib/mono/4.5/mcs.exe" @options "-out:$work/ArenaLedger.exe" $src
    if ($LASTEXITCODE) { throw "Compilation failed" }
    & "$mono/bin/mono.exe" "$work/ArenaLedger.exe" $archive 2>&1 | Tee-Object -FilePath "$work/result.log"
    if ($LASTEXITCODE) { throw "Ledger check failed" }
    if ((Get-FileHash -LiteralPath $files | Select-Object Path,Hash | ConvertTo-Json) -ne $before) { throw "Inputs changed" }
    $before | Set-Content "$work/build.json"
    Write-Output $work.FullName
    Get-FileHash -LiteralPath $files | ForEach-Object { "$($_.Hash) $(Split-Path $_.Path -Leaf)" }
} finally {
    Pop-Location
    $env:MONO_PATH = $original
}
