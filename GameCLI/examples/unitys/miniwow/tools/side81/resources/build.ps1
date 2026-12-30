param(
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Mode,
    [int]$EditorId,
    [ValidatePattern('^[0-9a-f]{32}$')][string]$Cleanup
)
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot/../../.."
try {
    $client=(Resolve-Path client).Path
    $work="$client/Library/GameCLI/Side81"
    $cli="$client/Library/UnityCLI/UnityCLI.exe"
    $asset='Assets/Editor/SideBundleCheck.cs'
    $target="$client/$asset"
    $source="$work/SideBundleCheck.cs"
    $request="$work/bundle.request"
    if (!$EditorId) {
        $editors=@(Get-Process Unity | Where-Object {$_.MainWindowTitle -like 'client - App - Android*'})
        if ($editors.Count -ne 1) { throw 'Specify the isolated Android Editor PID explicitly' }
        $EditorId=$editors[0].Id
    }
    $process=Get-CimInstance Win32_Process -Filter "ProcessId=$EditorId"
    if ($process.Name -ne 'Unity.exe' -or !$process.CommandLine.Contains($client)) { throw 'Unexpected Editor' }
    if (!(Test-Path -LiteralPath "$work/isolated-closeout-$Mode" -PathType Container)) { throw 'Missing isolated save' }
    $status=& $cli --project $client --format json run status | ConvertFrom-Json
    if (!$status.ok -or $status.data.isPlayingOrWillChangePlaymode) { throw 'Stop Play before building' }
    if (Test-Path -LiteralPath $request) { throw 'Pending build request' }
    if ($Cleanup) {
        $dir="$work/bundle-check-$Cleanup"
        $info=Get-Content "$dir/owner.json" -Raw | ConvertFrom-Json
        if ($info.mode -ne $Mode -or $info.pid -ne $EditorId -or $info.asset -ne $target -or
            (!(Test-Path "$dir/result.json") -and !(Test-Path "$dir/error.txt")) -or
            $info.hash -ne (Get-FileHash -LiteralPath $target).Hash -or
            (git ls-files -- "client/$asset" "client/$asset.meta")) { throw 'Unverified temporary probe' }
        foreach($file in $target,"$target.meta") {
            if ((Get-Item -LiteralPath $file).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Link' }
        }
        $reply=& $cli --project $client --format json asset delete --src $asset | ConvertFrom-Json
        if (!$reply.ok -or (Test-Path $target) -or (Test-Path "$target.meta")) { throw 'Check probe cleanup' }
        return
    }
    if ((Get-PSDrive -Name D).Free -lt 50GB) { throw 'Inspect project output before building' }
    if ((Test-Path $target) -or (Test-Path "$target.meta")) { throw 'Temporary probe path already exists' }
    $id=[guid]::NewGuid().ToString('N')
    $dir=New-Item -ItemType Directory -Path "$work/bundle-check-$id"
    $info=@{mode=$Mode;pid=$EditorId;hash=(Get-FileHash $source).Hash;asset=$target;id=$id;directory=$dir.FullName}
    $info | ConvertTo-Json | Set-Content "$dir/owner.json"
    $info | ConvertTo-Json
    [IO.File]::Copy($source,$target,$false)
    & $cli --project $client --format json asset refresh | Set-Content "$dir/refresh.json"
    if ($LASTEXITCODE) { throw 'Check refresh response before submitting' }
    @($EditorId,$Mode,$id) | Set-Content "$dir/pending.request" -Encoding utf8NoBOM
    Move-Item -LiteralPath "$dir/pending.request" -Destination $request
    "Check $dir/result.json or error.txt, then run python -B tools/side81/resources/audit.py $id"
    "After completion run & ./tools/side81/resources/build.ps1 -Mode $Mode -Cleanup $id"
} finally {
    Pop-Location
}
