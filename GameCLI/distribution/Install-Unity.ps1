#Requires -Version 7.0
param([Parameter(Mandatory)][string]$UnityProject)
$ErrorActionPreference='Stop'
$project=(Resolve-Path -LiteralPath $UnityProject).Path
& (Join-Path $PSScriptRoot 'runtime/node.exe') (Join-Path $PSScriptRoot 'check-files.mjs') $PSScriptRoot
if($LASTEXITCODE -ne 0){throw '发行包完整性检查失败。'}
if(!(Test-Path -LiteralPath (Join-Path $project 'Assets'))){throw '目标不是 Unity 工程。'}
$version=Get-Content -LiteralPath (Join-Path $project 'ProjectSettings/ProjectVersion.txt') -Raw
if($version -notmatch 'm_EditorVersion: 2022\.3\.62f2\b'){throw '版本不匹配：此发行快照要求 Unity 2022.3.62f2，不自动升级工程。'}
if(Test-Path -LiteralPath (Join-Path $project 'Temp/UnityLockfile')){throw '请先关闭目标 Unity 编辑器，再安装包。'}
$manifestPath=Join-Path $project 'Packages/manifest.json'
$manifest=Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json -AsHashtable
$registry=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'unity-registry.json') -Raw | ConvertFrom-Json -AsHashtable
foreach($key in $registry.Keys){
  if($manifest.dependencies.ContainsKey($key) -and $manifest.dependencies[$key] -ne $registry[$key]){throw "已有不同 Unity 包版本，拒绝覆盖: $key"}
  $manifest.dependencies[$key]=$registry[$key]
}
$operations=@()
foreach($dir in Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'unity') -Directory){
  $metadata=Get-Content -LiteralPath (Join-Path $dir.FullName 'package.json') -Raw | ConvertFrom-Json
  $value='file:../LocalPackages/'+$dir.Name
  if($manifest.dependencies.ContainsKey($metadata.name) -and $manifest.dependencies[$metadata.name] -ne $value){throw "已有不同包来源，拒绝覆盖: $($metadata.name)"}
  $operations+=@{Source=$dir.FullName;Target=(Join-Path $project ('LocalPackages/'+$dir.Name));Name=$metadata.name;Value=$value}
}
$operations+=@{Source=(Join-Path $PSScriptRoot 'unity-importer');Target=(Join-Path $project 'Assets/Editor/GameCLI')}
$operations+=@{Source=(Join-Path $PSScriptRoot 'tools/legacy-unity-cli');Target=(Join-Path $project 'Library/UnityCLI')}
$operations+=@{Source=(Join-Path $PSScriptRoot 'unity-assets');Target=(Join-Path $project 'Assets')}
# Preflight every collision before writing anything. Identical reruns are allowed.
foreach($op in $operations){
  foreach($file in Get-ChildItem -LiteralPath $op.Source -File -Recurse){
    $target=Join-Path $op.Target ([IO.Path]::GetRelativePath($op.Source,$file.FullName))
    if((Test-Path -LiteralPath $target) -and (Get-FileHash -LiteralPath $file.FullName).Hash -ne (Get-FileHash -LiteralPath $target).Hash){throw "目标有不同文件，拒绝覆盖: $target"}
  }
}
$backup=$manifestPath+'.before-gamecli-'+(Get-Date -Format yyyyMMddHHmmss)
Copy-Item -LiteralPath $manifestPath -Destination $backup
foreach($op in $operations){
  New-Item -ItemType Directory -Path $op.Target -Force | Out-Null
  Copy-Item -Path (Join-Path $op.Source '*') -Destination $op.Target -Recurse -Force
  if($op.Name){$manifest.dependencies[$op.Name]=$op.Value}
}
$manifest | ConvertTo-Json -Depth 40 | Set-Content -LiteralPath $manifestPath -Encoding utf8NoBOM
Write-Host '框架、桥接和导入器已安装。未复制项目身份、业务代码或场景。打开 Unity 后须完成编译及 Play 验收，并在 UIStudio 绑定本机工程。'
