param([ValidateSet('RelicBundleCheck','RelicOwnershipCheck')][string]$Name = 'RelicBundleCheck')
$ErrorActionPreference = 'Stop'
$client = (Resolve-Path (Join-Path $PSScriptRoot '../../../../client')).Path
$mono = 'D:/Program Files/Unity 2022.3.61f1/Editor/Data/MonoBleedingEdge'
$engine = (Resolve-Path "$mono/..").Path
$refs = @("$mono/lib/mono/4.5/Facades/netstandard.dll","$engine/Managed/UnityEditor.dll",
    (Resolve-Path "$client/Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime/Newtonsoft.Json.dll").Path)
$refs += (Get-ChildItem "$engine/Managed/UnityEngine" -Filter '*.dll').FullName
$refs += (Get-ChildItem "$client/Library/ScriptAssemblies" -Filter '*.dll').FullName
$referenceArgs = $refs | ForEach-Object { "/r:$_" }
$assembly = Join-Path $client "Library/GameCLI/RelicSystem/$Name-$([guid]::NewGuid().ToString('N')).dll"
& "$mono/bin/mono.exe" "$mono/lib/mono/4.5/csc.exe" /nologo /target:library /optimize+ "/out:$assembly" @referenceArgs "$PSScriptRoot/$Name.cs"
if ($LASTEXITCODE) { throw "$Name compilation failed" }
$assembly
