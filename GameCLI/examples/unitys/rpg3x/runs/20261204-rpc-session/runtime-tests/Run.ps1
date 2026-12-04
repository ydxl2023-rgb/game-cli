$ErrorActionPreference = 'Stop'
& dotnet run --project (Join-Path $PSScriptRoot 'RuntimeTests.csproj') -c Release 2>&1 | Tee-Object -FilePath (Join-Path $PSScriptRoot 'result.txt')
if ($LASTEXITCODE -ne 0) { throw 'Runtime tests failed.' }
