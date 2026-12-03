#Requires -Version 7.2
param([Parameter(Mandatory)][string]$SourceRoot,[Parameter(Mandatory)][string]$Godot,[Parameter(Mandatory)][string]$Evidence)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$sha = '348f4a25ff64b74d3b7df3c756c743e5467cc89f'
$source = (Resolve-Path -LiteralPath $SourceRoot).Path
$engine = (Resolve-Path -LiteralPath $Godot).Path
$evidence = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Evidence)
if (Test-Path -LiteralPath $evidence) { throw 'Usar destino nuevo.' }
$found = git -C $source rev-parse HEAD
if ($LASTEXITCODE -ne 0 -or $found -cne $sha) { throw 'SHA incorrecto.' }
$dirty = git -C $source status --porcelain --untracked-files=all
if ($LASTEXITCODE -ne 0 -or $dirty) { throw 'Checkout no limpio.' }
$null = New-Item -ItemType Directory -Path $evidence
$scratch = Join-Path ([IO.Path]::GetTempPath()) "orbital-ui61-$([guid]::NewGuid().ToString('N'))"
$shipping = Join-Path $scratch 'exact'
$probe = Join-Path $scratch 'viewport-probe'
$null = New-Item -ItemType Directory -Path $shipping,$probe
$exeName = 'OrbitalRocketSimulator.exe'
$pckName = 'OrbitalRocketSimulator.pck'
$exe = Join-Path $shipping $exeName
$nativePck = Join-Path $shipping $pckName
$probePck = Join-Path $probe $pckName
$probeExe = Join-Path $probe $exeName
$game = Join-Path $source 'game'
$project = Join-Path $game 'project.godot'
$projectBytes = [IO.File]::ReadAllBytes($project)
$projectText = [Text.Encoding]::UTF8.GetString($projectBytes)
$measurements = [Collections.Generic.List[object]]::new()

Add-Type -AssemblyName System.Windows.Forms
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class Ui61Window {
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int L,T,R,B; }
    [StructLayout(LayoutKind.Sequential)] public struct Point { public int X,Y; }
    [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr hwnd, out Rect box);
    [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr hwnd, ref Point point);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
}
'@

