param([Parameter(Mandatory)][string]$Godot, [string]$Evidence = 'c23-evidence')
$ErrorActionPreference = 'Stop'
$Godot = (Resolve-Path -LiteralPath $Godot).Path
# El wrapper _console.exe no es dueño de la ventana y puede terminar antes que su hijo.
$GodotWindow = $Godot -replace '_console\.exe -LiteralPath (Join-Path $PSScriptRoot '../game')).Path
$Evidence = (New-Item -ItemType Directory -Path $Evidence -Force).FullName
$env:DOTNET_ROLL_FORWARD = 'LatestMajor'

Add-Type -AssemblyName System.Windows.Forms
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class C23Window {
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int L,T,R,B; }
    [StructLayout(LayoutKind.Sequential)] public struct Point { public int X,Y; }
    [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr hwnd, out Rect box);
    [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr hwnd, ref Point point);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
}
'@
function Capture-Client($process, [string]$mode, [string]$name) {
    $h = [IntPtr]::Zero
    for ($i=0; $i -lt 40 -and $h -eq [IntPtr]::Zero; $i++) {
        Start-Sleep -Milliseconds 250
        $process.Refresh()
        if ($process.HasExited) { throw "Escena cerró antes de pintar: $name" }
        $h = $process.MainWindowHandle
    }
    if ($h -eq [IntPtr]::Zero) { throw "Sin ventana de juego: $name" }
    Start-Sleep -Milliseconds 800
    $previous = [C23Window]::SetThreadDpiAwarenessContext([IntPtr](-4))
    if ($previous -eq [IntPtr]::Zero) { throw 'No se obtuvo lectura por monitor DPI v2' }
    try {
        $width,$height = $mode.Split('x') | ForEach-Object { [int]$_ }
        $area = [Windows.Forms.Screen]::FromHandle($h).WorkingArea
        $client = [C23Window+Rect]::new()
        $origin = [C23Window+Point]::new()
        if (![C23Window]::GetClientRect($h, [ref]$client) -or
            ![C23Window]::ClientToScreen($h, [ref]$origin)) { throw "No se pudo confirmar cliente de $name" }
        $geometry = "cliente=$($client.R)x$($client.B) origen=$($origin.X),$($origin.Y) area_util=$($area.Width)x$($area.Height)"
        if ($client.R -ne $width -or $client.B -ne $height -or
            $origin.X -lt $area.Left -or $origin.Y -lt $area.Top -or
            $origin.X + $width -gt $area.Right -or $origin.Y + $height -gt $area.Bottom -or
            [C23Window]::GetForegroundWindow() -ne $h) {
            return "NO_MEDIDO $name $geometry (cliente no exacto/visible/en primer plano)"
        }
        $image = [Drawing.Bitmap]::new($width,$height)
        $pixels = [Drawing.Graphics]::FromImage($image)
        try {
            $pixels.CopyFromScreen($origin.X, $origin.Y, 0, 0, $image.Size)
            # Un escritorio bloqueado puede devolver negro sin error.
            $colors = @(for ($x = 20; $x -lt $width; $x += 25) {
                for ($y = 20; $y -lt $height; $y += 25) { $image.GetPixel($x,$y).ToArgb() }
            })
            if (@($colors | Sort-Object -Unique).Count -lt 2) {
                return "NO_MEDIDO $name $geometry (imagen uniforme)"
            }
            $file = Join-Path $Evidence "$name.png"
            $image.Save($file, [Drawing.Imaging.ImageFormat]::Png)
            return "CAPTURA $name $geometry SHA256=$((Get-FileHash -LiteralPath $file).Hash)"
        } finally { $pixels.Dispose(); $image.Dispose() }
    } finally { [void][C23Window]::SetThreadDpiAwarenessContext($previous) }
}

