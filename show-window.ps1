Add-Type @"
    using System;
    using System.Runtime.InteropServices;
    public class WindowHelper {
        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);
    }
"@

$process = Get-Process -Name "ClipboardTool" -ErrorAction SilentlyContinue
if ($process) {
    $hWnd = $process.MainWindowHandle
    if ($hWnd -ne 0) {
        [WindowHelper]::ShowWindow($hWnd, 5)  # SW_SHOW
        [WindowHelper]::SetForegroundWindow($hWnd)
        Write-Host "Window shown successfully"
    } else {
        Write-Host "MainWindowHandle is 0"
    }
} else {
    Write-Host "ClipboardTool process not found"
}