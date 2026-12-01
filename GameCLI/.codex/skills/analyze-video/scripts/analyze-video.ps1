#Requires -Version 5.1
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('scan', 'inspect', 'frame')]
    [string]$Action,

    [Parameter(Mandatory = $true)]
    [string]$Video,

    [ValidateSet('general', 'ui-motion')]
    [string]$Mode = 'general',

    [ValidateSet('quick', 'deep')]
    [string]$Depth = 'quick',

    [string]$ProjectRoot = (Get-Location).Path,
    [string]$OutputDir,
    [string]$FfmpegDir,
    [double]$StartSeconds = -1,
    [double]$EndSeconds = -1,
    [double]$TimestampSeconds = -1,
    [string]$FrameReason,
    [switch]$Refresh
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:AtlasVersion = '3'
$script:QuickAtlasLimit = 8
$script:QuickFullFrameLimit = 2

function Resolve-ActiveProjectRoot {
    param([string]$Path)

    $resolved = [System.IO.Path]::GetFullPath($Path)
    if (-not (Test-Path -LiteralPath $resolved -PathType Container)) {
        throw "Project root does not exist: $resolved"
    }

    try {
        $gitRoot = & git -C $resolved rev-parse --show-toplevel 2>$null
        if ($LASTEXITCODE -eq 0 -and $gitRoot) {
            return [System.IO.Path]::GetFullPath(($gitRoot | Select-Object -First 1))
        }
    }
    catch {
        # Git is optional.
    }

    return $resolved
}

function Initialize-BundledFfmpegTools {
    param([string]$Directory)

    # Windows PowerShell 5.1 does not load the ZIP framework assembly automatically.
    Add-Type -AssemblyName System.IO.Compression.FileSystem

    foreach ($name in 'ffmpeg', 'ffprobe') {
        $executable = Join-Path $Directory "$name.exe"
        if (Test-Path -LiteralPath $executable -PathType Leaf) {
            continue
        }
        $archivePath = Join-Path $Directory "$name.zip"
        if (-not (Test-Path -LiteralPath $archivePath -PathType Leaf)) {
            continue
        }

        $archive = [System.IO.Compression.ZipFile]::OpenRead($archivePath)
        $temporaryPath = Join-Path $Directory ('.' + $name + '-' + [Guid]::NewGuid().ToString('N') + '.tmp')
        try {
            $entry = $archive.GetEntry("$name.exe")
            if (-not $entry) {
                throw "Bundled archive does not contain $name.exe: $archivePath"
            }
            # Publish only a complete executable; never unpack unrelated archive entries.
            [System.IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $temporaryPath, $false)
            [System.IO.File]::Move($temporaryPath, $executable)
        }
        finally {
            $archive.Dispose()
            if (Test-Path -LiteralPath $temporaryPath -PathType Leaf) {
                Remove-Item -LiteralPath $temporaryPath
            }
        }
    }
}

function Resolve-FfmpegTools {
    param(
        [string]$ExplicitDirectory,
        [string]$BundledDirectory,
        [string]$Root
    )

    $directories = [System.Collections.Generic.List[string]]::new()
    if ($ExplicitDirectory) {
        $directories.Add($ExplicitDirectory)
    }
    if ($BundledDirectory) {
        $directories.Add($BundledDirectory)
    }
    if ($env:FFMPEG_HOME) {
        $directories.Add($env:FFMPEG_HOME)
        $directories.Add((Join-Path $env:FFMPEG_HOME 'bin'))
    }
    $directories.Add((Join-Path $Root 'work\ffmpeg-master-latest-win64-gpl\bin'))

    foreach ($directory in $directories) {
        $fullDirectory = [System.IO.Path]::GetFullPath($directory)
        if ($BundledDirectory -and $fullDirectory -eq [System.IO.Path]::GetFullPath($BundledDirectory)) {
            Initialize-BundledFfmpegTools -Directory $fullDirectory
        }
        $ffmpeg = Join-Path $fullDirectory 'ffmpeg.exe'
        $ffprobe = Join-Path $fullDirectory 'ffprobe.exe'
        if ((Test-Path -LiteralPath $ffmpeg -PathType Leaf) -and
            (Test-Path -LiteralPath $ffprobe -PathType Leaf)) {
            return [pscustomobject]@{
                ffmpeg = $ffmpeg
                ffprobe = $ffprobe
                source = $fullDirectory
            }
        }
    }

    $ffmpegCommand = Get-Command ffmpeg.exe -ErrorAction SilentlyContinue
    $ffprobeCommand = Get-Command ffprobe.exe -ErrorAction SilentlyContinue
    if ($ffmpegCommand -and $ffprobeCommand) {
        return [pscustomobject]@{
            ffmpeg = $ffmpegCommand.Source
            ffprobe = $ffprobeCommand.Source
            source = 'PATH'
        }
    }

    throw 'FFmpeg was not found. Restore bin/ffmpeg.zip and bin/ffprobe.zip for automatic extraction, pass -FfmpegDir, set FFMPEG_HOME, place FFmpeg under the project work directory, or add it to PATH.'
}

