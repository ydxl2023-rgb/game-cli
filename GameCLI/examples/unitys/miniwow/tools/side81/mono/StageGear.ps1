param([Parameter(Mandatory)][ValidatePattern('^[a-f0-9]{32}$')][string]$Run, [switch]$Poor, [switch]$Retry)
$ErrorActionPreference='Stop'
$base=(Resolve-Path "$PSScriptRoot/../../../client/Library/GameCLI/Side81").Path
$root="$base/mono/$Run"
$src="$root/checkpoint"
$dest=if($Poor){"$base/isolated-closeout-poor"}elseif($Retry){"$base/isolated-closeout-retry"}else{"$base/isolated-closeout-gear"}
if(Test-Path -LiteralPath $dest){ throw "Expected a fresh window sandbox" }
if($Poor){
    if(!(Select-String -LiteralPath "$root/balance.log" -SimpleMatch 'PASS insufficient')){throw "Missing balance observation"}
}elseif(!(Select-String -LiteralPath "$root/placement.log" -SimpleMatch 'PASS second slot')){ throw "Missing successful second-slot observation" }
$owner=[IO.File]::Open("$src/miniwow.db.owner",'Open','Read','None')
try {
    if(Get-ChildItem "$src/miniwow.db-*"){throw "Database sidecar"}
    if((Get-Item "$src/miniwow.db").Attributes -band [IO.FileAttributes]::ReparsePoint){throw "Linked file"}
    New-Item -ItemType Directory -Path $dest | Out-Null
    $manifest=foreach($file in 'miniwow.db','miniwow.db.initialized'){
        $hash=(Get-FileHash "$src/$file").Hash
        Copy-Item -LiteralPath "$src/$file" -Destination "$dest/$file"
        if($hash -ne (Get-FileHash "$dest/$file").Hash){throw "Window copy mismatch"}
        [pscustomobject]@{source="$src/$file";target="$dest/$file";sha256=$hash}
    }
    $name=if($Retry){"window-retry"}else{"window-copy"}
    $manifest|ConvertTo-Json|Set-Content "$root/$name.json"
    Get-Content "$root/$name.json"
}finally{
    $owner.Dispose()
}
