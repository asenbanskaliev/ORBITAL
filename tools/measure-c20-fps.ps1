#Requires -Version 7.2
<#
.SYNOPSIS
  Banco C20-B/729 para el export Windows de ORBITAL. No publica resultados.
.EXAMPLE
  pwsh -NoProfile -File tools/measure-c20-fps.ps1 -PlanOnly
.EXAMPLE
  pwsh -NoProfile -File tools/measure-c20-fps.ps1 -SelfTest
.EXAMPLE
  pwsh -NoProfile -File tools/measure-c20-fps.ps1 -Executable 'C:\ORBITAL\ORBITAL.exe' -ExpectedExeSha256 <SHA256> -OutputDirectory 'C:\evidencia\C20-01' -ConfirmConditions
.NOTES
  Usar el ZIP verificado del candidato #11, no un acceso directo, instalador ni
  exe suelto. El hash esperado debe obtenerse del manifiesto del artefacto
  comprobado independientemente. Usar una cuenta de Windows exclusiva, sin
  partidas personales. No usar VM, CI, Windows remoto, otro Godot, builds,
  overlays, modo de ahorro, limitador, ni override de VSync del controlador.
  ConfirmConditions es declaración del operador; el script no puede certificar
  el estado del controlador ni detectar toda actividad de GPU/CPU.
  Revisar carga, escena y exclusividad al terminar, independientemente del CSV.
  No se reintenta ni se descarta una corrida mala; se repite la campaña completa
  en otra ventana si fue contaminada. fps_p99 es 1/p99 de tiempo entre cuadros,
  NO el percentil superior de FPS. 'POSIBLE_CUMPLE' no cierra el ítem: requiere
  revisar el entorno, y comprobar que el escenario warp estuvo activo.
