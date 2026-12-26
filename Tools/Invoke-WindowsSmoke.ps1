param(
    [Parameter(Mandatory=$true)][string]$PlayerDirectory,
    [Parameter(Mandatory=$true)][string]$OutputDirectory,
    [ValidateSet('release','development')][string]$BuildKind='release',
    [ValidateSet('all','apartment','desktop','player')][string]$ProbeName='all'
)
$ErrorActionPreference='Stop'
if($BuildKind -eq 'release' -and $ProbeName -ne 'all'){throw 'Ordinary boot must not use a Development probe.'}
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

# Development builds only: opt-in real Unity scene/UGUI and camera probes.
# Each runs separately, on actual software D3D11. An unavailable renderer exits/marks SKIP (not PASS).
if($BuildKind -eq 'development'){
    function Invoke-DevelopmentProbe([string]$name,[string]$flag,[string]$directoryFlag,[string]$marker){
        $probeLog=Join-Path $out "$name-Player.log"
        $capture=Join-Path $out "$name-evidence"
        $probe=[Diagnostics.ProcessStartInfo]::new()
        $probe.FileName=$exe;$probe.WorkingDirectory=$root;$probe.UseShellExecute=$false
        foreach($arg in @('-force-d3d11','-force-driver-type-warp','-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-logFile',$probeLog,$flag)){
            $probe.ArgumentList.Add($arg)
        }
        # The growing desktop acceptance route has its own total watchdog; individual input/focus waits remain strict.
        if($name -ceq 'desktop'){$probe.ArgumentList.Add('-streamerDesktopProbeSeconds');$probe.ArgumentList.Add('1200')}
        if ($directoryFlag) { $probe.ArgumentList.Add($directoryFlag) }
        $probe.ArgumentList.Add($capture)
        $test=[Diagnostics.Process]::Start($probe)
        try{
            # RC5 already took close to twelve minutes for the physical software-rendered route.
            # The longer version adds two real purchased encoder tiers and captures. Only its outer
            # process allowance changes; individual gameplay and failure deadlines stay mandatory.
            $minutes=if($name -ceq 'player'){18}elseif($name -ceq 'desktop'){21}else{8}
            $startedUtc=[DateTime]::UtcNow
            $deadline=$startedUtc.AddMinutes($minutes);$focusTries=0
            Write-Host "Starting actual $name probe (hard limit: $minutes min)."
            while(-not $test.WaitForExit(1000)){
                if([DateTime]::UtcNow -gt $deadline){throw "$name timed out after $minutes minutes without a real result."}
                $test.Refresh()
                if($focusTries -lt 3 -and $test.MainWindowHandle -ne [IntPtr]::Zero){$focusTries++;if(Try-FocusProbeWindow $test){$focusTries=3}}
            }
            $text=if(Test-Path $probeLog){Get-Content $probeLog -Raw}else{''}
            if($test.ExitCode -eq 2 -or $text.Contains($marker+'_SKIP')){throw "$name SKIP: WARP renderer/runtime capability unavailable; cannot certify."}
            if($test.ExitCode -ne 0 -or -not $text.Contains($marker+'_PASS')){throw "$name failed (exit $($test.ExitCode)); inspect actual Player.log."}
            # Unity may emit an unhandled exception during teardown AFTER it has logged PASS.
            # Read the complete file only after exit; neither an early marker nor a pretty PNG can mask that.
            python (Join-Path $PSScriptRoot 'verify_player_exceptions.py') $probeLog
            if ($LASTEXITCODE -ne 0) { throw "$name logged an exception or contradictory result; inspect actual Player.log." }
            $pngs=@(Get-ChildItem -LiteralPath $capture -Filter '*.png' -File -ErrorAction SilentlyContinue)
            if($pngs.Count -eq 0){throw "$name has no actual captured Unity PNG evidence."}
            "$name PASS, $($pngs.Count) actual Unity WARP PNG(s)." | Add-Content $summary
        } finally {
            if(-not $test.HasExited){$test.CloseMainWindow() | Out-Null;if(-not $test.WaitForExit(10000)){$test.Kill();$test.WaitForExit()}}
            Write-Host ("{0} probe process ended after {1:F1}s; exit {2}." -f $name,([DateTime]::UtcNow-$startedUtc).TotalSeconds,$test.ExitCode)
        }
    }
    # Run isolated processes independently. A failing art check cannot erase otherwise
    # useful PC/player evidence, and no failed or skipped check can turn into a pass.
    $failures=@()
    foreach ($spec in @(
        @{n='apartment'; flag='-probeStreamerApartment'; dir='-streamerCaptureDir'; marker='STL_APARTMENT_PROBE'},
        @{n='desktop'; flag='-probeStreamerDesktop'; dir='-streamerDesktopCaptureDir'; marker='STL_DESKTOP_PROBE'},
        @{n='player'; flag='-probeApartmentPlayer'; dir=''; marker='STL_PLAYER_PROBE'}
    )) {
        if($ProbeName -ne 'all' -and $spec.n -cne $ProbeName){continue}
        try { Invoke-DevelopmentProbe $spec.n $spec.flag $spec.dir $spec.marker }
        catch {
            $message=($spec.n+': '+$_.Exception.Message)
            $failures+=@($message)
            ('FAIL: '+$message) | Add-Content $summary
        }
    }
    if ($failures.Count -gt 0) { throw ('Development qualification failed: '+($failures -join '; ')) }
    if($ProbeName -eq 'all'){
        "Development Player actual WARP scene/UI/world probes passed; source $env:VERIFIED_BUILD_SHA. Not physical user's GPU or FPS." | Add-Content $summary
    }
    Get-Content $summary
    return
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
        if ($text -match '(?i)(NullReferenceException|MissingReferenceException|InvalidOperationException|ArgumentException|ArgumentOutOfRangeException|InvalidDataException|MissingMethodException|TypeLoadException|IndexOutOfRangeException|FileNotFoundException|Failed to initialize graphics|Failed to initialize D3D11|Failed to create a graphics device|HDRP is not supported|Could not create device|FATAL ERROR)'){
            throw 'Player log contains a bootstrap/runtime/render error. Inspect Player.log.'
        }
        # The command line itself contains -force-d3d11. Require actual renderer output,
        # exact engine version and a native scene-load/managed bootstrap marker instead.
        $deviceReady=($text -match '(?im)^\s*(Version:\s*)?Direct3D\s+11(?:\.\d+)?\s*(?:\[level|$)') -and ($text -match '(?im)^\s*Renderer:\s*\S')
        $engineReady=$text -match '(?im)Initialize engine version:\s*6000\.7\.1f1'
        $sceneReady=($text -match '(?im)^\s*UnloadTime:\s*\d') -or ($text -match 'STL_BOOTSTRAP_READY')
        if ($deviceReady -and $engineReady -and $sceneReady) {
            if ($null -eq $firstGraphics){$firstGraphics=[DateTime]::UtcNow}
            # Give actual runtime initialization and the first software-rendered frames time to settle.
            if (([DateTime]::UtcNow - $firstGraphics) -ge [TimeSpan]::FromSeconds(45)) {
                $boot=$true
                break
            }
        }
    }
    if(-not $boot){throw 'No actual Unity 6000.7.1 Direct3D11 renderer + scene load observed before timeout.'}
    $bootLog=Get-Content -LiteralPath $log -Raw
    if($bootLog.Contains('STL_BOOTSTRAP_READY')){'Actual apartment, camera and game flow bootstrap marker present.' | Add-Content $summary}
    elseif($env:VERIFIED_REQUIRE_BOOTSTRAP -eq 'True'){throw 'Actual apartment bootstrap marker absent from the current Player.'}
    else{'Older build has no explicit apartment bootstrap marker; certify only the graphics process smoke.' | Add-Content $summary}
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
                            $pink=0;$dark=0;$samples=0;$low=1.0;$high=0.0
                            for($y=[int]($h*.15);$y -lt $h*.90;$y+=8){for($x=[int]($w*.10);$x -lt $w*.90;$x+=8){
                                $c=$bitmap.GetPixel($x,$y);[void]$inks.Add((($c.R -shr 4) -shl 8) -bor (($c.G -shr 4) -shl 4) -bor ($c.B -shr 4));$samples++
                                if($c.R -gt 220 -and $c.B -gt 220 -and $c.G -lt 40){$pink++}
                                $l=($c.R*.2126+$c.G*.7152+$c.B*.0722)/255.0
                                $low=[Math]::Min($low,$l);$high=[Math]::Max($high,$l);if($l -lt .012){$dark++}
                            }}
                            if($samples -gt 0 -and $inks.Count -ge 16 -and $pink*100 -lt $samples*2 -and $dark -lt $samples*.985 -and ($high-$low) -ge .035){
                                $bitmap.Save((Join-Path $out 'game-window.png'),[Drawing.Imaging.ImageFormat]::Png)
                                $picture=$true
                            }
                        }
                    } finally {$graphics.Dispose();$bitmap.Dispose()}
                }
            }
        } catch { "Window capture unavailable: $($_.Exception.Message)" | Add-Content $summary }
    }
    "Runtime stayed alive after Unity 6000.7.1 actual D3D11 renderer and scene-load initialization on Windows WARP." | Add-Content $summary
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
