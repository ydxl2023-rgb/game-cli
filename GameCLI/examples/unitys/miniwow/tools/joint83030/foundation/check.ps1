param([ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Variant='foundation83hud',[string]$EditorData='D:/Program Files/Unity 2022.3.61f1/Editor/Data')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../../../client"
$assembly=(Resolve-Path Library/MW-DB-20261222/$Variant).Path
$out=(New-Item -Type Directory "Library/foundation-check-$([DateTime]::UtcNow.Ticks)").FullName
Write-Output $out
$source='Library/GameCLI/Continuous/assisted/20261215-071941-fedb64a9/checkpoints/00001.json'
$hash=(Get-FileHash $source).Hash
if($hash -ne '16D07CD2A47D3A96D5756C9284D9B90DC8520FE3642E8B3C20FBF38F58006EFB'){throw 'Checkpoint hash changed'}
Write-Output "input=$source $hash"
Write-Output "assembly=$((Get-FileHash "$assembly/Assembly-CSharp.dll").Hash)"
$json=(Resolve-Path Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime).Path
$engine="$EditorData/Managed/UnityEngine"
$runtime="$EditorData/MonoBleedingEdge"
$env:MONO_PATH="$assembly;$json;$engine;$EditorData/Managed"
$env:PATH="$assembly;$env:PATH"
$refs=@("$runtime/lib/mono/4.5/Facades/netstandard.dll","$json/Newtonsoft.Json.dll","$assembly/Assembly-CSharp.dll","$assembly/Oathx.Sql.dll","$assembly/Oathx.Core.dll","$assembly/Oathx.Entity.dll","$engine/UnityEngine.CoreModule.dll")|ForEach-Object {"/r:$_"}
& "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /optimize+ "/out:$out/check.exe" @refs "$PSScriptRoot/FoundationChecks.cs"
if($LASTEXITCODE){throw 'compile failed'}
function Invoke-FoundationCheck($name,$mode){
    $env:MINIWOW_SAVE_DIR=(New-Item -ItemType Directory "$out/$name" -Force).FullName
    python -B "$PSScriptRoot/../../save-db/mono64.py" $runtime "$out/check.exe" $mode
    if($LASTEXITCODE){throw "$name $mode failed"}
}
Invoke-FoundationCheck blank new
New-Item -ItemType Directory "$out/migration"|Out-Null
Set-Content "$out/migration/home.homeentity.village.json" '{' -NoNewline
Invoke-FoundationCheck migration invalid
if(Test-Path "$out/migration/miniwow.db"){throw 'published corrupt input'}
$legacy=Get-Content $source -Raw | ConvertFrom-Json -AsHashtable
foreach ($key in 'home.homeentity.village','task.taskcollectionentity.chapterid','home.homeentity.opening'){
    $ext=if ($key.EndsWith('opening')) {'txt'} else {'json'}
    Set-Content "$out/migration/$key.$ext" $legacy[$key] -NoNewline
}
Invoke-FoundationCheck migration claim
Invoke-FoundationCheck migration resume
New-Item -ItemType Directory "$out/recovery"|Out-Null
Copy-Item "$out/migration/miniwow.db" "$out/recovery/miniwow.db"
$stream=[IO.File]::OpenWrite("$out/recovery/miniwow.db")
try {$stream.SetLength(128)} finally {$stream.Dispose()}
Invoke-FoundationCheck recovery corrupt
Copy-Item "$out/migration/miniwow.db" "$out/recovery/miniwow.db" -Force
if((Get-FileHash "$out/recovery/miniwow.db").Hash -ne (Get-FileHash "$out/migration/miniwow.db").Hash){throw 'hash mismatch'}
Invoke-FoundationCheck recovery resume


