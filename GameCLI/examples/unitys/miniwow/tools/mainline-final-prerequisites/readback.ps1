$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$folder="$PSScriptRoot/raw"
$tool="tools/development-tasks/tasks-db.mjs"
$validation=Get-Content "$PSScriptRoot/validation.json" -Raw | ConvertFrom-Json
foreach ($item in $validation.tickets) {
    $json=node $tool --get $item.id
    if($LASTEXITCODE){throw $item.id}
    $json | Set-Content "$folder/after-$($item.number).json"
    $ticket=$json | ConvertFrom-Json
    $old=Get-Content "$folder/$($item.number).json" -Raw | ConvertFrom-Json
    if (!$ticket.progress_notes.EndsWith($item.work+"。"+$item.test+"。"+$item.gap+"。见 tools/mainline-final-prerequisites/DELIVERY.md") -or $ticket.status -ne $item.status -or $ticket.definition_sha256 -ne $old.definition_sha256 -or !$ticket.progress_notes.StartsWith($old.progress_notes) -or !$ticket.completion_evidence.Contains("tools/mainline-final-prerequisites/DELIVERY.md")) {throw $item.id}
    "$($ticket.id) $($ticket.status)"
}
foreach ($check in 'check','ready') {
    node $tool "--$check" > "$folder/after-$check.txt"
    if($LASTEXITCODE){throw $check}
}
foreach ($n in 53,57) {
    node $tool --get MW-0$n > "$folder/after-$n.json"
    if($LASTEXITCODE -or (Get-FileHash "$folder/after-$n.json").Hash -ne (Get-FileHash "$folder/$n.json").Hash){throw "changed MW-0$n"}
    "MW-0$n unchanged"
}
Get-Content "$folder/after-check.txt"