function Invoke-Isolated([string]$File,[string[]]$Arguments,[string]$Tag) {
    $profile = Join-Path $scratch "profile-$Tag"
    $null = New-Item -ItemType Directory -Path $profile
    $info = [Diagnostics.ProcessStartInfo]::new($File)
    $info.WorkingDirectory = Split-Path -Parent $File
    $info.UseShellExecute = $false
    $info.Environment['APPDATA'] = $profile
    $info.Environment['LOCALAPPDATA'] = $profile
    foreach ($arg in $Arguments) { $info.ArgumentList.Add($arg) }
    $process = [Diagnostics.Process]::new()
    $process.StartInfo = $info
    if (!$process.Start()) { $process.Dispose(); throw "No arrancó $Tag." }
    $process
}
function Stop-Isolated($Process) {
    try {
        if (!$Process.HasExited) { $Process.Kill($true); $null = $Process.WaitForExit(6000) }
    } finally { $Process.Dispose() }
}
function Capture-ShippingClient([int]$Width,[int]$Height) {
    $size = '{0}x{1}' -f $Width,$Height
    $name = "shipping-menu-$size"
    $log = Join-Path $evidence "$name.log"
    $p = Invoke-Isolated $exe @('--windowed','--resolution',$size,'--position','0,0','--audio-driver','Dummy','--log-file',$log) $name
    $previous = [IntPtr]::Zero
    try {
        $h = [IntPtr]::Zero
        for ($i=0; $i -lt 40 -and $h -eq [IntPtr]::Zero -and !$p.HasExited; $i++) {
            Start-Sleep -Milliseconds 250
            $p.Refresh()
            $h = $p.MainWindowHandle
        }
        if ($h -eq [IntPtr]::Zero -or $p.HasExited) { return @{name=$name;status='NO_MEDIDO';reason='sin ventana propia'} }
        Start-Sleep -Milliseconds 900
        $previous = [Ui61Window]::SetThreadDpiAwarenessContext([IntPtr](-4))
        if ($previous -eq [IntPtr]::Zero) { return @{name=$name;status='NO_MEDIDO';reason='sin DPI por monitor'} }
        $desktop = [Windows.Forms.Screen]::FromHandle($h)
        $area = $desktop.Bounds
        $work = $desktop.WorkingArea
        $client = [Ui61Window+Rect]::new()
        $origin = [Ui61Window+Point]::new()
        if (![Ui61Window]::GetClientRect($h,[ref]$client) -or ![Ui61Window]::ClientToScreen($h,[ref]$origin)) {
            return @{name=$name;status='NO_MEDIDO';reason='cliente no consultable'}
        }
        $foreground = [Ui61Window]::GetForegroundWindow() -eq $h
        $row = @{
            name=$name;status='NO_MEDIDO';captureMethod='whole Win32 client pixels'
            requested=$size;client="$($client.R)x$($client.B)"
            origin="$($origin.X),$($origin.Y)";desktop="$($area.Width)x$($area.Height)";workArea="$($work.Width)x$($work.Height)"
            foreground=$foreground;reason='cliente no exacto, entero y en primer plano'
        }
        if (!$foreground -or $client.R -ne $Width -or $client.B -ne $Height -or
            $origin.X -lt $work.Left -or $origin.Y -lt $work.Top -or
            $origin.X + $Width -gt $work.Right -or $origin.Y + $Height -gt $work.Bottom) { return $row }
        $bitmap = [Drawing.Bitmap]::new($Width,$Height)
        $graphics = [Drawing.Graphics]::FromImage($bitmap)
        try {
            $graphics.CopyFromScreen($origin.X,$origin.Y,0,0,$bitmap.Size)
            if ([Ui61Window]::GetForegroundWindow() -ne $h) { $row.reason='perdió primer plano'; return $row }
            $palette = [Collections.Generic.HashSet[int]]::new()
            for ($x=10;$x -lt $Width;$x+=25) { for ($y=10;$y -lt $Height;$y+=25) {
                $null = $palette.Add($bitmap.GetPixel($x,$y).ToArgb())
            } }
            if ($palette.Count -lt 12) { $row.reason='imagen uniforme'; return $row }
            $file = Join-Path $evidence "$name.png"
            $bitmap.Save($file,[Drawing.Imaging.ImageFormat]::Png)
            $row.status='CAPTURA'; $row.reason='cliente Win32 completo'; $row.sha256=(Get-FileHash -LiteralPath $file).Hash
            return $row
        } finally { $graphics.Dispose(); $bitmap.Dispose() }
    } finally {
        if ($previous -ne [IntPtr]::Zero) { $null = [Ui61Window]::SetThreadDpiAwarenessContext($previous) }
        Stop-Isolated $p
    }
}
function Require-Okay([string]$Step) { if ($LASTEXITCODE -ne 0) { throw "$Step falló con código $LASTEXITCODE." } }