function Convert-ToPositiveDouble {
    param([object]$Value)

    if ($null -eq $Value) {
        return 0.0
    }

    $parsed = 0.0
    $valid = [double]::TryParse(
        [string]$Value,
        [Globalization.NumberStyles]::Float,
        [Globalization.CultureInfo]::InvariantCulture,
        [ref]$parsed
    )
    if (-not $valid -or $parsed -le 0) {
        return 0.0
    }
    return $parsed
}

function Convert-FrameRate {
    param([string]$Value)

    if (-not $Value) {
        return 0.0
    }
    if ($Value -match '^([0-9]+(?:\.[0-9]+)?)/([0-9]+(?:\.[0-9]+)?)$') {
        $denominator = [double]$Matches[2]
        if ($denominator -eq 0) {
            return 0.0
        }
        return [double]$Matches[1] / $denominator
    }
    return [double]$Value
}

function Format-VideoTimestamp {
    param([double]$Seconds)

    $milliseconds = [long][Math]::Round($Seconds * 1000)
    $hours = [Math]::Floor($milliseconds / 3600000)
    $remaining = $milliseconds % 3600000
    $minutes = [Math]::Floor($remaining / 60000)
    $remaining = $remaining % 60000
    $wholeSeconds = [Math]::Floor($remaining / 1000)
    $millisecondPart = $remaining % 1000
    return '{0:00}:{1:00}:{2:00}.{3:000}' -f $hours, $minutes, $wholeSeconds, $millisecondPart
}

function Write-Utf8Lines {
    param(
        [string]$Path,
        [string[]]$Lines
    )

    [System.IO.File]::WriteAllLines($Path, $Lines, [System.Text.UTF8Encoding]::new($false))
}

function Invoke-Ffmpeg {
    param(
        [string]$Executable,
        [string[]]$Arguments,
        [string]$Description
    )

    & $Executable @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "FFmpeg failed while $Description (exit code $LASTEXITCODE)."
    }
}

function Get-CandidateIntervals {
    param(
        [double[]]$Times,
        [double]$Duration
    )

    if (-not $Times -or $Times.Count -eq 0) {
        return @()
    }

    $sorted = @($Times | Sort-Object -Unique)
    $groups = [System.Collections.Generic.List[object]]::new()
    $groupStart = $sorted[0]
    $groupEnd = $sorted[0]

    foreach ($time in $sorted | Select-Object -Skip 1) {
        if (($time - $groupEnd) -le 0.35) {
            $groupEnd = $time
            continue
        }
        $groups.Add([pscustomobject]@{ start = $groupStart; end = $groupEnd })
        $groupStart = $time
        $groupEnd = $time
    }
    $groups.Add([pscustomobject]@{ start = $groupStart; end = $groupEnd })

    return @($groups | ForEach-Object {
        $start = [Math]::Max(0.0, [double]$_.start - 0.20)
        $end = [Math]::Min($Duration, [double]$_.end + 0.30)
        [pscustomobject]@{
            start_seconds = [Math]::Round($start, 3)
            end_seconds = [Math]::Round($end, 3)
            duration_seconds = [Math]::Round($end - $start, 3)
        }
    })
}

