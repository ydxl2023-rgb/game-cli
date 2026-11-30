#Requires -Version 7.0
param([int]$Port=18091)
$ErrorActionPreference='Stop'
& (Join-Path $PSScriptRoot 'runtime/node.exe') (Join-Path $PSScriptRoot 'check-files.mjs') $PSScriptRoot
if($LASTEXITCODE -ne 0){throw '文件校验失败。'}
foreach($path in @('/studio','/api/studio/templates','/api/studio/projects','/api/studio/animations')){
  $response=Invoke-WebRequest -Uri "http://127.0.0.1:$Port$path" -TimeoutSec 30
  if($response.StatusCode -ne 200){throw "服务检查失败: $path"}
  if($path -eq '/api/studio/templates'){
    $body=$response.Content | ConvertFrom-Json
    if($body.source -ne 'postgresql'){throw '当前使用内置模板，数据库未正确接入。'}
    Write-Host "数据库模板: $($body.templates.Count)"
  }
}
Write-Host '文件、页面、模板数据库、项目和标准动画接口检查通过。Unity 和 Codex 运行验收需按说明继续执行。'
