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
 'StreamerLife.Audio.master_h125'=[single].42
 'StreamerLife.Audio.room_h126'=[single].34
 'StreamerLife.Audio.ui_h127'=[single].53
}
function Show-KnownValue($key,$name){
  $kind=$key.GetValueKind($name)
  $raw=$key.GetValue($name)
  $type=$raw.GetType().FullName
  $len=if($raw -is [Array]){$raw.Length}else{1}
  $hex=if($raw -is [byte[]]){[Convert]::ToHexString($raw)}else{"not-byte-array"}
  "$name kind=$kind type=$type length=$len hex=$hex"
}
# Independent isolated synthetic scratch key: reproduce the original PowerShell
# provider's write path and exact input expression before any game process.
$scratch='HKCU:\Software\STL_RC3_ENCODING_DIAGNOSTIC_'+[Guid]::NewGuid().ToString('N')
if(Test-Path -LiteralPath $scratch){throw 'Synthetic scratch collision'}
New-Item -Path $scratch | Out-Null
foreach($item in $known.GetEnumerator()){
  $oldBytes=[BitConverter]::GetBytes([single]$item.Value)
  "Original source BitConverter result $($item.Key) type=$($oldBytes.GetType().FullName) length=$($oldBytes.Length) hex=$([Convert]::ToHexString($oldBytes))"
  New-ItemProperty -LiteralPath $scratch -Name $item.Key -Value $oldBytes -PropertyType Binary | Out-Null
}
$reg=Get-Item -LiteralPath $scratch
try {foreach($name in $known.Keys){'Before Player, original PowerShell scratch '+(Show-KnownValue $reg $name)}} finally {$reg.Dispose()}
# Keep authenticated source untouched; copy the reviewed original test, and replace
# precisely its old seeding block with explicit native RegistryKey.SetValue calls.
# This changed fixture may investigate a bug, not generate a qualification receipt.
$original=Get-Content -LiteralPath 'CandidateSource/Tools/Invoke-BrandStorageSmoke.ps1' -Raw
$replace=@'
$values=@{}
$known=[ordered]@{
 'afterSix.presentation.v1.look_h123'=[single]1.35
 'afterSix.presentation.v1.type_h124'=[single]1.2
 'StreamerLife.Audio.master_h125'=[single].42
 'StreamerLife.Audio.room_h126'=[single].34
 'StreamerLife.Audio.ui_h127'=[single].53
}
$registry=[Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('Software\Streamer Life True\Streamer Life True',$true)
if(!$registry){throw 'Synthetic legacy key not created'}
try {
 foreach($item in $known.GetEnumerator()){
  [byte[]]$raw=[byte[]]::new(4)
  [Buffer]::BlockCopy([single[]]@($item.Value),0,$raw,0,4)
  $values[$item.Key]=$raw
  $registry.SetValue($item.Key,$raw,[Microsoft.Win32.RegistryValueKind]::Binary)
  $actual=$registry.GetValue($item.Key)
  $kind=$registry.GetValueKind($item.Key)
  $hex=[Convert]::ToHexString($actual)
  "Corrected synthetic before Player $($item.Key): kind=$kind type=$($actual.GetType().FullName) length=$($actual.Length) hex=$hex"
  if($kind -ne [Microsoft.Win32.RegistryValueKind]::Binary -or $actual -isnot [byte[]] -or $actual.Length -ne 4 -or $hex -cne [Convert]::ToHexString($raw)){throw 'Corrected binary fixture failed preverification'}
 }
 $registry.SetValue('afterSix.presentation.v1.calm_h128',[int]1,[Microsoft.Win32.RegistryValueKind]::DWord)
 if($registry.GetValueKind('afterSix.presentation.v1.calm_h128') -ne [Microsoft.Win32.RegistryValueKind]::DWord -or $registry.GetValue('afterSix.presentation.v1.calm_h128') -ne 1){throw 'Corrected calm fixture preverification failed'}
}finally{$registry.Dispose()}
'@
$start=$original.IndexOf('$values=@{')
$end=$original.IndexOf('[IO.File]::WriteAllText((Join-Path $fixture')
if($start -lt 0 -or $end -le $start){throw 'Unexpected original fixture source'}
$copy=$original.Substring(0,$start)+$replace+"`n"+$original.Substring($end)
$script='CandidateSource/Tools/Invoke-BrandStorageDiagnostic.ps1'
[IO.File]::WriteAllText((Join-Path (Get-Location) $script),$copy,[Text.UTF8Encoding]::new($false))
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
"Corrected synthetic seed native RC3 reproduction. Original validation failed? $failed. Synthetic only; diagnostic, not qualification." | Set-Content -LiteralPath $observations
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
& dotnet run --project 'Tools/Rc3RegistryDiagnostic/RegistryShim.csproj' -c Release | Tee-Object -FilePath $observations -Append
if($LASTEXITCODE -ne 0){throw 'Exact-reader CoreCLR diagnostic failed'}
Get-Content -LiteralPath $observations
