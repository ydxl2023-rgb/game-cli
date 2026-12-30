param([Parameter(Mandatory)][string]$Ledger)
$ErrorActionPreference='Stop'
$inputPath=(Resolve-Path -LiteralPath $Ledger).Path
$editor='D:/Program Files/Unity 2022.3.61f1/Editor/Data'
$mono="$editor/MonoBleedingEdge"
$old=$env:MONO_PATH
Push-Location "$PSScriptRoot/../../../client"
try {
    $workspace=New-Item -ItemType Directory ("Library/GameCLI/Joint5357/reject-"+[guid]::NewGuid().ToString('N'))
    $src="$PSScriptRoot/Reject.cs"
    $json=@(Get-ChildItem "Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime/Newtonsoft.Json.dll")
    if ($json.Count -ne 1) { throw 'Unexpected Newtonsoft versions' }
    $env:MONO_PATH="$PWD/Library/ScriptAssemblies;$($json[0].DirectoryName);$editor/Managed/UnityEngine;$editor/Managed;$mono/lib/mono/4.5/Facades"
    $files=@($inputPath,$src,$PSCommandPath,"Library/ScriptAssemblies/Assembly-CSharp.dll")
    $hashes=Get-FileHash -LiteralPath $files | Select-Object Path,Hash | ConvertTo-Json
    $hashes | Set-Content "$workspace/inputs.json"
    & "$mono/bin/mono.exe" "$mono/lib/mono/4.5/csc.exe" /nologo "/out:$workspace/Reject.exe" "@Library/GameCLI/RelicSystem/probe.rsp" $src
    if ($LASTEXITCODE) { throw 'Compilation failed' }
    & "$mono/bin/mono.exe" "$workspace/Reject.exe" $inputPath 2>&1 | Tee-Object -FilePath "$workspace/result.log"
    if ($LASTEXITCODE) { throw 'Rejection test failed' }
    if ($hashes -ne (Get-FileHash -LiteralPath $files | Select-Object Path,Hash | ConvertTo-Json)) { throw 'Input drift' }
    $workspace.FullName
} finally {
    Pop-Location
    $env:MONO_PATH=$old
}
