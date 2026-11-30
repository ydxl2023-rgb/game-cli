#Requires -Version 7.0
[CmdletBinding()]
param([Parameter(Mandatory)][string]$DatabaseConfig, [switch]$RegisterCodex)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$node=Join-Path $root 'runtime/node.exe'
$studio=Join-Path $root 'GameCLI/integrations/codex'
& $node (Join-Path $root 'check-files.mjs') $root
if($LASTEXITCODE -ne 0){throw '发行包完整性检查失败。'}
$dotnet=Get-Command dotnet -ErrorAction Stop
$sdks=& $dotnet.Source --list-sdks
if($LASTEXITCODE -ne 0 -or !($sdks -match '^(8|9|10)\.')){throw '请先安装 .NET SDK 8 或更新版本。'}
$runtimes=& $dotnet.Source --list-runtimes
if(!($runtimes -match '^Microsoft.NETCore.App 8\.')){throw '请先安装 .NET 8 Runtime。'}
$config=(Resolve-Path -LiteralPath $DatabaseConfig).Path
$target=Join-Path $studio '.env.database'
if(Test-Path -LiteralPath $target){
  if((Get-FileHash -LiteralPath $target).Hash -ne (Get-FileHash -LiteralPath $config).Hash){throw '已存在不同的数据库配置，拒绝覆盖。'}
}else{Copy-Item -LiteralPath $config -Destination $target}
# Prevent inherited source-machine credentials from overriding the explicit target configuration.
foreach($key in @('PGHOST','PGPORT','PGDATABASE','PGUSER','PGPASSWORD','SSH_HOST','SSH_PORT','SSH_USER','SSH_PASSWORD','SSH_HOST_SHA256')){Remove-Item -LiteralPath "Env:$key" -ErrorAction SilentlyContinue}
& $node (Join-Path $studio 'scripts/distribution-db.mjs') import (Join-Path $root 'library') local
if($LASTEXITCODE -ne 0){throw '数据库安装失败；已有业务库不会被覆盖。'}
& $node (Join-Path $studio 'scripts/distribution-db.mjs') verify (Join-Path $root 'library')
if($LASTEXITCODE -ne 0){throw '数据库与标准模板快照校验不一致。'}
$env:PATH=(Join-Path $root 'runtime')+';'+$env:PATH
if($RegisterCodex){
  $codex=Get-Command codex -ErrorAction Stop
  & $codex.Source mcp add gamecli-ui-studio -- $node (Join-Path $root 'run-mcp.mjs')
  if($LASTEXITCODE -ne 0){throw 'Codex MCP 注册失败。'}
}
Write-Host '安装及模板校验通过。使用 pwsh.exe -File ./Start.ps1 启动，再运行 Verify.ps1 检查服务。'
