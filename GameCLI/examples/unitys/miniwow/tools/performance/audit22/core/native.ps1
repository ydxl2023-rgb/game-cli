$ErrorActionPreference='Stop'
$d='D:/mwperf22'
$ed='D:/Program Files/Unity 2022.3.61f1/Editor/Data'
$target="$d/trace/Audit_Data/Managed"
if(Get-Process Audit -ErrorAction Ignore|Where-Object {$_.Path -eq 'D:\mwperf22\trace\Audit.exe'}){throw 'Trace running'}
& 'C:/Program Files (x86)/Microsoft Visual Studio/2022/BuildTools/VC/Tools/MSVC/14.44.35207/bin/Hostx64/x64/cl.exe' /nologo /O2 /GS- /LD "$PSScriptRoot/Alloc.c" "/Fo$d/Alloc.obj" /link /NOENTRY /NODEFAULTLIB "/IMPLIB:$d/Alloc.lib" "/OUT:$d/trace/AuditAlloc.dll" 'C:/Program Files (x86)/Windows Kits/10/Lib/10.0.26100.0/um/x64/kernel32.lib'
if($LASTEXITCODE){throw 'Native counter'}
& "$ed/NetCoreRuntime/dotnet.exe" "$ed/DotNetSdkRoslyn/csc.dll" /target:library /nologo /nostdlib "/out:$target/AuditScope.dll" "/r:$ed/NetStandard/ref/2.1.0/netstandard.dll" "$PSScriptRoot/AuditScope.cs"
if($LASTEXITCODE){throw 'Scope compile failed'}
