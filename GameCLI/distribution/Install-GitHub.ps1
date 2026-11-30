#Requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Destination,
    [Parameter(Mandatory)][string]$DatabaseConfig,
    [string]$Version='v0.1.0-20261130',
    [string]$Repository='ydxl2023-rgb/game-cli',
    [switch]$RegisterCodex
)
$ErrorActionPreference='Stop'
if(!$IsWindows -or [Runtime.InteropServices.RuntimeInformation]::OSArchitecture -ne 'X64'){throw '当前在线安装支持 Windows x64。'}
if($Repository -notmatch '^[a-zA-Z0-9_.-]+/[a-zA-Z0-9_.-]+$' -or $Version -notmatch '^[a-zA-Z0-9][a-zA-Z0-9_.-]{0,79}$'){throw '无效 GitHub 仓库或版本。'}
$target=[IO.Path]::GetFullPath($Destination)
$config=(Resolve-Path -LiteralPath $DatabaseConfig).Path
if(Test-Path -LiteralPath $target){throw '目标目录已存在。请选择新的目录，已有安装不会被覆盖。'}
$dotnet=Get-Command dotnet -ErrorAction Stop
if(!((& $dotnet.Source --list-runtimes) -match '^Microsoft.NETCore.App 8\.')){throw '请先安装 .NET 8 Runtime。'}
if(!((& $dotnet.Source --list-sdks) -match '^(8|9|10)\.')){throw '请先安装 .NET SDK 8 或更新版本。'}
$parent=Split-Path -Parent $target
New-Item -ItemType Directory -Path $parent -Force | Out-Null
$stage=Join-Path $parent ('.gamecli-download-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage | Out-Null
$content=Join-Path $stage 'content'
New-Item -ItemType Directory -Path $content | Out-Null
$base="https://github.com/$Repository/releases/download/$Version"
$headers=@{'User-Agent'='GameCLI-Online-Installer'}
Write-Host "从 GitHub 安装 $Repository / $Version"
try{
    $manifest=Invoke-RestMethod -Uri "$base/online-release.json" -Headers $headers -TimeoutSec 60
    if($manifest.format -ne 'gamecli-online/1' -or $manifest.version -ne $Version -or $manifest.repository -ne $Repository -or $manifest.platform -ne 'win32-x64'){throw '在线发行清单不匹配。'}
    $names=@('application.zip','runtime.zip','tools.zip','unity.zip','library.zip')
    if($manifest.components.Count -ne $names.Count){throw '发行组件数量不匹配。'}
    $seen=[Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach($part in $manifest.components){
        if($part.name -notin $names -or !$seen.Add($part.name) -or $part.sha256 -notmatch '^[a-f0-9]{64}$' -or $part.size -le 0){throw '发行组件格式错误。'}
        $archive=Join-Path $stage $part.name
        Write-Host "下载 $($part.name)..."
        Invoke-WebRequest -Uri "$base/$($part.name)" -Headers $headers -OutFile $archive -TimeoutSec 900
        if((Get-Item -LiteralPath $archive).Length -ne $part.size -or (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant() -ne $part.sha256){throw "下载校验失败: $($part.name)"}
        $zip=[IO.Compression.ZipFile]::OpenRead($archive)
        try{
            foreach($entry in $zip.Entries){
                $path=[IO.Path]::GetFullPath((Join-Path $content $entry.FullName))
                if(!$path.StartsWith($content+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase) -or $entry.FullName.Contains(':') -or (($entry.ExternalAttributes -shr 16) -band 0xF000) -eq 0xA000){throw '压缩包包含非法路径。'}
            }
        }finally{$zip.Dispose()}
        [IO.Compression.ZipFile]::ExtractToDirectory($archive,$content,$false)
    }
    # Verify every installed file before running any release setup code.
    & (Join-Path $content 'runtime/node.exe') (Join-Path $content 'check-files.mjs') $content
    if($LASTEXITCODE -ne 0){throw '在线发行文件校验失败。'}
    if(Test-Path -LiteralPath $target){throw '安装期间目标目录被创建，拒绝覆盖。'}
    # Both paths are resolved and constrained to the intended installation parent.
    if(!([IO.Path]::GetFullPath($content)).StartsWith($stage+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw '暂存路径无效。'}
    Move-Item -LiteralPath $content -Destination $target
    $parameters=@{DatabaseConfig=$config}
    if($RegisterCodex){$parameters.RegisterCodex=$true}
    & (Join-Path $target 'Install.ps1') @parameters
    if($LASTEXITCODE -ne 0){throw '安装初始化失败。'}
    Write-Host "GitHub 在线安装完成：$target"
    Write-Host "启动：pwsh.exe -File `"$target\Start.ps1`""
}catch{
    Write-Warning "安装未完成。诊断下载保留在 $stage；若目录已移动到 $target，可修正数据库配置后运行其中的 Install.ps1 重试。"
    throw
}
# Leave downloaded files available for diagnostics; no automatic recursive deletion.
