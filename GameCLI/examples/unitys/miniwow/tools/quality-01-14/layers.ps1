$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../../client"
$editor=& Library/UnityCLI/UnityCLI.exe --project (Get-Location).Path --format json run status|ConvertFrom-Json
if(!$editor.ok -or $editor.data.isPlayingOrWillChangePlaymode -or $editor.data.isPaused -or (Test-Path Library/MW024-player-backup.json)){throw 'Editor not idle'}
$request='Library/GameCLI/InnSystem/setup.request'
foreach($owner in 'HomeEquipmentPurchaseView','HomeHospitalWorldView','HomeInnWorldView'){
foreach($step in 'preview','apply','verify'){
    $result="Library/GameCLI/Quality/qa4-$owner-layer-$step.json"
    if((Test-Path $result) -or (Test-Path $request)){throw 'Existing result or pending request'}
    $body=@{ownerType=$owner;operation="world-layer-$step";resultPath=$result}
    if($step -eq 'apply'){$body.planSha256=$data.planSha256}
    $body|ConvertTo-Json -Compress|Set-Content "$request.tmp"
    Move-Item -LiteralPath "$request.tmp" -Destination $request
    $end=(Get-Date).AddSeconds(150)
    while(!(Test-Path $result)){
        if((Get-Date) -gt $end){throw "Timeout $step"}
        Start-Sleep -Milliseconds 250
    }
    $data=Get-Content $result -Raw|ConvertFrom-Json
    if(!$data.ok -or !$data.planSha256){throw (Get-Content $result -Raw)}
    "$owner $step $($data.planSha256) $($data.afterReload.effectiveOrder)"
    if($step -ne "preview" -and $data.afterReload.effectiveOrder -ne -1){throw "Expected layer -1"}
}
}
