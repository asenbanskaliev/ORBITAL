param([switch]$ParserOnly)

$ErrorActionPreference = 'Stop'
function Read-FrameMeasurement([string]$trace, [string]$tag, [string]$expectedViewport) {
  $m = [regex]::Match($trace, '(?m)^FPSTEST escenario=editor fps_medios=[0-9.]+ fps_minimo=([0-9.]+) fps_p99=([0-9.]+) percentil=99 ventana_s=([0-9.]+) cuadros=(\d+) ventana_objetivo_s=20\.000 calentamiento_s=2\.000 pantalla=(\d+)x(\d+) vsync_antes=[a-z_]+ vsync_solicitado=disabled vsync_consultado=disabled vsync_consultado_fin=disabled ok=True\r?$')
  if (!$m.Success -or $trace -match 'FPSTEST NO_MEDIDO' -or
      [regex]::Matches($trace, '(?m)^FPSTEST\b').Count -ne 1) {
    throw "Traza sin una medición comparable: $tag"
  }
  $inv = [Globalization.CultureInfo]::InvariantCulture
  $worstRate = [double]::Parse($m.Groups[1].Value, $inv)
  $p99Rate = [double]::Parse($m.Groups[2].Value, $inv)
  $window = [double]::Parse($m.Groups[3].Value, $inv)
  $frames = [int]$m.Groups[4].Value
  $width = [int]$m.Groups[5].Value
  $height = [int]$m.Groups[6].Value
  if (![double]::IsFinite($worstRate) -or ![double]::IsFinite($p99Rate) -or ![double]::IsFinite($window) -or
      $frames -lt 100 -or $window -lt 20 -or $worstRate -le 0 -or $p99Rate -lt $worstRate) {
    throw "Muestras insuficientes o inválidas: $tag"
  }
  $viewport = '{0}x{1}' -f $width, $height
  if ($width -lt 960 -or $height -lt 540) { throw "Viewport por debajo de 960x540: $tag, $viewport" }
  if ($expectedViewport -and $viewport -cne $expectedViewport) {
    throw "Viewport distinto entre bloques: $tag, esperado=$expectedViewport efectivo=$viewport"
  }
  [pscustomobject]@{
    frames=$frames; window_s=$window; viewport=$viewport; viewport_width=$width; viewport_height=$height
    frame_p99_ms=(1000.0/$p99Rate); frame_worst_ms=(1000.0/$worstRate)
  }
}

function Assert-ParserRejects([string]$trace, [string]$expectedViewport, [string]$expectedError) {
  try {
    $null = Read-FrameMeasurement $trace 'prueba-parser' $expectedViewport
  } catch {
    if ($_.Exception.Message.StartsWith($expectedError, [StringComparison]::Ordinal)) { return }
    throw
  }
  throw "El parser aceptó un caso inválido: $expectedError"
}

