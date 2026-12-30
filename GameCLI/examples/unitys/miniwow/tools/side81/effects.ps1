$ErrorActionPreference='Stop'
$c=(Resolve-Path client).Path
$q="$c/Library/GameCLI/MW076/page-targets.request"
$stamp=Get-Date -Format HHmmssfff
foreach($dry in @($true,$false)){
    if(Test-Path $q){throw 'another request is pending'}
    $result="Library/GameCLI/Side81/side-$stamp-$dry.json"
    @{sideEffects=$true;dryRun=$dry;resultPath=$result} | ConvertTo-Json -Compress | Set-Content "$q.tmp"
    Move-Item -LiteralPath "$q.tmp" -Destination $q
    for($i=0;$i -lt 100 -and !(Test-Path "$c/$result");$i++){Start-Sleep 1}
    $report=Get-Content "$c/$result" -Raw | ConvertFrom-Json
    if(!$report.ok){throw $report.error}
    "$result pages $($report.pages.Count)"
}
