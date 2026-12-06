
$ErrorActionPreference = 'Stop'
Set-Location $env:GITHUB_WORKSPACE
$out = (New-Item -ItemType Directory -Path evidencia).FullName
$scratch = (New-Item -ItemType Directory -Path (Join-Path $env:RUNNER_TEMP ('ors-autoguardado-' + [guid]::NewGuid()))).FullName
$vers = @{base='e157fadc10e9a0eb651bcbccc9b20c3cb8dcba0c'; candidato='961e8f1810ac985a892fcf075dbc6c734677ae77'}
$export = @{}
$godot = Join-Path $HOME 'godot/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe'
$manifiesto = Join-Path $out 'manifiesto.txt'
"banco=$env:GITHUB_SHA runner=$env:ImageVersion" | Set-Content $manifiesto
foreach ($v in @('base','candidato')) {
    $checkout = Join-Path $env:GITHUB_WORKSPACE $v
    $sha = git -C $checkout rev-parse HEAD
    if ($LASTEXITCODE -ne 0 -or $sha -ne $vers[$v]) { throw "SHA inesperado de $v" }
    $preparer = Join-Path $PSScriptRoot 'prepare.py'
    python $preparer $checkout $v
    if ($LASTEXITCODE -ne 0) { throw "No se pudo preparar la sonda de $v" }
    Copy-Item (Join-Path $PSScriptRoot 'Main.AutosaveWindowProbe.cs') (Join-Path $checkout 'game/Scripts/')
    Copy-Item (Join-Path $PSScriptRoot 'AutosaveProbeEvents.cs') (Join-Path $checkout 'src/Ors.Core/Persistence/')
    $game = Join-Path $checkout 'game'
    dotnet build (Join-Path $game 'Ors.Game.csproj') -c Release --nologo
    if ($LASTEXITCODE -ne 0) { throw "Falló compilar $v" }
    & $godot --headless --path $game --editor --import
    if ($LASTEXITCODE -ne 0) { throw "Falló importar $v" }
    $dir = (New-Item -ItemType Directory -Path (Join-Path $scratch $v)).FullName
    $exe = Join-Path $dir 'OrbitalRocketSimulator.exe'
    & $godot --headless --path $game --export-release 'Windows Desktop' $exe
    if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $exe -PathType Leaf)) { throw "Falló exportar $v" }
    $export[$v] = $exe
    "$v sha=$sha exe_sha256=$((Get-FileHash $exe -Algorithm SHA256).Hash) preparador_sha256=$((Get-FileHash $preparer -Algorithm SHA256).Hash)" | Add-Content $manifiesto
}
foreach ($source in @('Main.AutosaveWindowProbe.cs','AutosaveProbeEvents.cs')) {
    "$source sha256=$((Get-FileHash (Join-Path $PSScriptRoot $source) -Algorithm SHA256).Hash)" | Add-Content $manifiesto
}
function Stat([string]$version, [string]$grupo, [double[]]$values) {
    $z = @($values | Sort-Object)
    if ($z.Length -lt 12) { throw "Muestra insuficiente $version/$grupo" }
    [pscustomobject]@{
        version=$version; grupo=$grupo; n=$z.Length
        p50_ms=$z[[Math]::Ceiling($z.Length*.50)-1]; p95_ms=$z[[Math]::Ceiling($z.Length*.95)-1]
        p99_ms=$z[[Math]::Ceiling($z.Length*.99)-1]; peor_ms=$z[-1]
        sobre_16_67= @($z | Where-Object { $_ -gt 16.6667 }).Length
        sobre_33_33= @($z | Where-Object { $_ -gt 33.3333 }).Length
    }
}
$frames = @{base=@(); candidato=@()}
$fases = @{base=@(); candidato=@()}
$porCorrida = @()
$control = @{'base-a'=@();'base-b'=@()}
$i = 0
foreach ($label in @('base-a','candidato','candidato','base-b','candidato','base-b','base-a','candidato')) {
    $v = if ($label -like 'base-*') { 'base' } else { 'candidato' }
    $i++
    $folder = (New-Item -ItemType Directory -Path (Join-Path $out "$i-$label")).FullName
    $profile = (New-Item -ItemType Directory -Path (Join-Path $scratch "perfil-$i")).FullName
    $log = Join-Path $folder 'escenario.log'
    $info = [Diagnostics.ProcessStartInfo]::new($export[$v])
    $info.UseShellExecute = $false
    $info.WorkingDirectory = Split-Path -Parent $export[$v]
    $info.Environment['APPDATA'] = $profile
    $info.Environment['LOCALAPPDATA'] = $profile
    $info.Environment['ORS_AUTOSAVE_PROBE_OUT'] = $folder
    $info.Environment['ORS_AUTOSAVE_PROBE_PROFILE'] = Join-Path $profile 'aislado'
    $info.Environment['ORS_AUTOSAVE_PROBE_VERSION'] = $v
    foreach ($arg in @('--rendering-method','gl_compatibility','--audio-driver','Dummy','--resolution','1280x720','--log-file',$log,'--','--autosave-window-probe')) {
        $info.ArgumentList.Add($arg)
    }
    $proc = [Diagnostics.Process]::Start($info)
    try {
        if (!$proc.WaitForExit(350000)) { throw "Tiempo agotado $i-$v" }
        $trace = Get-Content -LiteralPath $log -Raw
        Write-Host $trace
        if ($proc.ExitCode -ne 0 -or $trace -notmatch "AUTOGUARDADO VENTANA OK version=$v naves=25 piezas=525 disparos=50 raster=1280x720" -or $trace -match '(?im)^\s*(ERROR:|SCRIPT ERROR:|SHADER ERROR)') {
            throw "Banco fallido $i-$v"
        }
    } finally {
        if (!$proc.HasExited) { $proc.Kill($true); $null = $proc.WaitForExit(5000) }
        $proc.Dispose()
    }
    $draws = @(Import-Csv (Join-Path $folder 'fotogramas.csv'))
    $ph = @(Import-Csv (Join-Path $folder 'fases.csv'))
    $fire = @($draws | Where-Object fotograma_relativo -eq '0')
    if ($draws.Length -ne 1650 -or $fire.Length -ne 50 -or $ph.Length -ne 50) { throw "Muestra incompleta $i-$v" }
    $porCorrida += Stat "$i-$label" 'fotograma_disparo' @($fire | ForEach-Object { [double]$_.ms })
    $porCorrida += Stat "$i-$label" 'fotogramas_ventana' @($draws | ForEach-Object { [double]$_.ms })
    $porCorrida += Stat "$i-$label" 'captura_y_validacion_hilo_dibujo' @($ph | ForEach-Object { [double]$_.preparacion_ms })
    if ($v -eq "base") { $control[$label] += $draws }
    $frames[$v] += $draws
    $fases[$v] += $ph
    Start-Sleep -Seconds 2
}
$summary = @(foreach ($v in @('base','candidato')) {
    Stat $v 'fotograma_disparo' @($frames[$v] | Where-Object fotograma_relativo -eq '0' | ForEach-Object { [double]$_.ms })
    Stat $v 'fotogramas_ventana' @($frames[$v] | ForEach-Object { [double]$_.ms })
    Stat $v 'captura_y_validacion_hilo_dibujo' @($fases[$v] | ForEach-Object { [double]$_.preparacion_ms })
    Stat $v 'cola' @($fases[$v] | ForEach-Object { [double]$_.cola_ms })
    Stat $v 'sobre' @($fases[$v] | ForEach-Object { [double]$_.sobre_ms })
    Stat $v 'escritura' @($fases[$v] | ForEach-Object { [double]$_.escritura_ms })
    Stat $v 'captura_a_publicacion' @($fases[$v] | ForEach-Object { [double]$_.total_ms })
})
$porCorrida | Export-Csv -NoTypeInformation -Path (Join-Path $out 'por-corrida.csv')
$summary | Export-Csv -NoTypeInformation -Path (Join-Path $out 'resumen.csv')
$summary | Format-Table | Out-String | Write-Host
'Fotogramas: intervalos de FramePostDraw, no latencia de pantalla/GPU. p99 de 200 disparos por variante mide este escenario. No certifica todo main.' | Add-Content $manifiesto

