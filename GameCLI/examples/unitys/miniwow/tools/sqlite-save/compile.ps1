param([string]$EditorData='D:/Program Files/Unity 2022.3.61f1/Editor/Data', [ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Variant='delivery')
$ErrorActionPreference='Stop'

$originalLocation = Get-Location
$originalEnvironment = @{}
foreach($key in "MINIWOW_SAVE_DIR","MONO_PATH","PATH","MW_LATE"){
    $originalEnvironment[$key] = [Environment]::GetEnvironmentVariable($key)
}
try {
    Set-Location "$PSScriptRoot/../../client"
    $work="Library/MW-DB-20261222/$Variant"
    New-Item -ItemType Directory $work -Force|Out-Null
    $compiler="$EditorData/DotNetSdkRoslyn/csc.dll"
    $clr="$EditorData/UnityReferenceAssemblies/unity-4.8-api"
    Copy-Item Library/ScriptAssemblies/*.dll $work -Exclude 'Assembly-CSharp.dll','Oathx.Sql.dll'
    Copy-Item LocalPackages/com.oathx.sql/Plugins/x86_64/sqlite3.dll $work
    & "$EditorData/NetCoreRuntime/dotnet.exe" $compiler /nologo /target:library "/out:$work/Oathx.Sql.dll" /nostdlib "/r:$clr/mscorlib.dll" "/r:$clr/System.dll" "/r:$clr/System.Core.dll" LocalPackages/com.oathx.sql/Runtime/*.cs
    if($LASTEXITCODE){throw 'Framework compilation failed'}
    $rsp=Get-Content Library/Bee/artifacts/1300b0aE.dag/Assembly-CSharp.rsp|Where-Object {$_ -notmatch '^-(refout|out):|^"Assets/Scripts/|Oathx.Sql.ref.dll'}
    $rsp += @("-out:$work/Assembly-CSharp.dll","-r:$work/Oathx.Sql.dll",'-define:MINIWOW_OFFLINE')
    $rsp += Get-ChildItem Assets/Scripts -Recurse -Filter *.cs | ForEach-Object { '"'+$_.FullName+'"' }
    $rsp | Set-Content "$work/runtime.rsp"
    & "$EditorData/NetCoreRuntime/dotnet.exe" $compiler "@$work/runtime.rsp" | Tee-Object "$work/compile.log" | Select-String 'error CS'
    if($LASTEXITCODE){throw 'Client compilation failed'}
} finally {
    foreach($key in $originalEnvironment.Keys){
        [Environment]::SetEnvironmentVariable($key, $originalEnvironment[$key])
    }
    Set-Location -LiteralPath $originalLocation.Path
}
