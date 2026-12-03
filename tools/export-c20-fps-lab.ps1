#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$SourceRoot,
    [Parameter(Mandatory)][string]$GodotConsole,
    [Parameter(Mandatory)][string]$Package,
    [Parameter(Mandatory)][string]$Evidence
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if (!$IsWindows) { throw 'El ensayo requiere Windows x64.' }

$source = (Resolve-Path -LiteralPath $SourceRoot).Path
$godot = (Resolve-Path -LiteralPath $GodotConsole).Path
$packagePath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Package)
$evidencePath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Evidence)
$sep = [IO.Path]::DirectorySeparatorChar
if ($packagePath.TrimEnd($sep) -ieq $evidencePath.TrimEnd($sep) -or
    $packagePath.StartsWith($evidencePath.TrimEnd($sep) + $sep, [StringComparison]::OrdinalIgnoreCase) -or
    $evidencePath.StartsWith($packagePath.TrimEnd($sep) + $sep, [StringComparison]::OrdinalIgnoreCase) -or
    (Test-Path -LiteralPath $packagePath) -or (Test-Path -LiteralPath $evidencePath)) {
    throw 'Package y Evidence deben ser dos destinos nuevos, independientes y sin anidamiento.'
}
$sourceSha = '480ad0a28dc92dc3083f7b58134e646dd9d3fc93'
$observedSha = git -C $source rev-parse HEAD
if ($LASTEXITCODE -ne 0 -or $observedSha -cne $sourceSha) { throw 'No corresponde al SHA fijado de #53.' }
$dirty = git -C $source status --porcelain --untracked-files=all
if ($LASTEXITCODE -ne 0 -or $dirty) { throw 'Usar un checkout limpio y nuevo de #53.' }
if (Test-Path -LiteralPath (Join-Path $source 'game/.godot')) { throw 'No reutilizar el caché de importaciones.' }

$expectedGodot = '4.7.2.stable.mono.official.ed1daf0bf'
$version = (& $godot --version) -join ' '
if ($LASTEXITCODE -ne 0 -or $version -notmatch ('^' + [regex]::Escape($expectedGodot) + '(?:\s|$)')) {
    throw "Versión inesperada de Godot: $version."
}
$null = New-Item -ItemType Directory -Path $packagePath, $evidencePath
$profiles = Join-Path ([IO.Path]::GetTempPath()) "orbital-lab-profiles-$([guid]::NewGuid().ToString('N'))"
$null = New-Item -ItemType Directory -Path $profiles
$exe = Join-Path $packagePath 'OrbitalRocketSimulator.exe'