function New-MixedTimelineSamples {
    param(
        [double]$Start,
        [double]$End,
        [double]$FrameRate,
        [object[]]$ChangeEvents
    )

    $samples = [System.Collections.Generic.List[object]]::new()
    $uniformCount = 12
    $lastTimestamp = [Math]::Max($Start, $End - (2.0 / $FrameRate))
    for ($index = 0; $index -lt $uniformCount; $index++) {
        $fraction = if ($uniformCount -eq 1) { 0.5 } else { $index / [double]($uniformCount - 1) }
        $samples.Add([pscustomobject]@{
            timestamp = $Start + (($lastTimestamp - $Start) * $fraction)
            source = '均匀采样'
        })
    }

    $pageChangeEvents = @($ChangeEvents |
        Where-Object { $_.timestamp -ge $Start -and $_.timestamp -le $End } |
        Sort-Object @{ Expression = 'score'; Descending = $true },
            @{ Expression = 'timestamp'; Descending = $false } |
        Select-Object -First 12)
    foreach ($event in $pageChangeEvents) {
        $time = [double]$event.timestamp
        $score = [double]$event.score
        $scoreText = $score.ToString('0.000000', [Globalization.CultureInfo]::InvariantCulture)
        $existing = $samples | Where-Object { [Math]::Abs($_.timestamp - $time) -le 0.05 } | Select-Object -First 1
        if ($existing) {
            $existing.source = "均匀采样+变化峰值(score=$scoreText)"
        }
        else {
            $samples.Add([pscustomobject]@{
                timestamp = [double]$time
                source = "变化峰值(score=$scoreText)"
            })
        }
    }

    return @($samples | Sort-Object timestamp | Select-Object -First 24)
}

function New-UniformSamples {
    param(
        [double]$Start,
        [double]$End,
        [double]$FrameRate,
        [int]$Limit
    )

    $duration = $End - $Start
    $availableFrames = [Math]::Max(1, [Math]::Ceiling($duration * [Math]::Min(30.0, $FrameRate)))
    $count = [Math]::Min($Limit, $availableFrames)
    $lastOffset = [Math]::Max(0.0, $duration - (1.0 / $FrameRate))
    $samples = for ($index = 0; $index -lt $count; $index++) {
        $fraction = if ($count -eq 1) { 0.5 } else { $index / [double]($count - 1) }
        [pscustomobject]@{
            timestamp = $Start + ($lastOffset * $fraction)
            source = '区间采样'
        }
    }
    return @($samples)
}

function Get-FittedDimensions {
    param(
        [int]$SourceWidth,
        [int]$SourceHeight,
        [int]$TargetWidth,
        [int]$TargetHeight
    )

    $ratio = [Math]::Min($TargetWidth / [double]$SourceWidth, $TargetHeight / [double]$SourceHeight)
    $width = [Math]::Max(2, 2 * [Math]::Floor(($SourceWidth * $ratio) / 2))
    $height = [Math]::Max(2, 2 * [Math]::Floor(($SourceHeight * $ratio) / 2))
    return @([int]$width, [int]$height)
}

