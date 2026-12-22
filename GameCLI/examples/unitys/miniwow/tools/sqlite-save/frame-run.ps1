param([ValidateSet("before","after")][string]$Build="after",[switch]$Late,[switch]$Trade,[switch]$Recovery,[switch]$Counters,[switch]$Paid)
$ErrorActionPreference='Stop'

$originalLocation = Get-Location
$originalEnvironment = @{}
foreach($key in "MINIWOW_SAVE_DIR","MONO_PATH","PATH","MW_LATE"){
    $originalEnvironment[$key] = [Environment]::GetEnvironmentVariable($key)
}
try {
    $root='D:/MWBuild-20261222'
    $copy="$root/client"
    foreach($p in $root,$copy,"$copy/Assets"){
        if((Get-Item -LiteralPath $p).LinkType){throw "Refuse linked project"}
    }
    $env:MW_LATE=""
    if((Get-Content "$copy/ProjectSettings/ProjectSettings.asset" -Raw) -notmatch 'companyName: MWStorageIsolated' -or
        (Test-Path "$copy/Temp/UnityLockfile")){throw "Require idle isolated copy"}
    $run="$root/$Build-$(Get-Date -Format 'yyyyMMdd-HHmmss')"
    New-Item -ItemType Directory "$run/retained" |Out-Null
    $source=if($Build -eq 'before'){"$root/original"}else{(Resolve-Path "$PSScriptRoot/../../client").Path}
    foreach($dir in 'Scripts','Editor'){
        if(!(Test-Path "$source/Assets/$dir")){throw $source}
        $target=Get-Item "$copy/Assets/$dir"
        if($target.LinkType -or $target.FullName -ne "D:\MWBuild-20261222\client\Assets\$dir"){throw 'Unexpected directory'}
        Move-Item -LiteralPath $target.FullName -Destination "$run/retained/$dir"
        Copy-Item -LiteralPath "$source/Assets/$dir" -Destination "$copy/Assets/$dir" -Recurse
    }
    Copy-Item "$PSScriptRoot/FrameRun.cs" "$copy/Assets/Editor"
    if($Counters){
        if($Build -ne "after"){throw "Only the SQLite candidate provides SQL counters"}
        python -B "$PSScriptRoot/counters.py" $copy
        if($LASTEXITCODE){throw "instrumentation"}
    }
    $work="$PSScriptRoot/../../client/Library/MW-DB-20261222"
    if($Recovery -or $Paid){
        $inputDir=if($Paid){"$work/statesA/paid-call"}else{"$work/statesA/healing"}
        Copy-Item "$inputDir/*.json","$inputDir/*.txt" $run
        if($Build -eq "after"){
            $db="$inputDir/miniwow.db"
             $expected=if($Paid){"3DE481375407D2FB812A764C28F31684B54124B75ECFF8A1CA04277415FD183C"}else{"6D3F99EC8865454609D0F8C382C683999E83232A56395DFF4671E746C5C4F72E"}
            if((Get-FileHash $db).Hash -ne $expected){throw "Unexpected database"}
            python -B -c "import sqlite3,sys,pathlib;s=sqlite3.connect(pathlib.Path(sys.argv[1]).resolve().as_uri()+'?mode=ro',uri=True);t=sqlite3.connect(sys.argv[2]);s.backup(t);t.close();s.close()" $db "$run/miniwow.db"
            if($LASTEXITCODE){throw "backup"}
        }
        $env:MW_LATE=if($Paid){"4"}else{"3"}
    }elseif($Late -or $Trade){
        $checkpoint="$PSScriptRoot/../../client/Library/GameCLI/Continuous/MW052-R1C/20261218-095525-6b75b908/checkpoints/00001.json"
        if((Get-FileHash $checkpoint).Hash -ne '8a5b5fcfb9dd668294d3483a6507c37e96e42ad8072e15c72f736352b6b9d859'){throw 'Checkpoint changed'}
        if($Trade){
            $checkpoint="$PSScriptRoot/../../client/Library/GameCLI/Continuous/Joint057-R1sign/20261218-104758-45b93046/checkpoints/00006.json"
            if((Get-FileHash $checkpoint).Hash -ne 'ff2ecdd97676be148fa3664b40157bf65a461c13ac17be50d3ae00e26b20a494'){throw 'Invalid trade checkpoint'}
        }
        $doc=Get-Content $checkpoint -Raw|ConvertFrom-Json
        Set-Content "$run/home.homeentity.village.json" $doc.'home.homeentity.village' -NoNewline
        Set-Content "$run/task.taskcollectionentity.chapterid.json" $doc.'task.taskcollectionentity.chapterid' -NoNewline
        Set-Content "$run/home.homeentity.opening.txt" $doc.'home.homeentity.opening' -NoNewline
        $env:MW_LATE=if($Trade){'2'}else{'1'}
    }else{
    Copy-Item "$work/home.homeentity.village.json","$work/task.taskcollectionentity.chapterid.json" $run
    Set-Content "$run/home.homeentity.opening.txt" 15 -NoNewline
    }
    $env:MINIWOW_SAVE_DIR=$run
    $unity='D:/Program Files/Unity 2022.3.61f1/Editor/Unity.exe'
    Write-Output $run
    $process=Start-Process -WindowStyle Hidden -PassThru $unity -WorkingDirectory $copy -ArgumentList "-projectPath $copy -buildTarget Android -executeMethod FrameRun.Begin -logFile $run/editor.log"
    if(!$process.WaitForExit(360000)){throw "Timeout. Inspect $run/editor.log, pid $($process.Id)"}
    Get-Content "$run/editor.log"|Select-String 'MW_|error CS|Exception:'|Select-Object -Last 42
    if($process.ExitCode -ne 0 -or !(Test-Path "$run/frames.json")){throw "Editor failed $run"}


} finally {
    foreach($key in $originalEnvironment.Keys){
        [Environment]::SetEnvironmentVariable($key, $originalEnvironment[$key])
    }
    Set-Location -LiteralPath $originalLocation.Path
}
