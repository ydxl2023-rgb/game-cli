param([string]$EditorData = 'D:/Program Files/Unity 2022.3.61f1/Editor/Data')
$ErrorActionPreference = 'Stop'
$original = $env:MONO_PATH
Push-Location "$PSScriptRoot/../../client"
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
    $archive = "Library/GameCLI/Joint4282/172257-1b451/ledger-11.json"
    $expected = "F374A0D1FEE64959E2A7B63DC7295D31E991BBE0ED98B489A344B1EFD497DB7E"
    if ((Get-FileHash $archive).Hash -ne $expected) { throw "Unexpected input" }
    $work = New-Item -ItemType Directory -Path ("Library/GameCLI/Joint4282/index-" + [guid]::NewGuid().ToString("N"))
    $src = "$PSScriptRoot/ActivationCheck.cs"
    $files = @($archive,$src,$PSCommandPath,"Assets/Scripts/Systems/Home/HomeVillageEntity.cs",
        "Assets/Scripts/Systems/Recruit/RecruitEntity.Rewards.cs","Assets/Data/Jsons/Excels/RecruitHeroConfig.bytes",
        "Assets/Data/Jsons/Excels/BlacksmithHeroConfig.bytes","Assets/Data/Jsons/Excels/RecruitResultConfig.bytes") + $references
    $before = Get-FileHash -LiteralPath $files | Select-Object Path,Hash | ConvertTo-Json
    & "$mono/bin/mono.exe" "$mono/lib/mono/4.5/mcs.exe" @options "-out:$work/ActivationCheck.exe" $src
    if ($LASTEXITCODE) { throw "Compilation failed" }
    & "$mono/bin/mono.exe" "$work/ActivationCheck.exe" $archive 2>&1 | Tee-Object -FilePath "$work/result.log"
    if ($LASTEXITCODE) { throw "Ledger check failed" }
    if ((Get-FileHash -LiteralPath $files | Select-Object Path,Hash | ConvertTo-Json) -ne $before) { throw "Inputs changed" }
    $before | Set-Content "$work/build.json"
    Write-Output $work.FullName
    Get-FileHash -LiteralPath $files | ForEach-Object { "$($_.Hash) $(Split-Path $_.Path -Leaf)" }
} finally {
    Pop-Location
    $env:MONO_PATH = $original
}

