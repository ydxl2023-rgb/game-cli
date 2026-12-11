param([switch]$DryRun)
$ErrorActionPreference = 'Stop'
$equipmentRoot = (Resolve-Path "$PSScriptRoot/../../..").Path
$equipmentClient = Join-Path $equipmentRoot 'client'
$equipmentCli = Join-Path $equipmentClient 'Library/UnityCLI/UnityCLI.exe'
$equipmentInput = Join-Path $PSScriptRoot 'ui-input'

function Invoke-EquipmentCli([string[]]$Arguments) {
    $equipmentRaw = & $equipmentCli --project $equipmentClient --format json @Arguments | Out-String
    Write-Output $equipmentRaw
    if ($LASTEXITCODE -ne 0) { throw "UnityCLI failed: $($Arguments[0])" }
    $equipmentResult = $equipmentRaw | ConvertFrom-Json
    if (-not $equipmentResult.ok) { throw "UnityCLI rejected: $($Arguments[0])" }
    if ($equipmentResult.data.issues -and $equipmentResult.data.issues.Count -gt 0) {
        throw "Resolve dry-run issues before formal generation: $($Arguments[0])"
    }
    if ($Arguments[0] -eq 'console' -and $equipmentResult.data.totalCount -ne 0) {
        throw 'Console contains errors; preserve diagnostics before continuing.'
    }
    if ($Arguments[0] -eq 'call' -and $Arguments -contains 'Install') {
        $equipmentNative = $equipmentResult.data.returnSummary | ConvertFrom-Json
        if (-not $equipmentNative.ok) { throw 'Native equipment setup did not pass.' }
    }
}

# M owns this invocation and the Editor lease. This script never changes Play state.
Invoke-EquipmentCli @('ping')
Invoke-EquipmentCli @('console','--type','error','--count','20')
if (-not $DryRun) {
    $equipmentImports = Get-Content (Join-Path $equipmentInput 'imports.json') -Raw | ConvertFrom-Json
    foreach ($equipmentImport in $equipmentImports) {
        $equipmentSource = if ($equipmentImport.output) {
            Join-Path $equipmentRoot $equipmentImport.output
        } else {
            Join-Path $equipmentRoot $equipmentImport.source
        }
        $equipmentTarget = Join-Path $equipmentClient $equipmentImport.destination
        if (Test-Path -LiteralPath $equipmentTarget) {
            $equipmentHash = (Get-FileHash -LiteralPath $equipmentTarget -Algorithm SHA256).Hash.ToLowerInvariant()
            if ($equipmentHash -ne $equipmentImport.sha256) {
                throw "Existing object differs; review its identity before replacement: $equipmentTarget"
            }
        } else {
            New-Item -ItemType Directory -Force (Split-Path -Parent $equipmentTarget) | Out-Null
            Copy-Item -LiteralPath $equipmentSource -Destination $equipmentTarget
        }
    }
}

foreach ($equipmentName in @('UIBlacksmithHero','UIBlacksmith')) {
    $equipmentPrefab = if ($equipmentName -eq 'UIBlacksmithHero') {
        'Assets/Data/Widgets/Common/Micros/UIBlacksmithHero.prefab'
    } else {
        'Assets/Data/Widgets/Blacksmith/UIBlacksmith.prefab'
    }
    $equipmentArguments = @('ugui',$equipmentName,'--json',"$equipmentInput/$equipmentName.json",
        '--manifest',"$equipmentInput/$equipmentName.materials.json",'--prefab',$equipmentPrefab,'--no-scene-replace')
    Invoke-EquipmentCli ($equipmentArguments + @('--dry-run'))
    if (-not $DryRun) { Invoke-EquipmentCli $equipmentArguments }
}

if (-not $DryRun) {
    # Restore the installed recipe/shelf binding mechanism before appending the source buyer list.
    $equipmentLegacyResult = Join-Path $equipmentRoot 'tools/blacksmith-ui/bind-result.json'
    $equipmentLegacyBefore = if (Test-Path -LiteralPath $equipmentLegacyResult) {
        (Get-Item -LiteralPath $equipmentLegacyResult).LastWriteTimeUtc.Ticks
    } else { 0 }
    Set-Content -LiteralPath (Join-Path $equipmentRoot 'tools/blacksmith-ui/bind.request') -Value 'install'
    $equipmentDeadline = [DateTime]::UtcNow.AddSeconds(40)
    do {
        if ([DateTime]::UtcNow -gt $equipmentDeadline) { throw 'Existing forge binder did not finish.' }
        Start-Sleep -Milliseconds 200
    } until ((Test-Path -LiteralPath $equipmentLegacyResult) -and
        (Get-Item -LiteralPath $equipmentLegacyResult).LastWriteTimeUtc.Ticks -ne $equipmentLegacyBefore)
    $equipmentLegacy = Get-Content -LiteralPath $equipmentLegacyResult -Raw | ConvertFrom-Json
    if (-not $equipmentLegacy.ok) { throw 'Existing forge native binder failed.' }
    $equipmentNativeResult = Join-Path $PSScriptRoot '../setup-result.json'
    if (Test-Path -LiteralPath $equipmentNativeResult) { Remove-Item -LiteralPath $equipmentNativeResult }
    $equipmentNativeRequest = Join-Path $PSScriptRoot '../setup.request'
    Set-Content -LiteralPath $equipmentNativeRequest -Value '{"operation":"equipment"}'
    $equipmentDeadline = [DateTime]::UtcNow.AddSeconds(60)
    do {
        if ([DateTime]::UtcNow -gt $equipmentDeadline) { throw 'Native buyer binding did not finish.' }
        Start-Sleep -Milliseconds 200
    } until (Test-Path -LiteralPath $equipmentNativeResult)
    $equipmentNative = Get-Content -LiteralPath $equipmentNativeResult -Raw | ConvertFrom-Json
    if (-not $equipmentNative.ok) { throw $equipmentNative.error }
    foreach ($equipmentName in @('UIBlacksmithHero','UIBlacksmith')) {
        $equipmentPrefab = if ($equipmentName -eq 'UIBlacksmithHero') {
            'Assets/Data/Widgets/Common/Micros/UIBlacksmithHero.prefab'
        } else {
            'Assets/Data/Widgets/Blacksmith/UIBlacksmith.prefab'
        }
        $equipmentMetadata = @('widget-metadata',$equipmentName,'--vm',$equipmentName.Replace('UI','VM'),
            '--prefab',$equipmentPrefab)
        Invoke-EquipmentCli ($equipmentMetadata + @('--dry-run'))
        Invoke-EquipmentCli $equipmentMetadata
    }
    Invoke-EquipmentCli @('console','--type','error','--count','40')
    Invoke-EquipmentCli @('save')
}
