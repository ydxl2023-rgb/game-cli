$ErrorActionPreference='Stop'
$d='D:/mwperf22'
$ed='D:/Program Files/Unity 2022.3.61f1/Editor/Data'
$work="$d/rewritten"
Set-Location "$d/client"
New-Item -Type Directory "$work/next" -Force|Out-Null
Copy-Item "$PSScriptRoot/AuditProbe.cs" "$work/next/commands.cs"
(Get-Content "$work/business-Assembly-CSharp.rsp" -Raw).Replace("$work/business.cs","$work/next/commands.cs").Replace("$d/business/Audit_Data/Managed/Assembly-CSharp.dll","$work/next/Assembly-CSharp.dll")|Set-Content "$work/next/commands.rsp"
if((Get-Content "$work/next/commands.rsp" -Raw) -match 'out:.*business/Audit_Data'){throw 'unexpected output'}
& "$ed/NetCoreRuntime/dotnet.exe" "$ed/DotNetSdkRoslyn/csc.dll" "@$work/next/commands.rsp" > "$work/next/compile.log"
if($LASTEXITCODE){Get-Content "$work/next/compile.log"|Select-String 'error CS'|Select-Object -First 6;throw 'compile failed'}
