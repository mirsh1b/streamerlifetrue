param(
    [Parameter(Mandatory=$true)][string]$PlayerDirectory,
    [Parameter(Mandatory=$true)][string]$OutputDirectory
)
$ErrorActionPreference='Stop'
# Standard ephemeral Windows CI runner: no Unity license or user's real save involved.
# WARP is the official Unity software DX11 graphics mode. No -nographics or pipeline substitution.
$root=(Resolve-Path $PlayerDirectory).Path
$out=[IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path $out) { throw 'Use an empty evidence directory.' }
New-Item -ItemType Directory -Path $out | Out-Null
$log=Join-Path $out 'Player.log'
$summary=Join-Path $out 'smoke.txt'
$exe=Join-Path $root 'StreamerLifeTrue.exe'
# Request focus only for the process we launched on this ephemeral Windows runner.
# If the runner has no interactive desktop, do not fake focus or suppress game policy.
try {
    Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class StlProbeFocus {
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr handle);
    [DllImport("user32.dll")] public static extern bool ShowWindowAsync(IntPtr handle, int command);
}
'@
} catch { "Could not initialize optional window focus helper: $($_.Exception.Message)" | Add-Content $summary }
function Try-FocusProbeWindow([Diagnostics.Process]$target) {
    try {
        $target.Refresh()
        if($target.HasExited -or $target.MainWindowHandle -eq [IntPtr]::Zero){return $false}
        [void][StlProbeFocus]::ShowWindowAsync($target.MainWindowHandle,9)
        return [StlProbeFocus]::SetForegroundWindow($target.MainWindowHandle)
    } catch { return $false }
}

$start=[Diagnostics.ProcessStartInfo]::new()
$start.FileName=$exe
$start.WorkingDirectory=$root
$start.UseShellExecute=$false
foreach($arg in @('-force-d3d11','-force-driver-type-warp','-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-logFile',$log)){
    $start.ArgumentList.Add($arg)
}
$process=$null
$started=[DateTime]::UtcNow
$boot=$false
$picture=$false
try {
    $process=[Diagnostics.Process]::Start($start)
    $deadline=$started.AddMinutes(4)
    $firstGraphics=$null
    $focusTries=0
    while([DateTime]::UtcNow -lt $deadline) {
        Start-Sleep -Seconds 3
        $process.Refresh()
        if ($process.HasExited) { throw "Player exited before smoke finished ($($process.ExitCode))." }
        if($focusTries -lt 3 -and $process.MainWindowHandle -ne [IntPtr]::Zero){
            $focusTries++;if(Try-FocusProbeWindow $process){$focusTries=3}
        }
        $text=if(Test-Path $log){ Get-Content -LiteralPath $log -Raw }else{''}
        if ($text -match '(?i)(NullReferenceException|MissingReferenceException|InvalidOperationException|ArgumentException|ArgumentOutOfRangeException|InvalidDataException|MissingMethodException|TypeLoadException|IndexOutOfRangeException|FileNotFoundException|Failed to initialize graphics|Failed to create a graphics device|HDRP is not supported|Could not create device|FATAL ERROR)'){
            throw 'Player log contains a bootstrap/runtime/render error. Inspect Player.log.'
        }
        if ($text -match '(?i)(Direct3D 11|Direct3D11|D3D11)') {
            if ($null -eq $firstGraphics){$firstGraphics=[DateTime]::UtcNow}
            # Give actual runtime initialization and the first software-rendered frames time to settle.
            if (([DateTime]::UtcNow - $firstGraphics) -ge [TimeSpan]::FromSeconds(45)) {
                $boot=$true
                break
            }
        }
    }
    if(-not $boot){throw 'No actual Direct3D11 graphics initialization observed before timeout.'}
    # The window may be unavailable in the runner's desktop session. Capture only the started
    # Player window, never the desktop or other apps. WARP may render but PrintWindow may not expose it.
    if($process.MainWindowHandle -ne [IntPtr]::Zero) {
        try {
            Add-Type -AssemblyName System.Drawing
            Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class StlWindowCapture {
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left,Top,Right,Bottom; }
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr d, uint flags);
}
'@
            $rect=New-Object 'StlWindowCapture+RECT'
            if([StlWindowCapture]::GetWindowRect($process.MainWindowHandle,[ref]$rect)){
                $w=$rect.Right-$rect.Left;$h=$rect.Bottom-$rect.Top
                if($w -ge 400 -and $h -ge 300 -and $w -le 4000 -and $h -le 3000){
                    $bitmap=[Drawing.Bitmap]::new($w,$h)
                    $graphics=[Drawing.Graphics]::FromImage($bitmap)
                    try {
                        $hdc=$graphics.GetHdc()
                        try {$printed=[StlWindowCapture]::PrintWindow($process.MainWindowHandle,$hdc,2)}
                        finally {$graphics.ReleaseHdc($hdc)}
                        if($printed){
                            $inks=[Collections.Generic.HashSet[int]]::new()
                            $pink=0;$samples=0
                            for($y=8;$y -lt $h;$y+=8){for($x=8;$x -lt $w;$x+=8){
                                $c=$bitmap.GetPixel($x,$y);[void]$inks.Add((($c.R -shr 4) -shl 8) -bor (($c.G -shr 4) -shl 4) -bor ($c.B -shr 4));$samples++
                                if($c.R -gt 220 -and $c.B -gt 220 -and $c.G -lt 40){$pink++}
                            }}
                            if($inks.Count -ge 16 -and $pink*100 -lt $samples*2){
                                $bitmap.Save((Join-Path $out 'game-window.png'),[Drawing.Imaging.ImageFormat]::Png)
                                $picture=$true
                            }
                        }
                    } finally {$graphics.Dispose();$bitmap.Dispose()}
                }
            }
        } catch { "Window capture unavailable: $($_.Exception.Message)" | Add-Content $summary }
    }
    "Runtime stayed alive after D3D11 device initialization on Windows WARP." | Add-Content $summary
    "Window capture available: $picture. No GPU/FPS, control, gameplay, or complete PlayMode certification." | Add-Content $summary
    "Source: $env:VERIFIED_BUILD_SHA" | Add-Content $summary
    if(-not $picture){'No actual window screenshot; do not infer visual quality.' | Add-Content $summary}
    Get-Content $summary
} catch {
    "FAIL: $($_.Exception.Message)" | Add-Content $summary
    throw
} finally {
    if($null -ne $process -and -not $process.HasExited){
        # Stop only the specific test process that this script started.
        $process.CloseMainWindow() | Out-Null
        if(-not $process.WaitForExit(10000)){$process.Kill();$process.WaitForExit()}
    }
}
