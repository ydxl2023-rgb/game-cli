#Requires -Version 7.0
param(
    [Parameter(Mandatory)][string]$Snapshot,
    [Parameter(Mandatory)][string]$Output,
    [Parameter(Mandatory)][string]$SourceCommit,
    [string]$Version='v0.1.0-20261130',
    [string]$Repository='ydxl2023-rgb/game-cli'
)
$ErrorActionPreference='Stop'
if($SourceCommit -notmatch '^[a-f0-9]{40}$'){throw 'SourceCommit 必须是完整 commit SHA。'}
$snapshotRoot=(Resolve-Path -LiteralPath $Snapshot).Path
$out=[IO.Path]::GetFullPath($Output)
if(Test-Path -LiteralPath $out){throw '输出目录已存在，拒绝覆盖发行内容。'}
& (Join-Path $snapshotRoot 'runtime/node.exe') (Join-Path $snapshotRoot 'check-files.mjs') $snapshotRoot
if($LASTEXITCODE -ne 0){throw '基础快照校验失败。'}
New-Item -ItemType Directory -Path $out | Out-Null
$parts=@{application=[Collections.Generic.List[string]]::new();runtime=[Collections.Generic.List[string]]::new();tools=[Collections.Generic.List[string]]::new();unity=[Collections.Generic.List[string]]::new();library=[Collections.Generic.List[string]]::new()}
$release=Get-Content -LiteralPath (Join-Path $snapshotRoot 'release.json') -Raw | ConvertFrom-Json
# Replace the old snapshot's offline instructions with the online entry point.
$readme=Join-Path $PSScriptRoot 'ONLINE.md'
$readmeEntry=$release.files | Where-Object path -eq 'README.md'
$readmeEntry.size=(Get-Item -LiteralPath $readme).Length
$readmeEntry.sha256=(Get-FileHash -LiteralPath $readme).Hash.ToLowerInvariant()
$release | Add-Member -NotePropertyName onlineSourceCommit -NotePropertyValue $SourceCommit
$release | ConvertTo-Json -Depth 15 | Set-Content -LiteralPath (Join-Path $out 'release.json') -Encoding utf8NoBOM
foreach($file in $release.files){
    $part=switch -Regex ($file.path){
        '^(runtime/|GameCLI/integrations/codex/node_modules/)' {'runtime';break}
        '^tools/' {'tools';break}
        '^unity(?:/|-)' {'unity';break}
        '^library/' {'library';break}
        default {'application'}
    }
    $parts[$part].Add($file.path)
}
$parts.application.Add('release.json')
$components=@()
foreach($name in @('application','runtime','tools','unity','library')){
    $path=Join-Path $out "$name.zip"
    $zip=[IO.Compression.ZipFile]::Open($path,[IO.Compression.ZipArchiveMode]::Create)
    try{foreach($file in $parts[$name]){
        $source=if($file -eq 'README.md'){$readme}elseif($file -eq 'release.json'){Join-Path $out 'release.json'}else{Join-Path $snapshotRoot $file}
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$source,$file,[IO.Compression.CompressionLevel]::Optimal)|Out-Null
    }}finally{$zip.Dispose()}
    $components+=@{name="$name.zip";size=(Get-Item -LiteralPath $path).Length;sha256=(Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant()}
}
@{format='gamecli-online/1';repository=$Repository;version=$Version;platform='win32-x64';sourceCommit=$SourceCommit;snapshotCommit=$release.commit;node=$release.node;unity=$release.unity;counts=$release.counts;components=$components} | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $out 'online-release.json') -Encoding utf8NoBOM
Write-Host "在线组件已生成：$out"
