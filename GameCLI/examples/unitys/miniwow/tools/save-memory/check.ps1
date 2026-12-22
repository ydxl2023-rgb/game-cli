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
$oldPath = $env:MONO_PATH
try {
    $env:MONO_PATH = "$assembly;$json;$engine;$EditorData/Managed"
    $exe = "$out/CandidateChecks.exe"
    $refs = @("$EditorData/MonoBleedingEdge/lib/mono/4.5/Facades/netstandard.dll","$json/Newtonsoft.Json.dll",
        "$assembly/Assembly-CSharp.dll", "$assembly/Oathx.Entity.dll", "$assembly/Oathx.Core.dll",
        "$engine/UnityEngine.CoreModule.dll") | ForEach-Object { "/r:$_" }
    & $mono $csc /nologo /optimize+ "/out:$exe" @refs "$PSScriptRoot/CandidateChecks.cs"
    if ($LASTEXITCODE) { throw "Compile failed with exit code $LASTEXITCODE" }
    Get-FileHash -LiteralPath "$assembly/Assembly-CSharp.dll",$inputPath,"$json/Newtonsoft.Json.dll",
        "$PSScriptRoot/CandidateChecks.cs","$EditorData/MonoBleedingEdge/EmbedRuntime/mono-2.0-sgen.dll" |
        Select-Object @{n='file';e={Split-Path $_.Path -Leaf}},Hash | ConvertTo-Json | Set-Content "$out/inputs.json"
    python -B "$PSScriptRoot/../save-db/mono64.py" "$EditorData/MonoBleedingEdge" $exe $inputPath > "$out/samples.csv"
    if ($LASTEXITCODE) { throw "Checks failed with exit code $LASTEXITCODE" }
} finally {
    $env:MONO_PATH = $oldPath
}
