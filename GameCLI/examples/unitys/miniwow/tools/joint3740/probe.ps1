$ErrorActionPreference='Stop'
$r='client/Library/GameCLI/Joint3740'
$runtime='D:/Program Files/Unity 2022.3.61f1/Editor/Data/MonoBleedingEdge'
$s=(Get-Content tools/relic-system/RelicSafePreview.cs -Raw).Replace('UIRelicAlbum','UIDailyTask').Replace('UIRelicDraw','UIGrowthTrial')
$s=$s.Insert($s.LastIndexOf('}'),@"
    public static string Layers()
    {
        return JsonConvert.SerializeObject(Object.FindObjectsOfType<BuildingUpgradeEffect>()
            .Where(e => e.GetComponentInParent<UIDailyTask>())
            .Select(e => new { e.name, e.GetComponent<RawImage>().raycastTarget,
                live = ((RenderTexture)e.GetComponent<RawImage>().texture).IsCreated() }));
    }
"@)
$s|Set-Content "$r/Preview.cs"
& "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /target:library "/out:$r/Preview.dll" "@client/Library/GameCLI/RelicSystem/probe.rsp" "$r/Preview.cs"
$pointer=Get-Content tools/continuous-01-14/MiniwowPointerProbe.cs -Raw
$pointer.Replace('MiniwowPointerProbe','TrialReviewPointer').Replace('identity == 0 || Key(model) == identity','identity == 0 || Key(model) == identity || owner == "UIGrowthTrial" && button.transform.parent.name == "Progress" + identity')|Set-Content "$r/Pointer.cs"
& "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /target:library "/out:$r/Pointer.dll" "@client/Library/GameCLI/RelicSystem/probe.rsp" "$r/Pointer.cs"
