param([Parameter(Mandatory=$true)][string]$Output)
$ErrorActionPreference = 'Stop'
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class ChapterTwoForegroundWindow {
 [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hwnd);
 [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hwnd);
 [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
 [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hwnd,int command);
 [DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr hwnd);
 [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hwnd,IntPtr processId);
 [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
 [DllImport("user32.dll")] public static extern bool AttachThreadInput(uint source,uint target,bool attach);
}
'@
$editor = @(Get-Process Unity | Where-Object { $_.MainWindowHandle -ne 0 -and $_.MainWindowTitle -like 'client - App*' })
if ($editor.Count -ne 1) { throw 'Expected one explicit Miniwow App Editor window.' }
$handle = $editor[0].MainWindowHandle
$before = [ordered]@{ foreground=($handle -eq [ChapterTwoForegroundWindow]::GetForegroundWindow()); iconic=[ChapterTwoForegroundWindow]::IsIconic($handle); visible=[ChapterTwoForegroundWindow]::IsWindowVisible($handle) }
$controlPath = Join-Path (Split-Path -Parent $Output) 'native-foreground-control.json'
if (Test-Path -LiteralPath $controlPath) {
    $control = Get-Content -LiteralPath $controlPath -Raw | ConvertFrom-Json
    if ($control.disableReactivation -eq $true) {
        $record = [ordered]@{ utc=[DateTime]::UtcNow.ToString('O'); processId=$editor[0].Id; hwnd=$handle.ToInt64(); title=$editor[0].MainWindowTitle; before=$before; after=$before; observingOnly=$true; controlPath=$controlPath; reason=$control.reason }
        $record | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $Output -Encoding utf8
        $record | ConvertTo-Json -Depth 5
        exit 0
    }
}
[void][ChapterTwoForegroundWindow]::ShowWindow($handle,9)
$accepted = [ChapterTwoForegroundWindow]::SetForegroundWindow($handle)
$attached = $false
if ($handle -ne [ChapterTwoForegroundWindow]::GetForegroundWindow()) {
    $currentThread = [ChapterTwoForegroundWindow]::GetCurrentThreadId()
    $foregroundThread = [ChapterTwoForegroundWindow]::GetWindowThreadProcessId([ChapterTwoForegroundWindow]::GetForegroundWindow(),[IntPtr]::Zero)
    try {
        $attached = [ChapterTwoForegroundWindow]::AttachThreadInput($currentThread,$foregroundThread,$true)
        [void][ChapterTwoForegroundWindow]::BringWindowToTop($handle)
        $accepted = [ChapterTwoForegroundWindow]::SetForegroundWindow($handle)
    }
    finally { if ($attached) { [void][ChapterTwoForegroundWindow]::AttachThreadInput($currentThread,$foregroundThread,$false) } }
}
$shellActivated = $null
if ($handle -ne [ChapterTwoForegroundWindow]::GetForegroundWindow()) {
    $shell = New-Object -ComObject WScript.Shell
    try { $shellActivated = $shell.AppActivate($editor[0].Id) }
    finally { [void][Runtime.InteropServices.Marshal]::ReleaseComObject($shell) }
}
$after = [ordered]@{ foreground=($handle -eq [ChapterTwoForegroundWindow]::GetForegroundWindow()); iconic=[ChapterTwoForegroundWindow]::IsIconic($handle); visible=[ChapterTwoForegroundWindow]::IsWindowVisible($handle) }
$record = [ordered]@{ utc=[DateTime]::UtcNow.ToString('O'); processId=$editor[0].Id; hwnd=$handle.ToInt64(); title=$editor[0].MainWindowTitle; before=$before; temporaryInputQueueAttached=$attached; setForegroundAccepted=$accepted; shellAppActivateAccepted=$shellActivated; after=$after }
$record | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $Output -Encoding utf8
$record | ConvertTo-Json -Depth 5
if (-not $after.foreground -or $after.iconic -or -not $after.visible) { throw 'Native Editor foreground precondition was not established.' }
