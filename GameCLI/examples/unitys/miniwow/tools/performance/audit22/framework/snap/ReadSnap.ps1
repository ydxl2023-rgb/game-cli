param([Parameter(Mandatory)][string]$Snapshot,[Parameter(Mandatory)][string]$Destination)
$ErrorActionPreference="Stop"
$cache=Join-Path ([System.IO.Path]::GetTempPath()) "MiniwowSnapSurvey"
dotnet build "$PSScriptRoot/SnapSurvey.csproj" --artifacts-path $cache --configuration Release --nologo
if($LASTEXITCODE){throw "Snapshot reader build failed"}
dotnet "$cache/bin/SnapSurvey/release/SnapSurvey.dll" (Resolve-Path -LiteralPath $Snapshot).Path ($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Destination))
if($LASTEXITCODE){throw "Snapshot reader failed"}
