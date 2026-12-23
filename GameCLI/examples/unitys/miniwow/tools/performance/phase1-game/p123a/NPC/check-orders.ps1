# Compile only the selected pure method bodies against in-memory query inputs.
# No Player, GamePlugin, storage, registration, or real village state is constructed.
$ErrorActionPreference = 'Stop'
$systems = Resolve-Path "$PSScriptRoot/../../../../../client/Assets/Scripts/Systems"
function Get-QueryNode([string] $Path, [string] $Pattern, [string] $Node='MethodDeclarationSyntax') {
    $tree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText(
        (Get-Content -LiteralPath "$systems/$Path.cs" -Raw))
    $items = @($tree.GetRoot().DescendantNodes() | Where-Object {
        $_.GetType().Name -eq $Node -and $_.ToString().Split("`n")[0] -match $Pattern
    })
    if (!$items.Count) { throw "$Path $Pattern" }
    return ($items | ForEach-Object { $_.ToString() }) -join "`n"
}

$source = @(
    'using System; using System.Linq; using System.Collections.Generic;'
    (Get-QueryNode 'Tax/TaxSave' '.' 'ClassDeclarationSyntax')
    (Get-QueryNode 'Battle/FightReport' 'class FightReward$|class FightReward\s' 'ClassDeclarationSyntax')
    (Get-QueryNode 'Blacksmith/BlacksmithEntity' 'class BlacksmithPurchase\s*$' 'ClassDeclarationSyntax')
    (Get-QueryNode 'Inn/InnEntity' 'enum Inn(WaitReason|VisitPhase)' 'EnumDeclarationSyntax')
    (Get-QueryNode 'Inn/InnEntity' 'class InnVisitSave' 'ClassDeclarationSyntax')
    (Get-QueryNode 'Hospital/HospitalEntity' 'enum Hospital(WaitReason|VisitPhase|RecoveryUnit)' 'EnumDeclarationSyntax')
    (Get-QueryNode 'Hospital/HospitalEntity' 'class HospitalVisitSave' 'ClassDeclarationSyntax')
    'static class VillageCopy {'
    (Get-QueryNode 'Home/VillageCopy' ' Copy\((HomeHeroTaxSave|List<FightReward>|FightReward) source\)')
    '} static class TaxEntity {'
    (Get-QueryNode 'Tax/TaxEntity' ' bool IsPending\(')
    '} public class BlacksmithEntity {'
    'public static implicit operator bool(BlacksmithEntity value) { return value != null; }'
    (Get-QueryNode 'Blacksmith/BlacksmithEntity' 'List<BlacksmithPurchase> orders' 'FieldDeclarationSyntax')
    (Get-QueryNode 'Blacksmith/BlacksmithEntity' '(CapturePurchases|HasPurchase|TryGetBuyer|CapturePurchaseHeroes|CancelPurchase|CancelPurchases|MarkPurchaseCommitted)\(')
    'public void SeedOrder(int id, string key) { orders.Add(new BlacksmithPurchase { heroId=id, purchaseId=key }); }'
    '} public class HomeVillageEntity {'
    'public static implicit operator bool(HomeVillageEntity value) { return value != null; }'
    'class Queue<T> { public Dictionary<int,T> visits = new(); }'
    'class Input { public HomeTaxSave tax = new(); public Queue<HospitalVisitSave> hospital = new(); public Queue<InnVisitSave> inn = new(); }'
    'Input state = new();'
    (Get-QueryNode 'Home/HomeVillageEntity.Dungeon' ' pendingTaxes | taxCarriers | taxCarrierOrder ' 'FieldDeclarationSyntax')
    ((Get-QueryNode 'Home/HomeVillageEntity.Dungeon' '(HasPendingTax|CapturePendingTaxes|CaptureBusyHeroes|IndexTaxDeliveries|IsTaxCarrier)\(').Replace('HomeVillageSave saved','Input saved').Replace('internal static bool IsTaxCarrier','private static bool IsTaxCarrier'))
    (Get-QueryNode 'Home/HomeVillageEntity.Inn' '(MatchesInnRoute|TryGetInnVisitTiming)\(')
    (Get-QueryNode 'Home/HomeVillageEntity.Hospital' '(MatchesHospitalRoute|TryGetHospitalVisitTiming)\(')
    (Get-QueryNode 'Home/HomeVillageEntity' ' CollectIndoorHeroes\(')
    (Get-Content "$PSScriptRoot/CheckOrders.cs.inc" -Raw)
    '}'
) -join "`n"
Add-Type -TypeDefinition $source -CompilerOptions '/optimize+'
[HomeVillageEntity]::Check()
