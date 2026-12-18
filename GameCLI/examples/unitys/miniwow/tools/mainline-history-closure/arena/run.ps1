param([ValidateSet("interrupt","resume","verify")] [string]$Role)
$ErrorActionPreference="Stop"
$d='D:\ArenaRecovery_20261218_1654'
$settings = Get-Content "$d/ProjectSettings/ProjectSettings.asset" -Raw
if (!$settings.Contains('companyName: ArenaRecovery_20261218_1654') -or !$settings.Contains('productName: IsolatedTest') -or (Test-Path "$d/ProjectSettings/GameCLIProject.json")) {throw 'Profile not isolated'}
Set-Content "$d/role.txt" $Role
Copy-Item "$PSScriptRoot/ArenaRecoveryBatch.cs.txt" "$d/Assets/Editor/ArenaRecoveryProbe.cs"
$unity='D:\Program Files\Unity 2022.3.61f1\Editor\Unity.exe'
$p=Start-Process -WindowStyle Hidden -PassThru -FilePath $unity -ArgumentList "-batchmode -projectPath $d -job-worker-count 3 -executeMethod ArenaRecoveryProbe.Start -logFile $d/$Role.log"
"$(Get-Date -Format o) $Role start $($p.Id)" | Tee-Object "$d/process.txt" -Append
while (!$p.HasExited) {
    if ($Role -eq 'interrupt' -and (Test-Path "$d/interrupt-battle.json") -and (Select-String "$d/events.txt" -Pattern " $($p.Id) interrupt \d+ battle$" -Quiet)) {
        $p.Kill()
        $p.WaitForExit()
        "$(Get-Date -Format o) $Role killed $($p.Id)" | Tee-Object "$d/process.txt" -Append
        break
    }
    Start-Sleep -Milliseconds 250
}
"$(Get-Date -Format o) $Role exited $($p.Id) code $($p.ExitCode)" | Tee-Object "$d/process.txt" -Append

