[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$GameDirectory,
    [Parameter(Mandatory=$true)][string]$EvidenceDirectory,
    [Parameter(Mandatory=$true)][string]$ExpectedVersion
)
$ErrorActionPreference='Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_OS -ne 'Windows' -or $env:VERIFIED_BUILD_SHA -notmatch '^[0-9a-f]{40}$' -or $ExpectedVersion -notmatch '^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$') {
    throw 'Fresh disposable Windows Actions runner with a verified Development build required.'
}
$source=[IO.Path]::GetFullPath($GameDirectory)
$evidence=[IO.Path]::GetFullPath($EvidenceDirectory)
if (Test-Path -LiteralPath $evidence) {throw 'Evidence directory must be new.'}
$exeName='StreamerLifeTrue.exe'
$sourceExe=Join-Path $source $exeName
if (!(Test-Path -LiteralPath $sourceExe -PathType Leaf) -or !(Test-Path -LiteralPath (Join-Path $source 'StreamerLifeTrue_Data/globalgamemanagers'))) {throw 'Real Development Unity build missing.'}
$links=@(Get-ChildItem -LiteralPath $source -Force -Recurse | Where-Object {($_.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0})
if ($links.Count -ne 0 -or ((Get-Item -LiteralPath $source).Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {throw 'Fixture may not follow linked source files.'}
$root=Join-Path $env:RUNNER_TEMP ('streamer-portable-native-'+[Guid]::NewGuid().ToString('N')+' (Save and spaces)')
$game=Join-Path $root 'Game'
$save=Join-Path $root 'Save'
New-Item -ItemType Directory -Path $root,$game,$evidence | Out-Null
# Copy our own verified build into the explicit real Game/Save layout. Never copy from a
# user's installed game or change OS policy; retain any existing executable Internet zone.
Get-ChildItem -LiteralPath $source -Force | Copy-Item -Destination $game -Recurse -Force
$exe=Join-Path $game $exeName
if ((Get-FileHash -Algorithm SHA256 -LiteralPath $sourceExe).Hash -ne (Get-FileHash -Algorithm SHA256 -LiteralPath $exe).Hash) {throw 'Copied executable changed.'}
$oldZone=Get-Content -LiteralPath $sourceExe -Stream Zone.Identifier -Raw -ErrorAction SilentlyContinue
if ($null -ne $oldZone) {
    $newZone=Get-Content -LiteralPath $exe -Stream Zone.Identifier -Raw
    if ($oldZone -cne $newZone) {throw 'Fixture copy did not preserve the executable Internet zone.'}
}
[IO.File]::WriteAllText((Join-Path $root 'portable-fixture-v1.txt'),"STL_NATIVE_PORTABLE_ONLY_V1`n",[Text.UTF8Encoding]::new($false))
$env:STL_EXPECTED_PORTABLE_VERSION=$ExpectedVersion
$summary=Join-Path $evidence 'portable-native-result.txt'
function Run-PortablePhase([string]$phase) {
    $log=Join-Path $evidence ("portable-"+$phase+"-Player.log")
    $report=Join-Path $root ("portable-"+$phase+".txt")
    $info=[Diagnostics.ProcessStartInfo]::new()
    $info.FileName=$exe;$info.WorkingDirectory=$game
    # Use ordinary Windows Shell launch policy; if OS approval is required, fail the unattended
    # fixture honestly rather than bypassing it. WARP is a functional software renderer only.
    $info.UseShellExecute=$true
    foreach($argument in @('-force-d3d11','-force-driver-type-warp','-screen-fullscreen','0','-screen-width','1280','-screen-height','720',
        '-logFile',$log,'-streamerSaveRoot',$save,'-probePortableCareer',$phase)){$info.ArgumentList.Add($argument)}
    $p=$null
    try{
        $p=[Diagnostics.Process]::Start($info)
        if (!$p -or !$p.WaitForExit(240000)){throw "Portable $phase timed out (including possible Windows consent); no native pass."}
        $marker='STL_PORTABLE_CAREER_PASS '+$phase
        $identity='; configuredIdentifier=com.streamerlifetrue.game; company=Streamer Life; product=Streamer Life; executable=StreamerLifeTrue.exe; data=StreamerLifeTrue_Data; version='+$ExpectedVersion
        if($p.ExitCode -ne 0 -or !(Test-Path -LiteralPath $report) -or !(Test-Path -LiteralPath $log) -or
            !(Get-Content -LiteralPath $report -Raw).Contains($marker) -or !(Get-Content -LiteralPath $log -Raw).Contains($marker) -or
            !(Get-Content -LiteralPath $log -Raw).Contains('STL_WIN32_IDENTITY_READY: effectiveApplicationIdentifier=') -or
            !(Get-Content -LiteralPath $log -Raw).Contains($identity)){
            throw "Portable $phase did not produce the real Win32 identity and storage success markers."
        }
        Copy-Item -LiteralPath $report -Destination $evidence
        "$phase native process: PASS" | Add-Content $summary
    }finally{
        if($p){if(!$p.HasExited){[void]$p.CloseMainWindow();if(!$p.WaitForExit(8000)){$p.Kill();$p.WaitForExit()}};$p.Dispose()}
    }
}
try {
    Run-PortablePhase 'write'
    foreach($file in @('career.json','career.json.bak','settings.json')){if(!(Test-Path -LiteralPath (Join-Path $save $file) -PathType Leaf)){throw "Missing distinct adjacent save file: $file"}}
    $first=(Get-FileHash -LiteralPath (Join-Path $save 'career.json') -Algorithm SHA256).Hash
    Run-PortablePhase 'read'
    $second=(Get-FileHash -LiteralPath (Join-Path $save 'career.json') -Algorithm SHA256).Hash
    if($first -cne $second){throw 'Reading the existing career changed its bytes.'}
    "PASS: two separate actual Unity Development Player processes used one adjacent Save; SHA $env:VERIFIED_BUILD_SHA. No shipping marker or GPU benchmark." | Add-Content $summary
    Get-Content -LiteralPath $summary
}catch{("FAIL: "+$_.Exception.Message) | Add-Content $summary;throw}
# Do not delete or upload the synthetic profile; leave the fixture on this disposable runner.
