$ErrorActionPreference='Stop'
$base='client/Library/GameCLI/MW080'
$runtime='D:/Program Files/Unity 2022.3.61f1/Editor/Data/MonoBleedingEdge'
$pointer=Get-Content tools/continuous-01-14/MiniwowPointerProbe.cs -Raw
$pointer.Replace('MiniwowPointerProbe','RelicReviewPointer').Replace('case VMHomeEntry entry:',"case VMHeroCard card: return card.heroId;`n            case VMHomeEntry entry:")|Set-Content "$base/Pointer.cs"
& "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /target:library "/out:$base/TrialPointer.dll" "@client/Library/GameCLI/RelicSystem/probe.rsp" "$base/Pointer.cs" tools/relic-system/RelicWindowProbe.cs
if($LASTEXITCODE){throw 'Probe compilation failed'}
