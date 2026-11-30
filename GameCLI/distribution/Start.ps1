#Requires -Version 7.0
param([int]$Port=18091,[switch]$Lan)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$env:PATH=(Join-Path $root 'runtime')+';'+$env:PATH
$env:GAMECLI_UNITY_CLI=Join-Path $root 'tools/legacy-unity-cli/UnityCLI.exe'
$env:GAMECLI_CODE_VERIFY_DLL=Join-Path $root 'tools/code-verify/CodeVerify.dll'
$env:GAMECLI_STUDIO_PORT=[string]$Port
$env:GAMECLI_STUDIO_HOST=if($Lan){'0.0.0.0'}else{'127.0.0.1'}
$env:GAMECLI_ACTOR='local'
foreach($key in @('PGHOST','PGPORT','PGDATABASE','PGUSER','PGPASSWORD','SSH_HOST','SSH_PORT','SSH_USER','SSH_PASSWORD','SSH_HOST_SHA256')){Remove-Item -LiteralPath "Env:$key" -ErrorAction SilentlyContinue}
& (Join-Path $root 'runtime/node.exe') (Join-Path $root 'GameCLI/integrations/codex/server/http.mjs')
exit $LASTEXITCODE
