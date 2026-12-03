param([string]$EvidenceDirectory = "$PSScriptRoot/responsive-20261202")
$ErrorActionPreference = 'Stop'
$project = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../client'))
$cli = Join-Path $project 'Library/UnityCLI/UnityCLI.exe'
$prefab = 'Assets/Data/Widgets/Launch/Launch.prefab'
$identity = Get-Content (Join-Path $project 'ProjectSettings/GameCLIProject.json') -Raw | ConvertFrom-Json
if ($identity.projectId -ne 'p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3' -or
    $identity.unityProjectId -ne '83c29c9f-21c1-4597-9691-6707ca146fa7') {
    throw 'Miniwow project identity does not match.'
}
New-Item -ItemType Directory -Force -Path $EvidenceDirectory | Out-Null
$records = [Collections.Generic.List[object]]::new()
function Bridge([string[]]$Arguments) {
    $raw = & $cli --project $project --format json @Arguments
    $result = ($raw -join "`n") | ConvertFrom-Json
    $records.Add(@{ arguments = $Arguments; result = $result })
    $records | ConvertTo-Json -Depth 50 | Set-Content (Join-Path $EvidenceDirectory 'layout-evidence.json') -Encoding utf8
    if (!$result.ok) { throw ($raw -join "`n") }
    return $result
}
$state = Bridge @('run', 'status')
if ($state.data.isPlaying) { throw 'Stop Play Mode before changing the authored layout.' }
$errors = Bridge @('console', '--type', 'error', '--count', '80')
if ($errors.data.totalCount -gt 0) { throw 'Resolve Console errors before adapting the layout.' }
$before = Bridge @('prefab', 'inspect', '--prefab', $prefab, '--recursive')
$backup = Join-Path $EvidenceDirectory 'Launch.before.prefab.txt'
if (!(Test-Path -LiteralPath $backup)) {
    Copy-Item -LiteralPath (Join-Path $project $prefab) -Destination $backup
}

# Keep the original image's full UV range. Native layout crops the sides on tall
# screens and the bottom on wider screens, preserving the title at the top.
Bridge @('modify', '--asset', $prefab, '--path', 'Launch/Artwork', '--component', 'RectTransform',
    '--property', 'm_Pivot', '--value', '0.5,1') | Out-Null
foreach ($field in @(@('x', '0'), @('y', '0'), @('width', '1'), @('height', '1'))) {
    Bridge @('modify', '--asset', $prefab, '--path', 'Launch/Artwork', '--component', 'RawImage',
        '--property', "m_UVRect.$($field[0])", '--value', $field[1]) | Out-Null
}
if (($before | ConvertTo-Json -Depth 50 -Compress) -notmatch 'AspectRatioFitter') {
    Bridge @('components', 'add', '--asset', $prefab, '--path', 'Launch/Artwork',
        '--component', 'UnityEngine.UI.AspectRatioFitter') | Out-Null
}
Bridge @('modify', '--asset', $prefab, '--path', 'Launch/Artwork', '--component', 'AspectRatioFitter',
    '--property', 'm_AspectMode', '--value', '4') | Out-Null
Bridge @('modify', '--asset', $prefab, '--path', 'Launch/Artwork', '--component', 'AspectRatioFitter',
    '--property', 'm_AspectRatio', '--value', '0.46153846') | Out-Null
# Adding a fitter in Edit Mode can create an instance override while its mode
# is still None. Synchronize the installed scene instance as well as the asset.
$instances = Bridge @('search', 'LaunchCanvas/Launch/Artwork')
if ($instances.data.returnedCount -gt 0) {
    Bridge @('modify', '--path', 'LaunchCanvas/Launch/Artwork', '--component', 'AspectRatioFitter',
        '--property', 'm_AspectRatio', '--value', '0.46153846') | Out-Null
}

# Retain each panel's 1080x1920 design coordinates while attaching its bottom
# edge to the viewport. All existing progress references remain in place.
foreach ($panel in @('Loading', 'Update')) {
    foreach ($property in @('m_AnchorMin', 'm_AnchorMax', 'm_Pivot')) {
        Bridge @('modify', '--asset', $prefab, '--path', "Launch/$panel", '--component', 'RectTransform',
            '--property', $property, '--value', '0.5,0') | Out-Null
    }
    Bridge @('modify', '--asset', $prefab, '--path', "Launch/$panel", '--component', 'RectTransform',
        '--property', 'm_AnchoredPosition', '--value', '0,0') | Out-Null
}
Bridge @('prefab', 'inspect', '--prefab', $prefab, '--recursive') | Out-Null
Bridge @('console', '--type', 'error', '--count', '80') | Out-Null
Bridge @('save', '--scene', 'Assets/Scenes/App.unity') | Out-Null
Write-Output 'Launch background now covers the viewport proportionally; feedback follows its bottom edge.'