#>
[CmdletBinding(DefaultParameterSetName='Measure')]
param(
    [Parameter(ParameterSetName='Plan', Mandatory)][switch]$PlanOnly,
    [Parameter(ParameterSetName='Test', Mandatory)][switch]$SelfTest,
    [Parameter(ParameterSetName='Measure')][string]$Executable,
    [Parameter(ParameterSetName='Measure')][string]$ExpectedExeSha256,
    [Parameter(ParameterSetName='Measure')][string]$OutputDirectory,
    [Parameter(ParameterSetName='Measure')][switch]$ConfirmConditions
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$scenarios = @('vuelo','lanzamiento','mapa','warp','flota','menu','editor')
$candidate = '6ca4c122e778b97a746910d6af10fa186ab56d5f'
$invariant = [Globalization.CultureInfo]::InvariantCulture

function Get-Plan([string]$Directory) {
    foreach ($scenario in $scenarios) {
        for ($i = 0; $i -le 5; $i++) {
            $id = '{0}-{1}' -f $scenario, $i
            $log = [IO.Path]::Combine($Directory, "$id.log")
            [pscustomobject]@{
                Id = $id; Scenario = $scenario; Repetition = $i; Warmup = ($i -eq 0); Log = $log
                Arguments = @('--windowed','--resolution','1280x720','--rendering-method','gl_compatibility',
                    '--max-fps','0','--log-file',$log,'--','--fps-instrument',"--fps-escenario=$scenario",'--fps-ventana-s=10')
            }
        }
    }
}

function Read-FpsResult([string[]]$Lines, [string]$Scenario) {
    $selected = @($Lines | Where-Object { $_ -match '^FPSTEST(?:\s|$)' })
    if ($selected.Count -ne 1 -or $selected[0] -match '^FPSTEST (NO_MEDIDO|FALLIDO)') {
        throw 'Falta una única línea FPSTEST válida; revisar el log íntegro.'
    }
    $values = @{}
    foreach ($token in ($selected[0].Trim() -split '\s+' | Select-Object -Skip 1)) {
        $field = [regex]::Match($token, '^([a-z0-9_]+)=([^=]+)
            throw 'Campo FPSTEST duplicado o ilegible.'
        }
        $values[$field.Groups[1].Value] = $field.Groups[2].Value
    }
    $required = @{
        escenario = $Scenario; ok = 'True'; pantalla = '1280x720'; vsync_solicitado = 'disabled'
        vsync_consultado = 'disabled'; vsync_consultado_fin = 'disabled'; percentil = '99'
        ventana_objetivo_s = '10.000'; calentamiento_s = '2.000'
    }
    foreach ($key in $required.Keys) {
        if ($values[$key] -cne $required[$key]) { throw "FPSTEST: condición no acreditada: $key." }
    }
    foreach ($key in @('fps_medios','fps_minimo','fps_p99','ventana_s')) {
        if ($values[$key] -cnotmatch '^\d{1,12}\.\d{3}$') { throw "FPSTEST: falta valor decimal válido para $key." }
        $values[$key] = [decimal]::Parse($values[$key], $invariant)
        if ($values[$key] -le 0) { throw "FPSTEST: valor no positivo para $key." }
    }
    if ($values['cuadros'] -cnotmatch '^\d{1,9}$' -or [int]$values['cuadros'] -lt 2 -or $values['ventana_s'] -lt 10) {
        throw 'FPSTEST: ventana insuficiente o contador inválido.'
    }
    if ($Scenario -eq 'flota' -and ($values['piezas_flota_inicio'] -cnotmatch '^[1-9]\d*$' -or
                                    $values['piezas_flota_fin'] -cnotmatch '^[1-9]\d*$')) {
        throw 'FPSTEST: no consta el tamaño de la flota antes y después.'
    }
    # El instrumento redondea FPS a tres decimales. No aprobar un 60.000
    # ambiguo si el límite inferior del cociente tampoco permite certificar 60.
    $mean = $values['fps_medios']
    $frames = [int]$values['cuadros']
    $window = $values['ventana_s']
    $label = if ($mean -gt 60) { 'CUMPLE' } elseif ($mean -lt 60) { 'NO_ALCANZA' } elseif (
        $frames -ge (60 * ($window + [decimal]0.0005))) { 'CUMPLE' } elseif (
        $frames -lt (60 * ($window - [decimal]0.0005))) { 'NO_ALCANZA' } else { 'UMBRAL_INDETERMINADO' }
    [pscustomobject]@{
        Mean = $mean; Minimum = $values['fps_minimo']; P99 = $values['fps_p99']; Frames = $frames
        Seconds = $window; Threshold = $label
        FleetStart = $values['piezas_flota_inicio']; FleetEnd = $values['piezas_flota_fin']
    }
}

if ($PlanOnly) {
    $path = [IO.Path]::Combine([IO.Path]::GetTempPath(), 'orbital-c20-PLAN-NO-CREADO')
    [pscustomobject]@{ Candidate = $candidate; Mode = 'PLAN_ONLY'; Runs = @(Get-Plan $path) } | ConvertTo-Json -Depth 6
    return
}

if ($SelfTest) {
    $plan = @(Get-Plan ([IO.Path]::Combine([IO.Path]::GetTempPath(), 'C20 fixtures')))
    if ($plan.Count -ne 42 -or @($plan | Where-Object Warmup).Count -ne 7 -or
        @($plan.Log | Sort-Object -Unique).Count -ne 42) { throw 'Plan incorrecto' }
    foreach ($s in $scenarios) {
        $runs = @($plan | Where-Object Scenario -eq $s)
        if ($runs.Count -ne 6 -or !$runs[0].Warmup -or
            ($runs.Repetition -join ',') -ne '0,1,2,3,4,5' -or
            $runs[0].Arguments[-2] -cne "--fps-escenario=$s") { throw "Plan incorrecto para $s" }
    }
    $line = 'FPSTEST escenario=vuelo fps_medios=61.000 fps_minimo=40.000 fps_p99=55.000 percentil=99 ventana_s=10.000 cuadros=610 ventana_objetivo_s=10.000 calentamiento_s=2.000 pantalla=1280x720 vsync_antes=enabled vsync_solicitado=disabled vsync_consultado=disabled vsync_consultado_fin=disabled ok=True'
    if ((Read-FpsResult @($line) vuelo).Threshold -ne 'CUMPLE' -or
        (Read-FpsResult @($line.Replace('61.000','59.900').Replace('cuadros=610','cuadros=599')) vuelo).Threshold -ne 'NO_ALCANZA' -or
        (Read-FpsResult @($line.Replace('61.000','60.000').Replace('cuadros=610','cuadros=600')) vuelo).Threshold -ne 'UMBRAL_INDETERMINADO') {
        throw 'Clasificación de fixtures incorrecta'
    }
    foreach ($invalid in @('FPSTEST NO_MEDIDO', $line.Replace('1280x720','1920x1080'),
            $line.Replace('vsync_consultado_fin=disabled','vsync_consultado_fin=enabled'),
            $line.Replace('ventana_s=10.000','ventana_s=9.000'),
            $line.Replace('escenario=vuelo','escenario=warp'), "$line ok=True")) {
        $accepted = $true
        try { $null = Read-FpsResult @($invalid) vuelo } catch { $accepted = $false }
        if ($accepted) { throw "El fixture inválido pasó: $invalid" }
    }
    $accepted = $true
    try { $null = Read-FpsResult @($line,$line) vuelo } catch { $accepted = $false }
    if ($accepted) { throw 'Se aceptó una línea duplicada' }
    'C20 PLAN/PARSER OK: 42 entradas, 7 calentamientos, fixtures de aceptación y rechazo.'
    return
}

if (!$IsWindows -or !$ConfirmConditions -or !$Executable -or !$OutputDirectory -or
    $ExpectedExeSha256 -notmatch '^[a-fA-F0-9]{64}$' -or ![Environment]::UserInteractive -or
    $env:SESSIONNAME -ne 'Console' -or $env:CI -or $env:GITHUB_ACTIONS) {
    throw 'Medición bloqueada: exige Windows físico en consola, condiciones declaradas, exe, hash y destino nuevo. Use -PlanOnly para simular.'
}
$exe = Get-Item -LiteralPath $Executable
if ($exe.PSIsContainer -or $exe.Extension -ine '.exe' -or $exe.BaseName -match 'install|setup|unins') {
    throw 'Indique el ejecutable del juego, no un instalador, acceso directo ni directorio.'
}
$hash = (Get-FileHash -LiteralPath $exe.FullName -Algorithm SHA256).Hash
if ($hash -ine $ExpectedExeSha256) { throw 'El SHA-256 del ejecutable no coincide.' }
$cpu = @(Get-CimInstance Win32_Processor)
$os = Get-CimInstance Win32_OperatingSystem
$gpu = @(Get-CimInstance Win32_VideoController)
$machine = Get-CimInstance Win32_ComputerSystem
if ($cpu.Count -ne 1 -or $cpu[0].Name -notmatch 'i7-1165G7' -or $cpu[0].NumberOfCores -ne 4 -or
    $cpu[0].NumberOfLogicalProcessors -ne 8 -or $os.Version -ne '10.0.26200' -or
    [math]::Round($os.TotalVisibleMemorySize / 1MB, 2) -ne 11.65 -or
    @($gpu | Where-Object Name -Match 'Intel.*Iris.*Xe').Count -lt 1 -or
    "$($machine.Manufacturer) $($machine.Model)" -match 'virtual|vmware|qemu|kvm|hyper-v|xen') {
    throw 'El equipo no coincide con el objetivo aprobado o parece virtual.'
}
function Assert-Exclusive {
    $conflicts = @(Get-Process -Name 'Godot*','msbuild',$exe.BaseName -ErrorAction SilentlyContinue)
    if ($conflicts.Count -ne 0) { throw "Procesos incompatibles: $($conflicts.ProcessName -join ', ')." }
}
function Get-LoadSample {
    $c = Get-CimInstance Win32_Processor
    $o = Get-CimInstance Win32_OperatingSystem
    [pscustomobject]@{ Utc = [datetime]::UtcNow.ToString('o'); CpuLoad = $c.LoadPercentage; FreeRamKiB = $o.FreePhysicalMemory }
}
$dir = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
if (Test-Path -LiteralPath $dir) { throw 'El destino debe ser inexistente para no mezclar corridas.' }
$mutex = [Threading.Mutex]::new($false, 'Global\ORBITAL-C20-FPS')
$locked = $false
try {
    try { $locked = $mutex.WaitOne(0) } catch [Threading.AbandonedMutexException] { $locked = $true }
    if (!$locked) { throw 'Otra campaña C20 está activa.' }
    Assert-Exclusive
    $null = New-Item -ItemType Directory -Path $dir
    $plan = @(Get-Plan $dir)
    $plan | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $dir 'plan.json') -Encoding utf8
    $startLoad = Get-LoadSample
    [pscustomobject]@{
        Candidate = $candidate; Exe = $exe.FullName; ExeSha256 = $hash; Cpu = $cpu[0].Name
        Cores = $cpu[0].NumberOfCores; Logical = $cpu[0].NumberOfLogicalProcessors; OS = $os.Version
        VisibleRamKiB = $os.TotalVisibleMemorySize; Gpu = @($gpu | Select-Object Name, DriverVersion)
        ConditionsDeclaredByOperator = $true; StartLoad = $startLoad
    } | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $dir 'entorno.json') -Encoding utf8
    $rows = foreach ($run in $plan) {
        Assert-Exclusive
        $before = Get-LoadSample
        $result = $null
        $cause = ''
        $exit = $null
        $profile = Join-Path $dir "$($run.Id)-perfil"
        $null = New-Item -Type Directory -Path $profile
        $psi = [Diagnostics.ProcessStartInfo]::new($exe.FullName)
        $psi.WorkingDirectory = $exe.DirectoryName
        $psi.UseShellExecute = $false
        $psi.Environment['APPDATA'] = $profile
        $psi.Environment['LOCALAPPDATA'] = $profile
        foreach ($arg in $run.Arguments) { $psi.ArgumentList.Add($arg) }
        $process = [Diagnostics.Process]::new()
        $process.StartInfo = $psi
        $started = $false
        try {
            $started = $process.Start()
            if (!$started) { throw 'No arrancó el ejecutable.' }
            if (!$process.WaitForExit(90000)) {
                $process.Kill($true)
                if (!$process.WaitForExit(10000)) { throw 'Proceso propio sin terminar tras timeout.' }
                throw 'Timeout ejecutando la corrida; se conserva como no medida.'
            }
            $exit = $process.ExitCode
            if ($exit -ne 0) { throw "Código de salida $exit; revisar el log." }
            $lines = @(Get-Content -LiteralPath $run.Log)
            if (!($lines -match '^OpenGL API .*Compatibility.*Using Device:.*Intel.*Iris.*Xe')) {
                throw 'El log no acredita OpenGL Compatibility sobre Intel Iris Xe.'
            }
            $result = Read-FpsResult $lines $run.Scenario
        } catch { $cause = $_.Exception.Message } finally {
            try {
                if ($started -and !$process.HasExited) { $process.Kill($true); $null = $process.WaitForExit(10000) }
            } finally { $process.Dispose() }
        }
        Assert-Exclusive
        $after = Get-LoadSample
        $row = [pscustomobject]@{
            Scenario = $run.Scenario; Repetition = $run.Repetition; Warmup = $run.Warmup
            Exit = $exit; Status = if ($null -eq $result) { 'NO_MEDIDO' } else { $result.Threshold }
            Mean = if ($null -ne $result) { $result.Mean }; Minimum = if ($null -ne $result) { $result.Minimum }
            P99 = if ($null -ne $result) { $result.P99 }; Frames = if ($null -ne $result) { $result.Frames }
            Seconds = if ($null -ne $result) { $result.Seconds }
            FleetStart = if ($null -ne $result) { $result.FleetStart }; FleetEnd = if ($null -ne $result) { $result.FleetEnd }
            CpuBefore = $before.CpuLoad; CpuAfter = $after.CpuLoad; FreeRamBeforeKiB = $before.FreeRamKiB
            FreeRamAfterKiB = $after.FreeRamKiB; UtcBefore = $before.Utc; UtcAfter = $after.Utc
            Log = $run.Log; Cause = $cause
        }
        $row | Export-Csv -LiteralPath (Join-Path $dir 'corridas.csv') -Encoding utf8 -NoTypeInformation -Append
        $row
    }
    $endLoad = Get-LoadSample
    $summary = foreach ($s in $scenarios) {
        $scenarioRows = @($rows | Where-Object Scenario -eq $s)
        $measured = @($scenarioRows | Where-Object { !$_.Warmup })
        $scores = @($measured | Where-Object { $null -ne $_.Mean } | ForEach-Object Mean | Sort-Object)
        $verdict = if (@($measured | Where-Object Status -eq 'NO_ALCANZA').Count) { 'NO_ALCANZA' }
        elseif ($measured.Count -ne 5 -or $scores.Count -ne 5 -or $scenarioRows[0].Status -eq 'NO_MEDIDO') { 'NO_MEDIDO' }
        elseif (@($measured | Where-Object Status -ne 'CUMPLE').Count) { 'UMBRAL_INDETERMINADO' }
        elseif ($s -eq 'warp') { 'EXPLORATORIO_ESTADO_WARP_NO_ACREDITADO' }
        else { 'POSIBLE_CUMPLE_REQUIERE_REVISION' }
        [pscustomobject]@{
            Scenario = $s; Primary = ($s -eq 'vuelo'); Verdict = $verdict; Measured = $scores.Count
            Median = if ($scores.Count -eq 5) { $scores[2] }; Min = if ($scores.Count -eq 5) { $scores[0] }
            Max = if ($scores.Count -eq 5) { $scores[-1] }; Range = if ($scores.Count -eq 5) { $scores[-1] - $scores[0] }
        }
    }
    [pscustomobject]@{ ReviewRequired = $true; StartLoad = $startLoad; EndLoad = $endLoad; Results = @($summary) } |
        ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $dir 'resumen.json') -Encoding utf8
    $summary
} finally {
    if ($locked) { $mutex.ReleaseMutex() }
    $mutex.Dispose()
}
)
        if (!$field.Success -or $values.ContainsKey($field.Groups[1].Value)) {
            throw 'Campo FPSTEST duplicado o ilegible.'
        }
        $values[$Matches[1]] = $Matches[2]
    }
    $required = @{
        escenario = $Scenario; ok = 'True'; pantalla = '1280x720'; vsync_solicitado = 'disabled'
        vsync_consultado = 'disabled'; vsync_consultado_fin = 'disabled'; percentil = '99'
        ventana_objetivo_s = '10.000'; calentamiento_s = '2.000'
    }
    foreach ($key in $required.Keys) {
        if ($values[$key] -cne $required[$key]) { throw "FPSTEST: condición no acreditada: $key." }
    }
    foreach ($key in @('fps_medios','fps_minimo','fps_p99','ventana_s')) {
        if ($values[$key] -cnotmatch '^\d{1,12}\.\d{3}$') { throw "FPSTEST: falta valor decimal válido para $key." }
        $values[$key] = [decimal]::Parse($values[$key], $invariant)
        if ($values[$key] -le 0) { throw "FPSTEST: valor no positivo para $key." }
    }
    if ($values['cuadros'] -cnotmatch '^\d{1,9}$' -or [int]$values['cuadros'] -lt 2 -or $values['ventana_s'] -lt 10) {
        throw 'FPSTEST: ventana insuficiente o contador inválido.'
    }
    if ($Scenario -eq 'flota' -and ($values['piezas_flota_inicio'] -cnotmatch '^[1-9]\d*$' -or
                                    $values['piezas_flota_fin'] -cnotmatch '^[1-9]\d*$')) {
        throw 'FPSTEST: no consta el tamaño de la flota antes y después.'
    }
    # El instrumento redondea FPS a tres decimales. No aprobar un 60.000
    # ambiguo si el límite inferior del cociente tampoco permite certificar 60.
    $mean = $values['fps_medios']
    $frames = [int]$values['cuadros']
    $window = $values['ventana_s']
    $label = if ($mean -gt 60) { 'CUMPLE' } elseif ($mean -lt 60) { 'NO_ALCANZA' } elseif (
        $frames -ge (60 * ($window + [decimal]0.0005))) { 'CUMPLE' } elseif (
        $frames -lt (60 * ($window - [decimal]0.0005))) { 'NO_ALCANZA' } else { 'UMBRAL_INDETERMINADO' }
    [pscustomobject]@{
        Mean = $mean; Minimum = $values['fps_minimo']; P99 = $values['fps_p99']; Frames = $frames
        Seconds = $window; Threshold = $label
        FleetStart = $values['piezas_flota_inicio']; FleetEnd = $values['piezas_flota_fin']
    }
}

