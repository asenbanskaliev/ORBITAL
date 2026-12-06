[CmdletBinding(DefaultParameterSetName='Measure')]
param(
    [Parameter(Mandatory, ParameterSetName='Measure')][string]$RepositoryPath,
    [Parameter(Mandatory, ParameterSetName='Measure')][string]$EvidencePath,
    [Parameter(ParameterSetName='Measure')][switch]$AllowRestore,
    [Parameter(Mandatory, ParameterSetName='SelfTest')][switch]$CheckImplementation
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$baseline = '360097dce289d88679de4680df778fe7e7b8f0a7'
$expectedCases = 1631
$measuredBlocks = 6

function Get-Summary([object[]]$Rows,[int]$Blocks) {
    $pairs = @(
        foreach ($block in 1..$Blocks) {
            $xs = @($Rows | Where-Object { $_.Block -eq $block -and $_.Label -ceq 'x' })
            $ys = @($Rows | Where-Object { $_.Block -eq $block -and $_.Label -ceq 'y' })
            if ($xs.Count -ne 1 -or $ys.Count -ne 1 -or $xs[0].WallMs -le 0 -or $ys[0].WallMs -le 0) {
                throw "Par inválido: $block"
            }
            $x = [double]$xs[0].WallMs
            $y = [double]$ys[0].WallMs
            [pscustomobject]@{
                Block = $block
                XMs = $x
                YMs = $y
                AbsoluteDifferencePct = 200.0 * [math]::Abs($x - $y) / ($x + $y)
            }
        }
    )
    $sorted = @($pairs.AbsoluteDifferencePct | Sort-Object)
    $middle = [int][math]::Floor($sorted.Count / 2)
    $median = if ($sorted.Count % 2 -eq 1) { $sorted[$middle] } else { ($sorted[$middle - 1] + $sorted[$middle]) / 2 }
    $p95 = $sorted[[int][math]::Ceiling($sorted.Count * 0.95) - 1]
    $outside = @($pairs | Where-Object { $_.AbsoluteDifferencePct -gt 2.0 }).Count
    [pscustomobject]@{
        Pairs = $pairs
        Report = [ordered]@{
            MeasuredPairs = $Blocks; MedianAbsoluteDifferencePct = $median
            P95AbsoluteDifferencePct = $p95; WorstAbsoluteDifferencePct = $sorted[-1]
            AboveTwoPercent = $outside; RepeatableAtTwoPercent = ($outside -eq 0)
        }
    }
}

if ($CheckImplementation) {
    # Comprueba el cálculo del umbral sin ejecutar el juego ni el banco de Windows.
    $sample = @(
        [pscustomobject]@{Block=0;Label='x';WallMs=100}
        [pscustomobject]@{Block=0;Label='y';WallMs=200}
        [pscustomobject]@{Block=1;Label='x';WallMs=99}
        [pscustomobject]@{Block=1;Label='y';WallMs=101}
        [pscustomobject]@{Block=2;Label='x';WallMs=101}
        [pscustomobject]@{Block=2;Label='y';WallMs=101}
    )
    $s = Get-Summary -Rows $sample -Blocks 2
    if (!$s.Report.RepeatableAtTwoPercent -or $s.Report.P95AbsoluteDifferencePct -ne 2.0 -or
        $s.Report.MedianAbsoluteDifferencePct -ne 1.0) { throw 'El cálculo no conserva el umbral exacto o el calentamiento' }
    $sample[3].WallMs = 101.001
    if ((Get-Summary -Rows $sample -Blocks 2).Report.RepeatableAtTwoPercent) { throw 'El umbral no detectó un par por encima del 2 %' }
    $rejected = $false
    try { $null = Get-Summary -Rows $sample[0..4] -Blocks 2 } catch { $rejected = $true }
    if (!$rejected) { throw 'Faltaba un par y no se rechazó' }
    Write-Output 'Cálculo A/A comprobado: calentamiento, 2 % exacto, exceso y par incompleto.'
    return
}

if (!$IsWindows -or !$PSVersionTable.PSVersion.Major -or $PSVersionTable.PSVersion.Major -lt 7) {
    throw 'La medición exige PowerShell 7 en Windows.'
}

$root = (Resolve-Path -LiteralPath $RepositoryPath).ProviderPath
$evidence = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($EvidencePath)
$rootPrefix = $root.TrimEnd('\','/') + [IO.Path]::DirectorySeparatorChar
if ($evidence -eq $root -or $evidence.StartsWith($rootPrefix,[StringComparison]::OrdinalIgnoreCase) -or (Test-Path -LiteralPath $evidence)) {
    throw 'La carpeta de evidencia debe ser nueva y quedar fuera del repositorio.'
}
$project = 'tests/Ors.Core.Tests/Ors.Core.Tests.csproj'
$assembly = 'tests/Ors.Core.Tests/bin/Release/net8.0'
$bins = @('Ors.Core.Tests.dll','Ors.Core.dll','Ors.Core.Tests.runtimeconfig.json','Ors.Core.Tests.deps.json')
$git = (Get-Command git -CommandType Application).Source
$dotnet = (Get-Command dotnet -CommandType Application).Source

function Assert-Repository {
    $head = & $git rev-parse --verify HEAD
    if ($LASTEXITCODE -ne 0 -or $head -cne $baseline) { throw "Se exige la línea base exacta: $baseline" }
    $repo = & $git rev-parse --show-toplevel
    if ($LASTEXITCODE -ne 0 -or [IO.Path]::GetFullPath($repo) -ne $root) { throw 'Indica la raíz de la copia.' }
    $dirty = @(& $git status --porcelain --untracked-files=normal)
    if ($LASTEXITCODE -ne 0 -or $dirty.Count -ne 0) { throw 'Usa una copia limpia, sin archivos sin seguimiento.' }
}

function Get-Signature {
    foreach ($name in $bins) {
        $hash = (Get-FileHash -LiteralPath (Join-Path $assembly $name) -Algorithm SHA256).Hash
        "$name $hash"
    }
}

Push-Location -LiteralPath $root
try {
    Assert-Repository
    $null = New-Item -ItemType Directory -Path $evidence
    $buildArgs = @('build','Ors.slnx','-c','Release','--nologo')
    if (!$AllowRestore) { $buildArgs += '--no-restore' }
    & $dotnet @buildArgs
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación. Sin -AllowRestore, restaura previamente.' }
    Assert-Repository
    $signature = @(Get-Signature)
    $signature | Set-Content -LiteralPath (Join-Path $evidence 'sha256.txt') -Encoding utf8
    $sdk = & $dotnet --version
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo identificar el SDK' }
    [ordered]@{ Commit=$baseline; SDK=$sdk; OS=[Environment]::OSVersion.VersionString;
        LogicalProcessors=[Environment]::ProcessorCount; Architecture=[Runtime.InteropServices.RuntimeInformation]::OSArchitecture.ToString();
        UTC=[DateTime]::UtcNow.ToString('o')
    } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $evidence 'environment.json') -Encoding utf8

    $rows = [Collections.Generic.List[object]]::new()
    for ($block = 0; $block -le $measuredBlocks; $block++) {
        $order = if ($block % 2 -eq 1) { @('y','x') } else { @('x','y') }
        foreach ($label in $order) {
            $trx = "$block-$label.trx"
            $clock = [Diagnostics.Stopwatch]::StartNew()
            & $dotnet test $project -c Release --no-build --no-restore --nologo --results-directory $evidence --logger "trx;LogFileName=$trx"
            $code = $LASTEXITCODE
            $clock.Stop()
            if ($code -ne 0) { throw "Falló la suite: $block $label, código $code" }
            [xml]$result = Get-Content -LiteralPath (Join-Path $evidence $trx) -Raw
            $counts = $result.TestRun.ResultSummary.Counters
            if ([int]$counts.total -ne $expectedCases -or [int]$counts.passed -ne $expectedCases -or
                [int]$counts.failed -ne 0 -or [int]$counts.notExecuted -ne 0) { throw "Recuento inesperado: $block $label" }
            $r3 = @($result.TestRun.Results.UnitTestResult | Where-Object { $_.testName -like '*R3_VeinteRondasDeDosEscritoresEnLaMismaRuta*' })
            if ($r3.Count -ne 1) { throw 'Falta la medida única del guardado concurrente R3.' }
            $rows.Add([pscustomobject]@{
                Block=$block; Label=$label; WallMs=$clock.Elapsed.TotalMilliseconds
                ConcurrentSaveMs=[TimeSpan]::Parse($r3[0].duration,[Globalization.CultureInfo]::InvariantCulture).TotalMilliseconds
                Total=[int]$counts.total; Passed=[int]$counts.passed; Skipped=[int]$counts.notExecuted; Commit=$baseline
            })
            $rows | Export-Csv -LiteralPath (Join-Path $evidence 'repeatability.csv') -NoTypeInformation -Encoding utf8
        }
    }
    Assert-Repository
    if (Compare-Object -ReferenceObject $signature -DifferenceObject @(Get-Signature)) { throw 'Cambió la firma de los binarios durante la medición.' }
    $summary = Get-Summary -Rows @($rows.ToArray()) -Blocks $measuredBlocks
    $summary.Pairs | Export-Csv -LiteralPath (Join-Path $evidence 'pairs.csv') -NoTypeInformation -Encoding utf8
    $summary.Report | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $evidence 'summary.json') -Encoding utf8
    $summary.Report | ConvertTo-Json
    if (!$summary.Report.RepeatableAtTwoPercent) { exit 2 }
} finally {
    Pop-Location
}
