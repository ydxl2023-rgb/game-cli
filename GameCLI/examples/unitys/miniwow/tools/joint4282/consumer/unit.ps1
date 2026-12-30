param([string]$EditorData='D:/Program Files/Unity 2022.3.61f1/Editor/Data')
$ErrorActionPreference='Stop'
$original=$env:MONO_PATH
Push-Location "$PSScriptRoot/../../../client"
try {
    $mono="$EditorData/MonoBleedingEdge"
    $scripts="$PWD/Library/ScriptAssemblies"
    $engine="$EditorData/Managed/UnityEngine"
    $json=(Resolve-Path 'Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime').Path
    $env:MONO_PATH="$scripts;$json;$engine;$EditorData/Managed;$mono/lib/mono/4.5/Facades"
    $work=New-Item -ItemType Directory -Path ("Library/GameCLI/Joint4282/consumer-"+[guid]::NewGuid().ToString('N'))
    Write-Output $work.FullName
    $refs=@("$scripts/Assembly-CSharp.dll","$scripts/Oathx.Entity.dll","$scripts/Oathx.Core.dll",
        "$engine/UnityEngine.CoreModule.dll","$json/Newtonsoft.Json.dll","$mono/lib/mono/4.5/Facades/netstandard.dll")
    $flags=$refs | ForEach-Object {"/r:$_"}
    $manor="Assets/Scripts/Systems/Home/HomeVillageEntity.Manor.cs"
    $inputs=@($manor,"Assets/Scripts/Systems/Hero/HeroProgress.cs","Assets/Scripts/Systems/Shop/ShopEntity.cs",
        "$PSScriptRoot/Detached.cs.in",$PSCommandPath) + $refs
    $tables='ManorGlobal','DailySetting','HeroGrowth','HeroLevel','HeroGrowthSetting','HomeSettlement','ShopSetting','ExploreHornSetting'
    $inputs+= $tables | ForEach-Object {"Assets/Data/Jsons/Excels/${_}Config.bytes"}
    $before=Get-FileHash -LiteralPath $inputs | Select-Object Path,Hash | ConvertTo-Json
    $branch=[regex]::Matches((Get-Content $manor -Raw),'(?s)case ManorCommand\.Recover:.*?(?=case ManorCommand\.Train:)')
    if($branch.Count -ne 1){throw "Expected one Recover branch"}
    $src=(Get-Content "$PSScriptRoot/Detached.cs.in" -Raw).Replace('/*INSERT_RECOVER_CASE*/',$branch[0].Value)
    $src | Set-Content "$work/Detached.cs"
    & "$mono/bin/mono.exe" "$mono/lib/mono/4.5/csc.exe" /nologo @flags "/out:$work/check.exe" "$work/Detached.cs"
    if($LASTEXITCODE){throw "Offline build failed"}
    & "$mono/bin/mono.exe" "$work/check.exe" @tables 2>&1 | Tee-Object "$work/result.log"
    if($LASTEXITCODE){throw "Unit checks failed"}
    if((Get-FileHash -LiteralPath $inputs | Select-Object Path,Hash | ConvertTo-Json) -ne $before){throw "Inputs changed"}
    $before | Set-Content "$work/inputs.json"
} finally {
    Pop-Location
    $env:MONO_PATH=$original
}
