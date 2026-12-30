#requires -Version 7.0
param([string]$Exe = (Join-Path $PSScriptRoot '../bin/Release/net8.0/task-cli.exe'))
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$Exe = (Get-Item -LiteralPath $Exe).FullName
$root = Join-Path ([IO.Path]::GetTempPath()) ("task-cli-" + [guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Path $root
function Invoke-TaskStep {
    $response = & $Exe --json --project $root @args | ConvertFrom-Json
    if ($LASTEXITCODE -ne 0 -or !$response.ok) {
        throw "$args failed: $($response.error)"
    }
    return $response.data
}
function Assert-TaskStep($ok, $message) {
    if (!$ok) { throw $message }
}
try {
    $null = Invoke-TaskStep init
    $null = Invoke-TaskStep add root '生产任务' --priority 10 --plan 交接
    $null = Invoke-TaskStep add child '下游任务' --depends root --priority 99 --plan 交接
    $null = Invoke-TaskStep add spare '可并行任务' --plan 交接
    $null = Invoke-TaskStep claim --agent 甲
    $null = Invoke-TaskStep note root --agent 甲 --note '已完成第一步'
    $resumed = Invoke-TaskStep claim --agent 甲
    Assert-TaskStep ($resumed.id -eq 'root' -and $resumed.status -eq '开发中') 'Interrupted work skipped'
    $null = Invoke-TaskStep block root --agent 甲 --note '缺测试素材'
    Assert-TaskStep ((Invoke-TaskStep next).id -eq 'spare') 'Blocked branch still runnable'
    $null = Invoke-TaskStep unblock root --agent 甲
    $null = Invoke-TaskStep claim --agent 甲
    $null = Invoke-TaskStep test root --agent 甲
    $handover = Invoke-TaskStep takeover root --agent 乙 --from 甲 --note '接手验收'
    Assert-TaskStep ($handover.agent -eq '乙' -and $handover.status -eq '测试中') 'Handover reset status'
    Assert-TaskStep ((Invoke-TaskStep claim --agent 乙).status -eq '测试中') 'Test not resumed'
    $null = Invoke-TaskStep done root --agent 乙 --evidence '复测通过'
    Assert-TaskStep ((Invoke-TaskStep next).id -eq 'child') 'Successor not available'
    $null = Invoke-TaskStep claim child --agent 甲
    $null = Invoke-TaskStep release child --agent 甲 --note '交还'
    $null = Invoke-TaskStep init
    $events = Invoke-TaskStep history root
    Assert-TaskStep ('已完成第一步' -in $events.note -and '复测通过' -in $events.note) 'Lost history'
    $plan = @{plan=' 批量计划 '; tasks=@(foreach ($i in 1..1000) {
        $item = @{id="P$i"; title="处理批次 $i"}
        if ($i -gt 1) { $item.dependsOn = @("P$($i - 1)") }
        $item
    })}
    $response = $plan | ConvertTo-Json -Depth 5 -Compress | & $Exe --json --project $root import - | ConvertFrom-Json
    Assert-TaskStep ($response.ok -and $response.data.added -eq 1000) 'Batch import failed'
    $selected = Invoke-TaskStep next --plan 批量计划
    Assert-TaskStep ($selected.id -eq 'P1' -and $selected.title -eq '处理批次 1') 'Unexpected queue head'
    $path = Join-Path $root 'changes.json'
    $plan.tasks[0].title = '调整任务'
    $plan | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $path -Encoding utf8
    $result = Invoke-TaskStep import $path --update
    Assert-TaskStep ($result.updated -eq 1 -and $result.unchanged -eq 999) 'Wrong edit count'
    $plan.tasks[0].dependsOn = @('P1000')
    $plan | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $path -Encoding utf8
    $failed = & $Exe --json --project $root import $path --update | ConvertFrom-Json
    Assert-TaskStep (!$failed.ok -and (Invoke-TaskStep next --plan 批量计划).title -eq '调整任务') 'Cycle rollback failed'
    $nested = New-Item -ItemType Directory -Path (Join-Path $root '子项目')
    Push-Location $nested.FullName
    try {
        $absent = & $Exe --json list | ConvertFrom-Json
        Assert-TaskStep (!$absent.ok) 'Nested project used the parent task board'
    } finally {
        Pop-Location
    }
    Write-Output 'PASS task-cli recovery, handover, history, nested project and 1000-task chain'
} finally {
    if ((Resolve-Path -LiteralPath $root).Path -eq $root) {
        Remove-Item -LiteralPath $root -Recurse -Force
    }
}