function New-Atlas {
    param(
        [string]$Ffmpeg,
        [string]$VideoPath,
        [int]$SourceWidth,
        [int]$SourceHeight,
        [object[]]$Samples,
        [string]$ImagePath,
        [string]$IndexPath,
        [int]$Columns,
        [int]$Rows,
        [int]$TileWidth,
        [int]$FrameHeight,
        [string]$AtlasType,
        [double]$RangeStart,
        [double]$RangeEnd
    )

    if ($Samples.Count -eq 0) {
        throw 'Cannot create an atlas without samples.'
    }

    $fontPath = @(
        'C:\Windows\Fonts\consola.ttf',
        'C:\Windows\Fonts\arial.ttf'
    ) | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
    if (-not $fontPath) {
        throw 'A Windows font required for atlas numbering was not found.'
    }
    $escapedFontPath = ($fontPath -replace '\\', '/') -replace ':', '\:'
    $tileHeight = $FrameHeight + 28
    $fitted = Get-FittedDimensions -SourceWidth $SourceWidth -SourceHeight $SourceHeight -TargetWidth $TileWidth -TargetHeight $FrameHeight
    $outputDirectory = Split-Path $ImagePath -Parent
    New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null
    $temporaryDirectory = Join-Path $outputDirectory ('._atlas-' + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $temporaryDirectory | Out-Null

    try {
        $indexLines = [System.Collections.Generic.List[string]]::new()
        $indexLines.Add("聚合图：$(Split-Path $ImagePath -Leaf)")
        $indexLines.Add("类型：$AtlasType")
        $indexLines.Add("区间：$(Format-VideoTimestamp $RangeStart) - $(Format-VideoTimestamp $RangeEnd)")
        $indexLines.Add("布局：$Columns 列 x $Rows 行")
        $indexLines.Add('顺序：从左到右、从上到下')
        $indexLines.Add('')

        for ($index = 0; $index -lt $Samples.Count; $index++) {
            $number = $index + 1
            $label = '#{0:D2}' -f $number
            $timestamp = [double]$Samples[$index].timestamp
            $tilePath = Join-Path $temporaryDirectory ('tile-{0:D3}.png' -f $number)
            $filter = "scale=$($fitted[0]):$($fitted[1]),pad=$TileWidth`:$FrameHeight`:(ow-iw)/2`:(oh-ih)/2:color=black,pad=$TileWidth`:$tileHeight`:0:0:color=black,drawtext=fontfile='$escapedFontPath':text='$label':fontcolor=white:fontsize=18:x=8:y=$($FrameHeight + 4)"
            Invoke-Ffmpeg -Executable $Ffmpeg -Description "extracting atlas tile $label" -Arguments @(
                '-hide_banner', '-loglevel', 'error', '-y', '-ss',
                $timestamp.ToString('0.########', [Globalization.CultureInfo]::InvariantCulture),
                '-i', $VideoPath, '-an', '-frames:v', '1', '-vf', $filter, $tilePath
            )
            if (-not (Test-Path -LiteralPath $tilePath -PathType Leaf)) {
                throw "FFmpeg did not produce atlas tile $label at $(Format-VideoTimestamp $timestamp)."
            }
            $indexLines.Add("$label`t$(Format-VideoTimestamp $timestamp)`t$($Samples[$index].source)")
        }

        $tilePattern = Join-Path $temporaryDirectory 'tile-%03d.png'
        $tileFilter = "tile=$Columns`x$Rows`:padding=2:margin=2,format=yuvj420p"
        Invoke-Ffmpeg -Executable $Ffmpeg -Description 'assembling the atlas' -Arguments @(
            '-hide_banner', '-loglevel', 'error', '-y', '-framerate', '1', '-start_number', '1',
            '-i', $tilePattern, '-vf', $tileFilter, '-frames:v', '1', '-q:v', '2', $ImagePath
        )
        Write-Utf8Lines -Path $IndexPath -Lines $indexLines
    }
    finally {
        if (Test-Path -LiteralPath $temporaryDirectory -PathType Container) {
            Get-ChildItem -LiteralPath $temporaryDirectory -File -ErrorAction SilentlyContinue | Remove-Item
            Remove-Item -LiteralPath $temporaryDirectory
        }
    }

    return [pscustomobject]@{
        image = $ImagePath
        index = $IndexPath
        frame_count = $Samples.Count
        start_seconds = [Math]::Round($RangeStart, 3)
        end_seconds = [Math]::Round($RangeEnd, 3)
    }
}

function Clear-ManagedQuickFiles {
    param([string]$Directory)

    if (-not (Test-Path -LiteralPath $Directory -PathType Container)) {
        return
    }
    Get-ChildItem -LiteralPath $Directory -File -ErrorAction SilentlyContinue |
        Where-Object {
            $_.Name -match '^(timeline-atlas-|event-atlas-|full-frame-)' -or $_.Name -eq 'cache.txt'
        } |
        Remove-Item
}

function Clear-ManagedQuickDetails {
    param([string]$Directory)

    Get-ChildItem -LiteralPath $Directory -File -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -match '^(event-atlas-|full-frame-)' } |
        Remove-Item
}

function Get-CacheSignature {
    param(
        [System.IO.FileInfo]$VideoFile,
        [string]$AnalysisMode
    )

    return "$($VideoFile.FullName)|$($VideoFile.Length)|$($VideoFile.LastWriteTimeUtc.Ticks)|$AnalysisMode|atlas-$script:AtlasVersion"
}

