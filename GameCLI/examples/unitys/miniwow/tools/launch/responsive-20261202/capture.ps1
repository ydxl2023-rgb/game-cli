$ErrorActionPreference = 'Stop'
$project = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../client'))
$cli = Join-Path $project 'Library/UnityCLI/UnityCLI.exe'
$records = [Collections.Generic.List[object]]::new()
function CheckBridge([string[]]$Arguments) {
    $raw = & $cli --project $project --format json @Arguments
    $result = ($raw -join "`n") | ConvertFrom-Json
    $records.Add(@{ arguments = $Arguments; result = $result })
    $records | ConvertTo-Json -Depth 70 | Set-Content (Join-Path $PSScriptRoot 'runtime-evidence.json') -Encoding utf8
    if (!$result.ok) { throw ($raw -join "`n") }
}
foreach ($size in @(@(1080,1920), @(720,1600))) {
    $dimensions = '[' + $size[0] + ',' + $size[1] + ']'
    CheckBridge @('call','--invoke-type','MiniwowHomeProbe','--invoke-member','SetResolution','--args-json',$dimensions)
    Start-Sleep -Milliseconds 250
    CheckBridge @('call','--invoke-type','Oathx.Core.XLauncher','--invoke-member','Show')
    CheckBridge @('call','--invoke-type','Oathx.Core.XLauncher','--invoke-member','ShowLoading','--args-json','["Loading..."]')
    CheckBridge @('call','--invoke-type','Oathx.Core.XLauncher','--invoke-member','UpdateProgress','--args-json','[0.375,"Loading..."]')
    $capture = Join-Path $project 'Library/OpeningQA/full-resolution.png'
    $before = (Get-Item -LiteralPath $capture).LastWriteTimeUtc
    CheckBridge @('call','--invoke-type','MiniwowOpeningProbe','--invoke-member','Capture')
    $deadline = [DateTime]::UtcNow.AddSeconds(10)
    while ((Get-Item -LiteralPath $capture).LastWriteTimeUtc -eq $before) {
        if ([DateTime]::UtcNow -gt $deadline) { throw 'Rendered screenshot did not update.' }
        Start-Sleep -Milliseconds 100
    }
    $name = 'launch-' + $size[0] + 'x' + $size[1] + '.png'
    Copy-Item -LiteralPath $capture -Destination (Join-Path $PSScriptRoot $name)
    CheckBridge @('search', 'LaunchCanvas/Launch')
    Write-Output $name
}
CheckBridge @('call','--invoke-type','Oathx.Core.XLauncher','--invoke-member','ShowUpdate','--args-json','["Downloading resources..."]')
CheckBridge @('call','--invoke-type','Oathx.Core.XLauncher','--invoke-member','UpdateProgress','--args-json','[0.375,"Downloading resources..."]')
CheckBridge @('search','LaunchCanvas/Launch/Update')
CheckBridge @('call','--invoke-type','MiniwowHomeProbe','--invoke-member','SetResolution','--args-json','[1080,1920]')
CheckBridge @('console','--type','error','--count','80')
