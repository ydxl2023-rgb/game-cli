$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$dir=(Resolve-Path client/Library/GameCLI/Quality/Q15).Path
$file=(Resolve-Path "$dir/input/propCommonText.xlsx").Path
if((Get-FileHash $file).Hash -ne (Get-FileHash config/propCommonText.xlsx).Hash){throw 'Content differs'}
$cli='client/Library/UnityCLI/UnityCLI.exe'
$root=(Resolve-Path client).Path
foreach($row in @(@('TEXT_BLACKSMITH_RESTING','4200121','英雄正在休息，稍后会自动前往'),@('TEXT_BLACKSMITH_HEALING','4200122','英雄正在治疗，稍后会自动前往'))){
    $v=@{ID=$row[0];NumID=$row[1];Context=$row[2]}|ConvertTo-Json -Compress
    $a=@('--project',$root,'--format','json','excel','insert','--file',$file,'--sheet','CommonText','--header-row','2','--values-json',$v)
    $p=& $cli @a --dry-run
    $p|Set-Content "$dir/$($row[0])-preview.json"
    if(!($p|ConvertFrom-Json).ok -or ($p|ConvertFrom-Json).data.issues){throw $p}
    $w=& $cli @a
    $w|Set-Content "$dir/$($row[0])-apply.json"
    if(!($w|ConvertFrom-Json).ok){throw $w}
    $row[0]
}
