param([ValidateSet("plan","apply","sample","material-plan","material-apply")] [string]$Action)
$ErrorActionPreference="Stop"
$folder="client/Library/GameCLI/BattleSystem"
$op="fixed-late-$Action"
$req="$folder/assets.request.json"
$res="$folder/assets.result.json"
if(Test-Path $req){throw "Pending request"}
$target="client/Library/GameCLI/Fixed500/$op.json"
if(Test-Path $res){Copy-Item $res "$target.previous"}
$start=Get-Date
@{operation=$op}|ConvertTo-Json|Set-Content "$req.tmp"
Move-Item -LiteralPath "$req.tmp" -Destination $req
do{
 Start-Sleep -Milliseconds 400
 if(((Get-Date)-$start).TotalSeconds -gt 360){throw "Inspect Editor before retry"}
}while(!(Test-Path $res) -or (Get-Item $res).LastWriteTime -lt $start -or (Test-Path $req))
Copy-Item $res $target -Force
$r=Get-Content $target -Raw | ConvertFrom-Json -Depth 100
if(!$r.ok -or $r.operation -ne $op){throw $r.exception}
"$op OK"

