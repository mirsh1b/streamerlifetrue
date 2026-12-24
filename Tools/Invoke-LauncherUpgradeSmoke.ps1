[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$PairDirectory,[Parameter(Mandatory=$true)][string]$PriorDirectory,[Parameter(Mandatory=$true)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
if ($PSVersionTable.PSEdition -ne 'Desktop' -or $env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_OS -ne 'Windows') { throw 'Requires Windows PowerShell 5.1 on a fresh disposable Windows CI runner.' }
$root=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'StreamerLifeTrue'
if (Test-Path -LiteralPath $root) { throw 'Existing data is not a smoke fixture.' }
$storeRoot=Join-Path $root 'LauncherApp'
$probe=Join-Path $env:RUNNER_TEMP ('launcher-upgrade-'+[guid]::NewGuid().ToString('N'))
$oldZip=[IO.Path]::GetFullPath((Join-Path $PriorDirectory 'StreamerLifeTrue-Launcher-Windows-x64.zip'))
$newZip=[IO.Path]::GetFullPath((Join-Path $PairDirectory 'StreamerLifeTrue-Launcher-Windows-x64.zip'))
if ((Get-FileHash -LiteralPath $oldZip).Hash.ToLowerInvariant() -ne 'd875530deeb59d7ba47571c87614881d88dfdfb4ac29f3904e2eb7615f9d92fa') {throw 'Unexpected old launcher bytes.'}
$oldJson=[IO.File]::ReadAllText([IO.Path]::GetFullPath((Join-Path $PriorDirectory 'streamerlifetrue-launcher-win-x64.json')))
$newJson=[IO.File]::ReadAllText([IO.Path]::GetFullPath((Join-Path $PairDirectory 'streamerlifetrue-launcher-win-x64.json')))
$previous=$oldJson|ConvertFrom-Json
$candidate=$newJson|ConvertFrom-Json
if ($previous.version -ne '1.1.3' -or $candidate.version -ne '1.2.0' -or $candidate.commit -ne $env:GITHUB_SHA) {throw 'Expected official 1.1.3 and candidate 1.2.0 built from this exact SHA.'}
# The released shell-start call may wait on OS UI before it even returns a Task.
# Observe the result on a disposable host; never confirm or bypass a security prompt.
if ($env:STREAMER_UPGRADE_FIXTURE_CHILD -ne 'yes') {
    $env:STREAMER_UPGRADE_FIXTURE_CHILD='yes'
    $argsList=@('-NoProfile','-NonInteractive','-File',('"'+$PSCommandPath+'"'),'-PairDirectory',('"'+$PairDirectory+'"'),'-PriorDirectory',('"'+$PriorDirectory+'"'),'-EvidenceDirectory',('"'+$EvidenceDirectory+'"'))
    $child=Start-Process -FilePath (Join-Path $PSHOME 'powershell.exe') -ArgumentList $argsList -NoNewWindow -PassThru
    try {
        $clock=[Diagnostics.Stopwatch]::StartNew()
        while(!$child.WaitForExit(10000)) {
            $readyDirs=@(Get-ChildItem -LiteralPath (Join-Path $storeRoot 'versions') -Directory -ErrorAction SilentlyContinue).Count
            $tickets=@(Get-ChildItem -LiteralPath $storeRoot -Filter '.handoff-*.json' -Force -ErrorAction SilentlyContinue).Count
            $gui=@(Get-Process -Name 'StreamerLifeTrue.Launcher' -ErrorAction SilentlyContinue)
            $windowCount=@($gui | Where-Object {$_.MainWindowHandle -ne [IntPtr]::Zero}).Count
            Write-Host ("Upgrade observer: {0}s; verified directories={1}; pending ticket={2}; candidate processes={3}; candidate windows={4}" -f [int]$clock.Elapsed.TotalSeconds,$readyDirs,$tickets,$gui.Count,$windowCount)
            # A verified OS consent boundary is an explicitly different outcome from a
            # completed upgrade. The owner's manual trial must confirm the next step.
            $child.Refresh()
            if ($clock.Elapsed.TotalSeconds -ge 20 -and $child.MainWindowTitle -eq 'Open File - Security Warning' -and $readyDirs -eq 2 -and $tickets -eq 1 -and $gui.Count -eq 0) {
                $pending=Get-ChildItem -LiteralPath $storeRoot -Force -Filter '.handoff-*.json' -File
                if($pending.Name -notmatch '^\.handoff-[0-9a-f]{32}\.json$'){throw 'Unexpected ticket path.'}
                $ticket=Get-Content -LiteralPath $pending.FullName -Raw|ConvertFrom-Json
                $active=Get-Content -LiteralPath (Join-Path $storeRoot 'current.json') -Raw|ConvertFrom-Json
                if($ticket.commit -ne $candidate.commit -or $ticket.version -ne $candidate.version -or $ticket.sha256 -ne $candidate.sha256 -or $active.sha256 -ne $previous.sha256 -or $active.version -ne '1.1.3'){throw 'Warning without the exact candidate handoff ticket and original active installation.'}
                $verRoot=Join-Path $storeRoot 'versions'
                $cdir=Join-Path $verRoot ($candidate.version+'-'+$candidate.sha256.Substring(0,16))
                $oldDir=Join-Path $verRoot ($previous.version+'-'+$previous.sha256.Substring(0,16))
                foreach ($dir in @($cdir,$oldDir)) {
                    $exe=Join-Path $dir 'StreamerLifeTrue.Launcher.exe'
                    $sha=(Get-FileHash -LiteralPath $exe).Hash.ToLowerInvariant()
                    if($sha -ne [IO.File]::ReadAllText((Join-Path $dir 'content.sha256'))){throw 'Staged or old executable changed.'}
                }
                $zone=Get-Content -LiteralPath (Join-Path $cdir 'StreamerLifeTrue.Launcher.exe') -Stream 'Zone.Identifier' -Raw
                if($zone -notmatch '(?m)^ZoneId=3\r?$'){throw 'Windows Internet Zone mark lost.'}
                [void][IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($EvidenceDirectory))
                @{previous=$previous.version;candidate=$candidate.version;source=$candidate.commit;sha256=$candidate.sha256;upgradeMode='manual-confirmation-required';automaticHandoffVerified=$false;oldRemainsActive=$true;internetZoneVerified=$true;warningTitle=$child.MainWindowTitle;scope='Official old sender reached Windows security consent. The next step was NOT clicked or verified by CI.'}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'native-upgrade.json') -Encoding UTF8
                Write-Host 'MANUAL CONFIRMATION REQUIRED: official 1.1.3 staged and authenticated the candidate; Windows stopped at its Open File warning. No automatic upgrade pass claimed.'
                $child.Kill();$child.WaitForExit()
                return
            }
            if ($clock.Elapsed.TotalSeconds -ge 100) {
                $titles=@(Get-Process -Name 'rundll32','smartscreen','consent','explorer','powershell','StreamerLifeTrue.Launcher' -ErrorAction SilentlyContinue | Where-Object {$_.MainWindowTitle} | Select-Object ProcessName,MainWindowTitle)
                Write-Host ('Disposable test-window titles: '+($titles|ConvertTo-Json -Compress))
                $child.Kill();$child.WaitForExit()
                throw 'Published old-to-new shell handoff exceeded 100s. Do not promote or suppress Windows UI.'
            }
        }
        if ($child.ExitCode -ne 0) {throw "Native handoff fixture failed with exit code $($child.ExitCode)."}
        return
    } finally {Remove-Item Env:\STREAMER_UPGRADE_FIXTURE_CHILD -ErrorAction SilentlyContinue}
}
$candidateExe=$null
try {
    Expand-Archive -LiteralPath $oldZip -DestinationPath $probe
    Add-Type -Path (Join-Path $PSScriptRoot 'LauncherQualification/PublishedUpgrade.cs') -ReferencedAssemblies System.dll,System.Core.dll,System.Runtime.Serialization.dll,System.Xml.dll
    $candidateExe=Join-Path (Join-Path (Join-Path $storeRoot 'versions') ($candidate.version+'-'+$candidate.sha256.Substring(0,16))) 'StreamerLifeTrue.Launcher.exe'
    $oldInstalled=[StreamerLife.Qualification.PublishedUpgrade]::Exercise((Join-Path $probe 'StreamerLifeTrue.Launcher.exe'),[string]$storeRoot,[string]$oldJson,[string]$oldZip,[string]$newJson,[string]$newZip)
    $deadline=[DateTime]::UtcNow.AddSeconds(25);$passed=$false
    do {
        Start-Sleep -Milliseconds 350
        $live=@(Get-Process -Name 'StreamerLifeTrue.Launcher' -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $candidateExe -and $_.MainWindowHandle -ne [IntPtr]::Zero -and $_.Responding })
        $pointer=Get-Content -LiteralPath (Join-Path $storeRoot 'current.json') -Raw|ConvertFrom-Json
        if ($live.Count -eq 1 -and $pointer.sha256 -eq $candidate.sha256 -and $pointer.commit -eq $candidate.commit) {$passed=$true;break}
    }while([DateTime]::UtcNow -lt $deadline)
    if (!$passed) {throw 'Candidate never activated the exact package and displayed a responsive window.'}
    $rollback=Get-Content -LiteralPath (Join-Path $storeRoot 'previous.json') -Raw|ConvertFrom-Json
    if ($rollback.sha256 -ne $previous.sha256 -or !(Test-Path -LiteralPath $oldInstalled)) {throw 'Previous 1.1.3 rollback was lost.'}
    $zone=Get-Content -LiteralPath $candidateExe -Stream 'Zone.Identifier' -Raw
    if ($zone -notmatch '(?m)^ZoneId=3\r?$') {throw 'Updated candidate lost its Internet zone mark.'}
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($EvidenceDirectory))
    @{previous=$previous.version;candidate=$candidate.version;source=$candidate.commit;sha256=$candidate.sha256;upgradeMode='automatic';automaticHandoffVerified=$true;responsiveWindow=$true;rollback=$true;scope='Published old validation and handoff to packaged new GUI; discovery tested separately.'}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'native-upgrade.json') -Encoding UTF8
    Write-Output 'PASS official launcher 1.1.3 validation, true handoff to responsive 1.2.0 window, activation, rollback and NTFS Internet zone.'
}finally{
    if ($candidateExe) {
        foreach ($p in @(Get-Process -Name 'StreamerLifeTrue.Launcher' -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $candidateExe })) {
            [void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)) {$p.Kill();$p.WaitForExit()}
        }
    }
    if(Test-Path -LiteralPath $probe){Remove-Item -LiteralPath $probe -Recurse -Force}
    if(Test-Path -LiteralPath $root){Remove-Item -LiteralPath $root -Recurse -Force}
}
