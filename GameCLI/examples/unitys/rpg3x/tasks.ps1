#requires -Version 7.0
$ErrorActionPreference = 'Stop'
$tool = Join-Path $PSScriptRoot '../../../clis/task-cli'
$assembly = Join-Path $tool 'bin/Release/net8.0/task-cli.dll'
$build = Get-Item -LiteralPath $assembly -ErrorAction SilentlyContinue
if (!$build -or (Get-ChildItem -LiteralPath $tool -File | Where-Object {
    $_.Extension -in '.cs', '.csproj' -and $_.LastWriteTimeUtc -gt $build.LastWriteTimeUtc
})) {
    $log = & dotnet build (Join-Path $tool 'TaskCLI.csproj') -c Release --nologo
    if ($LASTEXITCODE) {
        [Console]::Error.WriteLine(($log -join [Environment]::NewLine))
        exit $LASTEXITCODE
    }
}
if (!$args.Count) {
    & dotnet $assembly --project $PSScriptRoot board
} else {
    & dotnet $assembly --project $PSScriptRoot @args
}
exit $LASTEXITCODE