$fixture = 'FPSTEST escenario=editor fps_medios=83.231 fps_minimo=25.239 fps_p99=60.842 percentil=99 ventana_s=20.005 cuadros=1665 ventana_objetivo_s=20.000 calentamiento_s=2.000 pantalla=1028x720 vsync_antes=enabled vsync_solicitado=disabled vsync_consultado=disabled vsync_consultado_fin=disabled ok=True'
$probe = Read-FrameMeasurement $fixture 'prueba-parser' ''
if ($probe.viewport -cne '1028x720' -or $probe.frames -ne 1665 -or $probe.window_s -ne 20.005 -or
    [Math]::Abs($probe.frame_p99_ms - 1000.0/60.842) -gt 1e-9 -or
    [Math]::Abs($probe.frame_worst_ms - 1000.0/25.239) -gt 1e-9) {
  throw 'El parser no reprodujo la medición del primer bloque'
}
$null = Read-FrameMeasurement $fixture 'prueba-parser' '1028x720'
Assert-ParserRejects $fixture '1280x720' 'Viewport distinto entre bloques'
Assert-ParserRejects ($fixture.Replace('1028x720', '959x720')) '' 'Viewport por debajo'
Assert-ParserRejects ($fixture.Replace('1028x720', '1028x539')) '' 'Viewport por debajo'
Assert-ParserRejects ($fixture.Replace('vsync_consultado_fin=disabled', 'vsync_consultado_fin=enabled')) '' 'Traza sin una medición'
Assert-ParserRejects ($fixture + [Environment]::NewLine + 'FPSTEST NO_MEDIDO') '' 'Traza sin una medición'
Assert-ParserRejects ($fixture + [Environment]::NewLine + $fixture) '' 'Traza sin una medición'
Assert-ParserRejects ($fixture.Replace('ventana_s=20.005', 'ventana_s=19.999')) '' 'Muestras insuficientes'
Write-Host 'Parser ABBA: 2 aceptaciones y 7 rechazos comprobados'
# La dispersión es simétrica: el mayor no puede superar al menor en más del 2 %.
function Test-ControlSpread([double[]]$values) {
  if ($values.Count -lt 2 -or @($values | Where-Object { ![double]::IsFinite($_) -or $_ -le 0 }).Count) {
    throw 'Control A/A sin datos suficientes'
  }
  $span = $values | Measure-Object -Minimum -Maximum
  return $span.Maximum -le $span.Minimum * 1.02
}
if (!(Test-ControlSpread @(100, 102)) -or (Test-ControlSpread @(102.001, 100)) -or
    (Test-ControlSpread @(20.683, 19.387)) -or (Test-ControlSpread @(100, 101, 102.001))) {
  throw 'El control A/A no detectó un límite, una inversión o una deriva histórica'
}
Write-Host 'Control A/A: límite del 2 %, deriva invertida y evidencia histórica comprobados'
if ($ParserOnly) { return }
$env:DOTNET_NOLOGO = 'true'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = 'true'
$root = (Get-Location).Path
$out = (New-Item -ItemType Directory -Force editor-runtime-evidence).FullName
$scratch = (New-Item -ItemType Directory -Force "$env:RUNNER_TEMP/ors-native-abba").FullName
$repo = Join-Path $root 'runtime-pilot'
$expectedSha = 'fdfc7c70c809104fbcd46565235b9280d457b233'
$actual = git -C $repo rev-parse HEAD
if ($LASTEXITCODE -ne 0 -or $actual -ne $expectedSha) { throw 'SHA de exportación inesperado' }
$expectedBase = 'e157fadc10e9a0eb651bcbccc9b20c3cb8dcba0c'
git -C $repo merge-base --is-ancestor $expectedBase $expectedSha
if ($LASTEXITCODE -ne 0) { throw 'La base fijada no está en la ascendencia del piloto' }
$godotDir = 'Godot_v4.7.2-stable_mono_win64'
$godot = Join-Path $HOME "godot/$godotDir/${godotDir}_console.exe"
"sha_workflow=$env:GITHUB_SHA sha_export=$actual sha_base=$expectedBase runner=$env:RUNNER_NAME arch=$env:RUNNER_ARCH" | Set-Content (Join-Path $out 'manifest.txt')
dotnet --list-sdks | Add-Content (Join-Path $out 'manifest.txt')
& $godot --version | Add-Content (Join-Path $out 'manifest.txt')
if ($LASTEXITCODE -ne 0) { throw 'Godot no está disponible' }
$exports = @{}
foreach ($major in 8, 11) {
  $build = Join-Path $scratch "source-$major"
  git -C $repo worktree add --detach $build $expectedSha
  if ($LASTEXITCODE -ne 0) { throw "No se pudo aislar el código: $major" }
  Push-Location $build
  try {
    $sdk = if ($major -eq 8) { '9.0.321' } else { '11.0.100' }
    @{sdk=@{version=$sdk;rollForward='disable';allowPrerelease=$false}} | ConvertTo-Json | Set-Content global.json
    if ((dotnet --version) -ne $sdk) { throw "SDK inesperado: $sdk" }
    $env:OrsDotNetPilot = "$major"
    dotnet build game/Ors.Game.csproj -c Release --nologo | Tee-Object (Join-Path $out "build-$major.log")
    if ($LASTEXITCODE -ne 0) { throw "No compiló net$major" }
    $export = (New-Item -ItemType Directory -Force (Join-Path $scratch "export-$major")).FullName
    $exe = Join-Path $export 'Orbital.exe'
    try {
      if ($major -eq 11) { $env:DOTNET_ROLL_FORWARD = 'LatestMajor' }
      & $godot --headless --path game --editor --import | Tee-Object (Join-Path $out "import-$major.log")
      if ($LASTEXITCODE -ne 0) { throw 'Falló la importación' }
      & $godot --headless --path game --export-release 'Windows Desktop' $exe | Tee-Object (Join-Path $out "export-$major.log")
      if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $exe -PathType Leaf)) { throw 'Falló la exportación' }
    } finally { Remove-Item Env:DOTNET_ROLL_FORWARD -ErrorAction SilentlyContinue }
    $configs = @(Get-ChildItem -LiteralPath $export -Filter Ors.Game.runtimeconfig.json -Recurse -File)
    $core = @(Get-ChildItem -LiteralPath $export -Filter coreclr.dll -Recurse -File)
    if ($configs.Count -ne 1 -or $core.Count -ne 1) { throw 'Runtime exportado ambiguo' }
    $opts = (Get-Content -LiteralPath $configs[0].FullName -Raw | ConvertFrom-Json).runtimeOptions
    $fw = @($opts.includedFrameworks | Where-Object name -eq 'Microsoft.NETCore.App')
    if ($opts.tfm -ne "net$major.0" -or $fw.Count -ne 1 -or
        $fw[0].version -notmatch ('^'+$major+'\.0\.\d+$') -or $core[0].VersionInfo.ProductMajorPart -ne $major) {
      throw 'El runtime del paquete no es el previsto'
    }
    $exports[$major] = @{Exe=$exe; Directory=$export; Version=$fw[0].version}
    "net$major SDK=$sdk runtime=$($fw[0].version) exe_sha256=$((Get-FileHash $exe -Algorithm SHA256).Hash)" |
      Add-Content (Join-Path $out 'manifest.txt')
  } finally { Pop-Location }
}

