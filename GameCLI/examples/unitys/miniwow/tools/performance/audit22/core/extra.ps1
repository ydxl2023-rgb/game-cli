$ErrorActionPreference='Stop'
$d='D:/mwperf22'
if(Test-Path "$d/extra"){throw 'Require new path'}
if((Get-Content "$d/release/Audit_Data/boot.config" -Raw) -match 'player-connection'){throw 'Wrong variant'}
robocopy "$d/release" "$d/extra" /E /XJ /NFL /NDL /NJH /NJS /NP /R:1 /W:1
if($LASTEXITCODE -ge 8){throw 'Copy failed'}
Copy-Item "$d/trace/AuditAlloc.dll" "$d/extra/"
Copy-Item "$d/rewritten/next/Assembly-CSharp.dll","$d/rewritten/next/Assembly-CSharp.pdb" "$d/extra/Audit_Data/Managed/"
