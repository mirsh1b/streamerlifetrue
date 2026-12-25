$ErrorActionPreference='Stop'
if($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_OS -ne 'Windows' -or $env:VERIFIED_BUILD_SHA -cne 'daa801f34518f861fa2b71002ca3b8555b8e0ccb'){throw 'Exact disposable runner/RC3 required'}
$legacy='HKCU:\Software\Streamer Life True\Streamer Life True'
$current='HKCU:\Software\Streamer Life\Streamer Life'
$low=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) '..\LocalLow'
$oldCareer=Join-Path $low 'Streamer Life True\Streamer Life True\career'
$newCareer=Join-Path $low 'Streamer Life\Streamer Life\career'
foreach($path in @($legacy,$current,$oldCareer,$newCareer,'Diagnostic')){
  if(Test-Path -LiteralPath $path){throw 'Not an empty disposable namespace; do not read or modify.'}
}
$known=[ordered]@{
 'afterSix.presentation.v1.look_h123'=[single]1.35
 'afterSix.presentation.v1.type_h124'=[single]1.2
 'StreamerLife.Audio.master_h125'=[single]0.42
 'StreamerLife.Audio.room_h126'=[single]0.34
 'StreamerLife.Audio.ui_h127'=[single]0.53
}
function Show-KnownValue($key,$name){
  $kind=$key.GetValueKind($name)
  $raw=$key.GetValue($name)
  $type=$raw.GetType().FullName
  $len=if($raw -is [Array]){$raw.Length}else{1}
  $hex=if($raw -is [byte[]]){[Convert]::ToHexString($raw)}else{"not-byte-array"}
  "$name kind=$kind type=$type length=$len hex=$hex"
}
# Confirm reviewed fix checkout itself before touching synthetic registry.
if((git -C FixtureFix rev-parse HEAD).Trim() -cne '56510573e3768c0736a416764ba25ed284a34429' -or
   (git -C FixtureFix rev-parse 'HEAD:Tools/Invoke-BrandStorageSmoke.ps1').Trim() -cne 'be758bdea3099022ca4b6a3478930794dd13e501' -or
   (git -C FixtureFix rev-parse 'HEAD:Tools/prepare_native_brand_fixture.py').Trim() -cne '9397cfb13240f6bb5571b5e94006ab53ffc4ed9a'){throw 'Wrong exact reviewed fixture correction'}
$script='FixtureFix/Tools/Invoke-BrandStorageSmoke.ps1'
$observations='Diagnostic/observations.txt'
$failed=$false
try {
  & $script -GameDirectory VerifiedPlayer -EvidenceDirectory Diagnostic -ExpectedVersion '0.1.3-rc.3'
} catch {
  $failed=$true
  if(!(Test-Path -LiteralPath 'Diagnostic/brand-legacy-Player.log') -or
    !(Get-Content -LiteralPath 'Diagnostic/brand-legacy-Player.log' -Raw).Contains('STL_BRAND_STORAGE_FAIL: Legacy known Windows values not loaded into actual settings and mixer.')) {
     "Corrected native stopped outside expected settings checkpoint: $($_.Exception.Message)"
  }
}
if(!(Test-Path -LiteralPath $legacy) -or !(Test-Path -LiteralPath 'Diagnostic' -PathType Container)){throw 'Expected generated synthetic key/evidence missing.'}
"Corrected synthetic seed native RC3 reproduction. Original RC3 binary with independently corrected fixture failed? $failed. Synthetic only; diagnostic, not qualification." | Set-Content -LiteralPath $observations
$key=Get-Item -LiteralPath $legacy
try {
 foreach($name in @($known.Keys)+@('afterSix.presentation.v1.calm_h128')){
  try {('After Player synthetic legacy '+(Show-KnownValue $key $name)) | Add-Content -LiteralPath $observations}
  catch {('After Player synthetic legacy '+$name+' unreadable') | Add-Content -LiteralPath $observations}
 }
} finally { $key.Dispose() }
$sidecar=Join-Path $oldCareer 'settings.json'
if(Test-Path -LiteralPath $sidecar -PathType Leaf){
  $entry=Get-Item -LiteralPath $sidecar
  if($entry.Length -gt 16384 -or ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Unexpected settings file'}
  $p=Get-Content -Raw -LiteralPath $sidecar | ConvertFrom-Json
  foreach($name in @('Look','Scale','Master','Room','Ui','Calm')){
    $v=$p.$name
    if($null -eq $v -or ($v -isnot [ValueType])){throw 'Unexpected sidecar value'}
    ("actual old-slot sidecar ${name}="+$v.ToString()) | Add-Content -LiteralPath $observations
  }
}else{'actual old-slot sidecar absent' | Add-Content -LiteralPath $observations}
& dotnet run --disable-build-servers -p:UseSharedCompilation=false --project 'Tools/Rc3RegistryDiagnostic/RegistryShim.csproj' -c Release | Tee-Object -FilePath $observations -Append
if($LASTEXITCODE -ne 0){throw 'Exact-reader CoreCLR diagnostic failed'}
Get-Content -LiteralPath $observations

if($failed){throw 'Original RC3 native diagnostic did not pass both actual phases with corrected fixture.'}
