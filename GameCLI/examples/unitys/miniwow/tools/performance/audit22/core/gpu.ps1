param([string]$Tag)
$ErrorActionPreference='Stop'
$folder="C:/MWPerf22/$Tag"
$meta=Get-Content "$folder/launch.json" -Raw|ConvertFrom-Json
$ownerId=$meta[3]
while(($process=Get-Process -Id $ownerId -ErrorAction Ignore) -and $process.Path -eq $meta[0][0]){
    $memory=Get-CimInstance Win32_PerfFormattedData_GPUPerformanceCounters_GPUProcessMemory -Filter "Name LIKE 'pid_${ownerId}%'"
    $engine=Get-CimInstance Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine -Filter "Name LIKE 'pid_${ownerId}%engtype_3D'"
    [pscustomobject]@{utc=[DateTimeOffset]::UtcNow.ToUnixTimeSeconds();pid=$ownerId;dedicated=$memory.DedicatedUsage;shared=$memory.SharedUsage;committed=$memory.TotalCommitted;util=$engine.UtilizationPercentage}|Export-Csv "$folder/gpu.csv" -Append -NoTypeInformation
    Start-Sleep -Seconds 55
}