if ($PlanOnly) {
    $path = [IO.Path]::Combine([IO.Path]::GetTempPath(), 'orbital-c20-PLAN-NO-CREADO')
    [pscustomobject]@{ Candidate = $candidate; Mode = 'PLAN_ONLY'; Runs = @(Get-Plan $path) } | ConvertTo-Json -Depth 6
    return
}

if ($SelfTest) {
    $plan = @(Get-Plan ([IO.Path]::Combine([IO.Path]::GetTempPath(), 'C20 fixtures')))
    if ($plan.Count -ne 42 -or @($plan | Where-Object Warmup).Count -ne 7 -or
        @($plan.Log | Sort-Object -Unique).Count -ne 42) { throw 'Plan incorrecto' }
    foreach ($s in $scenarios) {
        $runs = @($plan | Where-Object Scenario -eq $s)
        if ($runs.Count -ne 6 -or !$runs[0].Warmup -or
            ($runs.Repetition -join ',') -ne '0,1,2,3,4,5' -or
            $runs[0].Arguments[-2] -cne "--fps-escenario=$s") { throw "Plan incorrecto para $s" }
    }
    $line = 'FPSTEST escenario=vuelo fps_medios=61.000 fps_minimo=40.000 fps_p99=55.000 percentil=99 ventana_s=10.000 cuadros=610 ventana_objetivo_s=10.000 calentamiento_s=2.000 pantalla=1280x720 vsync_antes=enabled vsync_solicitado=disabled vsync_consultado=disabled vsync_consultado_fin=disabled ok=True'
    if ((Read-FpsResult @($line) vuelo).Threshold -ne 'CUMPLE' -or
        (Read-FpsResult @($line.Replace('61.000','59.900').Replace('cuadros=610','cuadros=599')) vuelo).Threshold -ne 'NO_ALCANZA' -or
        (Read-FpsResult @($line.Replace('61.000','60.000').Replace('cuadros=610','cuadros=600')) vuelo).Threshold -ne 'UMBRAL_INDETERMINADO') {
        throw 'Clasificación de fixtures incorrecta'
    }
    foreach ($invalid in @('FPSTEST NO_MEDIDO', $line.Replace('1280x720','1920x1080'),
            $line.Replace('vsync_consultado_fin=disabled','vsync_consultado_fin=enabled'),
            $line.Replace('ventana_s=10.000','ventana_s=9.000'),
            $line.Replace('escenario=vuelo','escenario=warp'), "$line ok=True")) {
        $accepted = $true
        try { $null = Read-FpsResult @($invalid) vuelo } catch { $accepted = $false }
        if ($accepted) { throw "El fixture inválido pasó: $invalid" }
    }
    $accepted = $true
    try { $null = Read-FpsResult @($line,$line) vuelo } catch { $accepted = $false }
    if ($accepted) { throw 'Se aceptó una línea duplicada' }
    'C20 PLAN/PARSER OK: 42 entradas, 7 calentamientos, fixtures de aceptación y rechazo.'
    return
}

