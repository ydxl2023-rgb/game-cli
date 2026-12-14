# Run in a fresh PowerShell 7 process. Load in-memory copies only. No Unity native calls or PlayerPrefs.
param([switch]$Probe, [string[]]$Only = @())
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = (Resolve-Path "$PSScriptRoot/../../../..").Path
$lib = "$root/client/Library/ScriptAssemblies"
$hashes = [ordered]@{}
$clock = [DateTimeOffset]::Parse('2026-12-14T23:59:55+08:00').ToUnixTimeMilliseconds()
$static = [Reflection.BindingFlags]'Static,NonPublic,Public'
$instance = [Reflection.BindingFlags]'Instance,NonPublic,Public'
$results = [Collections.Generic.List[object]]::new()
$timer = [Diagnostics.Stopwatch]::StartNew()

function Read-Bytes([string]$path) {
    $bytes = [IO.File]::ReadAllBytes($path)
    $hashes[[IO.Path]::GetFileName($path)] = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
    return ,$bytes
}

function Import-TestAssembly([string]$name) {
    $stream = [IO.MemoryStream]::new((Read-Bytes "$lib/$name.dll"))
    try { return [Runtime.Loader.AssemblyLoadContext]::Default.LoadFromStream($stream) }
    finally { $stream.Dispose() }
}

function Import-Configuration([string]$name) {
    $bytes = Read-Bytes "$root/client/Assets/Data/Jsons/Excels/${name}Config.bytes"
    $json = [Text.Encoding]::UTF8.GetString($bytes).TrimStart([char]0xfeff)
    $table = [Newtonsoft.Json.JsonConvert]::DeserializeObject($json, $assembly.GetType("Config.${name}Config",$true))
    $field = $assembly.GetType('Config.Excel',$true).GetField($table.GetName())
    # .NET cannot use FieldInfo.SetValue on a static readonly field. Populate this disposable copy of Excel.
    $loader = [Reflection.Emit.DynamicMethod]::new('LoadConfig',[void],[type[]]@([object]),$true)
    $il = $loader.GetILGenerator()
    $il.Emit([Reflection.Emit.OpCodes]::Ldarg_0)
    $il.Emit([Reflection.Emit.OpCodes]::Castclass,$field.FieldType)
    $il.Emit([Reflection.Emit.OpCodes]::Stsfld,$field)
    $il.Emit([Reflection.Emit.OpCodes]::Ret)
    $loader.CreateDelegate([Action[object]]).Invoke($table.GetData())
    return $field.GetValue($null)
}

function New-Document([string]$json = '{}') {
    return [Newtonsoft.Json.JsonConvert]::DeserializeObject($json,$saveType)
}

function Copy-Document($doc) {
    return New-Document ([Newtonsoft.Json.JsonConvert]::SerializeObject($doc))
}

