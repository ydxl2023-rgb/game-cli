param([string]$Project = "$PSScriptRoot/../../client")
$ErrorActionPreference = 'Stop'
Add-Type -Path (Resolve-Path "$Project/Library/ScriptAssemblies/oathx.maths.dll")
Add-Type -Path (Resolve-Path "$Project/Library/ScriptAssemblies/oathx.battle.dll")
$results = [Collections.Generic.List[string]]::new()
function Require([bool]$condition, [string]$message) {
    if (!$condition) { throw $message }
}
function Reject([scriptblock]$operation, [string]$message) {
    $failed = $false
    try { & $operation } catch { $failed = $true }
    Require $failed $message
}
function Serialize-Frame($frame) {
    $commands = @($frame.commands | ForEach-Object {
        "$($_.op):$($_.actorId):$($_.x.Raw):$($_.z.Raw)"
    })
    return "$($frame.fightId):$($frame.tick):$($commands -join ',')"
}
$system = [Oathx.Battle.XFightSystem]::new()
$first = $system.CreateFight(10, [int[]]@(2, 1))
$second = $system.CreateFight(20, [int[]]@(1, 2))
Require ($first.initialFrame.commands[0].actorId -eq 1) 'Initial commands must have stable actor order.'
Require ($second.initialFrame.fightId -eq 20) 'Spawn frame belongs to the wrong fight.'
$frame = $null
Require (!$first.TryStep([ref]$frame)) 'A missing input frame advanced the first fight.'
$quarter = [Oathx.Battle.Maths.f64]::Ratio(1, 4)
$half = [Oathx.Battle.Maths.f64]::Ratio(1, 2)
$inputA = [Oathx.Battle.FightInput]::new(1, $quarter, $quarter)
$inputB = [Oathx.Battle.FightInput]::new(1, $half, $half)
$second.SubmitInputs(1, [Oathx.Battle.FightInput[]]@($inputB))
Require ($second.TryStep([ref]$frame)) 'The second fight stalled behind the first fight.'
Require ($frame.fightId -eq 20 -and $frame.commands[0].x.Raw -eq $half.Raw) 'Second fight has wrong state.'
Require ($first.currentTick -eq 0) 'The first fight advanced with the second fight.'
$first.SubmitInputs(1, [Oathx.Battle.FightInput[]]@($inputA))
Require ($first.TryStep([ref]$frame)) 'First fight failed to advance.'
Require ($frame.fightId -eq 10 -and $frame.commands[0].x.Raw -eq $quarter.Raw) 'Actor state leaked across fights.'
$results.Add('independent actors, inputs, ticks and initial frames')

Reject { $null = $system.CreateFight(10, [int[]]@(1)) } 'Duplicate active fight ID was accepted.'
Reject { $null = $system.CreateFight(30, [int[]]@(1, 1)) } 'Duplicate actor IDs were accepted.'
$valid = $system.CreateFight(30, [int[]]@(1))
Require ($valid.fightId -eq 30) 'Failed creation reserved an ID.'
$results.Add('creation validates IDs without reserving failed instances')

$otherSystem = [Oathx.Battle.XFightSystem]::new()
$foreign = $otherSystem.CreateFight(10, [int[]]@(1))
Require (!$system.DestroyFight($foreign, [ref]$frame)) 'A foreign handle destroyed a registered fight.'
Require ($null -eq $frame) 'Rejected destruction emitted a frame.'
Require ($system.DestroyFight($first, [ref]$frame)) 'Owned handle could not be destroyed.'
Require ($frame.fightId -eq 10 -and $frame.tick -eq 2 -and $frame.commands.Count -eq 2) 'Invalid removal frame.'
Require ($frame.commands[0].op -eq [Oathx.Battle.RenderOp]::Despawn) 'Destruction did not remove actors.'
Require (!$first.TryStep([ref]$frame)) 'Destroyed runtime advanced.'
Reject { $first.SubmitInputs(2, [Oathx.Battle.FightInput[]]@()) } 'Destroyed runtime accepted inputs.'
Require (!$system.DestroyFight($first, [ref]$frame)) 'Repeated destruction succeeded.'
$newFirst = $system.CreateFight(10, [int[]]@(1))
Require (!$system.DestroyFight($first, [ref]$frame)) 'Stale handle destroyed a replacement fight.'
$newFirst.SubmitInputs(1, [Oathx.Battle.FightInput[]]@())
Require ($newFirst.TryStep([ref]$frame)) 'Replacement fight failed after stale handle rejection.'
Require ($system.DestroyFight($newFirst, [ref]$frame)) 'Replacement handle was removed by a stale handle.'
$second.SubmitInputs(2, [Oathx.Battle.FightInput[]]@($inputB))
Require ($second.TryStep([ref]$frame)) 'Destroying the first fight stopped the second fight.'
Require ($frame.commands[0].x.Raw -eq ([Oathx.Battle.Maths.f64]::One).Raw -and $frame.tick -eq 2) 'Second fight lost its position.'
$results.Add('destruction isolation, foreign ownership, ID reuse and stale handles')

function Replay([bool]$reversed) {
    $owner = [Oathx.Battle.XFightSystem]::new()
    $runtime = $owner.CreateFight(99, [int[]]@(2, 1))
    $frames = [Collections.Generic.List[string]]::new()
    $frames.Add((Serialize-Frame $runtime.initialFrame))
    $actorOne = [Oathx.Battle.FightInput]::new(1, $quarter, $quarter)
    $actorTwo = [Oathx.Battle.FightInput]::new(2, $half, $half)
    $inputs = if ($reversed) { $actorTwo, $actorOne } else { $actorOne, $actorTwo }
    if ($reversed) { $runtime.SubmitInputs(2, [Oathx.Battle.FightInput[]]@()) }
    $runtime.SubmitInputs(1, [Oathx.Battle.FightInput[]]$inputs)
    $inputs[0] = [Oathx.Battle.FightInput]::new(1, $half, $quarter)
    if (!$reversed) { $runtime.SubmitInputs(2, [Oathx.Battle.FightInput[]]@()) }
    $next = $null
    Require ($runtime.TryStep([ref]$next)) 'Replay failed to consume the first frame.'
    $frames.Add((Serialize-Frame $next))
    Require ($runtime.TryStep([ref]$next)) 'Replay failed to consume the empty second frame.'
    $frames.Add((Serialize-Frame $next))
    Require ($next.commands.Count -eq 0 -and $next.tick -eq 2) 'Empty frame was dropped.'
    Require ($owner.DestroyFight($runtime, [ref]$next)) 'Replay failed to release the fight.'
    $frames.Add((Serialize-Frame $next))
    return $frames -join '|'
}
Require ((Replay $false) -eq (Replay $true)) 'Input arrival order changed the replay.'
$results.Add('stable replay, out-of-order frames, copied inputs and empty frame advancement')

[ordered]@{
    passed = $true
    assembly = (Resolve-Path "$Project/Library/ScriptAssemblies/oathx.battle.dll").Path
    cases = $results
} | ConvertTo-Json -Depth 4 | Set-Content "$PSScriptRoot/runtime-results.json"
Get-Content "$PSScriptRoot/runtime-results.json"

