$ErrorActionPreference = 'Stop'
Push-Location "$PSScriptRoot/../../.."
try {
    $dest = 'client/Library/GameCLI/ManorPlunderCheer/transactions'
    New-Item -ItemType Directory -Force $dest | Out-Null
    dotnet run --project "$PSScriptRoot/Transactions.csproj" --artifacts-path $dest |
        Tee-Object "$PSScriptRoot/result.txt"
    if ($LASTEXITCODE -ne 0) { throw 'Manor transaction checks failed' }
} finally {
    Pop-Location
}