function New-Candidate($doc) {
    # Bypass the live constructor and copy only in-memory synthetic input, through the product's own cloner.
    $owner = [Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject($village)
    $village.GetField('state',$instance).SetValue($owner,$doc)
    return $village.GetMethod('ActivityCandidate',$instance).Invoke($owner,@())
}

function Test-Equal($actual,$expected,[string]$label) {
    $script:count++
    if ($actual -cne $expected) { throw "$label expected=$expected actual=$actual" }
}

function Test-Case([string]$name,[scriptblock]$body) {
    if ($Only.Count -and $name -notin $Only) { return }
    $script:count = 0
    $script:samples = [Collections.Generic.List[object]]::new()
    $failure = $null
    try { & $body | Out-Null }
    catch { $failure = $_.Exception.GetBaseException().Message + ' ' + $_.ScriptStackTrace }
    $results.Add([ordered]@{name=$name;checks=$script:count;samples=$script:samples;error=$failure})
}

function Add-Observation($doc,[string]$step) {
    $script:samples.Add([ordered]@{step=$step;stage=$doc.idle.stageId;through=$doc.idle.throughMs
        elapsed=$doc.idle.elapsedMs;pending=$doc.idle.pending;remainder=$doc.idle.remainder
        gold=$doc.items[70001];tax=$doc.tax.balance;collections=$doc.tax.collections
        taxReceipts=$doc.tax.collectionReceipts.Count;idleReceipts=$doc.idle.receipts.Count})
}

function Step-Clock($doc,[long]$offset,[bool]$qualified=$true) {
    return $advance.Invoke($null,@($doc,$qualified,[long]($clock + $offset)))
}

function New-Window([int]$stage=101001) {
    $doc = New-Document
    $doc.items[70001] = 0L
    [void]$doc.passedStages.Add($stage)
    [void](Step-Clock $doc 0)
    return $doc
}

function Test-Window($doc,[int]$stage,[long]$offset,[long]$elapsed,[long]$numerator) {
    Test-Equal $doc.idle.stageId $stage 'tier'
    Test-Equal $doc.idle.throughMs ($clock + $offset) 'high water'
    Test-Equal $doc.idle.elapsedMs $elapsed 'elapsed'
    Test-Equal $doc.idle.pending ([Math]::DivRem($numerator,3600000L).Item1) 'pending'
    Test-Equal $doc.idle.remainder ($numerator % 3600000L) 'remainder'
}

function Invoke-Claim($doc,[string]$key,[long]$tax,[long]$offset,[long]$expected) {
    $candidate = New-Candidate $doc
    $before = [Newtonsoft.Json.JsonConvert]::SerializeObject($doc)
    $arguments = [object[]]@($candidate,$key,$tax,70001,[long]($clock + $offset),0L)
    $ok = $receive.Invoke($null,$arguments)
    Test-Equal ([Newtonsoft.Json.JsonConvert]::SerializeObject($doc)) $before 'detached original'
    Test-Equal $ok ($expected -gt 0) 'accepted'
    Test-Equal $arguments[5] $expected 'feedback'
    if (!$ok) { return $doc }
    Test-Equal $candidate.items[70001] ($doc.items[70001] + $expected) 'gold delta'
    Test-Equal $candidate.tax.balance ($doc.tax.balance - $tax) 'tax balance'
    Test-Equal $candidate.tax.collections ($doc.tax.collections + [int]($tax -gt 0)) 'tax count'
    Test-Equal $candidate.tax.collectionReceipts.ContainsKey($key) ($tax -gt 0) 'tax receipt presence'
    Test-Equal $candidate.idle.receipts.ContainsKey($key) ($expected -gt $tax) 'idle receipt presence'
    if ($tax) { Test-Equal $candidate.tax.collectionReceipts[$key] $tax 'tax receipt' }
    if ($expected -gt $tax) { Test-Equal $candidate.idle.receipts[$key] ($expected - $tax) 'idle receipt' }
    return $candidate
}

[void](Import-TestAssembly Oathx.Core)
[void](Import-TestAssembly Oathx.Entity)
$assembly = Import-TestAssembly Assembly-CSharp
$saveType = $assembly.GetType('HomeVillageSave',$true)
$village = $assembly.GetType('HomeVillageEntity',$true)
$taxType = $assembly.GetType('TaxEntity',$true)
if ($Probe) {
    $old = Import-Configuration HomeTaxSetting
    $doc = New-Document '{"items":{"70001":9007199254740993},"tax":{"balance":5}}'
    $copy = New-Candidate (Copy-Document $doc)
    $accepted = $taxType.GetMethod('ReceiveTax',$static).Invoke($null,@($copy,'probe',5L,70001))
    if (!$accepted -or $copy.items[70001] -ne 9007199254740998L -or $doc.tax.balance -ne 5L) { throw 'DTO' }
    if ([Math]::DivRem(400000000L,3600000L).Item1 -ne 111L) { throw 'div' }
    $candidateType = $assembly.GetType('IdleProduction')
    if ($candidateType) {
        $advance = $candidateType.GetMethod('Advance',$static)
        $receive = $candidateType.GetMethod('Receive',$static)
        $settings = Import-Configuration IdleSetting
        $rows = Import-Configuration IdleProduction
        $advance.ToString()
        $receive.ToString()
        $rows.Count
        $settings[1048].MaxSeconds
        $copy.idle | ConvertTo-Json
    }
    return
}
$idleType = $assembly.GetType('IdleProduction',$true)
$advance = $idleType.GetMethod('Advance',$static)
$receive = $idleType.GetMethod('Receive',$static)
$settings = Import-Configuration IdleSetting
$rows = Import-Configuration IdleProduction

Test-Case 'qualification-and-migration' {
    $doc = New-Document '{"passedStages":[101001],"items":{"70001":0},"tax":{"collectionReceipts":{"old":91}}}'
    Test-Equal (Step-Clock $doc -300000 $false) $false 'no claim'
    Test-Equal $doc.idle.throughMs 0L 'no retroactive clock'
    $doc = Copy-Document $doc
    Test-Equal (Step-Clock $doc 0) $true 'start'
    Test-Window $doc 101001 0 0 0
    $doc = Copy-Document $doc
    Test-Equal (Step-Clock $doc 0) $false 'no repeated opening'
    [void](Step-Clock $doc 10001)
    Test-Window $doc 101001 10001 10001 400040000
    Test-Equal $doc.tax.collectionReceipts['old'] 91L 'legacy receipt'
    Add-Observation $doc 'eligible after migration'
    $eligible = New-Document '{"passedStages":[101005,101001],"items":{"70001":0}}'
    [void](Step-Clock $eligible 0)
    Test-Window $eligible 101005 0 0 0
    Add-Observation $eligible 'eligible first load'
    $none = New-Document '{"passedStages":[201002,101002],"items":{"70001":0}}'
    Test-Equal (Step-Clock $none 0) $false 'no tier'
    Test-Equal $none.idle.stageId 0 'no stage'
    [void]$none.passedStages.Add(101001)
    [void](Step-Clock $none 88888888)
    Test-Window $none 101001 88888888 0 0
    Add-Observation $none 'real tier requirement model'
}
Test-Case 'claimed-task-receipt' {
    $taskRows = Import-Configuration Task
    $tasks = [Activator]::CreateInstance($assembly.GetType('TaskCollectionEntity',$true))
    $task = [Activator]::CreateInstance($assembly.GetType('TaskEntity',$true),[object[]]@($taskRows[60212]))
    $doc = New-Document '{"passedStages":[101001],"items":{"70001":0}}'
    Test-Equal ($tasks.IsClaimed(60212)) $false 'not issued'
    $tasks.GetType().GetField('tasks',$instance).GetValue($tasks).Add(60212,$task)
    $gate = $settings[1048].RequiredTaskID
    foreach ($status in @('Active','Completed','Claimed')) {
        $task.Restore([long]($status -ne 'Active'),$status)
        Test-Equal ($tasks.IsClaimed($gate)) ($status -eq 'Claimed') 'real claim status'
        Test-Equal (Step-Clock $doc 0 ($tasks.IsClaimed($gate))) ($status -eq 'Claimed') 'start on claim'
        Add-Observation $doc $status
    }
}
Test-Case 'live-projections' {
    $doc = New-Window
    $owner = [Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject($village)
    $village.GetField('state',$instance).SetValue($owner,$doc)
    foreach ($elapsed in @(0,9999,10000,57599999,57600000,57600001)) {
        [void](Step-Clock $doc $elapsed)
        Test-Equal $owner.idleAvailable ($elapsed -ge 10000) 'receive enable'
        Test-Equal $owner.idleFull ($elapsed -ge 57600000) 'red dot'
        Test-Equal $owner.idleGold $doc.idle.pending 'view amount'
        Test-Equal $owner.idleDuration ([Math]::Min(57600000,$elapsed)) 'duration'
    }
    $doc = Invoke-Claim $doc 'reset' 0 57600001 640000
    $village.GetField('state',$instance).SetValue($owner,$doc)
    Test-Equal $owner.idleAvailable $false 'disabled on claim'
    Test-Equal $owner.idleFull $false 'hidden on claim'
}
Test-Case 'all-tiers' {
    Test-Equal $rows.Count 90 'rows'
    Test-Equal $settings[1048].RequiredTaskID 60212 'gate'
    Test-Equal $settings[1048].MinSeconds 10 'minimum'
    Test-Equal $settings[1048].MaxSeconds 57600 'maximum'
    $tiers = @($rows.Values | Sort-Object SourceOrder)
    for ($index=0; $index -lt 90; $index++) {
        $tier = $tiers[$index]
        $doc = New-Window $tier.ID
        [void](Step-Clock $doc 3600000)
        Test-Window $doc $tier.ID 3600000 3600000 (3600000L * $tier.Hourly)
        Test-Equal $doc.items[70001] 0L 'view only'
        Test-Equal $tier.SourceOrder ($index+1) 'order'
        if ($index -in @(0,45,89)) { Add-Observation $doc 'one hour' }
    }
}
Test-Case 'controlled-order-permutation' {
    # The actual IDs sort in the same order. Swap the first two source orders in a detached copy to disambiguate.
    $order = $rows[101001].GetType().GetProperty('SourceOrder')
    try {
        $order.SetValue($rows[101001],2)
        $order.SetValue($rows[101005],1)
        $doc = New-Window 101005
        [void]$doc.passedStages.Add(101001)
        [void](Step-Clock $doc 11000)
        Test-Window $doc 101001 11000 11000 (40500L*11000)
        Add-Observation $doc 'smaller ID wins'
    } finally {
        $order.SetValue($rows[101001],1)
        $order.SetValue($rows[101005],2)
    }
}
Test-Case 'threshold-midnight-and-replay' {
    $doc = New-Window
    $doc = Invoke-Claim $doc 'empty' 0 0 0
    [void](Step-Clock $doc 9999)
    Test-Window $doc 101001 9999 9999 (9999L*40000)
    $doc = Invoke-Claim $doc 'early' 0 9999 0
    Test-Equal $doc.idle.receipts.Count 0 'empty requests'
    Add-Observation $doc '9999'
    $doc = Invoke-Claim (Copy-Document $doc) 'claim' 0 10000 111
    Test-Window $doc 101001 10000 0 400000
    Add-Observation $doc '10000'
    $doc = Invoke-Claim $doc 'claim' 0 10000 0
    $doc = Invoke-Claim (Copy-Document $doc) 'claim' 0 30000 0
    $doc = Invoke-Claim $doc 'next' 0 30000 222
    Test-Window $doc 101001 30000 0 1200000
    Add-Observation $doc 'late replay then new'
}
Test-Case 'fraction-conservation' {
    $doc = New-Window
    $running = 0L
    $paid = 0L
    for ($i=1; $i -le 99; $i++) {
        $running += 10000L+$i
        $whole = [Math]::DivRem(($running*40000L),3600000L).Item1
        $doc = Invoke-Claim $doc "r$i" 0 $running ($whole-$paid)
        if ($i%10 -eq 0) { $doc = Copy-Document $doc }
        $paid = $whole
        Test-Equal ($doc.items[70001]*3600000L+$doc.idle.remainder) ($running*40000L) 'conservation'
    }
    Test-Equal $doc.idle.receipts.Count 99 'independent successes'
    Test-Equal $doc.tax.collections 0L 'idle does not count as tax'
    Add-Observation $doc '99 receipts'
}
Test-Case 'backward-forward-and-restart' {
    $doc = New-Window
    [void](Step-Clock $doc 17500)
    foreach ($t in @(-60000,0,12500,17499,17500)) {
        $doc = Copy-Document $doc
        Test-Equal (Step-Clock $doc $t) $false 'no rollback'
        Test-Window $doc 101001 17500 17500 (17500L*40000)
    }
    $doc = Invoke-Claim $doc 'during-rollback' 0 9000 194
    [void](Step-Clock $doc 17000)
    Test-Window $doc 101001 17500 0 1600000
    $doc = Invoke-Claim $doc 'too-soon' 0 27499 0
    $doc = Invoke-Claim $doc 'new' 0 27500 111
    Test-Window $doc 101001 27500 0 2000000
    Add-Observation $doc 'resumed'
}
Test-Case 'promotion-and-replay' {
    $doc = New-Window
    [void](Step-Clock $doc 5678)
    [void]$doc.passedStages.Add(101005)
    [void](Step-Clock $doc 12345)
    Test-Window $doc 101005 12345 12345 (12345L*40000)
    [void]$doc.passedStages.Add(101001)
    [void](Step-Clock $doc 23456)
    $sum = 12345L*40000+11111L*40500
    Test-Window $doc 101005 23456 23456 $sum
    Add-Observation $doc 'old and new rate'
    $doc = Invoke-Claim $doc 'tier2' 0 23456 ([Math]::DivRem($sum,3600000L).Item1)
    Test-Window $doc 101005 23456 0 ($sum%3600000L)
}
Test-Case 'cap-promotion-late-window' {
    $doc = New-Window
    [void](Step-Clock $doc 57599999)
    Test-Window $doc 101001 57599999 57599999 (57599999L*40000)
    Add-Observation $doc 'cap minus one'
    [void](Step-Clock $doc 57600000)
    Test-Window $doc 101001 57600000 57600000 (57600000L*40000)
    Add-Observation $doc 'full'
    [void]$doc.passedStages.Add(120050)
    [void](Step-Clock $doc 172800000)
    Test-Window $doc 120050 172800000 57600000 (57600000L*40000)
    Add-Observation $doc 'full after final tier'
    $doc = Invoke-Claim (Copy-Document $doc) 'late' 0 259200000 640000
    Test-Window $doc 120050 259200000 0 0
    $doc = Invoke-Claim $doc 'new' 0 259209999 0
    $doc = Invoke-Claim $doc 'future' 0 90000000000 1352000
    Test-Window $doc 120050 90000000000 0 0
    Add-Observation $doc 'new full window'
}
Test-Case 'tax-alone-and-legacy' {
    $doc = New-Document '{"tax":{"balance":60,"collections":1,"collectionReceipts":{"legacy":20}},"items":{"70001":0}}'
    $doc = Invoke-Claim $doc 'legacy' 60 0 0
    $doc = Invoke-Claim $doc 'only-tax' 60 0 60
    Test-Equal $doc.idle.stageId 0 'still closed'
    Test-Equal $doc.idle.throughMs 0L 'no window'
    [void]$doc.passedStages.Add(101001)
    [void](Step-Clock $doc 1000)
    $doc = Invoke-Claim $doc 'only-tax' 0 11000 0
    $doc = Invoke-Claim $doc 'legacy' 0 11000 0
    $doc = Invoke-Claim $doc 'idle' 0 11000 111
    Add-Observation $doc 'legacy replay'
}
Test-Case 'early-tax-and-combined' {
    $doc = New-Window
    $doc.tax.balance = 90L
    $doc = Invoke-Claim $doc 'tax' 31 9999 31
    Test-Window $doc 101001 9999 9999 (9999L*40000)
    Add-Observation $doc 'tax only 9999'
    $doc = Invoke-Claim $doc 'joint' 42 10000 153
    Test-Window $doc 101001 10000 0 400000
    Test-Equal $doc.tax.balance 17L 'later deposits retained'
    Add-Observation $doc 'joint 10000'
    $doc = Invoke-Claim (Copy-Document $doc) 'joint' 17 21000 0
    $doc = Invoke-Claim $doc 'other' 0 21000 122
    Test-Equal $doc.tax.balance 17L 'idle does not consume late tax'
    $doc = Invoke-Claim $doc 'other' 17 21000 0
    $doc = Invoke-Claim $doc 'tail' 17 21000 17
    Add-Observation $doc 'remaining balance'
}
Test-Case 'invalid-overflow-and-retry' {
    $doc = New-Window
    $doc.tax.balance = 18L
    $doc.items[70001] = [long]::MaxValue - 50L
    [void](Step-Clock $doc 11000)
    $doc = Invoke-Claim $doc 'too-much' 19 12000 0
    $doc = Invoke-Claim $doc 'negative' -1 12000 0
    $doc = Invoke-Claim $doc '' 18 12000 0
    $doc = Invoke-Claim $doc 'retry' 18 12000 0
    Test-Window $doc 101001 11000 11000 (11000L*40000)
    Test-Equal $doc.idle.receipts.Count 0 'idle rejected'
    Test-Equal $doc.tax.collectionReceipts.Count 0 'tax rejected'
    Add-Observation $doc 'rejected'
    $doc.items[70001] = 9007199254740993L
    $doc = Invoke-Claim $doc 'retry' 18 12000 151
    Test-Equal $doc.items[70001] 9007199254741144L 'gold above IEEE-754 integer precision'
    Add-Observation $doc 'exact retry'
}
Test-Case 'receipt-sum-overflow' {
    $doc = New-Window
    $doc.tax.balance = [long]::MaxValue
    $doc = Invoke-Claim $doc 'overflow' ([long]::MaxValue) 10000 0
    Add-Observation $doc 'total exceeds Int64'
}
Test-Case 'existing-delivery-and-daily' {
    $doc = New-Document '{"heroGold":600,"heroGoldById":{"129":45},"items":{"70001":0},"tax":{"entries":{"bag":{"heroId":129,"receiptId":"bag","gross":100,"net":78,"tax":22,"materials":[{"itemId":76001,"amount":4}]}}},"passedStages":[101001]}'
    [void](Step-Clock $doc 0)
    $submit = $taxType.GetMethod('SubmitHeroTax',$static)
    Test-Equal ($submit.Invoke($null,@($doc,125,'bag'))) $false 'wrong hero'
    Test-Equal ($submit.Invoke($null,@($doc,129,'bag'))) $true 'right hero'
    Test-Equal ($submit.Invoke($null,@($doc,129,'bag'))) $false 'already delivered'
    $day = $taxType.GetMethod('ReportDay',$static).Invoke($null,@($doc.tax.entries['bag'].submittedUtcTicks))
    $daily = $taxType.GetMethod('DailyTax',$static)
    Test-Equal ($daily.Invoke($null,@($doc.tax.entries.Values,$day))) 22L 'daily before'
    $before = [Newtonsoft.Json.JsonConvert]::SerializeObject($doc.tax.entries)
    $doc = Invoke-Claim $doc 'joint' 22 10000 133
    $doc = Invoke-Claim (Copy-Document $doc) 'idle' 0 20000 111
    Test-Equal ($daily.Invoke($null,@($doc.tax.entries.Values,$day))) 22L 'daily after'
    Test-Equal ([Newtonsoft.Json.JsonConvert]::SerializeObject($doc.tax.entries)) $before 'tax ledger'
    Test-Equal $doc.items[76001] 4L 'materials'
    Test-Equal $doc.items.Count 2 'no extra items'
    Test-Equal $doc.heroGold 600L 'hero wallet'
    Test-Equal $doc.heroGoldById[129] 45L 'other wallet'
    Add-Observation $doc 'deposited and collected'
}

$failed = @($results | Where-Object { $_.error }).Count
[ordered]@{kind='synthetic in-memory calls against the compiled product';utc=[DateTimeOffset]::UtcNow.ToString('O')
    elapsedMs=$timer.ElapsedMilliseconds;hashes=$hashes;baseUnixMs=$clock;cases=$results;failed=$failed
} | ConvertTo-Json -Depth 12
if ($failed -or !$results.Count) { exit 1 }

