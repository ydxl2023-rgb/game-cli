$ErrorActionPreference = 'Stop'
$project = [IO.Path]::GetFullPath("$PSScriptRoot/../../client")
$cli = "$project/Library/UnityCLI/UnityCLI.exe"
$prefab = 'Assets/Data/Widgets/Opening/UIHomeOpening.prefab'
$records = [Collections.Generic.List[object]]::new()
function Bridge([string[]]$arguments) {
    for ($attempt = 0; $attempt -lt 5; $attempt++) {
        $raw = & $cli --project $project --format json @arguments
        $result = ($raw -join "`n") | ConvertFrom-Json
        if ($result.error.code -ne 'unauthorized') { break }
        Start-Sleep -Milliseconds 500
    }
    $records.Add(@{ arguments = $arguments; result = $result })
    $records | ConvertTo-Json -Depth 30 | Set-Content "$PSScriptRoot/install-evidence.json" -Encoding utf8
    if (!$result.ok) { throw ($raw -join "`n") }
}
Bridge @('asset','refresh')
Bridge @('compile','--wait')
Bridge @('ugui','UIHomeOpening','--json',"$PSScriptRoot/ui.json",'--manifest',"$PSScriptRoot/materials.json",'--prefab',$prefab,'--dry-run','--no-scene-replace')
Bridge @('ugui','UIHomeOpening','--json',"$PSScriptRoot/ui.json",'--manifest',"$PSScriptRoot/materials.json",'--prefab',$prefab,'--no-scene-replace')
Bridge @('components','add','--asset',$prefab,'--path','UIHomeOpening','--component','UIHomeOpening')
Bridge @('widget-metadata','UIHomeOpening','--vm','VMHomeOpening','--prefab',$prefab,'--dry-run')
Bridge @('widget-metadata','UIHomeOpening','--vm','VMHomeOpening','--prefab',$prefab)
Set-Content "$PSScriptRoot/../prebattle-fidelity/install.request" 'install'

