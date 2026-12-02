$ErrorActionPreference = 'Stop'
$project = (Resolve-Path "$PSScriptRoot/../../client").Path
Add-Type -Path "$project/Library/ScriptAssemblies/oathx.battle.dll"
$value = [Oathx.Battle.Maths.f64]::Ratio(1, 4)
if ($value.Raw -ne 1073741824L) { throw 'Invalid Fix64 ratio.' }

