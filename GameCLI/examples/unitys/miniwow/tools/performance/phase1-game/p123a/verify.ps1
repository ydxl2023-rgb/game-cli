param([string]$Stage)
$env:DOTNET_ROLL_FORWARD='Major'
foreach($mode in 'code','architecture'){
$base="$PSScriptRoot/$Stage-$mode"
node ../../../integrations/codex/cli/gamecli.mjs verify $mode --project p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3 --output "$base.json" > "$base.log" 2>&1
(Get-Content "$base.log" -Raw).Substring(0,[Math]::Min(220,(Get-Item "$base.log").Length-3))
}
