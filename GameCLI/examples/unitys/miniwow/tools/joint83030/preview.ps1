$ErrorActionPreference = 'Stop'
$r = 'client/Library/GameCLI/Joint83030'
$runtime = 'D:/Program Files/Unity 2022.3.61f1/Editor/Data/MonoBleedingEdge'
$s = (Get-Content tools/relic-system/RelicSafePreview.cs -Raw).Replace('UIRelicAlbum','UIHomeOpening').Replace('UIRelicDraw','UIHome').Replace('RelicSafePreview','OpeningPreview')
$s = $s.Replace('!layer.GetComponentInParent<UIHome>()','!layer.GetComponentInParent<UIHome>() && !layer.GetComponentInParent<UIChapterTask>()').Replace('b.GetComponentInParent<UIHome>()','b.GetComponentInParent<UIHome>() || b.GetComponentInParent<UIChapterTask>()')
$s=$s.Replace('        return JsonConvert.SerializeObject(new { count,',@"
        int chapters = 0;
        foreach (var layer in Object.FindObjectsOfType<SafeAreaLayout>())
        {
            if (!layer.GetComponentInParent<UIChapterTask>())
                continue;
            layer.Apply(normalized);
            chapters++;
        }

        return JsonConvert.SerializeObject(new { count, chapters,
"@)
$s | Set-Content "$r/Preview.cs"
& "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /target:library "/out:$r/OpeningPreview.dll" "@client/Library/GameCLI/RelicSystem/probe.rsp" "$r/Preview.cs"
if ($LASTEXITCODE) { throw 'Preview compilation' }
if (!(Test-Path "$r/Pointer.dll")) { Copy-Item client/Library/GameCLI/Joint4282/Pointer.dll "$r/Pointer.dll" }

