param([int]$Player,[string]$Tag)
$ErrorActionPreference='Stop'
if($Tag -notmatch '^[a-zA-Z0-9]+$'){throw 'tag'}
$folder="C:/MWPerf22/$Tag"
$process=Get-Process -Id $Player
if($process.Path -ne 'D:\mwperf22\lf22\Audit.exe'){throw 'unexpected player'}
$main=$process.Threads[0].Id
$out=[IO.StreamWriter]::new("$folder/thread.csv",$false)
try{
    $out.WriteLine('tick,tid,state,reason,cpu100ns,costTicks')
    $index=0
    while(!$process.HasExited){
        $start=[Diagnostics.Stopwatch]::GetTimestamp()
        $process.Refresh()
        $threads=$process.Threads
        $t=$threads[0]
        if($t.Id -ne $main){$t=$threads|Where-Object Id -eq $main|Select-Object -First 1}
        if(!$t){break}
        $state=$t.ThreadState
        $why=if($state -eq 'Wait'){$t.WaitReason}else{'-'}
        $cpu=$t.TotalProcessorTime.Ticks
        $cost=[Diagnostics.Stopwatch]::GetTimestamp()-$start
        $out.WriteLine("$start,$main,$state,$why,$cpu,$cost")
        if((++$index%20) -eq 0){$out.Flush()}
        [Threading.Thread]::Sleep(40)
    }
}catch{if(!$process.HasExited){throw}}finally{$out.Dispose();$process.Dispose()}
