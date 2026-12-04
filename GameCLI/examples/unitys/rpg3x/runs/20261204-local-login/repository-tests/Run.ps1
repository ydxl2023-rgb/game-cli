$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    dotnet run --project ./RepositoryTests.csproj -c Release 2>&1 | Tee-Object -FilePath ./result.txt
    if ($LASTEXITCODE -ne 0) { throw 'Repository tests failed.' }
} finally { Pop-Location }
