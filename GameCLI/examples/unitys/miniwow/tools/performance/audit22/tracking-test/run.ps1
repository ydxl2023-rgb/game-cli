param([string]$Editor="D:/Program Files/Unity 2022.3.61f1/Editor/Data")
$ErrorActionPreference="Stop"
$root=(Resolve-Path "$PSScriptRoot/../../../..").Path
$work=Join-Path ([IO.Path]::GetTempPath()) ("tracking-"+[guid]::NewGuid())
New-Item -ItemType Directory $work|Out-Null
$old=$env:MONO_PATH
Push-Location "$root/client"
try {
    $rsp=Get-ChildItem Library/Bee/artifacts/*E.dag/Oathx.Core.rsp|Sort-Object LastWriteTime -Descending|Select-Object -First 1
    $opts=Get-Content $rsp|Where-Object {$_ -notmatch '^-(refout|out|target):' -and $_ -notlike '"LocalPackages/com.oathx.core/*'}
    $json=(Get-ChildItem Library/PackageCache/com.unity.nuget.newtonsoft-json*/Runtime/Newtonsoft.Json.dll|Select-Object -First 1).DirectoryName

    $env:MONO_PATH="$work;$json;$root/client/Library/ScriptAssemblies;$Editor/Managed/UnityEngine;$Editor/Managed"
    foreach($name in "development","miniwow"){
        $pkg=(Resolve-Path "$root/../$name/client/LocalPackages/com.oathx.core/Runtime").Path
        $options=$opts+@(Get-ChildItem $pkg -Recurse -Filter *.cs|ForEach-Object {'"'+$_.FullName+'"'})
        $options|Set-Content "$work/$name.rsp"
        & "$Editor/NetCoreRuntime/dotnet.exe" "$Editor/DotNetSdkRoslyn/csc.dll" "@$work/$name.rsp" "-target:exe" "-out:$work/$name.exe" "$PSScriptRoot/Probe.cs"
        if($LASTEXITCODE){throw "compile $name"}
        Write-Output $name
        python -B "$root/tools/save-db/mono64.py" "$Editor/MonoBleedingEdge" "$work/$name.exe"
        if($LASTEXITCODE){throw "probe $name"}
    }
}finally{Pop-Location;$env:MONO_PATH=$old}