function Get-PackageInventory {
    Get-ChildItem -LiteralPath $packagePath -Recurse -File -Force |
        Sort-Object FullName | ForEach-Object {
            [pscustomobject]@{
                path = [IO.Path]::GetRelativePath($packagePath, $_.FullName).Replace('\','/')
                size = $_.Length
                sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
            }
        }
}

function Invoke-LabSmoke([string]$Name, [string[]]$Arguments, [string[]]$UserArguments, [int]$ExpectedExit, [bool]$ExpectFpsDispatch) {
    $profile = Join-Path $profiles $Name
    $log = Join-Path $evidencePath "$Name.log"
    $null = New-Item -ItemType Directory -Path $profile
    $psi = [Diagnostics.ProcessStartInfo]::new($exe)
    $psi.WorkingDirectory = $packagePath
    $psi.UseShellExecute = $false
    $psi.Environment['APPDATA'] = $profile
    $psi.Environment['LOCALAPPDATA'] = $profile
    foreach ($arg in (@($Arguments) + @('--log-file',$log,'--') + @($UserArguments))) {
        $psi.ArgumentList.Add($arg)
    }
    $process = [Diagnostics.Process]::new()
    $process.StartInfo = $psi
    $started = $false
    try {
        $started = $process.Start()
        if (!$started) { throw "No arrancó $Name." }
        if (!$process.WaitForExit(45000)) { throw "Timeout en $Name." }
        if ($process.ExitCode -ne $ExpectedExit) { throw "$Name terminó con $($process.ExitCode); se esperaba $ExpectedExit." }
    } finally {
        try {
            if ($started -and !$process.HasExited) { $process.Kill($true); $null = $process.WaitForExit(5000) }
        } finally { $process.Dispose() }
    }

    $lines = @(Get-Content -LiteralPath $log)
    if (!($lines -cmatch ('^Godot Engine v' + [regex]::Escape($expectedGodot) + '(?:\s|$)'))) {
        throw "$Name no acredita el motor nativo fijado."
    }
    if ($lines -match '^ERROR:|ObjectDB instances were leaked|SELFTEST ERR') { throw "$Name produjo errores; revisar el log." }
    $fps = @($lines | Where-Object { $_ -match '^FPSTEST(?:\s|$)' })
    if ($ExpectFpsDispatch) {
        if ($fps.Count -ne 1 -or $fps[0] -cnotmatch '^FPSTEST NO_MEDIDO escenario=warp motivo="sin ventana: DisplayServer=headless" ' -or
            $fps[0] -notmatch '\bcuadros=0\b' -or $fps[0] -match 'fps_medios=|warp_version=') {
            throw "$Name no acredita despacho headless seguro."
        }
    } elseif ($fps.Count) {
        throw "$Name habilitó FPS sin la opción principal."
    }
    [pscustomobject]@{ test = $Name; exit = $ExpectedExit; fpsDispatch = $ExpectFpsDispatch; physicalMeasurement = $false }
}

Push-Location -LiteralPath $source
try {
    $sdk = (& dotnet --version) -join ' '
    if ($LASTEXITCODE -ne 0 -or $sdk -cne '11.0.100') { throw "SDK inesperado: $sdk." }
    dotnet build game/Ors.Game.csproj -c Release --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación Release.' }
    & $godot --headless --path game --editor --import
    if ($LASTEXITCODE -ne 0) { throw 'Falló la importación.' }
    & $godot --headless --path game --export-release 'Windows Desktop' $exe
    if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $exe -PathType Leaf)) { throw 'Export incompleto.' }

    $runtimeFile = @(Get-ChildItem -LiteralPath $packagePath -Recurse -File -Filter 'Ors.Game.runtimeconfig.json')
    $core = @(Get-ChildItem -LiteralPath $packagePath -Recurse -File -Filter 'coreclr.dll')
    if ($runtimeFile.Count -ne 1 -or $core.Count -ne 1 -or $core[0].VersionInfo.ProductMajorPart -ne 11) {
        throw 'El export no contiene un runtime self-contained único de .NET 11.'
    }
    $opts = (Get-Content -LiteralPath $runtimeFile[0].FullName -Raw | ConvertFrom-Json).runtimeOptions
    $framework = @($opts.includedFrameworks | Where-Object { $_.name -eq 'Microsoft.NETCore.App' })
    if ($opts.tfm -cne 'net11.0' -or $framework.Count -ne 1 -or $framework[0].version -notmatch '^11\.0\.\d+$') {
        throw 'El runtime integrado no es .NET 11 estable.'
    }

    $before = @(Get-PackageInventory)
    $checks = @(
        Invoke-LabSmoke 'normal' @('--headless','--quit-after','60') @() 0 $false
        Invoke-LabSmoke 'opcion-huerfana' @('--headless','--quit-after','60') @('--fps-warp-witness') 0 $false
        Invoke-LabSmoke 'despacho-control' @('--headless') @('--fps-instrument','--fps-escenario=warp','--fps-ventana-s=10') 2 $true
        Invoke-LabSmoke 'despacho-testigo' @('--headless') @('--fps-instrument','--fps-escenario=warp','--fps-ventana-s=10','--fps-warp-witness') 2 $true
    )
    $after = @(Get-PackageInventory)
    if (($before | ConvertTo-Json -Depth 4 -Compress) -cne ($after | ConvertTo-Json -Depth 4 -Compress)) {
        throw 'El directorio exportado cambió tras el ensayo.'
    }

    [pscustomobject]@{
        schema = 1; purpose = 'ORBITAL-FPS-WARP-LAB-ONLY'; sourceSha = $sourceSha
        notPr32 = $true; productionRelease = $false; physicalMeasurement = $false
        sdk = $sdk; nativeGodot = $expectedGodot; runtime = $framework[0].version
        templateCheck = 'native header of exported executable'; preset = 'Windows Desktop'
        exe = 'OrbitalRocketSimulator.exe'; fileCount = $after.Count; files = $after; smoke = $checks
    } | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $evidencePath 'lab-export-manifest.json') -Encoding utf8
    "ORBITAL LAB: paquete verificado de $($after.Count) archivos; 4 smokes; NO_MEDIDO físico."
} finally {
    Pop-Location
    Remove-Item -LiteralPath $profiles -Force -Recurse
}
