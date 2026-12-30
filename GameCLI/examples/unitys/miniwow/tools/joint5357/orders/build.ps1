$ErrorActionPreference='Stop'
$runtime='D:/Program Files/Unity 2022.3.61f1/Editor/Data/MonoBleedingEdge'
$root='client/Library/GameCLI/Joint5357'
$probe=Get-Content tools/continuous-01-14/MiniwowPointerProbe.cs -Raw
$anchor='        bool matchedOwner = string.IsNullOrEmpty(owner) && identity == 0;'
if ($probe.Split($anchor).Length -ne 2) { throw 'Unexpected pointer probe' }
$selector=@"
        if (request["offer"] != null)
        {
            var arena = button.GetComponentInParent<UIArena>();
            if (!arena || Read<Button[]>(arena, "offerButtons").ElementAtOrDefault(request.Value<int>("offer")) != button)
                return false;
        }
        if (request.Value<bool>("latest"))
        {
            var arena = button.GetComponentInParent<UIArena>();
            var row = button.GetComponentInParent<UIArenaRecord>();
            if (!arena || !row || !row.vm || row.vm != arena.vm.Records[0])
                return false;
        }
        if (request["roster"] != null)
        {
            var arena = button.GetComponentInParent<UIArena>();
            var row = button.GetComponentInParent<UIArenaHero>();
            if (!arena || !row || !row.vm || row.vm != arena.vm.AttackRoster[request.Value<int>("roster")])
                return false;

            result["hero"] = row.vm.heroId;
        }

"@
$file="$root/OrderPointer.cs"
$probe.Replace('MiniwowPointerProbe','OrderPointer').Replace($anchor,$selector+$anchor) | Set-Content $file
& "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /target:library "/out:$root/OrderPointer.dll" "@client/Library/GameCLI/RelicSystem/probe.rsp" $file
if ($LASTEXITCODE) { throw 'Order pointer compilation' }
Get-FileHash $file,"$root/OrderPointer.dll"
