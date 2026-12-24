[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$PairDirectory,
    [Parameter(Mandatory=$true)][string]$EvidenceDirectory
)
$ErrorActionPreference='Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_OS -ne 'Windows') {
    throw 'This destructive-free smoke is only for a fresh disposable Windows Actions runner.'
}
$root=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'StreamerLifeTrue'
if (Test-Path -LiteralPath $root) { throw 'Preexisting launcher or game data is not a test fixture; refusing to touch it.' }
$evidence=[IO.Path]::GetFullPath($EvidenceDirectory)
if (Test-Path -LiteralPath $evidence) { throw 'Evidence directory must be new.' }
New-Item -ItemType Directory -Path $evidence | Out-Null
$pair=[IO.Path]::GetFullPath($PairDirectory)
$manifest=Get-Content -LiteralPath (Join-Path $pair 'streamerlifetrue-launcher-win-x64.json') -Raw | ConvertFrom-Json
$extract=Join-Path $env:RUNNER_TEMP ("stl-launcher-test-"+[Guid]::NewGuid().ToString('N'))
Expand-Archive -LiteralPath (Join-Path $pair 'StreamerLifeTrue-Launcher-Windows-x64.zip') -DestinationPath $extract
$exe=Join-Path $extract 'StreamerLifeTrue.Launcher.exe'
$process=$null
$windowSeen=$false
$completed=$false
$expected='559e75dd93c569440e0c5aa3c71f6735bed23c6b00b57baf239b7b5bd155b520'
try {
    $process=Start-Process -FilePath $exe -WorkingDirectory $extract -PassThru
    $deadline=[DateTime]::UtcNow.AddSeconds(210)
    $pointer=Join-Path $root 'Launcher/current.json'
    while ([DateTime]::UtcNow -lt $deadline) {
        Start-Sleep -Seconds 2
        $process.Refresh()
        if ($process.HasExited) { throw "Packaged Windows launcher exited early with code $($process.ExitCode)." }
        if ($process.MainWindowHandle -ne [IntPtr]::Zero) { $windowSeen=$true }
        if ($windowSeen -and (Test-Path -LiteralPath $pointer)) {
            $installed=Get-Content -LiteralPath $pointer -Raw | ConvertFrom-Json
            if ($installed.version -notmatch '^(0|[1-9][0-9]{0,5})\.(0|[1-9][0-9]{0,5})\.(0|[1-9][0-9]{0,5})$' -or $installed.sha256 -notmatch '^[0-9a-f]{64}$' -or $installed.commit -notmatch '^[0-9a-f]{40}$') { throw 'Invalid installed pointer.' }
            # A newer official game can ship independently of this launcher. Authenticate the
            # installed pointer against the exact public tagged release; never trust a client file alone.
            $officialUri='https://github.com/mirsh1b/streamerlifetrue/releases/download/game-'+$installed.version+'/streamerlifetrue-win-x64.json'
            $official=Invoke-RestMethod -Uri $officialUri -TimeoutSec 25
            if ($official.repo -ne 'mirsh1b/streamerlifetrue' -or $official.version -ne $installed.version -or $official.sha256 -ne $installed.sha256 -or $official.commit -ne $installed.commit -or $official.entryPoint -ne 'StreamerLifeTrue.exe') { throw 'GUI did not install an authentic official game.' }
            if ($installed.version -eq '0.1.0' -and $installed.sha256 -ne $expected) {throw 'The immutable 0.1.0 digest changed.'}
            $folder=Join-Path $root ("Launcher/versions/"+$installed.commit+"-"+$installed.sha256.Substring(0,16))
            $game=Join-Path $folder 'StreamerLifeTrue.exe'
            if (!(Test-Path -LiteralPath (Join-Path $folder 'StreamerLifeTrue_Data/globalgamemanagers')) -or !(Test-Path -LiteralPath $game)) {throw 'Incomplete installed Unity player.'}
            $zone=Get-Content -LiteralPath $game -Stream 'Zone.Identifier' -Raw
            if ($zone -notmatch '(?m)^ZoneId=3\r?$') {throw 'Actual game installed from the GUI is missing the Internet Zone.Identifier stream.'}
            Start-Sleep -Seconds 3
            $process.Refresh()
            if ($process.HasExited -or !$process.Responding) {throw 'Launcher stopped responding after installing the actual game.'}
            @{
                candidate=$manifest.version
                source=$manifest.commit
                actualGame=$installed.version
                actualGameArchiveSha256=$installed.sha256
                windowTitle=$process.MainWindowTitle
                guiProcessAlive=$true
                actualGameInstallPointerVerified=$true
                actualInternetZoneVerified=$true
                scope='Native Windows GUI auto-download/install; not game GPU acceptance or SmartScreen bypass.'
            } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $evidence 'native-install.json') -Encoding utf8
            $completed=$true
            Write-Host 'PASS actual packaged Windows launcher window and full published game automatic install with NTFS Zone.Identifier.'
            break
        }
    }
    if (!$completed) {throw 'Timed out before actual GUI installed the published game. Do not claim a native pass.'}
}
finally {
    if ($process -and !$process.HasExited) {
        $null=$process.CloseMainWindow()
        if (!$process.WaitForExit(5000)) { $process.Kill(); $process.WaitForExit() }
    }
    if (Test-Path -LiteralPath $extract) { Remove-Item -LiteralPath $extract -Recurse -Force }
    # This root was verified nonexistent and is used only on a fresh CI runner.
    if (Test-Path -LiteralPath $root) { Remove-Item -LiteralPath $root -Recurse -Force }
}
