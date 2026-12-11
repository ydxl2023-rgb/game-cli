$ErrorActionPreference = 'Stop'
$miniwowRoot = (Resolve-Path (Join-Path $PSScriptRoot '../../../..')).Path
$recoveryOutput = Join-Path $miniwowRoot 'client/Library/MW024RegistryRecovery'
New-Item -ItemType Directory -Path $recoveryOutput -Force | Out-Null
try {
    & 'C:/Users/Admin/AppData/Local/Programs/Python/Python313/python.exe' (Join-Path $PSScriptRoot 'read_registry_history.py') *> (Join-Path $recoveryOutput 'admin-read.log')
    Set-Content -LiteralPath (Join-Path $recoveryOutput 'exit-code.txt') -Value $LASTEXITCODE
}
catch {
    $_ | Out-String | Set-Content -LiteralPath (Join-Path $recoveryOutput 'admin-read-error.txt')
    Set-Content -LiteralPath (Join-Path $recoveryOutput 'exit-code.txt') -Value 1
}
