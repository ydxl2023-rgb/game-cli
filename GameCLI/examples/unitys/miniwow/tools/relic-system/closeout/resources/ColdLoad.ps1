$ErrorActionPreference = 'Stop'
$client = (Resolve-Path (Join-Path $PSScriptRoot '../../../../client')).Path
$mono = 'D:/Program Files/Unity 2022.3.61f1/Editor/Data/MonoBleedingEdge'
$framework = "$client/LocalPackages/com.oathx.widget/Runtime/ResourceManager"
$inputs = @("$framework/UIResourceManager.cs","$framework/UILoader.cs","$PSScriptRoot/ColdLoadChecks.cs")
$out = Join-Path $PSScriptRoot "cold-$([guid]::NewGuid().ToString('N')).exe"
if (Test-Path -LiteralPath $out) { throw 'Unexpected collision.' }
try {
    & "$mono/bin/mono.exe" "$mono/lib/mono/4.5/csc.exe" /nologo /optimize+ "/out:$out" @inputs
    if ($LASTEXITCODE) { throw 'Compilation failed' }
    $lines = & "$mono/bin/mono.exe" $out
    if ($LASTEXITCODE) { throw 'Test failed' }
    $history = [ordered]@{
        scope = 'Standalone Mono with engine delivery doubles; production UIResourceManager and UIDefaultCacher sources'
        testBinary = $out
        inputs = @(Get-FileHash -LiteralPath $inputs | Select-Object Path,Hash)
        checks = $lines
    }
    $history | ConvertTo-Json -Depth 5 | Set-Content "$PSScriptRoot/cold.json" -Encoding utf8NoBOM
    $lines
} finally {
    if (Test-Path -LiteralPath $out) {
        $file = Get-Item -LiteralPath $out
        if (!$file.LinkType -and $file.DirectoryName -eq $PSScriptRoot) {
            $handle = [IO.File]::Open($file.FullName,'Open','Read','None')
            $handle.Dispose()
            Remove-Item -LiteralPath $file.FullName
        }
    }
}