if (!$IsWindows -or !$ConfirmConditions -or !$Executable -or !$OutputDirectory -or
    $ExpectedExeSha256 -notmatch '^[a-fA-F0-9]{64}$' -or ![Environment]::UserInteractive -or
    $env:SESSIONNAME -ne 'Console' -or $env:CI -or $env:GITHUB_ACTIONS) {
    throw 'Medición no autorizada: exige Windows físico en consola, condiciones declaradas, exe, hash y destino nuevo. Use -PlanOnly para simular.'
}
$exe = Get-Item -LiteralPath $Executable
if ($exe.PSIsContainer -or $exe.Extension -ine '.exe' -or $exe.BaseName -match 'install|setup|unins') {
    throw 'Indique el ejecutable del juego, no un instalador, acceso directo ni directorio.'
}
$hash = (Get-FileHash -LiteralPath $exe.FullName -Algorithm SHA256).Hash
if ($hash -ine $ExpectedExeSha256) { throw 'El SHA-256 del ejecutable no coincide.' }
$cpu = @(Get-CimInstance Win32_Processor)
$os = Get-CimInstance Win32_OperatingSystem
$gpu = @(Get-CimInstance Win32_VideoController)
$machine = Get-CimInstance Win32_ComputerSystem
if ($cpu.Count -ne 1 -or $cpu[0].Name -notmatch 'i7-1165G7' -or $cpu[0].NumberOfCores -ne 4 -or
    $cpu[0].NumberOfLogicalProcessors -ne 8 -or $os.Version -ne '10.0.26200' -or
    [math]::Round($os.TotalVisibleMemorySize / 1MB, 2) -ne 11.65 -or
    @($gpu | Where-Object Name -Match 'Intel.*Iris.*Xe').Count -lt 1 -or
    "$($machine.Manufacturer) $($machine.Model)" -match 'virtual|vmware|qemu|kvm|hyper-v|xen') {
    throw 'El equipo no coincide con el objetivo aprobado o parece virtual.'
}
function Assert-Exclusive {
    $conflicts = @(Get-Process -Name 'Godot*','msbuild',$exe.BaseName -ErrorAction SilentlyContinue)
    if ($conflicts.Count -ne 0) { throw "Procesos incompatibles: $($conflicts.ProcessName -join ', ')." }
}
function Get-LoadSample {
    $c = Get-CimInstance Win32_Processor
    $o = Get-CimInstance Win32_OperatingSystem
    [pscustomobject]@{ Utc = [datetime]::UtcNow.ToString('o'); CpuLoad = $c.LoadPercentage; FreeRamKiB = $o.FreePhysicalMemory }
}
$dir = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
if (Test-Path -LiteralPath $dir) { throw 'El destino debe ser inexistente para no mezclar corridas.' }
$mutex = [Threading.Mutex]::new($false, 'Global\ORBITAL-C20-FPS')
$locked = $false
try {
    try { $locked = $mutex.WaitOne(0) } catch [Threading.AbandonedMutexException] { $locked = $true }
    if (!$locked) { throw 'Otra campaña C20 está activa.' }
    Assert-Exclusive
    $null = New-Item -ItemType Directory -Path $dir
    $plan = @(Get-Plan $dir)
    $plan | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $dir 'plan.json') -Encoding utf8
    $startLoad = Get-LoadSample
    [pscustomobject]@{
        Candidate = $candidate; Exe = $exe.FullName; ExeSha256 = $hash; Cpu = $cpu[0].Name
        Cores = $cpu[0].NumberOfCores; Logical = $cpu[0].NumberOfLogicalProcessors; OS = $os.Version
        VisibleRamKiB = $os.TotalVisibleMemorySize; Gpu = @($gpu | Select-Object Name, DriverVersion)
        ConditionsDeclaredByOperator = $true; StartLoad = $startLoad
    } | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $dir 'entorno.json') -Encoding utf8
    $rows = foreach ($run in $plan) {
        Assert-Exclusive
        $before = Get-LoadSample
        $result = $null
        $cause = ''
        $exit = $null
        $profile = Join-Path $dir "$($run.Id)-perfil"
        $null = New-Item -Type Directory -Path $profile
        $psi = [Diagnostics.ProcessStartInfo]::new($exe.FullName)
        $psi.WorkingDirectory = $exe.DirectoryName
        $psi.UseShellExecute = $false
        $psi.Environment['APPDATA'] = $profile
        $psi.Environment['LOCALAPPDATA'] = $profile
        $psi.Environment['GODOT_SILENCE_ROOT_WARNING'] = '0'
        foreach ($arg in $run.Arguments) { $psi.ArgumentList.Add($arg) }
        $process = [Diagnostics.Process]::new()
        $process.StartInfo = $psi
        try {
            if (!$process.Start()) { throw 'No arrancó el ejecutable.' }
            if (!$process.WaitForExit(90000)) {
                $process.Kill($true)
                if (!$process.WaitForExit(10000)) { throw 'Proceso propio sin terminar tras timeout.' }
                throw 'Timeout ejecutando la corrida; se conserva como no medida.'
            }
            $exit = $process.ExitCode
            if ($exit -ne 0) { throw "Código de salida $exit; revisar el log." }
            $lines = @(Get-Content -LiteralPath $run.Log)
            if (!($lines -match '^OpenGL API .*Compatibility.*Using Device:.*Intel.*Iris.*Xe')) {
                throw 'El log no acredita OpenGL Compatibility sobre Intel Iris Xe.'
            }
            $result = Read-FpsResult $lines $run.Scenario
        } catch { $cause = $_.Exception.Message } finally { $process.Dispose() }
        Assert-Exclusive
        $after = Get-LoadSample
        $row = [pscustomobject]@{
            Scenario = $run.Scenario; Repetition = $run.Repetition; Warmup = $run.Warmup
            Exit = $exit; Status = if ($null -eq $result) { 'NO_MEDIDO' } else { $result.Threshold }
            Mean = if ($null -ne $result) { $result.Mean }; Minimum = if ($null -ne $result) { $result.Minimum }
            P99 = if ($null -ne $result) { $result.P99 }; Frames = if ($null -ne $result) { $result.Frames }
            Seconds = if ($null -ne $result) { $result.Seconds }
            FleetStart = if ($null -ne $result) { $result.FleetStart }; FleetEnd = if ($null -ne $result) { $result.FleetEnd }
            CpuBefore = $before.CpuLoad; CpuAfter = $after.CpuLoad; FreeRamBeforeKiB = $before.FreeRamKiB
            FreeRamAfterKiB = $after.FreeRamKiB; UtcBefore = $before.Utc; UtcAfter = $after.Utc
            Log = $run.Log; Cause = $cause
        }
        $row | Export-Csv -LiteralPath (Join-Path $dir 'corridas.csv') -Encoding utf8 -NoTypeInformation -Append
        $row
    }
    $endLoad = Get-LoadSample
    $summary = foreach ($s in $scenarios) {
        $scenarioRows = @($rows | Where-Object Scenario -eq $s)
        $measured = @($scenarioRows | Where-Object { !$_.Warmup })
        $scores = @($measured | Where-Object { $null -ne $_.Mean } | ForEach-Object Mean | Sort-Object)
        $verdict = if (@($measured | Where-Object Status -eq 'NO_ALCANZA').Count) { 'NO_ALCANZA' }
        elseif ($measured.Count -ne 5 -or $scores.Count -ne 5 -or $scenarioRows[0].Status -eq 'NO_MEDIDO') { 'NO_MEDIDO' }
        elseif (@($measured | Where-Object Status -ne 'CUMPLE').Count) { 'UMBRAL_INDETERMINADO' }
        elseif ($s -eq 'warp') { 'EXPLORATORIO_ESTADO_WARP_NO_ACREDITADO' }
        else { 'POSIBLE_CUMPLE_REQUIERE_REVISION' }
        [pscustomobject]@{
            Scenario = $s; Primary = ($s -eq 'vuelo'); Verdict = $verdict; Measured = $scores.Count
            Median = if ($scores.Count -eq 5) { $scores[2] }; Min = if ($scores.Count -eq 5) { $scores[0] }
            Max = if ($scores.Count -eq 5) { $scores[-1] }; Range = if ($scores.Count -eq 5) { $scores[-1] - $scores[0] }
        }
    }
    [pscustomobject]@{ ReviewRequired = $true; StartLoad = $startLoad; EndLoad = $endLoad; Results = @($summary) } |
        ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $dir 'resumen.json') -Encoding utf8
    $summary
} finally {
    if ($locked) { $mutex.ReleaseMutex() }
    $mutex.Dispose()
}
