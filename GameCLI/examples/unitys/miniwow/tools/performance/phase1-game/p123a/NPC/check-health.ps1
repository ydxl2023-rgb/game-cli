# Extract unchanged method bodies and compare old/new against query arguments in memory.
# No database, complete save, Player or live game state is loaded or written.
$ErrorActionPreference = 'Stop'
$systems = Resolve-Path "$PSScriptRoot/../../../../../client/Assets/Scripts/Systems"
$tables = Resolve-Path "$systems/../../Data/Jsons/Excels"
function Get-HealthMember([string]$Path, [string]$Pattern, [string]$Node='MethodDeclarationSyntax', [bool]$Old=$false) {
    $source = "$systems/$Path.cs"
    if ($Old) { $source = "$PSScriptRoot/pre-health/$([IO.Path]::GetFileName($Path)).cs.in" }
    $tree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText((Get-Content -LiteralPath $source -Raw))
    $matchesFound = @($tree.GetRoot().DescendantNodes() | Where-Object {
        $_.GetType().Name -eq $Node -and $(if ($Node -eq "ClassDeclarationSyntax") { "class "+$_.Identifier.Text } else { $_.ToString().Split("`n")[0] }) -match $Pattern
    })
    if (!$matchesFound.Count) { throw "$Path $Pattern" }
    return ($matchesFound | ForEach-Object { $_.ToString() }) -join "`n"
}

$names = 'HeroGrowth HeroLevel HeroSkillMap HeroStar RecruitHero BlacksmithHero BlacksmithSetting BlacksmithAffixPack BlacksmithEnhance ManorGlobal ManorAura Totem StatuePart StatueAttribute FightRule ExploreDispatchSetting'.Split(' ')
$source = @(
    'using System; using System.Linq; using System.Collections.Generic; using System.Text.Json; using Config;'
    'namespace Config {'
    foreach ($name in $names) {
        (Get-HealthMember "../Config/client/${name}Config" "class $name\s*$" ClassDeclarationSyntax).Replace('[JsonProperty]', '').Replace('private set;', 'set;')
    }
    'public static class Excel {'
    foreach ($name in $names) {
        $field = $name.Substring(0,1).ToLowerInvariant() + $name.Substring(1) + 'Config'
        "public static IReadOnlyDictionary<int,$name> $field;"
    }
    'public static void Load(string root) {'
    foreach ($name in $names) {
        $field = $name.Substring(0,1).ToLowerInvariant() + $name.Substring(1) + 'Config'
        "{ using var doc = JsonDocument.Parse(System.IO.File.ReadAllBytes(System.IO.Path.Combine(root,`"${name}Config.bytes`")));"
        "$field = doc.RootElement.GetProperty(`"data`").Deserialize<Dictionary<int,$name>>(); }"
    }
    '} } }'
    (Get-HealthMember 'Hero/HeroProgress' 'class HeroProgress\s*$' ClassDeclarationSyntax)
    (Get-HealthMember 'Blacksmith/BlacksmithEntity' 'class Blacksmith(Equipment|Attributes)\s*$' ClassDeclarationSyntax)
    (Get-HealthMember 'Home/HomeVillageEntity.Statue' 'class StatueAffix\s*$' ClassDeclarationSyntax)
    'static class VillageCopy {'
    (Get-HealthMember 'Home/VillageCopy' ' Copy\((BlacksmithEquipment|List<int>) source\)')
    '} static class FightResolver {'
    (Get-HealthMember 'Battle/FightResolver' ' NormalizeHero\(')
    '} public class Gear { public Dictionary<int,BlacksmithEquipment> equipped=new(), armor=new(), rings=new();'
    (Get-HealthMember 'Blacksmith/BlacksmithEntity' ' (Owners|Worn)\(')
    '} public class Token { public bool inStatue; public int defId; public List<StatueAffix> attrList = new(); }'
    'public class Roster { public HashSet<int> heroes=new(); public Dictionary<int,int> health=new(); }'
    'public class Aura { public int auraLevel; }'
    'public class Input { public int heroId; public int healthPercent; public Roster recruit=new(); public Gear blacksmith=new();'
    'public Aura manor=new(); public Dictionary<int,HeroProgress> growth=new(); public Dictionary<int,long> healthPoints=new();'
    'public Dictionary<long, Token> totems=new(); public Dictionary<int,int> statueParts=new();'
    (Get-HealthMember 'Home/HomeVillageEntity.Statue' 'internal int StatuePartId\(')
    '}'
    foreach ($old in $true,$false) {
        if ($old) { 'namespace Before {' } else { 'namespace After {' }
        'public static class HeroEntity {'
        (Get-HealthMember 'Hero/HeroProgress' ' (ReadBase|ReadStar|ReadLevel|ReadSkills)\(')
        (Get-HealthMember 'Hero/HeroEntity' ' (ReadHealth|ReadMaxHealth|ReadHealthPercent|DisplayHealthPercent|RecoverHealth)\(' MethodDeclarationSyntax $old)
        '} public static class BlacksmithEntity {'
        (Get-HealthMember 'Blacksmith/BlacksmithEntity' '(internal static BlacksmithAttributes CaptureAttributes| ReadEquippedHealth| CalculateEquipment)\(' MethodDeclarationSyntax $old)
        '} public class HomeVillageEntity { public Input state;'
        (Get-HealthMember 'Home/HomeVillageEntity.ManorAura' ' AddAuraModifiers\(' MethodDeclarationSyntax $old)
        (Get-HealthMember 'Home/HomeVillageEntity.StatueAttributes' ' (AddStatueAttributes|ReadStatueAttributes|StatueAttributes)\(' MethodDeclarationSyntax $old)
        '} }'
    }
    (Get-Content "$PSScriptRoot/CheckHealth.cs.inc" -Raw)
) -join "`n"

Add-Type -TypeDefinition $source.Replace('HomeVillageSave ', 'Input ') -CompilerOptions '/optimize+'
[HealthCheck]::Run($tables.Path)