function Invoke-Native([int]$major, [string]$tag, [string[]]$testArgs) {
  $info = [Diagnostics.ProcessStartInfo]::new($exports[$major].Exe)
  $info.UseShellExecute = $false
  $info.WorkingDirectory = Split-Path -Parent $exports[$major].Exe
  $null = $info.Environment.Remove('DOTNET_ROLL_FORWARD')
  $profile = (New-Item -ItemType Directory (Join-Path $scratch "profile-$tag")).FullName
  $info.Environment['APPDATA'] = $profile
  $info.Environment['LOCALAPPDATA'] = $profile
  $info.Environment['ORS_RUNTIME_PILOT'] = '1'
  $log = Join-Path $out "$tag.log"
  foreach ($arg in @('--rendering-method','gl_compatibility','--audio-driver','Dummy','--resolution','1280x720','--log-file',$log,'--') + $testArgs) {
    $info.ArgumentList.Add($arg)
  }
  $p = [Diagnostics.Process]::Start($info)
  try {
    if (!$p.WaitForExit(90000)) { $p.Kill($true); throw "Tiempo agotado: $tag" }
    if ($p.ExitCode -ne 0) { throw "Salida $($p.ExitCode): $tag" }
  } finally { $p.Dispose() }
  $raw = Get-Content -LiteralPath $log -Raw
  Write-Host $raw
  if ($raw -match '(?im)^\s*(ERROR:|SCRIPT ERROR:|SHADER ERROR)') { throw "Error de juego: $tag" }
  return $raw
}
foreach ($major in 8, 11) {
  $raw = Invoke-Native $major "preflight-$major" @('--menu-test')
  $runtimeMarker = '(?m)^RUNTIMEPILOT tfm=\.NETCoreApp,Version=v' + $major + '\.0 runtime=' + $major + '\.0\.\d+\s*$'
  if ($raw -notmatch $runtimeMarker -or $raw -notmatch '(?m)^MENUTEST OK\s*$') { throw "No se comprobó el runtime nativo: $major" }
}



