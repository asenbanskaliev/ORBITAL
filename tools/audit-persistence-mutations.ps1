# Ejecutar únicamente en un árbol de pruebas limpio. Cada mutación se restaura
# en finally y sólo se acepta un fallo de la prueba, nunca uno de compilación.
param([string]$Salida = "evidencia-mutaciones-persistencia")
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
Set-Location (Join-Path $PSScriptRoot '..')
$root = (Get-Location).Path
$project = Join-Path $root 'tests/Ors.Core.Tests/Ors.Core.Tests.csproj'
$out = (New-Item -ItemType Directory -Force -Path $Salida).FullName
$cases = @(
    @{Id='futuro'; File='src/Ors.Core/Persistence/PlayerFile.cs'; Before='PreserveFutureVersion(target + BackupSuffix, target, version);'; After='/* omitir archivo futuro */'; Test='RespaldoFuturoYaExistente_NoSePierdeAlRotar'},
    @{Id='temporal'; File='src/Ors.Core/Persistence/PlayerFile.cs'; Before='longitud, no puede llegar a la ruta viva ni al respaldo.' + [Environment]::NewLine + '                EnsureTempComplete(temp, content);'; After='longitud, no puede llegar a la ruta viva ni al respaldo.'; Test='TemporalConIgualLongitudPeroBytesDistintos_NoSePublica'},
    @{Id='recuperacion'; File='src/Ors.Core/Persistence/ProgressTransaction.cs'; Before='RecoverCore(DirectoryOf(path));'; After='/* omitir recuperación */'; Test='PrimerGuardadoInterrumpido_ApareceTrasConsultarSuExistencia'},
    @{Id='idempotencia'; File='src/Ors.Core/Persistence/ProgressTransaction.cs'; Before='if (!recovering || !string.Equals(existing, content, StringComparison.Ordinal))'; After='if (true)'; Test='VueloYDesafios_SeRecuperanJuntosTrasCadaInterrupcion'},
    @{Id='integridad'; File='src/Ors.Core/Persistence/FlightArchiveStore.cs'; Before='Hash(body.GetRawText())'; After='sha.GetString()'; Test='AlterarUnDatoSinActualizarLaSuma_RechazaLaImportacion'},
    @{Id='intervalo'; File='src/Ors.Core/Persistence/AutoSaveClock.cs'; Before='Reset();' + [Environment]::NewLine + '        return true;'; After='return true;'; Test='Autoguardado_RespetaTiempoRealConfiguracionYNoAcumulaRafagas'}
)

git diff --exit-code -- src/Ors.Core
if ($LASTEXITCODE -ne 0) { throw 'El código de origen no está limpio.' }
dotnet restore $project
if ($LASTEXITCODE -ne 0) { throw 'No se restauraron las dependencias.' }

function Invoke-Test([string]$id, [string]$filter) {
    $dir = (New-Item -ItemType Directory -Force -Path (Join-Path $out $id)).FullName
    $trx = Join-Path $dir 'resultado.trx'
    if (Test-Path -LiteralPath $trx) { Remove-Item -LiteralPath $trx }
    & dotnet test $project --configuration Release --no-restore --nologo --filter $filter --results-directory $dir --logger "trx;LogFileName=resultado.trx" 2>&1 |
        Tee-Object -FilePath (Join-Path $dir 'prueba.log') | Out-Host
    $code = $LASTEXITCODE
    if (!(Test-Path -LiteralPath $trx)) { throw "$id no produjo resultados de pruebas (posible error de compilación)." }
    [xml]$xml = Get-Content -LiteralPath $trx -Raw
    $results = @($xml.SelectNodes("//*[local-name()='UnitTestResult']"))
    if (!$results.Count) { throw "$id no ejecutó ninguna prueba." }
    return @{Code=$code; Results=$results}
}

$filter = ($cases | ForEach-Object {"FullyQualifiedName~$($_.Test)"}) -join '|'
$baseline = Invoke-Test 'base' $filter
if ($baseline.Code -ne 0 -or @($baseline.Results | Where-Object {$_.outcome -ne 'Passed'}).Count -gt 0) {
    throw 'La base sin mutaciones no está verde.'
}
foreach ($case in $cases) {
    if (!@($baseline.Results | Where-Object {$_.testName -like "*$($case.Test)*"}).Count) {
        throw "Falta la prueba base: $($case.Test)"
    }
}

$report = @()
foreach ($case in $cases) {
    $path = Join-Path $root $case.File
    $originalBytes = [IO.File]::ReadAllBytes($path)
    $original = [IO.File]::ReadAllText($path)
    $before = $case.Before.Replace("`r`n", "`n")
    if ($original.Contains("`r`n")) { $before = $before.Replace("`n", "`r`n") }
    if ([regex]::Matches($original, [regex]::Escape($before)).Count -ne 1) {
        throw "La mutación $($case.Id) no identifica exactamente una expresión."
    }
    try {
        [IO.File]::WriteAllText($path, $original.Replace($before, $case.After))
        $result = Invoke-Test $case.Id "FullyQualifiedName~$($case.Test)"
        $failed = @($result.Results | Where-Object {$_.outcome -eq 'Failed' -and $_.testName -like "*$($case.Test)*"})
        if ($result.Code -eq 0 -or !$failed.Count) { throw "La mutación $($case.Id) no fue detectada por su prueba." }
        $report += "DETECTADA $($case.Id): $($failed.Count) fallos esperados de $($case.Test)"
    } finally {
        [IO.File]::WriteAllBytes($path, $originalBytes)
    }
}
git diff --exit-code -- src/Ors.Core
if ($LASTEXITCODE -ne 0) { throw 'No se restauró el código original.' }
$final = Invoke-Test 'restaurada' $filter
if ($final.Code -ne 0 -or @($final.Results | Where-Object {$_.outcome -ne 'Passed'}).Count -gt 0) {
    throw 'La base restaurada no está verde.'
}
$report += "AUDITORIA PERSISTENCIA OK mutaciones=$($cases.Count) base=$($baseline.Results.Count) restaurada=$($final.Results.Count) codigo_restaurado=True"
$report | Tee-Object -FilePath (Join-Path $out 'resultado.txt')
