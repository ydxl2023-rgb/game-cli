# Build the existing isolated gesture driver for the chapter list and Home icon.
$ErrorActionPreference='Stop'
$runtime='D:/Program Files/Unity 2022.3.61f1/Editor/Data/MonoBleedingEdge'
$out='client/Library/GameCLI/Joint5357'
$code=(Get-Content tools/relic-system/closeout/RelicGestures.cs -Raw).Replace('RelicGestures','ChapterInput').Replace('UIRelicDraw','UIHome').Replace('UIRelicAlbum','UIChapterTask').Replace('No collection drag','No chapter drag').Replace('Vector2.up*850','Vector2.up*(operation=="middle"?390:675)').Replace('step/10f','Math.Min(step,10)/10f').Replace('++step<=10','++step<=(operation=="middle"?32:10)').Replace('++step<3','++step<1')
$code |Set-Content "$out/ChapterInput.cs"
& "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /target:library "/out:$out/ChapterInput.dll" "@client/Library/GameCLI/RelicSystem/probe.rsp" "$out/ChapterInput.cs"
if($LASTEXITCODE){throw 'compile failed'}

