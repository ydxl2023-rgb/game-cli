#requires -Version 7.2
[CmdletBinding(SupportsShouldProcess)]
param()

$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath "$PSScriptRoot/../../client").Path
$assets = Join-Path $project 'Assets'
$writes = [ordered]@{}
$utf8 = [Text.UTF8Encoding]::new($false)

foreach ($relative in 'Scripts/GamePlugin.cs','Scripts/Systems/Home/HomeSystem.cs','Scripts/Systems/LocalServer/LocalServer.cs') {
    $path = Join-Path $assets $relative
    $class = [IO.Path]::GetFileNameWithoutExtension($relative)
    $bytes = [IO.File]::ReadAllBytes($path)
    $source = $utf8.GetString($bytes)
    if ($source.Contains("partial class $class :")) {
        continue
    }
    if (-not $source.Contains("class $class :")) {
        throw "未找到预期类声明 $path"
    }
    $writes[$path] = $utf8.GetBytes($source.Replace("class $class :", "partial class $class :"))
}

foreach ($relative in 'Scripts/HomeGm.cs','Editor/Rpg3xGmWindow.cs') {
    $path = Join-Path $assets $relative
    $source = Join-Path $PSScriptRoot ([IO.Path]::GetFileName($relative))
    $content = [IO.File]::ReadAllText($source).ReplaceLineEndings("`r`n")
    if (Test-Path -LiteralPath $path) {
        if ([IO.File]::ReadAllText($path) -cne $content) {
            throw "目标文件已有其他内容，保留原文件 $path"
        }
        continue
    }
    $writes[$path] = $utf8.GetBytes($content)
}

if ($writes.Count -eq 0) {
    Write-Output 'GM 已安装'
    return
}

$cli = Join-Path $project 'Library/UnityCLI/UnityCLI.exe'
function Test-GmEditorIdle {
    $result = & $cli --project $project --format json run status | ConvertFrom-Json
    if ($LASTEXITCODE -ne 0 -or !$result.ok -or $result.data.isPlaying -ne $false -or
        $result.data.isPlayingOrWillChangePlaymode -ne $false) {
        throw '未写入文件。请在 Unity 打开此工程且已停止播放时接入 GM。'
    }
}

Test-GmEditorIdle
if ($PSCmdlet.ShouldProcess($project, '安装 Rpg3x/GM')) {
    foreach ($path in $writes.Keys) {
        [IO.File]::WriteAllBytes($path, $writes[$path])
    }
    Write-Output 'GM 已写入。Unity 导入和编译通过后可打开 Rpg3x → GM。'
}