function Read-ScanCache {
    param(
        [string]$Path,
        [string]$ExpectedSignature
    )

    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        return $null
    }
    $lines = Get-Content -LiteralPath $Path -Encoding UTF8
    if (-not $lines -or $lines[0] -ne "signature=$ExpectedSignature") {
        return $null
    }

    $candidates = [System.Collections.Generic.List[object]]::new()
    $atlases = [System.Collections.Generic.List[object]]::new()
    foreach ($line in $lines | Select-Object -Skip 1) {
        if ($line -like 'candidate=*') {
            $parts = $line.Substring(10).Split('|')
            $candidates.Add([pscustomobject]@{
                start_seconds = [double]::Parse($parts[0], [Globalization.CultureInfo]::InvariantCulture)
                end_seconds = [double]::Parse($parts[1], [Globalization.CultureInfo]::InvariantCulture)
                duration_seconds = [double]::Parse($parts[2], [Globalization.CultureInfo]::InvariantCulture)
            })
        }
        elseif ($line -like 'timeline=*') {
            $parts = $line.Substring(9).Split('|')
            if ($parts.Count -ne 5 -or
                -not (Test-Path -LiteralPath $parts[0] -PathType Leaf) -or
                -not (Test-Path -LiteralPath $parts[1] -PathType Leaf)) {
                return $null
            }
            $atlases.Add([pscustomobject]@{
                image = $parts[0]
                index = $parts[1]
                frame_count = [int]$parts[2]
                start_seconds = [double]::Parse($parts[3], [Globalization.CultureInfo]::InvariantCulture)
                end_seconds = [double]::Parse($parts[4], [Globalization.CultureInfo]::InvariantCulture)
            })
        }
    }
    if ($atlases.Count -eq 0) {
        return $null
    }
    return [pscustomobject]@{
        candidates = @($candidates)
        atlases = @($atlases)
    }
}

function Write-ScanCache {
    param(
        [string]$Path,
        [string]$Signature,
        [object[]]$Candidates,
        [object[]]$Atlases
    )

    $lines = [System.Collections.Generic.List[string]]::new()
    $lines.Add("signature=$Signature")
    foreach ($candidate in $Candidates) {
        $lines.Add(('candidate={0}|{1}|{2}' -f
            $candidate.start_seconds.ToString('0.###', [Globalization.CultureInfo]::InvariantCulture),
            $candidate.end_seconds.ToString('0.###', [Globalization.CultureInfo]::InvariantCulture),
            $candidate.duration_seconds.ToString('0.###', [Globalization.CultureInfo]::InvariantCulture)))
    }
    foreach ($atlas in $Atlases) {
        $lines.Add(('timeline={0}|{1}|{2}|{3}|{4}' -f
            $atlas.image,
            $atlas.index,
            $atlas.frame_count,
            $atlas.start_seconds.ToString('0.###', [Globalization.CultureInfo]::InvariantCulture),
            $atlas.end_seconds.ToString('0.###', [Globalization.CultureInfo]::InvariantCulture)))
    }
    Write-Utf8Lines -Path $Path -Lines $lines
}

$root = Resolve-ActiveProjectRoot -Path $ProjectRoot
$videoPath = (Resolve-Path -LiteralPath $Video).Path
if (-not (Test-Path -LiteralPath $videoPath -PathType Leaf)) {
    throw "Video does not exist: $Video"
}
$videoFile = Get-Item -LiteralPath $videoPath
$bundledFfmpegDirectory = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\bin'))
$tools = Resolve-FfmpegTools -ExplicitDirectory $FfmpegDir -BundledDirectory $bundledFfmpegDirectory -Root $root

$probeJson = & $tools.ffprobe -v error -select_streams 'v:0' `
    -show_entries 'stream=width,height,avg_frame_rate,r_frame_rate,codec_name,duration:format=duration' `
    -of json $videoPath
if ($LASTEXITCODE -ne 0) {
    throw "ffprobe failed for: $videoPath"
}
$probe = $probeJson | ConvertFrom-Json
$streams = @($probe.streams)
if ($streams.Count -eq 0) {
    throw "No video stream was found in: $videoPath"
}
$stream = $streams[0]
$streamDurationProperty = $stream.PSObject.Properties['duration']
$streamDuration = if ($streamDurationProperty) { Convert-ToPositiveDouble $streamDurationProperty.Value } else { 0.0 }
$formatProperty = $probe.PSObject.Properties['format']
$formatDurationProperty = if ($formatProperty -and $formatProperty.Value) {
    $formatProperty.Value.PSObject.Properties['duration']
}
else {
    $null
}
$formatDuration = if ($formatDurationProperty) { Convert-ToPositiveDouble $formatDurationProperty.Value } else { 0.0 }
$duration = if ($streamDuration -gt 0) { $streamDuration } else { $formatDuration }
$frameRate = Convert-FrameRate $stream.avg_frame_rate
if ($frameRate -le 0) {
    $frameRate = Convert-FrameRate $stream.r_frame_rate
}
if ($duration -le 0 -or $frameRate -le 0) {
    throw 'The video duration or frame rate could not be determined.'
}

