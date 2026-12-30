$ErrorActionPreference='Stop'
$runtime='D:/Program Files/Unity 2022.3.61f1/Editor/Data/MonoBleedingEdge'
$root='client/Library/GameCLI/Joint5357'
$probe=Get-Content tools/continuous-01-14/MiniwowPointerProbe.cs -Raw
$anchor='        bool matchedOwner = string.IsNullOrEmpty(owner) && identity == 0;'
if ($probe.Split($anchor).Length -ne 2) { throw 'Unexpected pointer probe' }
$selector=@"
        if (request["cell"] != null)
        {
            var cell = button.GetComponentInParent<BattleRandomMapCellView>();
            if (!cell || Read<string>(cell, "eventId") != request.Value<string>("cell"))
                return false;

            result["cell"] = request.Value<string>("cell");
        }

"@
$file="$root/FinalBattlePointer.cs"
$probe.Replace('MiniwowPointerProbe','FinalBattlePointer').Replace($anchor,$selector+$anchor) | Set-Content $file
& "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /target:library "/out:$root/FinalBattlePointer.dll" "@client/Library/GameCLI/RelicSystem/probe.rsp" $file
if ($LASTEXITCODE) { throw 'Final battle pointer compilation' }
Get-FileHash $file,"$root/FinalBattlePointer.dll"
