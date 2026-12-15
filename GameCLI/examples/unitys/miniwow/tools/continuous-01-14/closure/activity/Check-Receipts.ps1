# Run in a separate pwsh process. No Unity APIs, preferences, live calendars or inputs are modified.
$ErrorActionPreference = 'Stop'
Set-Location (Resolve-Path "$PSScriptRoot/../../../..")
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path client/Library/ScriptAssemblies/Assembly-CSharp.dll))
$internal = [Reflection.BindingFlags]'Instance,NonPublic'
function Read-ActivityTable([string]$Name) {
    (Get-Content "client/Assets/Data/Jsons/Excels/${Name}Config.bytes" -Raw | ConvertFrom-Json -AsHashtable).data
}
function Read-ActivityCheckpoint([string]$Run, [string]$Number) {
    $path = "client/Library/GameCLI/Continuous/assisted/$Run/checkpoints/$Number.json"
    Write-Host "$Run/$Number $((Get-FileHash $path).Hash)"
    $prefs = Get-Content $path -Raw | ConvertFrom-Json -AsHashtable
    $prefs.'home.homeentity.village' | ConvertFrom-Json -AsHashtable
}
function ConvertTo-ActivityModel($Value, [string]$TypeName) {
    return ,([Newtonsoft.Json.JsonConvert]::DeserializeObject((ConvertTo-Json -InputObject $Value -Depth 12), $assembly.GetType($TypeName, $true)))
}
$tasks = Read-ActivityTable Task
$slots = ConvertTo-ActivityModel @((Read-ActivityTable SevenDaySignDay).Values | Sort-Object NeedDay) 'Config.SevenDaySignDay[]'
$duration = (Read-ActivityTable GrowthTrialSetting)['5'].DurationDays
foreach ($id in '61421','61423') {
    $run = if ($id -eq '61421') { '20261215-070505-4f2e30bd' } else { '20261215-071511-5a02107a' }
    $before = Read-ActivityCheckpoint $run '00001'
    $after = Read-ActivityCheckpoint $run '00002'
    if ($before.receipts -contains [int]$id -or $after.receipts -contains [int]$id) { throw "chapter already claimed $id" }
    if ($id -eq '61421') {
        $count = $after.sevenDaySign.receipts.Count
        foreach ($doc in $before,$after) {
            $sign = ConvertTo-ActivityModel $doc.sevenDaySign SevenDaySignSave
            $date = [datetime]::new([long]$sign.lastLogin * [timespan]::TicksPerDay)
            $view = $sign.GetType().GetMethod('Capture',$internal).Invoke($sign,@($slots,$date))
            $select = $view.GetType().GetMethod('SelectRewards',$internal)
            if ($select.Invoke($view,@(0)).Length -ne (1 - $sign.receipts.Count) -or
                $select.Invoke($view,@(2)).Length -ne 0 -or
                $sign.GetType().GetMethod('Visit',$internal).Invoke($sign,@($date,$slots.Length))) {
                throw 'Sign replay or eligibility mismatch'
            }
        }
        if ($before.sevenDaySign.receipts.Count -or $after.sevenDaySign.receipts['1'].itemNum -ne 1000) { throw 'Sign receipt' }
    } else {
        $trial = ConvertTo-ActivityModel $after.growthTrial GrowthTrialSave
        $count = $trial.tasks.Count
        if ($before.growthTrial.tasks.Count -or !$trial.tasks.ContainsKey(90001)) { throw 'Trial receipt' }
        foreach ($item in $tasks['90001'].Rewards) {
            if ($trial.tasks[90001][[int]$item.Id] -ne $item.Num) { throw 'Trial amount' }
        }
        # Pure half-open interval predicate only. Never advance a profile or set a clock.
        if (!$trial.IsOpen($trial.period + $duration - 1,$duration) -or
            $trial.IsOpen($trial.period + $duration,$duration) -or $trial.IsOpen($trial.period - 1,$duration)) {
            throw 'Trial window'
        }
    }
    $row = ConvertTo-ActivityModel $tasks[$id] Config.Task
    $task = [Activator]::CreateInstance($assembly.GetType('TaskEntity'),@($row))
    $signal = [Activator]::CreateInstance($assembly.GetType('TaskProgressReported'))
    $signal.condition = $row.TaskConditionType
    $signal.value = $count
    if ($count -ne 1 -or !$task.Apply($signal) -or $task.status.ToString() -ne 'Completed' -or
        $task.Apply($signal) -or $task.progress -ne 1) { throw "Receipt replay mismatch $id" }
    Write-Host "$id persisted count before task observation -> Completed once, repeat ignored"
}