$stem = [System.IO.Path]::GetFileNameWithoutExtension($videoPath)
$slug = ($stem -replace '[<>:"/\\|?*]', '-').Trim(' ', '.', '-')
if (-not $slug) {
    $slug = 'video'
}
$videoOutputRoot = Join-Path $root ".ai-debug\video-analysis\$slug"
if ($OutputDir) {
    $outputRoot = if ([System.IO.Path]::IsPathRooted($OutputDir)) {
        [System.IO.Path]::GetFullPath($OutputDir)
    }
    else {
        [System.IO.Path]::GetFullPath((Join-Path $root $OutputDir))
    }
}
elseif ($Depth -eq 'quick') {
    $outputRoot = Join-Path $videoOutputRoot 'quick'
}
else {
    $outputRoot = Join-Path $videoOutputRoot (Join-Path 'deep' (Get-Date -Format 'yyyyMMdd-HHmmss'))
}
New-Item -ItemType Directory -Force -Path $outputRoot | Out-Null

$metadata = [ordered]@{
    duration_seconds = [Math]::Round($duration, 3)
    width = [int]$stream.width
    height = [int]$stream.height
    frame_rate = [Math]::Round($frameRate, 3)
    codec = [string]$stream.codec_name
}
$signature = Get-CacheSignature -VideoFile $videoFile -AnalysisMode $Mode
$cachePath = Join-Path $outputRoot 'cache.txt'

