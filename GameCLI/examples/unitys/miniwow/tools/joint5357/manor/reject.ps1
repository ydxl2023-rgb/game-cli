$ErrorActionPreference='Stop'
$editor='D:/Program Files/Unity 2022.3.61f1/Editor/Data'
$mono="$editor/MonoBleedingEdge"
$old=$env:MONO_PATH
Push-Location "$PSScriptRoot/../../../client"
try {
    $root='Library/GameCLI/Joint5357'
    $work=New-Item -ItemType Directory "$root/manor-reject-$([guid]::NewGuid().ToString('N'))"
    $work.FullName
    $src="$PSScriptRoot/RejectHelp.cs"
    $json=Get-Item "Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime/Newtonsoft.Json.dll"
    $env:MONO_PATH="$PWD/Library/ScriptAssemblies;$($json.DirectoryName);$editor/Managed/UnityEngine;$editor/Managed;$mono/lib/mono/4.5/Facades"
    $files=@("$root/185017-07b15241/ledger-preview-2.json","$root/185017-07b15241/ledger-sent-2.json",
        "$root/185017-07b15241/ledger-paid-2.json","$root/184951-7908f315/ledger-preview-1.json",
        "$root/184951-7908f315/ledger-withdrawn-1.json","$root/185352-d2e52eb3/ledger-paid-5.json")
    $all=$files+@($src,$PSCommandPath,"Library/ScriptAssemblies/Assembly-CSharp.dll","Library/GameCLI/RelicSystem/probe.rsp")
    $all+= 'Task','TaskGuide','TaskChapter','DailySetting','ManorGlobal','ManorLevel','ManorResource','ManorPlunder' | ForEach-Object { "Assets/Data/Jsons/Excels/${_}Config.bytes" }
    $hashes=Get-FileHash -LiteralPath $all | Select-Object Path,Hash | ConvertTo-Json
    $hashes | Set-Content "$work/inputs.json"
    & "$mono/bin/mono.exe" "$mono/lib/mono/4.5/csc.exe" /nologo "/out:$work/RejectHelp.exe" "@Library/GameCLI/RelicSystem/probe.rsp" $src
    if ($LASTEXITCODE) { throw 'Compilation failed' }
    & "$mono/bin/mono.exe" "$work/RejectHelp.exe" @files 2>&1 | Tee-Object -FilePath "$work/result.log"
    if ($LASTEXITCODE) { throw 'Rejection test failed' }
    if ($hashes -ne (Get-FileHash -LiteralPath $all | Select-Object Path,Hash | ConvertTo-Json)) { throw 'Input drift' }
    Write-Output 'All input hashes preserved.'
} finally {
    Pop-Location
    $env:MONO_PATH=$old
}