$cases = @(
    @{ Name='menu'; Scene='Menu'; Flag='--menu-test'; Mark='MENUTEST' },
    @{ Name='hud'; Scene='Main'; Flag='--hud-test'; Mark='HUDTEST' },
    @{ Name='editor'; Scene='Editor'; Flag='--editor-test'; Mark='EDITORTEST' },
    @{ Name='pausa'; Scene='Main'; Flag='--pause-test'; Mark='PAUSATEST' }
)
$originalAppData = $env:APPDATA
$results = [Collections.Generic.List[string]]::new()
try {
    foreach ($mode in @('1280x720','1920x1080')) {
        foreach ($case in $cases) {
            $name = "$($case.Name)-$mode"
            $scratch = (New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) "ors-c23-$([guid]::NewGuid())")).FullName
            $env:APPDATA = $scratch
            $argsGame = @('--audio-driver','Dummy','--path',('"{0}"' -f $game),"res://Scenes/$($case.Scene).tscn",'--resolution',$mode)
            try {
                $out = Join-Path $Evidence "$name.stdout.txt"
                $err = Join-Path $Evidence "$name.stderr.txt"
                $p = Start-Process -FilePath $Godot -PassThru -ArgumentList ($argsGame + @('--',$case.Flag)) -RedirectStandardOutput $out -RedirectStandardError $err
                try {
                    if (!$p.WaitForExit(60000)) { throw "Tiempo agotado: $name" }
                    $p.Refresh()
                    $log = Get-Content -LiteralPath $out -Raw
                    $errors = Get-Content -LiteralPath $err -Raw
                    if ($p.ExitCode -ne 0 -or $log -notmatch ("(?m)^" + $case.Mark + " OK\r?$") -or
                        ($log + [Environment]::NewLine + $errors) -match '(?im)^\s*(ERROR:|SCRIPT ERROR:)|ObjectDB instances were leaked') {
                        throw "Instrumento de escena falló: $name código=$($p.ExitCode). Ver stdout/stderr."
                    }
                    $results.Add("ESCENA_OK $name (lienzo lógico; no verifica la ventana ni legibilidad)")
                    foreach ($line in $log -split '\r?\n') {
                        if ($line -match '^(HUDTEST (franja_pixeles|mapa_banda|ancho peor|aviso caso=piezas)|MENUTEST (aviso|geometria|ajustes_video)|EDITORTEST medidas_pantalla|PAUSATEST medida)') {
                            $results.Add("$name $line")
                        }
                    }
                } finally {
                    if (!$p.HasExited) { $p.Kill($true); $p.WaitForExit() }
                    $p.Dispose()
                }
                if ($case.Name -notin @('menu','hud')) { continue }
                if (![Environment]::UserInteractive) {
                    $results.Add("NO_MEDIDO $name sesión sin escritorio interactivo")
                    continue
                }
                $p = Start-Process -FilePath $GodotWindow -PassThru -ArgumentList $argsGame -RedirectStandardOutput (Join-Path $Evidence "$name.window.txt") -RedirectStandardError (Join-Path $Evidence "$name.window.stderr.txt")
                try { $results.Add((Capture-Client $p $mode $name)) }
                catch { $results.Add("NO_MEDIDO $name captura de escritorio no válida: $($_.Exception.Message)") }
                finally {
                    if (!$p.HasExited) { $p.Kill($true); $p.WaitForExit() }
                    $p.Dispose()
                }
            } finally {
                for ($i=0; $i -lt 5; $i++) {
                    try { Remove-Item -LiteralPath $scratch -Recurse -Force; break }
                    catch [IO.IOException] { if ($i -eq 4) { throw }; Start-Sleep -Milliseconds 200 }
                }
            }
        }
    }
} finally {
    $env:APPDATA = $originalAppData
    $results | Set-Content -LiteralPath (Join-Path $Evidence 'resumen.txt')
    $results | Write-Output
}
, '.exe'
if (!(Test-Path -LiteralPath $GodotWindow -PathType Leaf)) { throw "Falta el binario dueño de la ventana: $GodotWindow" }
$game = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../game')).Path
$Evidence = (New-Item -ItemType Directory -Path $Evidence -Force).FullName
$env:DOTNET_ROLL_FORWARD = 'LatestMajor'

Add-Type -AssemblyName System.Windows.Forms
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class C23Window {
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int L,T,R,B; }
    [StructLayout(LayoutKind.Sequential)] public struct Point { public int X,Y; }
    [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr hwnd, out Rect box);
    [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr hwnd, ref Point point);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
}
'@
function Capture-Client($process, [string]$mode, [string]$name) {
    $h = [IntPtr]::Zero
    for ($i=0; $i -lt 40 -and $h -eq [IntPtr]::Zero; $i++) {
        Start-Sleep -Milliseconds 250
        $process.Refresh()
        if ($process.HasExited) { throw "Escena cerró antes de pintar: $name" }
        $h = $process.MainWindowHandle
    }
    if ($h -eq [IntPtr]::Zero) { throw "Sin ventana de juego: $name" }
    Start-Sleep -Milliseconds 800
    $previous = [C23Window]::SetThreadDpiAwarenessContext([IntPtr](-4))
    if ($previous -eq [IntPtr]::Zero) { throw 'No se obtuvo lectura por monitor DPI v2' }
    try {
        $width,$height = $mode.Split('x') | ForEach-Object { [int]$_ }
        $area = [Windows.Forms.Screen]::FromHandle($h).WorkingArea
        $client = [C23Window+Rect]::new()
        $origin = [C23Window+Point]::new()
        if (![C23Window]::GetClientRect($h, [ref]$client) -or
            ![C23Window]::ClientToScreen($h, [ref]$origin)) { throw "No se pudo confirmar cliente de $name" }
        $geometry = "cliente=$($client.R)x$($client.B) origen=$($origin.X),$($origin.Y) area_util=$($area.Width)x$($area.Height)"
        if ($client.R -ne $width -or $client.B -ne $height -or
            $origin.X -lt $area.Left -or $origin.Y -lt $area.Top -or
            $origin.X + $width -gt $area.Right -or $origin.Y + $height -gt $area.Bottom -or
            [C23Window]::GetForegroundWindow() -ne $h) {
            return "NO_MEDIDO $name $geometry (cliente no exacto/visible/en primer plano)"
        }
        $image = [Drawing.Bitmap]::new($width,$height)
        $pixels = [Drawing.Graphics]::FromImage($image)
        try {
            $pixels.CopyFromScreen($origin.X, $origin.Y, 0, 0, $image.Size)
            # Un escritorio bloqueado puede devolver negro sin error.
            $colors = @(for ($x = 20; $x -lt $width; $x += 25) {
                for ($y = 20; $y -lt $height; $y += 25) { $image.GetPixel($x,$y).ToArgb() }
            })
            if (@($colors | Sort-Object -Unique).Count -lt 2) {
                return "NO_MEDIDO $name $geometry (imagen uniforme)"
            }
            $file = Join-Path $Evidence "$name.png"
            $image.Save($file, [Drawing.Imaging.ImageFormat]::Png)
            return "CAPTURA $name $geometry SHA256=$((Get-FileHash -LiteralPath $file).Hash)"
        } finally { $pixels.Dispose(); $image.Dispose() }
    } finally { [void][C23Window]::SetThreadDpiAwarenessContext($previous) }
}