$comparison = foreach ($group in @('fotograma_disparo','fotogramas_ventana')) {
    $onlyFire = $group -eq 'fotograma_disparo'
    $a1 = Stat 'base-a' $group @($control['base-a'] | Where-Object { !$onlyFire -or $_.fotograma_relativo -eq '0' } | ForEach-Object { [double]$_.ms })
    $a2 = Stat 'base-b' $group @($control['base-b'] | Where-Object { !$onlyFire -or $_.fotograma_relativo -eq '0' } | ForEach-Object { [double]$_.ms })
    $a = $summary | Where-Object { $_.version -eq 'base' -and $_.grupo -eq $group }
    $b = $summary | Where-Object { $_.version -eq 'candidato' -and $_.grupo -eq $group }
    foreach ($metric in @('p99_ms','peor_ms')) {
        $spread = 100 * ([Math]::Max($a1.$metric,$a2.$metric) / [Math]::Min($a1.$metric,$a2.$metric) - 1)
        $delta = 100 * ($b.$metric / $a.$metric - 1)
        $decision = if ($spread -gt 2) { 'INCONCLUSO_AA' } elseif ($delta -gt 2) { 'REGRESION' } else { 'SIN_REGRESION_MEDIDA' }
        [pscustomobject]@{escenario=$group;metrica=$metric;base=$a.$metric;candidato=$b.$metric;control_aa_percent=$spread;cambio_percent=$delta;veredicto=$decision}
    }
}
$comparison | Export-Csv -NoTypeInformation -Path (Join-Path $out 'comparacion.csv')
$comparison | Format-Table | Out-String | Write-Host
