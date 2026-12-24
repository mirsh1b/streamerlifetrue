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
$mutex=$null;$held=$false;$candidateExe=$null
try {
    Expand-Archive -LiteralPath $oldZip -DestinationPath $probe
    Add-Type -AssemblyName System.Runtime.Serialization
    $assembly=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Join-Path $probe 'StreamerLifeTrue.Launcher.exe')))
    if ($assembly.GetName().Version.ToString(3) -ne '1.1.3') {throw 'Wrong actual previous assembly.'}
    $up=$assembly.GetType('StreamerLife.Launcher.LauncherUpdates',$true)
    $handoff=$assembly.GetType('StreamerLife.Launcher.UpdateHandoff',$true)
    $manifestType=$assembly.GetType('StreamerLife.Launcher.ReleaseManifest',$true)
    $store=[Activator]::CreateInstance($up,[object[]]@($storeRoot))
    $serializer=[Runtime.Serialization.Json.DataContractJsonSerializer]::new($manifestType)
    $versions=Join-Path $storeRoot 'versions'
    [void][IO.Directory]::CreateDirectory($versions)
    function Prepare([string]$json,[string]$zip) {
        $stream=[IO.MemoryStream]::new([Text.Encoding]::UTF8.GetBytes($json))
        try {$manifest=$serializer.ReadObject($stream)}finally{$stream.Dispose()}
        $dir=Join-Path $versions ($manifest.Version+'-'+$manifest.Sha256.Substring(0,16))
        # Use the real released 1.1.3 validator/ZIP reader and its normal MOTW code, not an imitation.
        [void]$up.GetMethod('Unpack',[Reflection.BindingFlags]'NonPublic,Static').Invoke($null,[object[]]@($zip,$dir,$manifest,[Threading.CancellationToken]::None))
        $copy=$up.GetMethod('Verified',[Reflection.BindingFlags]'NonPublic,Instance').Invoke($store,[object[]]@($manifest))
        if ($null -eq $copy) {throw 'Released updater rejected a staged package.'}
        return $copy
    }
    $oldCopy=Prepare $oldJson $oldZip
    $newCopy=Prepare $newJson $newZip
    $candidateExe=$newCopy.Exe
    [void]$up.GetMethod('Activate').Invoke($store,[object[]]@($oldCopy))
    $mutex=[Threading.Mutex]::new($false,'Local\StreamerLifeTrue.Launcher.v1')
    $held=$mutex.WaitOne(0)
    if (!$held) {throw 'Unrelated active launcher; refusing to interfere.'}
    # Real released sender creates a ticket, starts the candidate, and waits for its ready-event.
    $task=$handoff.GetMethod('Try').Invoke($null,[object[]]@($store,$newCopy,[Threading.CancellationToken]::None))
    if (!$task.Wait(20000) -or !$task.Result) {throw '1.1.3 did not accept the real 1.2.0 window.'}
    $mutex.ReleaseMutex();$held=$false
    $deadline=[DateTime]::UtcNow.AddSeconds(25);$passed=$false
    do {
        Start-Sleep -Milliseconds 350
        $live=@(Get-Process -Name 'StreamerLifeTrue.Launcher' -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $candidateExe -and $_.MainWindowHandle -ne [IntPtr]::Zero -and $_.Responding })
        $pointer=Get-Content -LiteralPath (Join-Path $storeRoot 'current.json') -Raw|ConvertFrom-Json
        if ($live.Count -eq 1 -and $pointer.sha256 -eq $candidate.sha256 -and $pointer.commit -eq $candidate.commit) {$passed=$true;break}
    }while([DateTime]::UtcNow -lt $deadline)
    if (!$passed) {throw 'Candidate never activated the exact package and displayed a responsive window.'}
    $rollback=Get-Content -LiteralPath (Join-Path $storeRoot 'previous.json') -Raw|ConvertFrom-Json
    if ($rollback.sha256 -ne $previous.sha256 -or !(Test-Path -LiteralPath $oldCopy.Exe)) {throw 'Previous 1.1.3 rollback was lost.'}
    $zone=Get-Content -LiteralPath $candidateExe -Stream 'Zone.Identifier' -Raw
    if ($zone -notmatch '(?m)^ZoneId=3\r?$') {throw 'Updated candidate lost its Internet zone mark.'}
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($EvidenceDirectory))
    @{previous=$previous.version;candidate=$candidate.version;source=$candidate.commit;sha256=$candidate.sha256;responsiveWindow=$true;rollback=$true;scope='Published old validation and handoff to packaged new GUI; discovery tested separately.'}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'native-upgrade.json') -Encoding UTF8
    Write-Output 'PASS official launcher 1.1.3 validation, true handoff to responsive 1.2.0 window, activation, rollback and NTFS Internet zone.'
}finally{
    if ($held) {$mutex.ReleaseMutex()};if ($mutex) {$mutex.Dispose()}
    if ($candidateExe) {
        foreach ($p in @(Get-Process -Name 'StreamerLifeTrue.Launcher' -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $candidateExe })) {
            [void]$p.CloseMainWindow();if(!$p.WaitForExit(5000)) {$p.Kill();$p.WaitForExit()}
        }
    }
    if(Test-Path -LiteralPath $probe){Remove-Item -LiteralPath $probe -Recurse -Force}
    if(Test-Path -LiteralPath $root){Remove-Item -LiteralPath $root -Recurse -Force}
}
