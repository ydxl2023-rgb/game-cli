$ErrorActionPreference='Stop'
. "$PSScriptRoot/../hospital-ui/bridge.ps1"
$checkpoint='Library/OpeningQA/shop-navigation-user-'+(Get-Date -Format 'yyyyMMdd-HHmmss')+'.json'
$prepared=$false
try {
    Invoke-HospitalBridge @('run','play') | Out-Null
    Invoke-Hospital 'SetResolution' '[1080,1920]' 'MiniwowHomeProbe' | Out-Null
    for($i=0;$i -lt 60;$i++) {
        if ((Invoke-Hospital 'IsLoginReady' '[]' 'MiniwowPrebattleProbe').data.returnSummary -eq 'True') { break }
        Start-Sleep -Milliseconds 500
    }
    Invoke-Hospital 'PrepareReplay' (ConvertTo-Json -InputObject @($checkpoint) -Compress) 'MiniwowPrebattleProbe' | Out-Null
    $prepared=$true
    Invoke-Hospital 'PrepareShopNavigation' '[]' 'MiniwowPrebattleProbe' | Out-Null
    Invoke-Hospital 'ClickStart' '[]' 'MiniwowSessionProbe' | Out-Null
    for($i=0;$i -lt 60;$i++) {
        if ((Invoke-Hospital 'IsOpeningReady' '[]' 'MiniwowPrebattleProbe').data.returnSummary -eq 'True') { break }
        Start-Sleep -Milliseconds 500
    }
    Remove-Item -LiteralPath "$PSScriptRoot/shop-navigation-result.json" -ErrorAction SilentlyContinue
    Invoke-Hospital 'VerifyShopNavigation' '[]' 'MiniwowPrebattleProbe' | Out-Null
    for($i=0;$i -lt 60;$i++) {
        if (Test-Path "$PSScriptRoot/shop-navigation-result.json") { break }
        Start-Sleep -Milliseconds 500
    }
    $result=Get-Content "$PSScriptRoot/shop-navigation-result.json" -Raw | ConvertFrom-Json
    if (!$result.passed) { throw 'Shop navigation before opening failed.' }
    $errors=Invoke-HospitalBridge @('console','--type','error','--count','20')
    if ($errors.data.totalCount -ne 0) { throw 'Unity runtime errors.' }
    @{passed=$true;checkpoint=$checkpoint;navigation=$result;console=$errors.data} | ConvertTo-Json -Depth 10 | Set-Content "$PSScriptRoot/shop-navigation-acceptance.json"
}
finally {
    if ($prepared) {
        Invoke-Hospital 'Return' '[]' 'MiniwowTaskProbe' | Out-Null
        Start-Sleep -Seconds 2
        Invoke-Hospital 'RestoreUser' (ConvertTo-Json -InputObject @($checkpoint) -Compress) 'MiniwowPrebattleProbe' | Out-Null
    }
    Invoke-HospitalBridge @('run','stop') | Out-Null
}