$cases = @(
    @{ Name='menu'; Scene='Menu'; Flag='--menu-test'; Mark='MENUTEST' },
    @{ Name='hud'; Scene='Main'; Flag='--hud-test'; Mark='HUDTEST' },
    @{ Name='editor'; Scene='Editor'; Flag='--editor-test'; Mark='EDITORTEST' },
    @{ Name='pausa'; Scene='Main'; Flag='--pause-test'; Mark='PAUSATEST' }
)
$originalAppData = $env:APPDATA
$results = [Collections.Generic.List[string]]::new()
try {
    foreach ($mode in @('1280x720','1920x1080')) {
        foreach ($case in $cases) {
            $name = "$($case.Name)-$mode"
            $scratch = (New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) "ors-c23-$([guid]::NewGuid())")).FullName
            $env:APPDATA = $scratch
            $argsGame = @('--audio-driver','Dummy','--path',('"{0}"' -f $game),"res://Scenes/$($case.Scene).tscn",'--resolution',$mode)
            try {
                $out = Join-Path $Evidence "$name.stdout.txt"
                $err = Join-Path $Evidence "$name.stderr.txt"
                $p = Start-Process -FilePath $Godot -PassThru -ArgumentList ($argsGame + @('--',$case.Flag)) -RedirectStandardOutput $out -RedirectStandardError $err
                try {
                    if (!$p.WaitForExit(60000)) { throw "Tiempo agotado: $name" }
                    $p.Refresh()
                    $log = Get-Content -LiteralPath $out -Raw
                    $errors = Get-Content -LiteralPath $err -Raw
                    if ($p.ExitCode -ne 0 -or $log -notmatch ("(?m)^" + $case.Mark + " OK\r?$") -or
                        ($log + [Environment]::NewLine + $errors) -match '(?im)^\s*(ERROR:|SCRIPT ERROR:)|ObjectDB instances were leaked') {
                        throw "Instrumento de escena falló: $name código=$($p.ExitCode). Ver stdout/stderr."
                    }
                    $results.Add("ESCENA_OK $name (lienzo lógico; no verifica la ventana ni legibilidad)")
                    foreach ($line in $log -split '\r?\n') {
                        if ($line -match '^(HUDTEST (franja_pixeles|mapa_banda|ancho peor|aviso caso=piezas)|MENUTEST (aviso|geometria|ajustes_video)|EDITORTEST medidas_pantalla|PAUSATEST medida)') {
                            $results.Add("$name $line")
                        }
                    }
                } finally {
                    if (!$p.HasExited) { $p.Kill($true); $p.WaitForExit() }
                    $p.Dispose()
                }
                if ($case.Name -notin @('menu','hud')) { continue }
                if (![Environment]::UserInteractive) {
                    $results.Add("NO_MEDIDO $name sesión sin escritorio interactivo")
                    continue
                }
                $p = Start-Process -FilePath $Godot -PassThru -ArgumentList $argsGame -RedirectStandardOutput (Join-Path $Evidence "$name.window.txt") -RedirectStandardError (Join-Path $Evidence "$name.window.stderr.txt")
                try { $results.Add((Capture-Client $p $mode $name)) }
                catch { $results.Add("NO_MEDIDO $name captura de escritorio no válida: $($_.Exception.Message)") }
                finally {
                    if (!$p.HasExited) { $p.Kill($true); $p.WaitForExit() }
                    $p.Dispose()
                }
            } finally {
                Remove-Item -LiteralPath $scratch -Recurse -Force
            }
        }
    }
} finally {
    $env:APPDATA = $originalAppData
    $results | Set-Content -LiteralPath (Join-Path $Evidence 'resumen.txt')
    $results | Write-Output
}
