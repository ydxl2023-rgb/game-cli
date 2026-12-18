param([string]$EditorData)
$ErrorActionPreference = "Stop"
$original = $env:MONO_PATH
Push-Location "$PSScriptRoot/../../../client"
try {
    if (!$EditorData) {
        $editor = @(Get-Process Unity | Select-Object -ExpandProperty Path -Unique)
        if ($editor.Count -ne 1) { throw "Provide -EditorData" }
        $EditorData = Join-Path (Split-Path $editor[0]) Data
    }
    $mono = "$EditorData/MonoBleedingEdge"
    $work = New-Item -ItemType Directory -Path ("Library/GameCLI/SearchRejection/" + [guid]::NewGuid().ToString("N"))
    $src = "$PSScriptRoot/SearchRejection.cs"
    $assembly = "$PWD/Library/ScriptAssemblies"
    $json = @(Get-ChildItem "Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime/Newtonsoft.Json.dll")
    if ($json.Count -ne 1) { throw "Ambiguous Newtonsoft.Json" }
    $engine = "$EditorData/Managed/UnityEngine"
    $env:MONO_PATH = "$assembly;$($json[0].DirectoryName);$engine;$EditorData/Managed;$mono/lib/mono/4.5/Facades"
    $references = @("$assembly/Assembly-CSharp.dll","$assembly/Oathx.Entity.dll","$assembly/Oathx.Core.dll",
        "$assembly/Oathx.Widget.dll",$json[0].FullName,"$engine/UnityEngine.CoreModule.dll","$mono/lib/mono/4.5/Facades/netstandard.dll")
    $options = $references | ForEach-Object { "-r:$_" }
    $archive = "Library/GameCLI/Continuous/MW055-R9/20261216-132127-61c7ec17/checkpoints/00210.json"
    $expected = "381b38a53d6a51678715398b9489edd38c030afd0e0d234d040f4d2a98ebbc07"
    if ((Get-FileHash $archive).Hash -ne $expected) { throw "Unexpected input" }
    & "$mono/bin/mono.exe" "$mono/lib/mono/4.5/mcs.exe" @options "-out:$work/SearchRejection.exe" $src
    if ($LASTEXITCODE) { throw "Compilation failed" }
    $files = @($src,$PSCommandPath,$archive,"$work/SearchRejection.exe","Assets/Scripts/Systems/Explore/ExploreEntity.Search.cs",
        "Assets/Data/Jsons/Excels/ExploreSearchConfig.bytes","Assets/Data/Jsons/Excels/HomeFeatureConfig.bytes") + $references
    $before = Get-FileHash -LiteralPath $files | Select-Object Path,Hash | ConvertTo-Json
    & "$mono/bin/mono.exe" "$work/SearchRejection.exe" $archive 2>&1 | Tee-Object -FilePath "$work/result.log"
    if ($LASTEXITCODE) { throw "Rejection check failed" }
    if ((Get-FileHash -LiteralPath $files | Select-Object Path,Hash | ConvertTo-Json) -ne $before) { throw "Inputs changed" }
    $before | Set-Content "$work/build.json"
    Write-Output $work.FullName
} finally {
    Pop-Location
    $env:MONO_PATH = $original
}
