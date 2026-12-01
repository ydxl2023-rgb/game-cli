$ErrorActionPreference = 'Stop'
$env:UNITYCLI_REQUEST_TIMEOUT_SECONDS = '30'
. "$PSScriptRoot/../hospital-ui/bridge.ps1"
$checkpoint = 'Library/OpeningQA/prebattle-user-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.json'
$prepared = $false
$evidence = [Collections.Generic.List[object]]::new()
function Observe {
    $result = Invoke-Hospital 'Snapshot' '[]' 'MiniwowPrebattleProbe'
    $state = $result.data.returnSummary | ConvertFrom-Json
    $evidence.Add($state)
    return $state
}
function Wait-Phase([string]$phase) {
    for ($index = 0; $index -lt 20; $index++) {
        $state = Observe
        if ($state.phase -eq $phase) { return $state }
        Start-Sleep -Milliseconds 500
    }
    throw "Opening did not reach $phase"
}
function Continue-Line([string]$phase) {
    Start-Sleep -Milliseconds 350
    Invoke-Hospital 'Click' '["ContinueClick"]' 'MiniwowOpeningProbe' | Out-Null
    if ((Observe).phase -eq $phase) {
        Invoke-Hospital 'Click' '["ContinueClick"]' 'MiniwowOpeningProbe' | Out-Null
    }
}
try {
    Invoke-HospitalBridge @('run','play') | Out-Null
    Invoke-Hospital 'SetResolution' '[1080,1920]' 'MiniwowHomeProbe' | Out-Null
    for ($index = 0; $index -lt 120; $index++) {
        $ready = (Invoke-Hospital 'IsLoginReady' '[]' 'MiniwowPrebattleProbe').data.returnSummary
        if ($ready -eq 'True' -or $ready -eq 'true') { break }
        Start-Sleep -Seconds 1
    }
    if ($ready -ne 'True' -and $ready -ne 'true') { throw 'Login did not become ready.' }
    Invoke-Hospital 'PrepareReplay' (ConvertTo-Json -InputObject @($checkpoint) -Compress) 'MiniwowPrebattleProbe' | Out-Null
    $prepared = $true
    Invoke-Hospital 'ClickStart' '[]' 'MiniwowSessionProbe' | Out-Null
    for ($index = 0; $index -lt 120; $index++) {
        $ready = (Invoke-Hospital 'IsOpeningReady' '[]' 'MiniwowPrebattleProbe').data.returnSummary
        if ($ready -eq 'True' -or $ready -eq 'true') { break }
        Start-Sleep -Seconds 1
    }
    if ($ready -ne 'True' -and $ready -ne 'true') { throw 'Home did not become ready.' }
    Wait-Phase 'Movie' | Out-Null
    Invoke-Hospital 'ValidateRecoveredEffects' '[]' 'MiniwowPrebattleProbe' | Out-Null
    Invoke-Hospital 'Click' '["SkipClick"]' 'MiniwowOpeningProbe' | Out-Null
    Invoke-Hospital 'Click' '["ConfirmClick"]' 'MiniwowOpeningProbe' | Out-Null
    Wait-Phase 'Introduction' | Out-Null
    Invoke-Hospital 'Capture' '[]' 'MiniwowOpeningProbe' | Out-Null
    Start-Sleep -Milliseconds 400
    Copy-Item "$hospitalProject/Library/OpeningQA/full-resolution.png" "$PSScriptRoot/dialogue-runtime.png"
    Invoke-Hospital 'Click' '["DialogueSkipClick"]' 'MiniwowPrebattleProbe' | Out-Null
    $state = Wait-Phase 'FetchWater'
    if ($state.taskVisible -or $state.dialogueSkip) { throw 'FetchWater exposed an incorrect overlay.' }
    if ($state.hudVisible -or $state.guideCorners -lt 2) { throw 'Opening HUD or navigation hint is incorrect.' }
    if (!$state.perimeterVisible) { throw 'Original opening fire perimeter is missing.' }
    Invoke-Hospital 'Capture' '[]' 'MiniwowOpeningProbe' | Out-Null
    Start-Sleep -Milliseconds 200
    Copy-Item "$hospitalProject/Library/OpeningQA/full-resolution.png" "$PSScriptRoot/well-runtime.png"
    Invoke-Hospital 'WalkToWater' '[]' 'MiniwowOpeningProbe' | Out-Null
    $state = Wait-Phase 'CarryWater'
    Start-Sleep -Milliseconds 500
    $state = Observe
    if ($state.water -ne 10 -or [Math]::Abs($state.speed - 4.2) -gt 0.01 -or $state.animation -ne 'idle_water') {
        throw 'Carrying data, movement or animation mismatch.'
    }
    if (!$state.taskVisible) { throw 'Carrying water did not reveal the task control.' }
    Invoke-Hospital 'ValidateTaskBar' '[]' 'MiniwowPrebattleProbe' | Out-Null
    Invoke-Hospital 'Capture' '[]' 'MiniwowOpeningProbe' | Out-Null
    Start-Sleep -Milliseconds 200
    Copy-Item "$hospitalProject/Library/OpeningQA/full-resolution.png" "$PSScriptRoot/water-final-runtime.png"
    Invoke-Hospital 'CaptureWater' '[]' 'MiniwowPrebattleProbe' | Out-Null
    Invoke-Hospital 'Click' '["RescueClick"]' 'MiniwowOpeningProbe' | Out-Null
    $state = Wait-Phase 'Thanks'
    Copy-Item "$hospitalProject/Library/OpeningQA/water-effect.png" "$PSScriptRoot/water-effect-runtime.png"
    if ($state.water -ne 0) { throw 'Auction did not consume water.' }
    Continue-Line 'Thanks'
    Invoke-Hospital 'Click' '["TaskClick"]' 'MiniwowHomeProbe' | Out-Null
    Wait-Phase 'FetchSecondWater' | Out-Null
    Invoke-Hospital 'Click' '["ResourceClick"]' 'MiniwowOpeningProbe' | Out-Null
    Wait-Phase 'CarryHotelWater' | Out-Null
    Start-Sleep -Seconds 1
    $before = (Invoke-Hospital 'Snapshot' '[]' 'MiniwowOpeningProbe').data.returnSummary | ConvertFrom-Json
    Start-Sleep -Seconds 1
    $after = (Invoke-Hospital 'Snapshot' '[]' 'MiniwowOpeningProbe').data.returnSummary | ConvertFrom-Json
    if (($before.position | ConvertTo-Json -Compress) -ne ($after.position | ConvertTo-Json -Compress)) {
        throw 'Automatic well navigation left residual movement after collection.'
    }
    $state = Observe
    if ($state.water -ne 10 -or $state.animation -ne 'idle_water') { throw 'Second collection mismatch.' }
    Invoke-Hospital 'Click' '["RescueClick"]' 'MiniwowOpeningProbe' | Out-Null
    $state = Wait-Phase 'HotelThanks'
    if ($state.water -ne 5) { throw 'Hotel did not retain the remaining water.' }
    Continue-Line 'HotelThanks'
    Wait-Phase 'CarryHospitalWater' | Out-Null
    Invoke-Hospital 'Click' '["RescueClick"]' 'MiniwowOpeningProbe' | Out-Null
    $state = Wait-Phase 'SecondClaim'
    if ($state.water -ne 0) { throw 'Hospital did not consume the remaining water.' }
    Invoke-Hospital 'Click' '["TaskClick"]' 'MiniwowHomeProbe' | Out-Null
    Wait-Phase 'ClearDebris' | Out-Null
    Start-Sleep -Seconds 1
    Invoke-Hospital 'Capture' '[]' 'MiniwowOpeningProbe' | Out-Null
    Start-Sleep -Milliseconds 300
    Copy-Item "$hospitalProject/Library/OpeningQA/full-resolution.png" "$PSScriptRoot/clear-runtime.png"
    Invoke-Hospital 'CaptureClearing' '[]' 'MiniwowPrebattleProbe' | Out-Null
    Invoke-Hospital 'Click' '["ClearClick"]' 'MiniwowPrebattleProbe' | Out-Null
    Wait-Phase 'RescuePerson' | Out-Null
    $construction = Get-Content "$PSScriptRoot/clearing-effect-runtime.json" -Raw | ConvertFrom-Json
    if (!$construction.active -or $construction.particles -eq 0 -or $construction.tools -eq 0) {
        throw 'Original construction smoke or tools did not render during the operation.'
    }
    Start-Sleep -Seconds 1
    Invoke-Hospital 'Capture' '[]' 'MiniwowOpeningProbe' | Out-Null
    Start-Sleep -Milliseconds 300
    Copy-Item "$hospitalProject/Library/OpeningQA/full-resolution.png" "$PSScriptRoot/rescue-runtime.png"
    Invoke-Hospital 'Click' '["ClearClick"]' 'MiniwowPrebattleProbe' | Out-Null
    $state = Wait-Phase 'AwaitRecruit'
    if ($state.hudVisible) { throw 'HUD appeared before initial recruitment.' }
    Start-Sleep -Milliseconds 500
    Invoke-Hospital 'Capture' '[]' 'MiniwowOpeningProbe' | Out-Null
    Start-Sleep -Milliseconds 250
    Copy-Item "$hospitalProject/Library/OpeningQA/full-resolution.png" "$PSScriptRoot/rescued-dialogue-runtime.png"
    Invoke-Hospital 'Click' '["ContinueClick"]' 'MiniwowPrebattleProbe' | Out-Null
    Invoke-Hospital 'Click' '["ContinueClick"]' 'MiniwowPrebattleProbe' | Out-Null
    Invoke-Hospital 'Click' '["RecruitClick"]' 'MiniwowPrebattleProbe' | Out-Null
    Start-Sleep -Milliseconds 800
    Invoke-Hospital 'Capture' '[]' 'MiniwowOpeningProbe' | Out-Null
    Start-Sleep -Milliseconds 250
    Copy-Item "$hospitalProject/Library/OpeningQA/full-resolution.png" "$PSScriptRoot/recruit-received-runtime.png"
    Invoke-Hospital 'Click' '["RecruitCloseClick"]' 'MiniwowPrebattleProbe' | Out-Null
    Start-Sleep -Milliseconds 400
    Invoke-Hospital 'Click' '["ContinueClick"]' 'MiniwowPrebattleProbe' | Out-Null
    Invoke-Hospital 'Click' '["ContinueClick"]' 'MiniwowPrebattleProbe' | Out-Null
    Start-Sleep -Seconds 1
    Invoke-Hospital 'Capture' '[]' 'MiniwowOpeningProbe' | Out-Null
    Start-Sleep -Milliseconds 250
    Copy-Item "$hospitalProject/Library/OpeningQA/full-resolution.png" "$PSScriptRoot/narration-runtime.png"
    Start-Sleep -Seconds 2
    $state = Observe
    if (!$state.hudVisible -or !$state.recruitmentComplete -or $state.task -ne 60101) {
        throw 'Narration did not reveal the HUD and advance to hospital repair.'
    }
    if ($state.perimeterVisible) { throw 'Opening fire perimeter remained after recruitment.' }
    Invoke-Hospital 'Capture' '[]' 'MiniwowOpeningProbe' | Out-Null
    Start-Sleep -Milliseconds 250
    Copy-Item "$hospitalProject/Library/OpeningQA/full-resolution.png" "$PSScriptRoot/hospital-repair-entry-runtime.png"
    Remove-Item -LiteralPath "$PSScriptRoot/hospital-construction-runtime.json" -ErrorAction SilentlyContinue
    Invoke-Hospital 'CaptureHospitalRepair' '[]' 'MiniwowPrebattleProbe' | Out-Null
    Invoke-Hospital 'Click' '["RepairClick"]' 'MiniwowPrebattleProbe' | Out-Null
    Start-Sleep -Seconds 10
    $repair = Get-Content "$PSScriptRoot/hospital-construction-runtime.json" -Raw | ConvertFrom-Json
    if (!$repair.active -or $repair.particles -eq 0 -or !$repair.countdownVisible) {
        throw 'Hospital repair smoke or countdown is missing.'
    }
    $titles = [int](Invoke-Hospital 'VisibleResidentTitles' '[]' 'MiniwowPrebattleProbe').data.returnSummary
    if ($titles -lt 1) { throw 'Home resident titles are missing.' }
    foreach ($method in @('ShowMap', 'ShowFacility')) {
        Invoke-Hospital $method '[true]' 'MiniwowPrebattleProbe' | Out-Null
        Start-Sleep -Milliseconds 200
        $hidden = [int](Invoke-Hospital 'VisibleResidentTitles' '[]' 'MiniwowPrebattleProbe').data.returnSummary
        if ($hidden -ne 0) { throw "Resident titles leaked through $method." }
        Invoke-Hospital $method '[false]' 'MiniwowPrebattleProbe' | Out-Null
        Start-Sleep -Milliseconds 200
        $restored = [int](Invoke-Hospital 'VisibleResidentTitles' '[]' 'MiniwowPrebattleProbe').data.returnSummary
        if ($restored -lt 1) { throw "Resident titles did not return after $method." }
    }
    Invoke-Hospital 'VerifyTaskRewards' '[]' 'MiniwowPrebattleProbe' | Out-Null
    Start-Sleep -Seconds 5
    $reward = Get-Content "$PSScriptRoot/reward-runtime.json" -Raw | ConvertFrom-Json
    if (!$reward.passed) { throw 'Mixed reward animation, hidden-page queue or claim idempotency failed.' }
    $errors = Invoke-HospitalBridge @('console','--type','error','--count','20')
    if ($errors.data.totalCount -ne 0) { throw 'Unity reported runtime errors.' }
    @{passed=$true;checkpoint=$checkpoint;states=$evidence;console=$errors.data} |
        ConvertTo-Json -Depth 20 | Set-Content "$PSScriptRoot/opening-runtime.json"
}
finally {
    if ($prepared) {
        Invoke-Hospital 'Return' '[]' 'MiniwowTaskProbe' | Out-Null
        Start-Sleep -Seconds 2
        Invoke-Hospital 'RestoreUser' (ConvertTo-Json -InputObject @($checkpoint) -Compress) 'MiniwowPrebattleProbe' | Out-Null
    }
    Invoke-HospitalBridge @('run','stop') | Out-Null
}
