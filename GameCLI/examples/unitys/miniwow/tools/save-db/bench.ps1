param(
    [Parameter(Mandatory)] [string]$AssemblyDir,
    [Parameter(Mandatory)] [string]$LegacyCopy,
    [Parameter(Mandatory)] [string]$OutputDir,
    [string]$EditorData = 'D:/Program Files/Unity 2022.3.61f1/Editor/Data'
)
$ErrorActionPreference = 'Stop'
$assembly = (Resolve-Path -LiteralPath $AssemblyDir).Path
$inputPath = (Resolve-Path -LiteralPath $LegacyCopy).Path
$out = (New-Item -ItemType Directory -Path $OutputDir).FullName
$mono = "$EditorData/MonoBleedingEdge/bin/mono.exe"
$csc = "$EditorData/MonoBleedingEdge/lib/mono/4.5/csc.exe"
$json = (Resolve-Path "$PSScriptRoot/../../client/Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime").Path
$engine = "$EditorData/Managed/UnityEngine"
$oldBin = $env:PATH
$env:PATH = "$out;$oldBin"
$oldPath = $env:MONO_PATH
$oldSandbox = $env:MINIWOW_SAVE_DIR
$env:MONO_PATH = "$assembly;$json;$engine;$EditorData/Managed"
try {
    $env:MINIWOW_SAVE_DIR = (New-Item -ItemType Directory "$out/sandbox").FullName
    Copy-Item -LiteralPath $inputPath -Destination "$out/sandbox/home.homeentity.village.json"
    Copy-Item -LiteralPath "$PSScriptRoot/../../client/LocalPackages/com.oathx.sql/Plugins/x86_64/sqlite3.dll" -Destination $out
    $exe = "$out/VillageBench.exe"
    $refs = @("$EditorData/MonoBleedingEdge/lib/mono/4.5/Facades/netstandard.dll","$json/Newtonsoft.Json.dll", "$assembly/Assembly-CSharp.dll", "$assembly/Oathx.Entity.dll",
        "$assembly/Oathx.Core.dll", "$engine/UnityEngine.CoreModule.dll") | ForEach-Object { "/r:$_" }
    & $mono $csc /nologo /optimize+ "/out:$exe" @refs "$PSScriptRoot/VillageBench.cs"
    if ($LASTEXITCODE) { throw "Compile failed with exit code $LASTEXITCODE" }
    $hashes = Get-FileHash -LiteralPath "$assembly/Assembly-CSharp.dll",$inputPath,"$json/Newtonsoft.Json.dll",$mono,"$PSScriptRoot/VillageBench.cs","$EditorData/MonoBleedingEdge/EmbedRuntime/mono-2.0-sgen.dll","$PSScriptRoot/mono64.py"
    $hashes | Select-Object @{n='file';e={Split-Path $_.Path -Leaf}},Hash | ConvertTo-Json | Set-Content "$out/inputs.json"
    python -B "$PSScriptRoot/mono64.py" "$EditorData/MonoBleedingEdge" $exe $inputPath > "$out/mono.log"
    if ($LASTEXITCODE) { throw "Measurement failed with exit code $LASTEXITCODE" }

    $samples = Get-Content "$out/mono.log" | Where-Object { $_ -match '^[A-Za-z0-9]+(,\d+){5}$' }
    if (!$samples -or ($samples | Group-Object { ($_ -split ',')[0] } | Where-Object Count -ne 60)) {
        throw 'Unexpected sample count, inspect mono.log'
    }
    @('operation,iteration,ticks,frequency,bytes,gc') + $samples | Set-Content "$out/samples.csv"
} finally {
    $env:PATH = $oldBin
    $env:MONO_PATH = $oldPath
    $env:MINIWOW_SAVE_DIR = $oldSandbox
}
