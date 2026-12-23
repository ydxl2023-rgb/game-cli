param([string]$EditorData='D:/Program Files/Unity 2022.3.61f1/Editor/Data',[string]$Destination="repeat",[switch]$Cached)
$ErrorActionPreference="Stop"
$client=(Resolve-Path "$PSScriptRoot/../../../../client").Path
$assembly="$client/Library/ScriptAssemblies"
$json=(Resolve-Path "$client/Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime").Path
$runtime="$EditorData/MonoBleedingEdge"
$engine="$EditorData/Managed/UnityEngine"
$previous=$env:MONO_PATH
$out=(New-Item -ItemType Directory -Path "$PSScriptRoot/$Destination").FullName
$exe=Join-Path ([System.IO.Path]::GetTempPath()) ("FrameworkProbe-"+[guid]::NewGuid()+".exe")
try {
    $env:MONO_PATH="$assembly;$json;$engine;$EditorData/Managed"
    $libs=@("$runtime/lib/mono/4.5/Facades/netstandard.dll","$json/Newtonsoft.Json.dll","$assembly/Oathx.Core.dll","$assembly/Oathx.Entity.dll","$engine/UnityEngine.CoreModule.dll")

    $files=@((Get-ChildItem "$client/Assets/Scripts/Config" -Recurse -Filter *.cs).FullName)
    $core="$client/LocalPackages/com.oathx.core/Runtime"
    $sources=@("XSimpleSingleton","XEventDispatcher","XEventModule","XPlugin","XPluginManager") | ForEach-Object {"$core/$_.cs"}
    $sources+=@((Get-ChildItem "$client/LocalPackages/com.oathx.entity/Runtime" -Filter *.cs).FullName)
    if(!$Cached){
        $libs=@($libs | Where-Object {$_ -notlike "*Oathx.*.dll"})
        $files+=$sources
    }
    $refs=$libs | ForEach-Object {"/r:$_"}
    $data=@((Get-ChildItem "$client/Assets/Data/Jsons" -Recurse -Filter *.bytes).FullName)
    Get-FileHash ($libs+$files+$data+@("$runtime/EmbedRuntime/mono-2.0-sgen.dll","$PSScriptRoot/FrameworkProbe.cs","$PSScriptRoot/run_mono.py")) | Select-Object Path,Hash | Export-Csv "$out/hashes.csv" -NoTypeInformation
    $clr="$EditorData/UnityReferenceAssemblies/unity-4.8-api"
    $refs+=@("mscorlib","System","System.Core") | ForEach-Object {"/r:$clr/$_.dll"}
    & "$EditorData/NetCoreRuntime/dotnet.exe" "$EditorData/DotNetSdkRoslyn/csc.dll" /nologo /nostdlib /optimize+ "/out:$exe" @refs "$PSScriptRoot/FrameworkProbe.cs" @files
    if($LASTEXITCODE){throw "Probe compilation failed"}
    python -B "$PSScriptRoot/run_mono.py" $runtime $exe "$client/Assets/Data/Jsons" $out
    if($LASTEXITCODE){throw "Probe execution failed"}
} finally {
    $env:MONO_PATH=$previous
    if(Test-Path -LiteralPath $exe){Remove-Item -LiteralPath $exe}
}