Push-Location -LiteralPath $source
try {
    $sdk = & dotnet --version
    if ($LASTEXITCODE -ne 0 -or $sdk -cne '11.0.100') { throw 'SDK inesperado.' }
    $version = & $engine --version
    if ($LASTEXITCODE -ne 0 -or $version -cnotmatch '^4\.7\.2\.stable\.mono\.official\.ed1daf0bf(?:\s|$)') { throw 'Godot inesperado.' }
    dotnet build game/Ors.Game.csproj -c Release --nologo
    Require-Okay 'Compilación'
    & $engine --headless --path game --editor --import
    Require-Okay 'Importación exacta'
    & $engine --headless --path game --export-release 'Windows Desktop' $exe
    Require-Okay 'Exportación exacta'
    $exeSha = (Get-FileHash -LiteralPath $exe).Hash
    $pckSha = (Get-FileHash -LiteralPath $nativePck).Hash
    $managed = @(Get-ChildItem -LiteralPath $shipping -File -Recurse -Filter 'Ors.Game.dll')
    if ($managed.Count -ne 1) { throw 'No hay una DLL de juego única para comprobar.' }
    foreach ($size in @('1280x720','1920x1080')) {
        $width,$height = $size.Split('x')
        $attempt = Capture-ShippingClient $width $height
        $measurements.Add($attempt)
        Write-Host ('UI61 WIN32 ' + ($attempt | ConvertTo-Json -Compress))
    }
    $measurements | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $evidence 'shipping-window-attempts.json') -Encoding utf8

    Get-ChildItem -LiteralPath $shipping -Force | Where-Object Name -ne $pckName | Copy-Item -Destination $probe -Recurse
    $probeGame = Join-Path $game '_ui61_probe'
    if (Test-Path -LiteralPath $probeGame) { throw 'Ruta de sonda no exclusiva.' }
    $null = New-Item -ItemType Directory -Path $probeGame
    $hook = 'run/main_scene="res://Scenes/Menu.tscn"'
    if ([regex]::Matches($projectText,[regex]::Escape($hook)).Count -ne 1) { throw 'No se encontró el arranque exacto.' }
    try {
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ui61-viewport-probe.gd'),(Join-Path $PSScriptRoot 'ui61-viewport-probe.tscn') -Destination $probeGame
        [IO.File]::WriteAllText($project,$projectText.Replace($hook,'run/main_scene="res://_ui61_probe/ui61-viewport-probe.tscn"'),[Text.UTF8Encoding]::new($false))
        & $engine --headless --path game --editor --import
        Require-Okay 'Importación de sonda'
        & $engine --headless --path game --export-pack 'Windows Desktop' $probePck
        Require-Okay 'Exportación de PCK de prueba'
    } finally {
        [IO.File]::WriteAllBytes($project,$projectBytes)
        Remove-Item -LiteralPath $probeGame -Recurse -Force
    }
    $probePckSha = (Get-FileHash -LiteralPath $probePck).Hash
    if ((Get-FileHash -LiteralPath $probeExe).Hash -cne $exeSha -or $probePckSha -ceq $pckSha) {
        throw 'El EXE probe debe ser byte-idéntico y el PCK probe debe ser distinto.'
    }
    foreach ($original in (Get-ChildItem -LiteralPath $shipping -File -Recurse -Force | Where-Object FullName -ne $nativePck)) {
        $relative = [IO.Path]::GetRelativePath($shipping,$original.FullName)
        if ((Get-FileHash -LiteralPath (Join-Path $probe $relative)).Hash -cne (Get-FileHash -LiteralPath $original.FullName).Hash) { throw "Cambió una dependencia: $relative" }
    }
    [pscustomobject]@{
        sourceSha=$sha;sdk=$sdk;godot=$version;exeSha256=$exeSha;gameDllSha256=(Get-FileHash -LiteralPath $managed[0].FullName).Hash
        exactPckSha256=$pckSha;probePckSha256=$probePckSha;probeChanges='only bootstrap and test harness'
        sameExeAndRuntime=$true;physicalDisplay=$false;fpsMeasured=$false
    } | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $evidence 'provenance.json') -Encoding utf8
    $failures = [Collections.Generic.List[string]]::new()
    foreach ($size in @('1280x720','1920x1080')) {
        $width,$height = $size.Split('x')
        foreach ($kind in @('menu','editor','hud')) {
            $name = "probe-$kind-$size"
            $output = Join-Path $evidence $name
            $log = $output + '.log'
            try {
                $p = Invoke-Isolated $probeExe @('--windowed','--resolution','320x200','--audio-driver','Dummy','--log-file',$log,'--',$kind,$width,$height,$output) $name
                try {
                    if (!$p.WaitForExit(45000)) { throw 'tiempo agotado' }
                    if ($p.ExitCode -ne 0) { throw "salida $($p.ExitCode)" }
                } finally { Stop-Isolated $p }
                $logText = Get-Content -LiteralPath $log -Raw
                if ($logText -notmatch "(?m)^UI61 RENDER_OK $kind $size " -or
                    $logText -match '(?im)^\s*(ERROR:|SCRIPT ERROR:)') { throw 'renderer o escena falló' }
                $data = Get-Content -LiteralPath ($output + '.json') -Raw | ConvertFrom-Json
                $image = [Drawing.Image]::FromFile($output + '.png')
                try {
                    if ($image.Width -ne $width -or $image.Height -ne $height -or $data.width -ne $width -or
                        $data.height -ne $height -or !$data.native_texture -or $data.display -eq 'headless') { throw 'PNG y viewport no acreditados' }
                } finally { $image.Dispose() }
                $summary = @{name=$name;status='RENDER_OK';display=$data.display;sha256=(Get-FileHash -LiteralPath ($output + '.png')).Hash
                    possibleClipping=@($data.possible_clipping).Count;notice=$data.notice}
                $measurements.Add($summary)
                Write-Host ('UI61 TEXTURE ' + ($summary | ConvertTo-Json -Depth 5 -Compress))
            } catch {
                $failures.Add(('{0}: {1}' -f $name,$_.Exception.Message))
                Remove-Item -LiteralPath ($output + '.png') -ErrorAction SilentlyContinue
                $measurements.Add(@{name=$name;status='NO_MEDIDO';reason=$_.Exception.Message})
            }
        }
    }
    $measurements | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $evidence 'results.json') -Encoding utf8
    if ($failures.Count) { throw ($failures -join [Environment]::NewLine) }
} finally {
    Pop-Location
    Remove-Item -LiteralPath $scratch -Recurse -Force
}