function Get-ExportManifest([int]$major) {
  $dir = $exports[$major].Directory
  Get-ChildItem -LiteralPath $dir -File -Recurse | Sort-Object FullName | ForEach-Object {
    '{0} {1}' -f $_.FullName.Substring($dir.Length), (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash
  }
}
$hashes = @{}
foreach ($major in 8, 11) {
  $hashes[$major] = @(Get-ExportManifest $major)
  if (!$hashes[$major]) { throw "Paquete sin archivos: net$major" }
  $hashes[$major] | Set-Content (Join-Path $out "paquete-net$major.txt")
}
function Assert-ExportIdentity {
  foreach ($major in 8, 11) {
    $observed = @(Get-ExportManifest $major)
    if (!$observed -or (Compare-Object $hashes[$major] $observed)) {
      throw "El paquete net$major cambió entre corridas"
    }
  }
}

$block = 0
$expectedViewport = ''
function Measure-Block([int]$major, [string]$tag, [string]$viewport) {
  $trace = Invoke-Native $major $tag @('--fps-instrument','--fps-escenario=editor','--fps-ventana-s=20')
  $sample = Read-FrameMeasurement $trace $tag $viewport
  [pscustomobject]@{
    block=$tag; major=$major; runtime=$exports[$major].Version; frames=$sample.frames; window_s=$sample.window_s
    viewport=$sample.viewport; viewport_width=$sample.viewport_width; viewport_height=$sample.viewport_height
    frame_p99_ms=$sample.frame_p99_ms; frame_worst_ms=$sample.frame_worst_ms
  }
}

# Precontrol de dos procesos separados del MISMO paquete .NET 8, con perfiles limpios.
$first = Measure-Block 8 'control-a1-net8' ''
$second = Measure-Block 8 'control-a2-net8' $first.viewport
$controls = @($first, $second)
$controls | Export-Csv -NoTypeInformation (Join-Path $out 'control-aa.csv')
Assert-ExportIdentity
$result = Join-Path $out 'resultado.txt'
if (!(Test-ControlSpread $controls.frame_p99_ms)) {
  'NO_CONCLUYENTE: la dispersión p99 del mismo paquete .NET 8 ya supera el 2 %. No se midió .NET 11.' |
    Tee-Object -FilePath $result
  return
}

# Intercalar en el mismo trabajo: basales exteriores verifican si la máquina mantuvo su estabilidad.
$rows = foreach ($major in 8, 11, 11, 8) {
  $block++
  Measure-Block $major "block-$block-net$major" $first.viewport
}
$rows | Export-Csv -NoTypeInformation (Join-Path $out 'frames.csv')
Assert-ExportIdentity
$allBaseline = $controls + @($rows | Where-Object major -eq 8)
$allBaseline | Export-Csv -NoTypeInformation (Join-Path $out 'control-aa-total.csv')
if (!(Test-ControlSpread $allBaseline.frame_p99_ms)) {
  'NO_CONCLUYENTE: la dispersión p99 basal durante ABBA supera el 2 %. Conservar trazas, no interpretar diferencias A/B.' |
    Tee-Object -FilePath $result
  return
}

# Dos comparaciones vecinas y en sentidos opuestos. Ninguna mejora compensa una regresión.
$threshold = 1.02
$ratio1 = $rows[1].frame_p99_ms / $rows[0].frame_p99_ms
$ratio2 = $rows[2].frame_p99_ms / $rows[3].frame_p99_ms
$state = if ($ratio1 -le $threshold -and $ratio2 -le $threshold) { 'DENTRO_DEL_UMBRAL' }
  elseif ($ratio1 -gt $threshold -and $ratio2 -gt $threshold) { 'REGRESION_EN_AMBOS_PARES' }
  else { 'NO_CONCLUYENTE_PARES_DISCORDANTES' }
[pscustomobject]@{
  estado=$state; metrica='p99 de intervalo del editor'; limite_porcentaje=2
  delta_par_directo_pct=100*($ratio1-1); delta_par_inverso_pct=100*($ratio2-1)
  runner_dedicado=$false; alcance='misma escena nativa; no mide GPU, despegue, FPS de juego general ni certificación de runtime'
} | ConvertTo-Json | Tee-Object -FilePath $result
