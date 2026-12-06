param(
  [Parameter(Mandatory=$true)][string]$Executable,
  [Parameter(Mandatory=$true)][string]$Output,
  [ValidateSet('tank','separator','hawk','seat')][string]$Lane = 'tank',
  [ValidateSet('tank_1x2','tank_2x4','tank_2x8','tank_4x8')][string]$Tank = 'tank_2x4',
  [ValidateSet('1280x720','1920x1080')][string]$Resolution = '1920x1080',
  [switch]$Reverse
)
$ErrorActionPreference = 'Stop'
$exe = (Resolve-Path -LiteralPath $Executable).Path
$out = (New-Item -ItemType Directory -Path $Output).FullName
$profile = (New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ('ors-tank-profile-' + [guid]::NewGuid().ToString()))).FullName
$log = Join-Path $out 'editor.log'
$info = [Diagnostics.ProcessStartInfo]::new($exe)
$info.UseShellExecute = $false
$info.WorkingDirectory = Split-Path -Parent $exe
$info.Environment['APPDATA'] = $profile
$info.Environment['LOCALAPPDATA'] = $profile
$info.Environment['ORS_EDITOR_VISUAL_EVIDENCE'] = $out
$info.Environment['ORS_EDITOR_ART_ENGLISH'] = if ($Resolution -eq '1920x1080') { '1' } else { '0' }
$info.Environment['ORS_EDITOR_ASSEMBLY_JOINTS_AB'] = '1'
$info.Environment['ORS_EDITOR_TANK_VARIANT'] = $Tank
$info.Environment['ORS_EDITOR_JOINTS_ISOLATE'] = $Lane
$info.Environment['ORS_EDITOR_JOINTS_ISOLATE_REVERSE'] = if ($Reverse) { '1' } else { '0' }
foreach ($arg in @('--rendering-method','gl_compatibility','--audio-driver','Dummy','--log-file',$log,'--resolution',$Resolution,'--','--editor-pieza-arte-test')) {
  $info.ArgumentList.Add($arg)
}
$before = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash
$p = [Diagnostics.Process]::Start($info)
try {
  if (!$p.WaitForExit(90000) -or $p.ExitCode -ne 0) { throw 'Falló la corrida visual aislada.' }
  $trace = Get-Content -LiteralPath $log -Raw
  if ($trace -match '(?im)^\s*(ERROR:|SCRIPT ERROR:|SHADER ERROR)' -or $trace -notmatch 'JUNTASCONJUNTO OK') { throw 'Faltó el control visual original.' }
  if ($before -ne (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash) { throw 'Cambió el ejecutable.' }
} finally {
  if (!$p.HasExited) { $p.Kill($true); $null = $p.WaitForExit(5000) }
  $p.Dispose()
}
$order = if ($Reverse) { 'BAABABBA' } else { 'ABBABAAB' }
python (Join-Path $PSScriptRoot 'read_isolated.py') $log $Lane $order
if ($LASTEXITCODE -ne 0) { throw 'Evidencia aislada no verificable.' }
