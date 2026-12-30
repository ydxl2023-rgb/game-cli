param([string]$Run)
$ErrorActionPreference='Stop'
$helper=(Resolve-Path ../../../.codex/skills/analyze-video/scripts/analyze-video.ps1).Path
$project=git rev-parse --show-toplevel
$video=(Resolve-Path "client/Library/GameCLI/Joint3740/$Run-*/capture/capture.mp4").Path
$scan=& $helper -Action scan -Depth quick -Mode ui-motion -Video $video -ProjectRoot $project|ConvertFrom-Json
$scan|ConvertTo-Json -Depth 15|Set-Content "client/Library/GameCLI/Joint3740/$Run-scan.json"
foreach($a in $scan.timeline_atlases){
    $dest="client/Library/GameCLI/Joint3740/$Run-atlas"
    Copy-Item $a.image "$dest.jpg"
    Copy-Item $a.index "$dest.txt"
    & ../../../.codex/skills/analyze-video/bin/ffmpeg.exe -loglevel error -y -i "$dest.jpg" -vf scale=920:-2 "$dest-small.jpg"
}

