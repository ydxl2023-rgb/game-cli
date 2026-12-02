param([string]$Label = 'baseline', [int]$Width = 720, [int]$Height = 1600,
    [switch]$ShopOnly, [switch]$FacilityTasks, [switch]$SettlementGuide, [switch]$GuideAnimation)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/../hospital-ui/bridge.ps1"
$checkpoint = 'Library/OpeningQA/video-pages-user-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.json'
$prepared = $false
$output = "$PSScriptRoot/video-$Label"
New-Item -ItemType Directory -Path $output -Force | Out-Null
function Capture-Page([string]$name) {
    Start-Sleep -Seconds 1
    Invoke-Hospital 'Capture' '[]' 'MiniwowOpeningProbe' | Out-Null
    Start-Sleep -Milliseconds 400
    Copy-Item "$hospitalProject/Library/OpeningQA/full-resolution.png" "$output/$name.png"
}
try {
    Invoke-HospitalBridge @('run','play') | Out-Null
    Invoke-Hospital 'SetResolution' "[$Width,$Height]" 'MiniwowHomeProbe' | Out-Null
    for ($index = 0; $index -lt 120; $index++) {
        $ready = (Invoke-Hospital 'IsLoginReady' '[]' 'MiniwowPrebattleProbe').data.returnSummary
        if ($ready -eq 'True') { break }
        Start-Sleep -Seconds 1
    }
    if ($ready -ne 'True') { throw 'Login did not become ready.' }
    Invoke-Hospital 'PrepareReplay' (ConvertTo-Json -InputObject @($checkpoint) -Compress) 'MiniwowPrebattleProbe' | Out-Null
    $prepared = $true
    Invoke-Hospital 'UseFixture' '[]' 'MiniwowUiPolishProbe' | Out-Null
    Capture-Page 'login'
    Invoke-Hospital 'ClickStart' '[]' 'MiniwowSessionProbe' | Out-Null
    Start-Sleep -Seconds 3
    Capture-Page 'home'
    if ($FacilityTasks) { Invoke-Hospital 'SelectFixtureTask' '[60102]' 'MiniwowUiPolishProbe' | Out-Null }
    Invoke-Hospital 'Open' '[]' 'MiniwowShopProbe' | Out-Null
    Capture-Page 'shop'
    if ($FacilityTasks) { Invoke-Hospital 'ValidateFacilityTask' '[]' 'MiniwowUiPolishProbe' | Out-Null }
    Invoke-Hospital 'ClickOffer' '[6006]' 'MiniwowShopProbe' | Out-Null
    Capture-Page 'purchase'
    $quantity = (Invoke-Hospital 'ClickSlider' '[0.5]' 'MiniwowUiPolishProbe').data.returnSummary
    if ([float]$quantity -lt 40 -or [float]$quantity -gt 60) { throw 'Purchase slider did not accept the real click.' }
    Invoke-Hospital 'Click' '["ResetQuantity"]' 'MiniwowHospitalProbe' | Out-Null
    Invoke-Hospital 'Click' '["CancelClick"]' 'MiniwowHospitalProbe' | Out-Null
    Invoke-Hospital 'Click' '["CloseClick"]' 'MiniwowHospitalProbe' | Out-Null
    if ($ShopOnly) {
        $errors = Invoke-HospitalBridge @('console','--type','error','--count','20')
        if ($errors.data.totalCount -ne 0) { throw 'Unity reported runtime errors.' }
        @{checkpoint=$checkpoint; scope='Login, Home, Shop, Purchase and slider'; console=$errors.data; label=$Label} |
            ConvertTo-Json -Depth 20 | Set-Content "$output/result.json"
        return
    }
    if ($FacilityTasks) { Invoke-Hospital 'SelectFixtureTask' '[60109]' 'MiniwowUiPolishProbe' | Out-Null }
    Invoke-Hospital 'Open' '[10007]' 'MiniwowUiPolishProbe' | Out-Null
    Capture-Page 'inn'
    if ($FacilityTasks) { Invoke-Hospital 'ValidateFacilityTask' '[]' 'MiniwowUiPolishProbe' | Out-Null }
    Invoke-Hospital 'Click' '["CraftClick"]' 'MiniwowHospitalProbe' | Out-Null
    Start-Sleep -Seconds 2
    Capture-Page 'inn-product'
    Invoke-Hospital 'Click' '["CloseClick"]' 'MiniwowHospitalProbe' | Out-Null
    if ($FacilityTasks) { Invoke-Hospital 'SelectFixtureTask' '[60103]' 'MiniwowUiPolishProbe' | Out-Null }
    Invoke-Hospital 'ClickHospitalScene' '[]' 'MiniwowHospitalProbe' | Out-Null
    Start-Sleep -Seconds 7
    Capture-Page 'hospital'
    if ($FacilityTasks) { Invoke-Hospital 'ValidateFacilityTask' '[]' 'MiniwowUiPolishProbe' | Out-Null }
    Invoke-Hospital 'Click' '["CraftClick"]' 'MiniwowHospitalProbe' | Out-Null
    Start-Sleep -Seconds 2
    Capture-Page 'hospital-product'
    if ($SettlementGuide) {
        Invoke-Hospital 'Click' '["UpgradeGo"]' 'MiniwowHospitalProbe' | Out-Null
        Start-Sleep -Seconds 2
        Capture-Page 'settlement-guide'
        Invoke-Hospital 'Click' '["LeaderPlate"]' 'MiniwowHospitalProbe' | Out-Null
        Start-Sleep -Seconds 2
        Capture-Page 'settlement'
        if ($GuideAnimation) {
            Invoke-Hospital 'Record' '[]' 'MiniwowGuideAnimationProbe' | Out-Null
            Start-Sleep -Seconds 2
            $animation = Get-Content "$PSScriptRoot/../task-guide/animation-runtime-result.json" -Raw | ConvertFrom-Json
            if (!$animation.passed) { throw 'Guide Animator did not move.' }
        }
        Invoke-Hospital 'ValidateSettlement' '[]' 'MiniwowUiPolishProbe' | Out-Null
        Invoke-Hospital 'Click' '["CloseClick"]' 'MiniwowHospitalProbe' | Out-Null
        Invoke-Hospital 'CancelPendingSettlementGuide' '[]' 'MiniwowUiPolishProbe' | Out-Null
        Invoke-Hospital 'Click' '["LeaderPlate"]' 'MiniwowHospitalProbe' | Out-Null
        Start-Sleep -Seconds 2
        Invoke-Hospital 'ValidateCancelledSettlementGuide' '[]' 'MiniwowUiPolishProbe' | Out-Null
        Invoke-Hospital 'Click' '["CloseClick"]' 'MiniwowHospitalProbe' | Out-Null
    }
    else {
        Invoke-Hospital 'Click' '["CloseClick"]' 'MiniwowHospitalProbe' | Out-Null
    }
    Invoke-Hospital 'Open' '[10011]' 'MiniwowUiPolishProbe' | Out-Null
    Capture-Page 'battle-entry'
    $errors = Invoke-HospitalBridge @('console','--type','error','--count','20')
    if ($errors.data.totalCount -ne 0) { throw 'Unity reported runtime errors.' }
    @{checkpoint=$checkpoint; fixture='ui-polish-fixture.json'; console=$errors.data; label=$Label} |
        ConvertTo-Json -Depth 20 | Set-Content "$output/result.json"
}
finally {
    if ($prepared) {
        Invoke-Hospital 'Return' '[]' 'MiniwowTaskProbe' | Out-Null
        Start-Sleep -Seconds 2
        Invoke-Hospital 'RestoreUser' (ConvertTo-Json -InputObject @($checkpoint) -Compress) 'MiniwowPrebattleProbe' | Out-Null
    }
    Invoke-HospitalBridge @('run','stop') | Out-Null
}
