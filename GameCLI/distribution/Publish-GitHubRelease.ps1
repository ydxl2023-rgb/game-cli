#Requires -Version 7.0
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Assets,[switch]$Publish)
$ErrorActionPreference='Stop'
$directory=(Resolve-Path -LiteralPath $Assets).Path
$manifest=Get-Content -LiteralPath (Join-Path $directory 'online-release.json') -Raw | ConvertFrom-Json
if($manifest.format -ne 'gamecli-online/1' -or $manifest.repository -notmatch '^[a-zA-Z0-9_.-]+/[a-zA-Z0-9_.-]+$' -or $manifest.sourceCommit -notmatch '^[a-f0-9]{40}$'){throw 'Invalid online release manifest'}
foreach($part in $manifest.components){
    if($part.name -notin @('application.zip','runtime.zip','tools.zip','unity.zip','library.zip')){throw 'Invalid component'}
    $path=Join-Path $directory $part.name
    if((Get-Item -LiteralPath $path).Length -ne $part.size -or (Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant() -ne $part.sha256){throw "Invalid archive: $($part.name)"}
}
if(!$Publish){Write-Host "预检通过。使用 -Publish 发布 $($manifest.version)，已有同名 Release 拒绝覆盖。";return}
$token=$env:GH_TOKEN
if(!$token){
    $env:GIT_TERMINAL_PROMPT='0'
    $lines="protocol=https`nhost=github.com`n`n" | git credential fill 2>$null
    if($LASTEXITCODE -ne 0){throw 'GitHub credential unavailable'}
    foreach($line in $lines){if($line.StartsWith('password=')){$token=$line.Substring(9)}}
}
if(!$token){throw '请使用有仓库发布权限的 Git 凭据或 GH_TOKEN。'}
$headers=@{'User-Agent'='GameCLI-release';Authorization=('Bearer '+$token);Accept='application/vnd.github+json';'X-GitHub-Api-Version'='2022-11-28'}
$api="https://api.github.com/repos/$($manifest.repository)"
try{$existing=Invoke-RestMethod "$api/releases/tags/$($manifest.version)" -Headers $headers;throw '同名 Release 已存在，拒绝覆盖。'}catch{if($_.Exception.Response.StatusCode.value__ -ne 404){throw}}
$body=@{tag_name=$manifest.version;target_commitish=$manifest.sourceCommit;name="GameCLI $($manifest.version) 在线安装";draft=$true;prerelease=$false;body="通过仓库 Install-GitHub.ps1 在线安装。自动下载、SHA-256 校验、独立数据库导入。包含固定模板/历史/资源快照，不包含生产项目或凭据。安装说明见仓库 README。Unity/Codex 需接收方登录和运行验收。"}|ConvertTo-Json
$release=Invoke-RestMethod "$api/releases" -Headers $headers -Method Post -ContentType application/json -Body $body
# Keep a draft on upload failure; never publish an incomplete set of components.
foreach($name in @('online-release.json')+@($manifest.components.name)){
    $type=if($name.EndsWith('.zip')){'application/zip'}else{'application/json'}
    $url="https://uploads.github.com/repos/$($manifest.repository)/releases/$($release.id)/assets?name=$name"
    $asset=Invoke-RestMethod $url -Headers $headers -Method Post -ContentType $type -InFile (Join-Path $directory $name) -TimeoutSec 1200
    if($asset.state -ne 'uploaded'){throw "Upload incomplete: $name"}
    Write-Host "Uploaded $name"
}
$check=Invoke-RestMethod "$api/releases/$($release.id)" -Headers $headers
if($check.assets.Count -ne 6){throw 'Release component count mismatch'}
$published=Invoke-RestMethod "$api/releases/$($release.id)" -Headers $headers -Method Patch -ContentType application/json -Body '{"draft":false}'
Write-Host "Published $($published.html_url)"
