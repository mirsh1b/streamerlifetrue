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
$observations='Diagnostic/observations.txt'
$failed=$false
try {
  CandidateSource/Tools/Invoke-BrandStorageSmoke.ps1 -GameDirectory VerifiedPlayer -EvidenceDirectory Diagnostic -ExpectedVersion '0.1.3-rc.3'
} catch {
  $failed=$true
  if(!(Test-Path -LiteralPath 'Diagnostic/brand-legacy-Player.log') -or
    !(Get-Content -LiteralPath 'Diagnostic/brand-legacy-Player.log' -Raw).Contains('STL_BRAND_STORAGE_FAIL: Legacy known Windows values not loaded into actual settings and mixer.')) {
     throw 'The exact expected actual native failure was not reproduced; stop without reading profile or registry.'
  }
}
if(!(Test-Path -LiteralPath $legacy)){throw 'Expected generated synthetic key missing.'}
"Original native RC3 reproduction. Failed at legacy settings: $failed. Synthetic only; diagnostic, not qualification." | Set-Content -LiteralPath $observations
$values=[ordered]@{
 'afterSix.presentation.v1.look_h123'=[single]1.35
 'afterSix.presentation.v1.type_h124'=[single]1.2
 'StreamerLife.Audio.master_h125'=[single].42
 'StreamerLife.Audio.room_h126'=[single].34
 'StreamerLife.Audio.ui_h127'=[single].53
 'afterSix.presentation.v1.calm_h128'=1
}
$key=Get-Item -LiteralPath $legacy
try {
  foreach($item in $values.GetEnumerator()){
    $kind=$key.GetValueKind($item.Key)
    $raw=$key.GetValue($item.Key)
    if($item.Key -eq 'afterSix.presentation.v1.calm_h128'){
      if($kind -ne [Microsoft.Win32.RegistryValueKind]::DWord -or $raw -ne 1){throw 'Synthetic legacy dword differs'}
      ('synthetic legacy calm kind='+$kind+' value='+$raw) | Add-Content -LiteralPath $observations
    } else {
      if($kind -ne [Microsoft.Win32.RegistryValueKind]::Binary -or $raw.Length -ne 4){throw 'Synthetic legacy single encoding differs'}
      $value=[BitConverter]::ToSingle([byte[]]$raw,0)
      if($value -ne $item.Value){throw 'Synthetic legacy single differs'}
      ('synthetic legacy '+$item.Key+' kind='+$kind+' value='+$value.ToString('R',[Globalization.CultureInfo]::InvariantCulture)) | Add-Content -LiteralPath $observations
    }
  }
} finally { $key.Dispose() }
$sidecar=Join-Path $oldCareer 'settings.json'
if(Test-Path -LiteralPath $sidecar -PathType Leaf){
  $entry=Get-Item -LiteralPath $sidecar
  if($entry.Length -gt 16384 -or ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Unexpected settings file'}
  $known=Get-Content -Raw -LiteralPath $sidecar | ConvertFrom-Json
  foreach($name in @('Look','Scale','Master','Room','Ui','Calm')){
    $v=$known.$name
    if($null -eq $v -or ($v -isnot [ValueType])){throw 'Unexpected sidecar value'}
    ("actual old-slot sidecar ${name}="+$v.ToString()) | Add-Content -LiteralPath $observations
  }
}else{'actual old-slot sidecar absent' | Add-Content -LiteralPath $observations}
# Run the exact unchanged RC3 registry C# using genuine Windows CoreCLR P/Invoke and
# trivial stubs for Unity identity and current PlayerPrefs (known-empty before fixture).
# This does not test Unity's Mono marshalling or successful game execution.
& dotnet run --project 'Tools/Rc3RegistryDiagnostic/RegistryShim.csproj' -c Release | Tee-Object -FilePath $observations -Append
if($LASTEXITCODE -ne 0){throw 'Exact-reader CoreCLR diagnostic failed'}
Get-Content -LiteralPath $observations
