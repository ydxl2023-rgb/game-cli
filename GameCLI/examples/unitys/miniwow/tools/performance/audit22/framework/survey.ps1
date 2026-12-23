$ErrorActionPreference="Stop"
$cache=Join-Path ([System.IO.Path]::GetTempPath()) "MiniwowSourceSurvey"
dotnet build "$PSScriptRoot/SourceSurvey.csproj" --artifacts-path $cache --configuration Release --nologo
if($LASTEXITCODE){throw 'Compilation failed'}
dotnet "$cache/bin/SourceSurvey/release/SourceSurvey.dll" "$PSScriptRoot" "$PSScriptRoot/../../../../client"
if($LASTEXITCODE){throw 'Analysis failed'}
