# Isolated rule units, with no Player, filesystem persistence or game reward receiver.
$ErrorActionPreference = 'Stop'
$client = Resolve-Path "$PSScriptRoot/../../../../../client"
$task = "$client/Assets/Scripts/Systems/Task"
$cfg = "$client/Assets/Scripts/Config/client"
$tables = "$client/Assets/Data/Jsons/Excels"

function Read-RuleNodes([string]$source,[string]$pattern) {
    $tree=[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText((Get-Content $source -Raw))
    $types=@($tree.GetRoot().Members)
    if ($types[0].GetType().Name -eq 'NamespaceDeclarationSyntax') { $types=$types[0].Members }
    $matchesFound=@($types | Where-Object {$_.Identifier.Text -match $pattern})
    if (!$matchesFound.Count) { throw "$source $pattern" }
    ($matchesFound | ForEach-Object {$_.ToString()}) -join [Environment]::NewLine
}

$source = @(
    'using System; using System.Linq; using System.Collections.Generic; using System.Text.Json; using Config;'
    'public class XEntity { public XEntity(int id=0){} public virtual void Destroy(){} }'
    'public interface IEvent {}'
    'public static class TaskConfigurationIds { public const int settings=1; }'
    'namespace Config {'
    (Read-RuleNodes "$cfg/ExcelEnumDefine.cs" '^ETask(ConditionType|ConditionShape|BuildingType|GuideType)$')
    foreach($name in 'Task','TaskGuide','TaskChapter','TaskSetting') {
        (Read-RuleNodes "$cfg/$($name)Config.cs" "^($name|TaskRewards|TaskConditionItems)$").Replace('[JsonProperty]', '').Replace('private set;', 'set;')
    }
    'public static class Excel {'
    foreach($name in 'Task','TaskGuide','TaskChapter','TaskSetting') {
        $field = $name.Substring(0,1).ToLowerInvariant() + $name.Substring(1) + 'Config'
        "public static Dictionary<int,$name> $field;"
    }
    'public static void Load(string path) {'
    foreach($name in 'Task','TaskGuide','TaskChapter','TaskSetting') {
        $field = $name.Substring(0,1).ToLowerInvariant() + $name.Substring(1) + 'Config'
        '{ using var doc=JsonDocument.Parse(System.IO.File.ReadAllBytes(System.IO.Path.Combine(path,"' + $name + 'Config.bytes")));' + $field + '=doc.RootElement.GetProperty("data").Deserialize<Dictionary<int,' + $name + '>>(); }'
    }
    '} } }'
    (Read-RuleNodes "$task/TaskEvents.cs" '^TaskProgressReported$')
    (Read-RuleNodes "$task/TaskEntity.cs" '.*')
    (Read-RuleNodes "$task/TaskCollectionEntity.cs" '.*').Replace('[Initialize(InstallType.Startup, true)]','') -replace '\[JsonProperty\([^\]]+\)\]', ''
    (Get-Content "$PSScriptRoot/TaskChecks.cs.inc" -Raw)
) -join [Environment]::NewLine
Add-Type -TypeDefinition $source -CompilerOptions '/optimize+'
[TaskChecks]::Run($tables)
