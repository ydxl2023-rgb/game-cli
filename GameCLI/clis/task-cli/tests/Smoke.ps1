#requires -Version 7.0
param([string]$Exe = (Join-Path $PSScriptRoot '../bin/Release/net8.0/task-cli.exe'))
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$Exe = (Get-Item -LiteralPath $Exe).FullName
$root = Join-Path ([IO.Path]::GetTempPath()) ("task-cli-" + [guid]::NewGuid().ToString('N'))
$main = Join-Path $root '项目 A'
$second = Join-Path $root '项目 B'
$plan = Join-Path $root '任务.json'
$encoding = [Console]::OutputEncoding
function Assert-TaskResult($condition, $message) { if (!$condition) { throw $message } }
function Read-TaskResult($raw, $code, $command) {
    $result = $raw | ConvertFrom-Json
    Assert-TaskResult ($result.ok -is [bool] -and $result.ok -eq ($code -eq 0)) "$command (exit $code) $raw"
    if (!$result.ok) { Assert-TaskResult ($null -ne $result.error) "$command missing error $raw" }
    return $result
}
function Invoke-TaskCli([switch]$Reject, [switch]$Other) {
    $project = if ($Other) { $second } else { $main }
    $raw = & $Exe --project $project --json @args
    $result = Read-TaskResult $raw $LASTEXITCODE "$args"
    Assert-TaskResult ($result.ok -eq !$Reject) "$args returned $raw"
    if (!$Reject) { return $result }
}
function Write-TaskPlan([array]$tasks) {
    @{ plan = '冒烟测试'; tasks = $tasks } | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $plan -Encoding utf8
}
$null = New-Item -ItemType Directory -Path $root
Push-Location -LiteralPath $root
$processes = @()
try {
    [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
    $null = New-Item -ItemType Directory -Path $main, $second
    $null = Invoke-TaskCli init
    $null = Invoke-TaskCli -Other init
    $a = @{ id = 'a'; title = '集成'; priority = 10; acceptance = '集成通过'; dependsOn = @('b') }
    $b = @{ id = 'b'; title = '构建'; priority = 5; acceptance = '构建成功' }
    $c = @{ id = 'c'; title = '文档'; priority = 1; acceptance = '示例可用' }
    Write-TaskPlan @($c, $a)
    Invoke-TaskCli -Reject import $plan
    Assert-TaskResult ((Invoke-TaskCli list).data.Count -eq 0) 'Missing dependency left partial data'
    Write-TaskPlan @($c, $a, ($b + @{ dependsOn = @('a') }))
    Invoke-TaskCli -Reject import $plan
    Assert-TaskResult ((Invoke-TaskCli list).data.Count -eq 0) 'Cycle left partial data'
    Write-TaskPlan @($c, $a, $b)
    $null = Invoke-TaskCli import $plan
    Assert-TaskResult ((Invoke-TaskCli -Other list).data.Count -eq 0) 'Tasks leaked across projects'
    $null = Invoke-TaskCli -Other import $plan
    Assert-TaskResult ((Invoke-TaskCli next).data.id -eq 'b') 'Expected highest unblocked priority'
    Invoke-TaskCli -Reject claim a --agent alice
    Invoke-TaskCli -Reject test b --agent alice
    $claimed = (Invoke-TaskCli claim --agent alice).data
    Assert-TaskResult ($claimed.id -eq 'b' -and $claimed.status -eq '开发中') 'Auto-claim failed'
    $null = Invoke-TaskCli import $plan
    Assert-TaskResult ((Invoke-TaskCli show b).data.status -eq '开发中') 'Import reset active task'
    Invoke-TaskCli -Reject done b --agent alice --evidence '跳过测试'
    Invoke-TaskCli -Reject test b --agent bob
    $null = Invoke-TaskCli test b --agent alice
    Assert-TaskResult ((Invoke-TaskCli show b).data.status -eq '测试中') 'Test transition failed'
    Invoke-TaskCli -Reject done b --agent bob --evidence '他人提交'
    Invoke-TaskCli -Reject done b --agent alice
    $null = Invoke-TaskCli rework b --agent alice --note '补充测试'
    Assert-TaskResult ((Invoke-TaskCli show b).data.status -eq '开发中') 'Rework failed'
    $null = Invoke-TaskCli test b --agent alice
    $null = Invoke-TaskCli done b --agent alice --evidence '构建通过'
    $null = Invoke-TaskCli import $plan
    Assert-TaskResult ((Invoke-TaskCli list).data.Count -eq 3) 'Repeated import duplicated tasks'
    Assert-TaskResult ((Invoke-TaskCli show b).data.status -eq '完成') 'Import reset completed task'
    Assert-TaskResult ((Invoke-TaskCli -Other show b).data.status -eq '未开发') 'State leaked across projects'
    Assert-TaskResult ((Invoke-TaskCli next).data.id -eq 'a') 'Dependency did not unlock'

    # Start both claimants before waiting for either process.
    foreach ($agent in 'alice', 'bob') {
        $info = [Diagnostics.ProcessStartInfo]::new($Exe)
        $info.UseShellExecute = $false
        $info.CreateNoWindow = $true
        $info.WorkingDirectory = $root
        $info.RedirectStandardOutput = $true
        $info.StandardOutputEncoding = [Text.Encoding]::UTF8
        foreach ($arg in '--project', $main, '--json', 'claim', 'a', '--agent', $agent) { $info.ArgumentList.Add($arg) }
        $processes += [Diagnostics.Process]::Start($info)
    }
    $wins = 0
    foreach ($process in $processes) {
        $output = $process.StandardOutput.ReadToEndAsync()
        Assert-TaskResult ($process.WaitForExit(20000)) 'Concurrent claim timed out'
        $result = Read-TaskResult $output.Result $process.ExitCode 'claim a'
        if ($result.ok) {
            Assert-TaskResult ($result.data.id -eq 'a' -and $result.data.status -eq '开发中') 'Wrong claim result'
            $winner = $process.StartInfo.ArgumentList[-1]
            $wins++
        }
    }
    Assert-TaskResult ($wins -eq 1 -and (Invoke-TaskCli show a).data.status -eq '开发中') 'Expected one winner'
    $null = Invoke-TaskCli test a --agent $winner
    Assert-TaskResult ((Invoke-TaskCli claim --agent carol).data.id -eq 'c') 'Expected last available task'
    $empty = Invoke-TaskCli next
    Assert-TaskResult ('data' -in $empty.PSObject.Properties.Name -and $null -eq $empty.data) 'Expected null next'
    Write-Output 'PASS task-cli smoke tests'
} finally {
    foreach ($process in $processes) {
        if (!$process.HasExited) { $process.Kill(); $process.WaitForExit() }
        $process.Dispose()
    }
    Pop-Location
    [Console]::OutputEncoding = $encoding
    if ((Resolve-Path -LiteralPath $root).Path -eq $root) { Remove-Item -LiteralPath $root -Recurse -Force }
}
