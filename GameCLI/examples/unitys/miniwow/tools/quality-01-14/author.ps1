param([ValidateSet('activity','title','quote','detail','borders','slices')][string]$Target)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../../client"
$editor=& Library/UnityCLI/UnityCLI.exe --project (Get-Location).Path --format json run status|ConvertFrom-Json
if(!$editor.ok -or $editor.data.isPlayingOrWillChangePlaymode -or $editor.data.isPaused -or (Test-Path Library/MW024-player-backup.json)){throw 'Editor not idle'}
switch($Target){
 'activity' {$request='Library/MW037/request'}
 'detail' {$request='Library/MW037/request'}
 'slices' {$request='Library/GameCLI/Quality/slices-request.txt';$result='Library/GameCLI/Quality/slices-result.json'}
 'borders' {$request='Library/GameCLI/Quality/borders-request.txt';$result='Library/GameCLI/Quality/borders-result.json'}
 'title' {$request='Library/FirstRechargeEntry.request';$result='Library/FirstRechargeEntry.json'}
 'quote' {$request='Library/GameCLI/EquipmentSystem/blacksmith-layout-request.txt';$result='Library/GameCLI/EquipmentSystem/blacksmith-layout-result.json'}
}
foreach($step in 'preview','apply','verify'){
 $mode="$Target-$step"
 $body=$mode
 if($Target -in 'borders','slices'){$body=$step}
 if($Target -eq 'quote' -and $step -eq 'apply'){$body+=' '+$data.sha256}
 $start=[datetime]::UtcNow
 if(Test-Path $request){throw 'Pending request'}
 $tmp="$request.$([guid]::NewGuid())"
 [IO.File]::WriteAllText((Join-Path $PWD $tmp),$body)
 Move-Item -LiteralPath $tmp -Destination $request
 do {
   Start-Sleep -Milliseconds 250
   if($Target -in 'activity','detail'){$result="Library/GameCLI/Continuous/daily-surface/$mode-*.json"}
   $item=Get-ChildItem $result -ErrorAction SilentlyContinue|Where-Object LastWriteTimeUtc -ge $start|Select-Object -First 1
   if(([datetime]::UtcNow-$start).TotalSeconds -gt 60){throw "No result for $mode"}
 }until($item)
 $data=Get-Content $item.FullName -Raw|ConvertFrom-Json
 Copy-Item $item.FullName "Library/GameCLI/Quality/$mode.json"
 $data|ConvertTo-Json -Compress -Depth 8
 if($data.error){throw $data.error}
 if($Target -eq 'title'){
  if($data.mode -ne $mode -or $data.count -ne 1 -or $data.outlineWidth -ne 3){throw $mode}
 }elseif(!$data.ok){throw $mode}
 if($Target -eq 'borders' -and ($data.mode -ne $step -or $data.sprites.Count -ne 5 -or ($step -ne 'preview' -and $data.sprites.matched -contains $false))){throw $mode}
 if($Target -eq 'detail' -and $step -ne 'preview' -and (!$data.bagAfter -or !$data.arrowAfter)){throw $mode}
 if($Target -eq 'quote' -and ($data.action -ne $mode -or ($step -ne 'preview' -and !$data.matched))){throw $mode}
}

