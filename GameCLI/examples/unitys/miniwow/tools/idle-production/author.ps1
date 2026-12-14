param([switch]$Apply,[switch]$Inspect)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$queue="$root/client/Library/GameCLI/NextCapabilityBatch/dungeon-setup.request"
if(Test-Path $queue){throw 'Authoring queue busy'}
$mode=if($Inspect){'idle-inspect'}elseif($Apply){'idle-apply'}else{'idle-preview'}
$result="$root/client/Library/GameCLI/IdleProduction/$mode-$([DateTime]::UtcNow.Ticks).json"
New-Item -ItemType Directory -Force (Split-Path $result) | Out-Null
@{operation=$mode;dryRun=(!$Apply);resultPath=$result} | ConvertTo-Json | Set-Content "$queue.idle"
Move-Item -LiteralPath "$queue.idle" -Destination $queue
for($i=0;$i -lt 120;$i++){
    Start-Sleep -Milliseconds 250
    if(Test-Path $result){
        $raw=Get-Content -Raw $result
        $raw
        if($Inspect -and ($raw | ConvertFrom-Json).ok){return}
        if(!($raw | ConvertFrom-Json).ok -or $raw -notmatch 'exploration dot'){throw 'Native authoring failed'}
        if($Apply){
            $cli="$root/client/Library/UnityCLI/UnityCLI.exe"
            foreach($phase in 'dry-run','apply','validate-existing'){
                $options=@('widget-metadata','UIHomeTax','--vm','VMHomeTax','--prefab','Assets/Data/Widgets/Tax/UIHomeTax.prefab')
                if($phase -ne 'apply'){$options+="--$phase"}
                $reply=& $cli --project "$root/client" --format json @options
                $reply | Set-Content "$result.$phase.json"
                if(!($reply | ConvertFrom-Json).ok){throw $reply}
            }
        }
        return
    }
}
throw 'No Unity authoring response'

