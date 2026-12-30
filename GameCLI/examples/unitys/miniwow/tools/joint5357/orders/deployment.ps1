$ErrorActionPreference='Stop'
$runtime='D:/Program Files/Unity 2022.3.61f1/Editor/Data/MonoBleedingEdge'
$root='client/Library/GameCLI/Joint5357'
$probe=Get-Content tools/continuous-01-14/MiniwowPointerProbe.cs -Raw
$anchor='        bool matchedOwner = string.IsNullOrEmpty(owner) && identity == 0;'
$target='            case VMArenaHero hero: return hero.heroId;'
if ($probe.Split($anchor).Length -ne 2 -or $probe.Split($target).Length -ne 2) { throw 'Unexpected pointer probe' }
$selector=@"
        if (owner == "UIBattleDeploymentHero")
        {
            var page = button.GetComponentInParent<UIBattleDeployment>();
            var card = button.GetComponent<UIBattleDeploymentHero>();
            var cell = button.GetComponent<FancyGridScrollViewCell>();
            if (!page || !card || !cell || cell.Index < 0 || cell.Index >= page.vm.Heroes.Count
                || page.vm.Heroes[cell.Index].heroId != identity || page.vm.Heroes[cell.Index] != card.vm)
                return false;

            result["cellIndex"] = cell.Index;
        }

"@
$keys=@"
            case VMBattleDeploymentHero card: return card.heroId;
            case VMBattleDeploymentSlot occupied: return occupied.heroId;

"@
$file="$root/DeploymentPointer.cs"
$probe.Replace('MiniwowPointerProbe','DeploymentPointer').Replace($anchor,$selector+$anchor).Replace($target,$keys+$target) | Set-Content $file
& "$runtime/bin/mono.exe" "$runtime/lib/mono/4.5/csc.exe" /nologo /target:library "/out:$root/DeploymentPointer.dll" "@client/Library/GameCLI/RelicSystem/probe.rsp" $file
if ($LASTEXITCODE) { throw 'Deployment pointer compilation' }
Get-FileHash $file,"$root/DeploymentPointer.dll"
