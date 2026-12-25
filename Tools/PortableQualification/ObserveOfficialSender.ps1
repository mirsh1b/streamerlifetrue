[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$PairDirectory,
      [Parameter(Mandatory=$true)][string]$PriorDirectory,
      [Parameter(Mandatory=$true)][string]$EvidenceDirectory,
      [switch]$Worker)
$ErrorActionPreference='Stop'
if ($PSVersionTable.PSEdition -ne 'Desktop' -or $env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_OS -ne 'Windows') {throw 'Fresh disposable Windows Actions worker required.'}
$root=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'StreamerLifeTrue'
$storeRoot=Join-Path $root 'LauncherApp'
$oldZip=[IO.Path]::GetFullPath((Join-Path $PriorDirectory 'StreamerLifeTrue-Launcher-Windows-x64.zip'))
$newZip=[IO.Path]::GetFullPath((Join-Path $PairDirectory 'StreamerLifeTrue-Launcher-Windows-x64.zip'))
$oldJson=[IO.File]::ReadAllText([IO.Path]::GetFullPath((Join-Path $PriorDirectory 'streamerlifetrue-launcher-win-x64.json')))
$newJson=[IO.File]::ReadAllText([IO.Path]::GetFullPath((Join-Path $PairDirectory 'streamerlifetrue-launcher-win-x64.json')))
$previous=$oldJson|ConvertFrom-Json
$candidate=$newJson|ConvertFrom-Json
$expectedOld='c911e1db6900dd917e60436b59e7c56f1d87f6bd384c4d8e959fa816192287f3'
if ($previous.repo -ne 'mirsh1b/streamerlifetrue' -or $previous.version -ne '1.2.0' -or $previous.commit -ne '010d9bda7a73a83dd2b88c278486be6a59637bc5' -or $previous.sha256 -ne $expectedOld -or $previous.sizeBytes -ne 185991 -or (Get-FileHash -LiteralPath $oldZip).Hash.ToLowerInvariant() -ne $expectedOld -or (Get-Item -LiteralPath $oldZip).Length -ne 185991){throw 'Not the immutable ordinary launcher-1.2.0 pair.'}
if ($candidate.repo -ne $previous.repo -or $candidate.version -ne '1.2.1' -or $candidate.commit -ne $env:CANDIDATE_SOURCE -or $candidate.sha256 -ne (Get-FileHash -LiteralPath $newZip).Hash.ToLowerInvariant() -or $candidate.sizeBytes -ne (Get-Item -LiteralPath $newZip).Length){throw 'Wrong candidate pair.'}
$verRoot=Join-Path $storeRoot 'versions'
$cdir=Join-Path $verRoot ($candidate.version+'-'+$candidate.sha256.Substring(0,16))
$odir=Join-Path $verRoot ($previous.version+'-'+$previous.sha256.Substring(0,16))
$newExe=Join-Path $cdir 'StreamerLifeTrue.Launcher.exe'
$oldExe=Join-Path $odir 'StreamerLifeTrue.Launcher.exe'
if ($Worker){
    if (Test-Path -LiteralPath $root){throw 'Existing profile must not be altered.'}
    $probe=Join-Path $env:RUNNER_TEMP ('launcher121-old-'+[guid]::NewGuid().ToString('N'))
    Expand-Archive -LiteralPath $oldZip -DestinationPath $probe
    $old=Join-Path $probe 'StreamerLifeTrue.Launcher.exe'
    if ((Get-FileHash -LiteralPath $old).Hash.ToLowerInvariant() -ne 'b1ca560153204584777bf09429b1d11817f1d49ec79777b040409edb35cc1cca'){throw 'Wrong old executable.'}
    Add-Type -Path (Join-Path $PSScriptRoot 'PublishedUpgrade121.cs') -ReferencedAssemblies System.dll,System.Core.dll,System.Runtime.Serialization.dll,System.Xml.dll
    # Exercise actual old Unpack/Verified/Activate/Try. Never launch by an alternate API.
    [void][StreamerLife.PortableQualification.PublishedUpgrade121]::Exercise($old,[string]$storeRoot,[string]$oldJson,[string]$oldZip,[string]$newJson,[string]$newZip)
    Write-Host 'OLD 1.2.0 sender received real candidate ready event.'
    exit 0
}
if ((Test-Path -LiteralPath $root) -or (Test-Path -LiteralPath $EvidenceDirectory) -or @(Get-Process -Name 'StreamerLifeTrue.Launcher' -ErrorAction SilentlyContinue).Count -ne 0){throw 'Existing launcher/profile/evidence is not a test fixture.'}
[void][IO.Directory]::CreateDirectory($EvidenceDirectory)
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
function OwnGui {
    @(Get-Process -Name 'StreamerLifeTrue.Launcher' -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $newExe -and $_.Responding })
}
function KnownFolderPrompt($process) {
    # Read only this candidate's UI. Never invoke a folder picker or a Windows consent action.
    try {
        $condition=New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ProcessIdProperty,[int]$process.Id)
        $windows=[System.Windows.Automation.AutomationElement]::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children,$condition)
        $needle=(-join [char[]] @(1042,1099,1073,1077,1088,1080,1090,1077,32,1087,1072,1087,1082,1091,32,1080,1075,1088,1099,32,1080,32,1083,1072,1091,1085,1095,1077,1088,1072,46,32,1057,1090,1072,1088,1099,1077,32,1092,1072,1081,1083,1099,32,1086,1089,1090,1072,1085,1091,1090,1089,1103,32,1085,1072,32,1084,1077,1089,1090,1077,46))
        $nameCondition=New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty,$needle)
        foreach($window in $windows) {
            if($window.Current.Name -eq $needle){return $true}
            if($null -ne $window.FindFirst([System.Windows.Automation.TreeScope]::Descendants,$nameCondition)){return $true}
        }
    } catch { }
    return $false
}
function CheckGeneration {
    foreach ($dir in @($cdir,$odir)){
        $exe=Join-Path $dir 'StreamerLifeTrue.Launcher.exe'
        if (!(Test-Path -LiteralPath $exe) -or (Get-FileHash -LiteralPath $exe).Hash.ToLowerInvariant() -ne [IO.File]::ReadAllText((Join-Path $dir 'content.sha256'))){throw 'Staged executable mismatch.'}
    }
    if ((Get-FileHash -LiteralPath $oldExe).Hash.ToLowerInvariant() -ne 'b1ca560153204584777bf09429b1d11817f1d49ec79777b040409edb35cc1cca'){throw 'Old executable changed.'}
    $zone=Get-Content -LiteralPath $newExe -Stream 'Zone.Identifier' -Raw
    if($zone -notmatch '(?m)^ZoneId=3\r?$'){throw 'Preserved Internet zone missing.'}
    $active=Get-Content -LiteralPath (Join-Path $storeRoot 'current.json') -Raw|ConvertFrom-Json
    $tickets=@(Get-ChildItem -LiteralPath $storeRoot -Force -Filter '.handoff-*.json' -File -ErrorAction SilentlyContinue)
    if($active.sha256 -eq $expectedOld -and $active.commit -eq $previous.commit -and $tickets.Count -eq 1){
        $ticket=Get-Content -LiteralPath $tickets[0].FullName -Raw|ConvertFrom-Json
        if ($tickets[0].Name -notmatch '^\.handoff-[0-9a-f]{32}\.json$' -or $ticket.commit -ne $candidate.commit -or $ticket.sha256 -ne $candidate.sha256 -or $ticket.version -ne '1.2.1'){throw 'Wrong pending ticket.'}
        return 'old-active-ticket'
    }
    if($active.sha256 -eq $candidate.sha256 -and $active.commit -eq $candidate.commit -and $tickets.Count -eq 0){
        $backup=Get-Content -LiteralPath (Join-Path $storeRoot 'previous.json') -Raw|ConvertFrom-Json
        if($backup.sha256 -ne $expectedOld -or $backup.commit -ne $previous.commit){throw 'Old rollback lost.'}
        return 'candidate-active-old-rollback'
    }
    throw 'Neither exact pending handoff nor verified rollback.'
}
$argsList=@('-NoProfile','-NonInteractive','-File',('"'+$PSCommandPath+'"'),'-PairDirectory',('"'+$PairDirectory+'"'),'-PriorDirectory',('"'+$PriorDirectory+'"'),'-EvidenceDirectory',('"'+$EvidenceDirectory+'"'),'-Worker')
$child=Start-Process -FilePath (Join-Path $PSHOME 'powershell.exe') -ArgumentList $argsList -NoNewWindow -PassThru
try {
    $clock=[Diagnostics.Stopwatch]::StartNew()
    do {
        Start-Sleep -Milliseconds 500
        $child.Refresh()
        $gui=@(OwnGui)
        if($child.MainWindowTitle -eq 'Open File - Security Warning' -and $gui.Count -eq 0 -and $clock.Elapsed.TotalSeconds -ge 5){
            $state=CheckGeneration
            if($state -ne 'old-active-ticket'){throw 'Warning without exact pending candidate state.'}
            @{previous='1.2.0';candidate='1.2.1';source=$candidate.commit;sha256=$candidate.sha256;mode='manual-confirmation-required';automaticHandoffVerified=$false;oldPreserved=$true;internetZoneVerified=$true;state=$state;observedWarning=$child.MainWindowTitle;folderConfirmed=$false}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'native-sender.json') -Encoding UTF8
            Write-Host 'Old official sender staged the exact candidate and stopped at ordinary Windows consent. Not acknowledged. Old launcher intact.'
            return
        }
        if($child.HasExited -and $child.ExitCode -eq 0 -and $gui.Count -eq 1 -and (KnownFolderPrompt $gui[0])){
            $state=CheckGeneration
            @{previous='1.2.0';candidate='1.2.1';source=$candidate.commit;sha256=$candidate.sha256;mode='handoff-awaiting-portable-folder';automaticHandoffVerified=$false;oldPreserved=$true;internetZoneVerified=$true;state=$state;folderConfirmed=$false}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'native-sender.json') -Encoding UTF8
            Write-Host 'Old official sender authenticated actual candidate; app requests the chosen folder. No selection or activation claim.'
            return
        }
        if($child.HasExited -and $child.ExitCode -ne 0){throw 'Actual published sender failed.'}
    } while($clock.Elapsed.TotalSeconds -lt 100)
    Write-Host ('Candidate GUI count '+@((OwnGui)).Count+'; worker ended '+$child.HasExited+'; worker own title '+$child.MainWindowTitle)
    throw 'No verified consent/chooser boundary. Do not publish.'
}finally{
    # Fresh CI only: terminate the specific owned candidate/worker, never acknowledge a dialog
    # or delete files. Evidence and rollback remain on this disposable host.
    foreach($p in @(OwnGui)){if(!$p.HasExited){$p.Kill();$p.WaitForExit()}}
    if(!$child.HasExited){$child.Kill();$child.WaitForExit()}
}