if ($Action -eq 'scan') {
    if ($Depth -eq 'quick' -and -not $Refresh) {
        $cached = Read-ScanCache -Path $cachePath -ExpectedSignature $signature
        if ($cached) {
            Clear-ManagedQuickDetails -Directory $outputRoot
            [ordered]@{
                action = 'scan'
                depth = $Depth
                mode = $Mode
                cache_hit = $true
                video = $videoPath
                project_root = $root
                output_dir = $outputRoot
                ffmpeg_source = $tools.source
                metadata = $metadata
                timeline_atlases = @($cached.atlases)
                candidates = @($cached.candidates)
                candidate_count = @($cached.candidates).Count
                atlas_count = @($cached.atlases).Count
                image_files = @($cached.atlases | ForEach-Object image)
                index_files = @($cached.atlases | ForEach-Object index)
            } | ConvertTo-Json -Depth 7
            exit 0
        }
    }

    if ($Depth -eq 'quick') {
        Clear-ManagedQuickFiles -Directory $outputRoot
    }

    $scanRate = [Math]::Min(10.0, $frameRate)
    $scanFilter = "fps=$($scanRate.ToString('0.########', [Globalization.CultureInfo]::InvariantCulture)),select='gt(scene,0.003)',metadata=print"
    # In Windows PowerShell 5.1, redirected native stderr becomes ErrorRecords.
    # FFmpeg writes normal scan metadata there; judge success by its exit code.
    $previousErrorActionPreference = $ErrorActionPreference
    try {
        $ErrorActionPreference = 'Continue'
        $scanLines = & $tools.ffmpeg -hide_banner -loglevel info -i $videoPath -an -vf $scanFilter -f null 'NUL' 2>&1
        $scanExitCode = $LASTEXITCODE
    }
    finally {
        $ErrorActionPreference = $previousErrorActionPreference
    }
    if ($scanExitCode -ne 0) {
        throw "FFmpeg failed while scanning for visual changes (exit code $scanExitCode)."
    }
    $changeEvents = [System.Collections.Generic.List[object]]::new()
    $pendingTimestamp = $null
    foreach ($line in $scanLines) {
        $text = [string]$line
        if ($text -match 'frame:\s*[0-9]+.*pts_time:([0-9]+(?:\.[0-9]+)?)') {
            $pendingTimestamp = [double]::Parse($Matches[1], [Globalization.CultureInfo]::InvariantCulture)
            continue
        }
        if ($null -ne $pendingTimestamp -and $text -match 'lavfi\.scene_score=([0-9]+(?:\.[0-9]+)?)') {
            $changeEvents.Add([pscustomobject]@{
                timestamp = $pendingTimestamp
                score = [double]::Parse($Matches[1], [Globalization.CultureInfo]::InvariantCulture)
            })
            $pendingTimestamp = $null
        }
    }
    $changeTimes = @($changeEvents | ForEach-Object timestamp)
    $candidates = @(Get-CandidateIntervals -Times $changeTimes -Duration $duration)
    $uncappedPageCount = [Math]::Max(1, [Math]::Ceiling($duration / 30.0))
    $pageCount = if ($Depth -eq 'quick') { [Math]::Min(4, $uncappedPageCount) } else { $uncappedPageCount }
    $timelineAtlases = [System.Collections.Generic.List[object]]::new()
    for ($pageIndex = 0; $pageIndex -lt $pageCount; $pageIndex++) {
        $pageStart = $duration * $pageIndex / $pageCount
        $pageEnd = $duration * ($pageIndex + 1) / $pageCount
        $samples = @(New-MixedTimelineSamples -Start $pageStart -End $pageEnd `
            -FrameRate $metadata.frame_rate -ChangeEvents @($changeEvents))
        $imagePath = Join-Path $outputRoot ('timeline-atlas-{0:D2}.jpg' -f ($pageIndex + 1))
        $indexPath = Join-Path $outputRoot ('timeline-atlas-{0:D2}.txt' -f ($pageIndex + 1))
        $timelineAtlases.Add((New-Atlas -Ffmpeg $tools.ffmpeg -VideoPath $videoPath `
            -SourceWidth $stream.width -SourceHeight $stream.height -Samples $samples `
            -ImagePath $imagePath -IndexPath $indexPath -Columns 6 -Rows 4 `
            -TileWidth 320 -FrameHeight 180 -AtlasType '全片时间轴' `
            -RangeStart $pageStart -RangeEnd $pageEnd))
    }
    if ($Depth -eq 'quick') {
        Write-ScanCache -Path $cachePath -Signature $signature -Candidates $candidates -Atlases @($timelineAtlases)
    }

    [ordered]@{
        action = 'scan'
        depth = $Depth
        mode = $Mode
        cache_hit = $false
        video = $videoPath
        project_root = $root
        output_dir = $outputRoot
        ffmpeg_source = $tools.source
        metadata = $metadata
        timeline_atlases = @($timelineAtlases)
        candidates = $candidates
        candidate_count = $candidates.Count
        atlas_count = $timelineAtlases.Count
        image_files = @($timelineAtlases | ForEach-Object image)
        index_files = @($timelineAtlases | ForEach-Object index)
    } | ConvertTo-Json -Depth 7
    exit 0
}

if ($Action -eq 'inspect') {
    if ($StartSeconds -lt 0 -or $EndSeconds -le $StartSeconds) {
        throw 'Inspect requires -StartSeconds >= 0 and -EndSeconds greater than -StartSeconds.'
    }
    if ($StartSeconds -ge $duration -or $EndSeconds -gt $duration) {
        throw "The requested interval must stay within the video duration 0-$([Math]::Round($duration, 3)) seconds."
    }

    $startMs = [int][Math]::Round($StartSeconds * 1000)
    $endMs = [int][Math]::Round($EndSeconds * 1000)
    $imagePath = Join-Path $outputRoot ('event-atlas-{0:D7}-{1:D7}ms.jpg' -f $startMs, $endMs)
    $indexPath = Join-Path $outputRoot ('event-atlas-{0:D7}-{1:D7}ms.txt' -f $startMs, $endMs)
    $cacheSignatureMatches = $false
    if (Test-Path -LiteralPath $cachePath -PathType Leaf) {
        $firstLine = Get-Content -LiteralPath $cachePath -Encoding UTF8 -TotalCount 1
        $cacheSignatureMatches = $firstLine -eq "signature=$signature"
    }
    if (-not $Refresh -and $cacheSignatureMatches -and
        (Test-Path -LiteralPath $imagePath -PathType Leaf) -and
        (Test-Path -LiteralPath $indexPath -PathType Leaf)) {
        $frameCount = @((Get-Content -LiteralPath $indexPath -Encoding UTF8) | Where-Object { $_ -match '^#[0-9]+' }).Count
        $atlas = [pscustomobject]@{
            image = $imagePath
            index = $indexPath
            frame_count = $frameCount
            start_seconds = [Math]::Round($StartSeconds, 3)
            end_seconds = [Math]::Round($EndSeconds, 3)
        }
        [ordered]@{
            action = 'inspect'
            depth = $Depth
            mode = $Mode
            cache_hit = $true
            video = $videoPath
            output_dir = $outputRoot
            metadata = $metadata
            event_atlas = $atlas
            image_files = @($imagePath)
            index_files = @($indexPath)
            image_count = 1
        } | ConvertTo-Json -Depth 6
        exit 0
    }

    if ($Depth -eq 'quick') {
        $targetPath = [System.IO.Path]::GetFullPath($imagePath)
        $atlasCount = @(Get-ChildItem -LiteralPath $outputRoot -File -Filter '*-atlas-*.jpg' -ErrorAction SilentlyContinue |
            Where-Object { $_.FullName -ne $targetPath }).Count
        if ($atlasCount -ge $script:QuickAtlasLimit) {
            throw "Quick mode atlas limit reached: $script:QuickAtlasLimit images."
        }
    }
    $samples = @(New-UniformSamples -Start $StartSeconds -End $EndSeconds -FrameRate $frameRate -Limit 16)
    $atlas = New-Atlas -Ffmpeg $tools.ffmpeg -VideoPath $videoPath `
        -SourceWidth $stream.width -SourceHeight $stream.height -Samples $samples `
        -ImagePath $imagePath -IndexPath $indexPath -Columns 4 -Rows 4 `
        -TileWidth 480 -FrameHeight 270 -AtlasType '区间细查' `
        -RangeStart $StartSeconds -RangeEnd $EndSeconds
    [ordered]@{
        action = 'inspect'
        depth = $Depth
        mode = $Mode
        cache_hit = $false
        video = $videoPath
        output_dir = $outputRoot
        metadata = $metadata
        event_atlas = $atlas
        image_files = @($imagePath)
        index_files = @($indexPath)
        image_count = 1
    } | ConvertTo-Json -Depth 6
    exit 0
}

if ($TimestampSeconds -lt 0 -or $TimestampSeconds -ge $duration) {
    throw "Frame requires -TimestampSeconds within 0-$([Math]::Round($duration, 3)) seconds."
}
if ([string]::IsNullOrWhiteSpace($FrameReason)) {
    throw 'Frame requires -FrameReason describing the unresolved conclusion.'
}
$timestampMs = [int][Math]::Round($TimestampSeconds * 1000)
$framePath = Join-Path $outputRoot ('full-frame-{0:D9}ms.png' -f $timestampMs)
if ($Depth -eq 'quick' -and -not (Test-Path -LiteralPath $framePath -PathType Leaf)) {
    $fullFrameCount = @(Get-ChildItem -LiteralPath $outputRoot -File -Filter 'full-frame-*.png' -ErrorAction SilentlyContinue).Count
    if ($fullFrameCount -ge $script:QuickFullFrameLimit) {
        throw "Quick mode full-frame limit reached: $script:QuickFullFrameLimit images. Use deep mode for more evidence."
    }
}
if ($Refresh -or -not (Test-Path -LiteralPath $framePath -PathType Leaf)) {
    Invoke-Ffmpeg -Executable $tools.ffmpeg -Description 'extracting a full-resolution frame' -Arguments @(
        '-hide_banner', '-loglevel', 'error', '-y', '-ss',
        $TimestampSeconds.ToString('0.########', [Globalization.CultureInfo]::InvariantCulture),
        '-i', $videoPath, '-an', '-frames:v', '1', $framePath
    )
    if (-not (Test-Path -LiteralPath $framePath -PathType Leaf)) {
        throw "FFmpeg did not produce a frame at $(Format-VideoTimestamp $TimestampSeconds)."
    }
}
[ordered]@{
    action = 'frame'
    depth = $Depth
    mode = $Mode
    video = $videoPath
    output_dir = $outputRoot
    timestamp_seconds = [Math]::Round($TimestampSeconds, 3)
    reason = $FrameReason
    frame = $framePath
    image_files = @($framePath)
    image_count = 1
} | ConvertTo-Json -Depth 5
