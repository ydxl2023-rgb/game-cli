param([string]$Editor="D:/Program Files/Unity 2022.3.61f1/Editor/Data",[string]$Source="",[string]$Mode="zero")
$ErrorActionPreference="Stop"
$root=(Resolve-Path "$PSScriptRoot/../../../..").Path
if(!$Source){$Source=(Resolve-Path "$root/..").Path}
$work=Join-Path ([IO.Path]::GetTempPath()) ("type-test-"+[guid]::NewGuid())
New-Item -ItemType Directory $work|Out-Null
$old=$env:MONO_PATH
Push-Location "$root/client"
try {
    $json=(Get-ChildItem Library/PackageCache/com.unity.nuget.newtonsoft-json*/Runtime/Newtonsoft.Json.dll|Select-Object -First 1).DirectoryName
    $env:MONO_PATH="$work;$json;$root/client/Library/ScriptAssemblies;$Editor/Managed/UnityEngine;$Editor/Managed"
    foreach($name in "development","miniwow"){
        $refs=@()
        foreach($lib in 'Core','Entity'){
            $rsp=Get-ChildItem "Library/Bee/artifacts/*P.dag/Oathx.$lib.rsp"|Sort-Object LastWriteTime -Descending|Select-Object -First 1
            $opts=Get-Content $rsp|Where-Object {$_ -notmatch '^-(refout|out|target):' -and $_ -notlike '"LocalPackages/*'}
            $pkg=(Resolve-Path "$Source/$name/client/LocalPackages/com.oathx.$lib/Runtime").Path
            $options=$opts+@(Get-ChildItem $pkg -Recurse -Filter *.cs|ForEach-Object {'"'+$_.FullName+'"'})
            $options|Set-Content "$work/$lib.rsp"
            & "$Editor/NetCoreRuntime/dotnet.exe" "$Editor/DotNetSdkRoslyn/csc.dll" "@$work/$lib.rsp" "-target:library" "-out:$work/Oathx.$lib.dll"
            if($LASTEXITCODE){throw "compile $name $lib"}
            $refs+="-r:$work/Oathx.$lib.dll"
        }
        $opts|Set-Content "$work/test.rsp"
        & "$Editor/NetCoreRuntime/dotnet.exe" "$Editor/DotNetSdkRoslyn/csc.dll" "@$work/test.rsp" @refs "-target:exe" "-out:$work/$name.exe" "$PSScriptRoot/Probe.cs"
        if($LASTEXITCODE){throw "compile $name"}
        Write-Output $name
        python -B "$root/tools/save-db/mono64.py" "$Editor/MonoBleedingEdge" "$work/$name.exe" $Mode
        if($LASTEXITCODE){throw "probe $name"}
    }
}finally{Pop-Location;$env:MONO_PATH=$old}
