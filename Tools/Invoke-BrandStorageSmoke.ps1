[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$GameDirectory,
    [Parameter(Mandatory=$true)][string]$ExpectedVersion,
    [Parameter(Mandatory=$true)][string]$EvidenceDirectory
)
$ErrorActionPreference='Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_OS -ne 'Windows' -or $env:VERIFIED_BUILD_SHA -notmatch '^[0-9a-f]{40}$' -or $ExpectedVersion -notmatch '^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$') {
    throw 'Fresh Windows Actions runner and exact verified renamed Development build/version required.'
}
$game=[IO.Path]::GetFullPath($GameDirectory)
$exe=Join-Path $game 'StreamerLifeTrue.exe'
if (!(Test-Path -LiteralPath $exe -PathType Leaf) -or !(Test-Path -LiteralPath (Join-Path $game 'StreamerLifeTrue_Data/globalgamemanagers'))) {throw 'Missing real Windows Player.'}
$evidence=[IO.Path]::GetFullPath($EvidenceDirectory)
if (Test-Path -LiteralPath $evidence) {throw 'Evidence directory must be new.'}
$fixture=Join-Path $env:RUNNER_TEMP ('stl-brand-fixture-'+[Guid]::NewGuid().ToString('N'))
$low=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) '..\LocalLow'
foreach($product in @('Streamer Life','Streamer Life True')){
    $slot=Join-Path $low ($product+'\'+$product+'\career')
    if(Test-Path -LiteralPath $slot){throw 'A supposed clean runner has an existing career folder; do not touch it.'}
}
# Synthetic, exact legacy product hive only. No graphics-driver or other app settings.
# This validates the supported binary/dword migration formats on native Windows; it does not
# claim undocumented Unity registry encodings are all supported or inspect real user prefs.
$legacy='HKCU:\Software\Streamer Life True\Streamer Life True'
if (Test-Path -LiteralPath $legacy) {throw 'A supposed clean runner has an existing legacy product preference key.'}
# The source compiler extracts only exact released 0.1.2 C# domain files; never
# serialize today's game as 'the old build'. Fetch/verify that tag before this step.
New-Item -ItemType Directory -Path $fixture,$evidence | Out-Null
& python (Join-Path $PSScriptRoot 'prepare_native_brand_fixture.py') (Join-Path $fixture 'historical012')
if($LASTEXITCODE -ne 0){throw 'Failed to generate an exact old 0.1.2 synthetic fixture.'}
if(Test-Path -LiteralPath $legacy){throw 'Old product preferences appeared during preparation; refuse.'}
# Repeat the empty-career guard before creating any fixture registry keys.
foreach($product in @('Streamer Life','Streamer Life True')){
    if(Test-Path -LiteralPath (Join-Path $low ($product+'\'+$product+'\career'))){throw 'An ordinary career appeared; refuse.'}
}
New-Item -Path $legacy -Force | Out-Null
# Exact IEEE754 binary32 bytes, not PowerShell's ambiguous leading-dot
# cast syntax: [single].42 was measured as zero on Windows.  Validate
# the actual stored kind and bytes before any Player can consume them.
$values=[ordered]@{
 'afterSix.presentation.v1.look_h123'='CDCCAC3F' # 1.35f
 'afterSix.presentation.v1.type_h124'='9A99993F' # 1.2f
 'StreamerLife.Audio.master_h125'='3D0AD73E'     # 0.42f
 'StreamerLife.Audio.room_h126'='7B14AE3E'       # 0.34f
 'StreamerLife.Audio.ui_h127'='14AE073F'         # 0.53f
}
$legacySubkey='Software\Streamer Life True\Streamer Life True'
function Assert-LegacyFixture {
    $key=[Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($legacySubkey,$false)
    if(!$key){throw 'Synthetic legacy fixture is absent.'}
    try {
        foreach($item in $values.GetEnumerator()){
            $kind=$key.GetValueKind($item.Key)
            $raw=$key.GetValue($item.Key)
            if($kind -ne [Microsoft.Win32.RegistryValueKind]::Binary -or $raw -isnot [byte[]] -or $raw.Length -ne 4 -or
                [Convert]::ToHexString($raw) -cne $item.Value){throw 'Known synthetic legacy binary fixture differs: '+$item.Key}
        }
        if($key.GetValueKind('afterSix.presentation.v1.calm_h128') -ne [Microsoft.Win32.RegistryValueKind]::DWord -or
            $key.GetValue('afterSix.presentation.v1.calm_h128') -ne 1){throw 'Known synthetic legacy dword fixture differs.'}
    }finally{$key.Dispose()}
}
$seed=[Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($legacySubkey,$true)
if(!$seed){throw 'Could not open the newly generated synthetic legacy fixture.'}
try {
    foreach($item in $values.GetEnumerator()){
        $seed.SetValue($item.Key,[Convert]::FromHexString($item.Value),[Microsoft.Win32.RegistryValueKind]::Binary)
    }
    $seed.SetValue('afterSix.presentation.v1.calm_h128',[int]1,[Microsoft.Win32.RegistryValueKind]::DWord)
}finally{$seed.Dispose()}
Assert-LegacyFixture
'Exact synthetic legacy registry types and five nonzero binary32 values verified before Player.'
[IO.File]::WriteAllText((Join-Path $fixture 'brand-fixture.txt'),"STL_BRAND_NATIVE_V1`n",[Text.UTF8Encoding]::new($false))
$env:STL_EXPECTED_BRAND_VERSION=$ExpectedVersion
$summary=Join-Path $evidence 'brand-native-result.txt'
try {
    foreach($phase in @('legacy','current')){
        $log=Join-Path $evidence ("brand-"+$phase+"-Player.log")
        $report=Join-Path $fixture ("brand-"+$phase+".txt")
        $info=[Diagnostics.ProcessStartInfo]::new()
        $info.FileName=$exe;$info.WorkingDirectory=$game;$info.UseShellExecute=$true
        foreach($arg in @('-force-d3d11','-force-driver-type-warp','-logFile',$log,'-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-probeBrandStorage',$phase,'-brandStorageFixture',$fixture)){$info.ArgumentList.Add($arg)}
        $p=$null
        try{
            $p=[Diagnostics.Process]::Start($info)
            if(!$p -or !$p.WaitForExit(240000)){throw "Brand $phase timed out; no real native pass."}
            $mark='STL_BRAND_STORAGE_PASS '+$phase
            $identity='; configuredIdentifier=com.streamerlifetrue.game; company=Streamer Life; product=Streamer Life; executable=StreamerLifeTrue.exe; data=StreamerLifeTrue_Data; version='+$ExpectedVersion
            if($p.ExitCode -ne 0 -or !(Test-Path -LiteralPath $log) -or !(Test-Path -LiteralPath $report) -or
                !(Get-Content -LiteralPath $log -Raw).Contains($mark) -or !(Get-Content -LiteralPath $report -Raw).Contains($mark) -or
                !(Get-Content -LiteralPath $log -Raw).Contains('STL_WIN32_IDENTITY_READY: effectiveApplicationIdentifier=') -or
                !(Get-Content -LiteralPath $log -Raw).Contains($identity)){throw "Brand $phase did not pass the actual Player identity/storage gate."}
            Copy-Item -LiteralPath $report -Destination $evidence
            "$phase actual Windows Player PASS" | Add-Content $summary
        }finally{
            if($p){if(!$p.HasExited){[void]$p.CloseMainWindow();if(!$p.WaitForExit(8000)){$p.Kill();$p.WaitForExit()}};$p.Dispose()}
        }
    }
    Assert-LegacyFixture
    "PASS: exact actual renamed Company/Product, candidate version and stable configured identifier/actual native Win32 layout; legacy and current career slots never mixed; verified 0.1.2 source-written v5 career upgraded in place with retained wallet and backup; recognized old settings retained. SHA $env:VERIFIED_BUILD_SHA. No GPU benchmark or automatic NVIDIA recognition." | Add-Content $summary
    Get-Content -LiteralPath $summary
}catch{("FAIL: "+$_.Exception.Message) | Add-Content $summary;throw}
# Preserve synthetic data on the single-use runner; don't touch another profile or any OS protection.
