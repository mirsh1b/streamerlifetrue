[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$GameDirectory,
    [Parameter(Mandatory=$true)][string]$EvidenceDirectory,
    [Parameter(Mandatory=$true)][string]$ExpectedVersion
)
$ErrorActionPreference='Stop'
if($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_OS -ne 'Windows' -or
    $env:VERIFIED_BUILD_SHA -notmatch '^[0-9a-f]{40}$' -or $ExpectedVersion -notmatch '^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$'){
    throw 'Only a fresh Windows Actions runner and authenticated Development build may run this fixture.'
}
$source=[IO.Path]::GetFullPath($GameDirectory)
$evidence=[IO.Path]::GetFullPath($EvidenceDirectory)
if(Test-Path -LiteralPath $evidence){throw 'Evidence directory must be new.'}
$srcExe=Join-Path $source 'StreamerLifeTrue.exe'
if(!(Test-Path -LiteralPath $srcExe -PathType Leaf) -or !(Test-Path -LiteralPath (Join-Path $source 'StreamerLifeTrue_Data/globalgamemanagers'))){
    throw 'Missing actual authenticated Windows development Player.'
}
foreach($name in @('Avatar','Save')){
    if(Test-Path -LiteralPath (Join-Path $source $name)){throw 'Refuse source with any optional private files.'}
}
if(((Get-Item -LiteralPath $source).Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0 -or
    @(Get-ChildItem -LiteralPath $source -Force -Recurse | Where-Object {($_.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0}).Count -ne 0){
    throw 'Refuse linked source files.'
}
$low=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) '..\LocalLow'
foreach($name in @('Streamer Life','Streamer Life True')){
    if(Test-Path -LiteralPath (Join-Path $low ($name+'\'+$name+'\career'))){throw 'A supposedly fresh runner has an ordinary career; refuse.'}
}
$root=Join-Path $env:RUNNER_TEMP ('stl-neutral-load-'+[Guid]::NewGuid().ToString('N'))
$game=Join-Path $root 'Game'
$save=Join-Path $root 'Save'
New-Item -ItemType Directory -Path $root,$game,$evidence | Out-Null
[IO.File]::WriteAllText((Join-Path $root 'neutral-fixture.txt'),"STL_SYNTHETIC_NEUTRAL_ONLY_V1`n",[Text.UTF8Encoding]::new($false))
& python (Join-Path $PSScriptRoot 'LocalStudioProof/create_packet.py') $root
if($LASTEXITCODE -ne 0){throw 'Synthetic authored packet failed.'}
& dotnet run --project (Join-Path $PSScriptRoot 'LocalStudioProof/Fixture.csproj') -c Release -- $root
if($LASTEXITCODE -ne 0){throw 'Synthetic career/actual parser fixture failed.'}
Get-ChildItem -LiteralPath $source -Force | Copy-Item -Destination $game -Recurse -Force
$exe=Join-Path $game 'StreamerLifeTrue.exe'
if((Get-FileHash -Algorithm SHA256 -LiteralPath $srcExe).Hash -ne (Get-FileHash -Algorithm SHA256 -LiteralPath $exe).Hash){throw 'Copied executable changed.'}
$zone=Get-Content -LiteralPath $srcExe -Stream Zone.Identifier -Raw -ErrorAction SilentlyContinue
if($null -ne $zone -and $zone -cne (Get-Content -LiteralPath $exe -Stream Zone.Identifier -Raw)){throw 'Internet zone was not preserved.'}
$packet=Join-Path $save 'Avatar/Presenter.studioactor'
$packetHash=(Get-FileHash -Algorithm SHA256 -LiteralPath $packet).Hash
$log=Join-Path $evidence 'ordinary-local-actor-Player.log'
$summary=Join-Path $evidence 'ordinary-local-actor-result.txt'
$start=[Diagnostics.ProcessStartInfo]::new()
$start.FileName=$exe;$start.WorkingDirectory=$game;$start.UseShellExecute=$true
# This is ordinary play with the exact user's production portable flag. No probe flag,
# no synthetic screenshot, no special trusted binary path override.
foreach($arg in @('-force-d3d11','-force-driver-type-warp','-streamerSaveRoot',$save,'-logFile',$log,'-screen-fullscreen','0','-screen-width','1280','-screen-height','720')){$start.ArgumentList.Add($arg)}
$proc=$null
try{
    $proc=[Diagnostics.Process]::Start($start)
    if(!$proc){throw 'Windows launch blocked.'}
    $deadline=[DateTime]::UtcNow.AddSeconds(240)
    $ready=$false
    while(!$proc.HasExited -and [DateTime]::UtcNow -lt $deadline){
        if(Test-Path -LiteralPath $log){
            $text=Get-Content -LiteralPath $log -Raw -ErrorAction SilentlyContinue
            if($null -ne $text -and $text.Contains('STL_BOOTSTRAP_READY:') -and
                $text.Contains('STL_OPTIONAL_STUDIOACTOR_READY '+$ExpectedVersion)){$ready=$true;break}
        }
        Start-Sleep -Milliseconds 700
    }
    if(!$ready -or $proc.HasExited){throw 'Ordinary Player did not build the actual local skinned model and initialize the apartment.'}
    # Existing synthetic profile has no live stream. The normal window close must exit
    # cleanly, otherwise the result is failure; finally cleans up only this process.
    if(!$proc.CloseMainWindow() -or !$proc.WaitForExit(45000) -or $proc.ExitCode -ne 0){throw 'Ordinary Player did not close cleanly.'}
    & python (Join-Path $PSScriptRoot 'verify_player_exceptions.py') $log
    if($LASTEXITCODE -ne 0){throw 'Player logged an exception.'}
    if((Get-FileHash -Algorithm SHA256 -LiteralPath $packet).Hash -ne $packetHash){throw 'Ordinary local fixture bytes changed.'}
    foreach($name in @('Streamer Life','Streamer Life True')){
        if(Test-Path -LiteralPath (Join-Path $low ($name+'\'+$name+'\career'))){throw 'Ordinary save escaped chosen sibling Save.'}
    }
    "PASS: actual ordinary native Development Player accepted anonymous self-authored local STAC4 mesh and exited 0; exact verified build SHA $env:VERIFIED_BUILD_SHA." | Set-Content -LiteralPath $summary
    Get-Content -LiteralPath $summary
}catch{("FAIL: "+$_.Exception.Message) | Set-Content -LiteralPath $summary;throw}
finally{if($proc){if(!$proc.HasExited){[void]$proc.CloseMainWindow();if(!$proc.WaitForExit(8000)){$proc.Kill();$proc.WaitForExit()}};$proc.Dispose()}}
# Only evidence log/summary are deliverable. Never upload fixture Save/avatar. No release marker.
