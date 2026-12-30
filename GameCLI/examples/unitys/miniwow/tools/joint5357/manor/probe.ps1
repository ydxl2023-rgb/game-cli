# Build only the external isolated-session probe. Reuse the original pointer, recording and raycast checks.
$ErrorActionPreference = 'Stop'
$runtime = 'D:/Program Files/Unity 2022.3.61f1/Editor/Data/MonoBleedingEdge'
$out = 'client/Library/GameCLI/Joint5357'
$src = (Get-Content -Raw tools/continuous-01-14/MiniwowPointerProbe.cs).Replace('MiniwowPointerProbe','FinalManorPointer')
$previous = Get-Content -Raw tools/manor-resource-system/build.py
$start = $previous.IndexOf('        bool hauling = selected.')
$stop = $previous.IndexOf('"""+code[end:]', $start)
$a = $src.IndexOf('        if (hitId != surface')
$b = $src.IndexOf('        {', $a)
if ($start -lt 0 -or $stop -le $start -or $a -lt 0 -or $b -le $a) { throw 'Review changed movement thresholds' }
$src = $src.Substring(0,$a) + $previous.Substring($start,$stop-$start) + $src.Substring($b)
$key = '            case VMHomeEntry entry:'
$selector = '        bool matchedOwner'
if (!$src.Contains($key) -or !$src.Contains($selector)) { throw 'Review changed pointer selectors' }
$src = $src.Replace($key,@'
            case VMManorWorker worker: return worker.identity;
            case VMManorRival rival: return rival.sourceIndex >= 0 ? (long?)rival.uid : null;
            case VMManorQueue job: return job.resourceId;
            case VMHomeEntry entry:
'@)
$src = $src.Replace($selector,@'
        string field = request.Value<string>("manorField");
        if (field != null)
        {
            var page = button.GetComponentInParent<UIManor>();
            if (!page || !(field == "locations" || field == "actions" || field == "dismiss" || field == "plunderButtons")
                || Read<Button[]>(page, field).ElementAtOrDefault(request.Value<int>("slot")) != button)
                return false;
        }
        bool matchedOwner
'@)
$src = $src.Insert($src.LastIndexOf('}'),@'
    /// <summary>Reads visible page state without issuing commands or changing the VM.</summary>
    /// <returns>Visible territory, overlays and current help invitations.</returns>
    public static string View()
    {
        var page = UnityEngine.Object.FindObjectOfType<UIManor>();
        if (!page)
            return "{}";

        var state = Read<ManorView>(page, "state");
        return JsonConvert.SerializeObject(new
        {
            owner = Read<long>(page, "visiting"),
            selection = Read<List<long>>(page, "selection"),
            pages = Read<GameObject[]>(page, "pages").Select(p => p.activeInHierarchy),
            state.invitations
        });
    }
'@)
Set-Content "$out/FinalManorPointer.cs" $src
& "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /target:library "/out:$out/FinalManorPointer.dll" "@client/Library/GameCLI/RelicSystem/probe.rsp" "$out/FinalManorPointer.cs"
if ($LASTEXITCODE) { throw 'External manor pointer compilation failed' }
Get-FileHash "$out/FinalManorPointer.dll"
