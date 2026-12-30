$ErrorActionPreference='Stop'
$r='client/Library/GameCLI/Joint4282'
$runtime='D:/Program Files/Unity 2022.3.61f1/Editor/Data/MonoBleedingEdge'
$s=(Get-Content tools/relic-system/RelicSafePreview.cs -Raw).Replace('RelicSafePreview','ArenaPreview').Replace('UIRelicAlbum','UIArena').Replace('UIRelicDraw','UIArena')
$s=$s.Insert($s.LastIndexOf('}'),@"
    public static string Layers()
    {
        return JsonConvert.SerializeObject(Object.FindObjectsOfType<BuildingUpgradeEffect>()
            .Where(e => e.GetComponentInParent<UIArena>())
            .Select(e => new { e.name, e.GetComponent<RawImage>().raycastTarget,
                live = ((RenderTexture)e.GetComponent<RawImage>().texture).IsCreated() }));
    }
"@)
$s|Set-Content "$r/Preview.cs"
& "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /target:library "/out:$r/ArenaPreview.dll" "@client/Library/GameCLI/RelicSystem/probe.rsp" "$r/Preview.cs"

