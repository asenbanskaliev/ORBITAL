param([Parameter(Mandatory)][string]$Godot, [string]$Evidence = 'c24-evidence', [switch]$InspectMetadata, [switch]$PathMapExperiment, [switch]$SceneUidProbe, [switch]$DisposableFixture)
$ErrorActionPreference = 'Stop'
if ($DisposableFixture -and ($env:GITHUB_ACTIONS -cne 'true' -or $env:GITHUB_HEAD_REF -cne 'ci/c24-fixture-combinada-desechable' -or !$InspectMetadata -or !$PathMapExperiment -or !$SceneUidProbe)) {
    throw 'La combinación sólo se ejecuta en el job aislado de diagnóstico y requiere las tres verificaciones'
}
if ($SceneUidProbe -and !$InspectMetadata) { throw 'El análisis de escenas requiere inventarios de metadatos' }
$Godot = (Resolve-Path -LiteralPath $Godot).Path
$repo = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$evidenceDir = (New-Item -ItemType Directory -Path $Evidence -Force).FullName
$root = (New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) "c24-$([guid]::NewGuid().ToString('N').Substring(0,8))")).FullName
$expectedEngine = '4.7.2.stable.mono.official.ed1daf0bf'
$templateVersion = '4.7.2.stable.mono'
$templateFile = 'windows_release_x86_64.exe'
$expectedTemplateSha = 'B6B6E9D3BCEB5B6C5A2E26C6676C32C76BD98CD0FA93AB244F84CF297F780E53205A63A960941B749BDB6FD6FB1C8CC4922425813D395118FFCB9174A6864A6F'
$envNames = @('APPDATA','NUGET_PACKAGES','DOTNET_CLI_HOME','TMP','TEMP','DOTNET_ROLL_FORWARD','DOTNET_NOLOGO','UseSharedCompilation','MSBUILDDISABLENODEREUSE','DOTNET_CLI_USE_MSBUILD_SERVER','PathMap','EnableSourceLink','SourceLink')
$previousEnv = @{}
foreach ($key in $envNames) { $previousEnv[$key] = [Environment]::GetEnvironmentVariable($key) }
$sourceTemplates = Join-Path $env:APPDATA "Godot/export_templates/$templateVersion"
$worktrees = [Collections.Generic.List[string]]::new()

function File-Inventory([string]$folder) {
    $files = [Collections.Generic.SortedDictionary[string,object]]::new([StringComparer]::Ordinal)
    foreach ($item in Get-ChildItem -LiteralPath $folder -Force -Recurse -File) {
        $name = [IO.Path]::GetRelativePath($folder, $item.FullName).Replace('\','/')
        $files.Add($name, [ordered]@{ bytes = $item.Length; sha256 = (Get-FileHash -LiteralPath $item.FullName).Hash })
    }
    return ,$files
}

function Layer([string]$path) {
    switch -Regex ($path) {
        '^OrbitalRocketSimulator\.exe$' { 'ejecutable-nativo'; break }
        '\.pck$' { 'recursos-pck'; break }
        '/Ors\.(Core|Game)\.dll$' { 'ensamblado-propio'; break }
        '\.pdb$' { 'simbolos-depuracion'; break }
        '\.(runtimeconfig|deps)\.json$' { 'configuracion-runtime'; break }
        '/(GodotSharp|GodotSharpEditor)\.dll$' { 'binding-godot'; break }
        '(^|/)([^/]*[Ll][Ii][Cc][Ee][Nn][Ss][Ee][^/]*|[^/]*[Nn][Oo][Tt][Ii][Cc][Ee][^/]*)$' { 'avisos'; break }
        '^data_Ors\.Game_windows_x86_64/' { 'runtime-o-dependencia'; break }
        default { 'otro' }
    }
}

try {
    $sha = (& git -C $repo rev-parse HEAD).Trim()
    if ($LASTEXITCODE -ne 0 -or $sha -notmatch '^[a-f0-9]{40}$') { throw 'No se pudo fijar el SHA fuente' }
    $engine = (& $Godot --version | Select-Object -Last 1).Trim()
    if ($LASTEXITCODE -ne 0 -or $engine -cne $expectedEngine) { throw "Motor inesperado: $engine" }
    $releaseTemplate = Join-Path $sourceTemplates $templateFile
    if ((Get-Content -LiteralPath (Join-Path $sourceTemplates 'version.txt') -Raw).Trim() -cne $templateVersion -or
        (Get-FileHash -LiteralPath $releaseTemplate -Algorithm SHA512).Hash -cne $expectedTemplateSha) {
        throw 'La plantilla Windows x64 no coincide con el SHA512 esperado de C24-B'
    }

    $runs = @{}
    $fixtureSceneIds = [ordered]@{ Editor = 41001; Hub = 41002; Main = 41003; Menu = 41004 }
    $fixtureHashes = @{}
    $map = Join-Path $root 'sourcelink-identico.json'
    if ($DisposableFixture) {
        [IO.File]::WriteAllText($map, '{"documents":{"/_/ors/*":"https://example.invalid/ors/*"}}')
    }
    foreach ($id in @('A','B')) {
        $work = Join-Path $root $id
        $source = Join-Path $work 'source'
        $out = (New-Item -ItemType Directory -Path (Join-Path $work 'export') -Force).FullName
        & git -C $repo worktree add --detach $source $sha
        if ($LASTEXITCODE -ne 0) { throw "No se pudo crear checkout $id" }
        $worktrees.Add($source)
        $generated = @(Get-ChildItem -LiteralPath $source -Directory -Recurse -Force |
            Where-Object { $_.Name -in @('bin','obj','.godot') })
        if ($generated.Count) { throw "Árbol $id no limpio: $($generated.FullName -join ', ')" }

        if ($DisposableFixture) {
            $worktreeSha = (& git -C $source rev-parse HEAD).Trim()
            if ($LASTEXITCODE -ne 0 -or $worktreeSha -cne $sha -or @(git -C $source status --porcelain).Count) {
                throw "No se acreditó un checkout limpio del SHA $sha en $id"
            }
            $fixtureHashes[$id] = [ordered]@{}
            $allowed = @(foreach ($scene in $fixtureSceneIds.Keys) {
                $rel = "game/Scenes/$scene.tscn"
                $file = Join-Path $source $rel
                $text = [IO.File]::ReadAllText($file)
                $pattern = '(?m)^(\[node [^\r\n]*)(\]\r?) -ItemType Directory -Path (Join-Path $work 'appdata')).FullName
        $env:TEMP = (New-Item -ItemType Directory -Path (Join-Path $work 'temp')).FullName
        $env:TMP = $env:TEMP
        $env:NUGET_PACKAGES = (New-Item -ItemType Directory -Path (Join-Path $work 'nuget')).FullName
        $env:DOTNET_CLI_HOME = (New-Item -ItemType Directory -Path (Join-Path $work 'dotnet-home')).FullName
        $env:DOTNET_ROLL_FORWARD = 'LatestMajor'
        $env:DOTNET_NOLOGO = 'true'
        # No conservar un VBCSCompiler con DLL de analizadores en el TEMP A/B.
        $env:UseSharedCompilation = 'false'
        $env:MSBUILDDISABLENODEREUSE = '1'
        $env:DOTNET_CLI_USE_MSBUILD_SERVER = '0'
        if ($PathMapExperiment) { $env:PathMap = "$source=/_/ors" }
        if ($DisposableFixture) {
            $env:EnableSourceLink = 'false'
            $env:SourceLink = $map
        }
        $templates = (New-Item -ItemType Directory -Path (Join-Path $env:APPDATA "Godot/export_templates/$templateVersion") -Force).FullName
        Copy-Item -LiteralPath @($releaseTemplate,(Join-Path $sourceTemplates 'version.txt')) -Destination $templates
        if ((Get-FileHash -LiteralPath (Join-Path $templates $templateFile) -Algorithm SHA512).Hash -cne $expectedTemplateSha) {
            throw "Copia de plantilla $id no coincide"
        }

        $bin = Join-Path $out 'OrbitalRocketSimulator.exe'
        Push-Location -LiteralPath $source
        try {
            $sdk = (& dotnet --version).Trim()
            if ($LASTEXITCODE -ne 0 -or $sdk -cne '11.0.100') { throw "SDK inesperado en $id : $sdk" }
            & dotnet build Ors.slnx --configuration Release --nologo --disable-build-servers |
                Tee-Object -FilePath (Join-Path $evidenceDir "$id-build.log")
            if ($LASTEXITCODE -ne 0) { throw "Compilación $id falló" }
            & $Godot --headless --path game --editor --import |
                Tee-Object -FilePath (Join-Path $evidenceDir "$id-import.log")
            if ($LASTEXITCODE -ne 0) { throw "Importación $id falló" }
            & $Godot --headless --path game --export-release 'Windows Desktop' $bin 2>&1 |
                Tee-Object -FilePath (Join-Path $evidenceDir "$id-export.log")
            if ($LASTEXITCODE -ne 0) { throw "Exportación $id falló" }
        } finally { Pop-Location }

        $files = File-Inventory $out
        $data = 'data_Ors.Game_windows_x86_64/'
        foreach ($name in @('OrbitalRocketSimulator.exe','OrbitalRocketSimulator.pck',
            "${data}Ors.Game.dll","${data}Ors.Core.dll","${data}GodotSharp.dll","${data}coreclr.dll",
            "${data}hostfxr.dll","${data}hostpolicy.dll","${data}clrjit.dll",
            "${data}Ors.Game.runtimeconfig.json","${data}Ors.Game.deps.json")) {
            if (!$files.ContainsKey($name) -or $files[$name].bytes -le 0) { throw "Falta $name en exportación $id" }
        }
        $pe = [IO.BinaryReader]::new([IO.File]::OpenRead($bin))
        try {
            if ($pe.ReadUInt16() -ne 0x5A4D) { throw "EXE $id no es MZ" }
            $pe.BaseStream.Position = 0x3C
            $pe.BaseStream.Position = $pe.ReadUInt32()
            if ($pe.ReadUInt32() -ne 0x4550 -or $pe.ReadUInt16() -ne 0x8664) { throw "EXE $id no es PE x64" }
        } finally { $pe.Dispose() }
        $runtime = (Get-Content -LiteralPath (Join-Path $out "${data}Ors.Game.runtimeconfig.json") -Raw | ConvertFrom-Json).runtimeOptions
        $framework = @($runtime.includedFrameworks | Where-Object { $_.name -eq 'Microsoft.NETCore.App' })
        if ($runtime.tfm -ne 'net11.0' -or $framework.Count -ne 1 -or $framework[0].version -cne '11.0.0') {
            throw "Runtime integrado inesperado en $id"
        }

        $menu = Join-Path $evidenceDir "$id-menu.log"
        $p = Start-Process -FilePath $bin -WorkingDirectory $out -PassThru -ArgumentList @(
            '--audio-driver','Dummy','--log-file',('"{0}"' -f $menu),'--','--menu-test')
        try {
            if (!$p.WaitForExit(45000)) { throw "El menú exportado $id no cerró" }
            $p.Refresh()
            if ($p.ExitCode -ne 0 -or !(Test-Path -LiteralPath $menu)) { throw "El menú exportado $id falló" }
            $logged = Get-Content -LiteralPath $menu -Raw
            if ($logged -notmatch '(?m)^MENUTEST OK\r?$' -or
                $logged -match '(?mi)^\s*(ERROR:|SCRIPT ERROR:)|ObjectDB instances were leaked' -or
                $logged -notmatch ('(?m)^Godot Engine v' + [regex]::Escape($expectedEngine) + '(?:\s|$)')) {
                throw "Menu $id sin evidencia limpia de arranque con el motor esperado"
            }
        } finally {
            if (!$p.HasExited) { $p.Kill($true); $p.WaitForExit() }
            $p.Dispose()
        }

        $restored = @(Get-ChildItem -LiteralPath $env:NUGET_PACKAGES -Filter '*.nupkg' -Recurse -File |
            Sort-Object FullName | ForEach-Object {
                [ordered]@{ path = [IO.Path]::GetRelativePath($env:NUGET_PACKAGES, $_.FullName).Replace('\','/'); sha256 = (Get-FileHash -LiteralPath $_.FullName).Hash }
            })
        if (!$restored.Count) { throw "No se acreditó la restauración aislada $id" }
        $runs[$id] = [ordered]@{
            source_sha=$sha; engine=$engine; sdk=$sdk; preset='Windows Desktop'; template_sha512=$expectedTemplateSha;
            arch='x86_64'; runtime='11.0.0'; menu='MENUTEST OK'; sdk_inputs=$restored;
            count=$files.Count; bytes=($files.Values.bytes | Measure-Object -Sum).Sum; files=$files
        }
        if ($InspectMetadata) {
            $probe = Join-Path $PSScriptRoot 'c24-export-probe.cs'
            $metadata = Join-Path $evidenceDir "$id-metadata.json"
            & dotnet run --file $probe -- $out $metadata
            if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $metadata)) { throw "Falló el lector de metadatos $id" }
        }
        $runs[$id] | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $evidenceDir "$id-inventario.json")
        Write-Host "C24 EXPORT $id sha=$sha files=$($files.Count) bytes=$($runs[$id].bytes) packages=$($restored.Count) MENUTEST OK"
    }

    if ($DisposableFixture) {
        if (($fixtureHashes.A | ConvertTo-Json -Compress) -cne ($fixtureHashes.B | ConvertTo-Json -Compress)) {
            throw 'Las fuentes transformadas no tienen los mismos hashes'
        }
        $managedReport = Join-Path $evidenceDir 'sourcelink-cotejado.json'
        & dotnet run --file (Join-Path $PSScriptRoot 'c24-pdb-input-probe.cs') -- (Join-Path $root 'A/export/data_Ors.Game_windows_x86_64') (Join-Path $root 'B/export/data_Ors.Game_windows_x86_64') $managedReport $map
        if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $managedReport)) { throw 'No se acreditó el Source Link del export real' }
        [ordered]@{ original_checkout_sha=$sha; diagnostic_only=$true; root_ids=$fixtureSceneIds; transformed_scene_hashes=$fixtureHashes } |
            ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $evidenceDir 'fixture-transformada.json')
    }
    $a = $runs.A.files
    $b = $runs.B.files
    $names = [Collections.Generic.SortedSet[string]]::new([StringComparer]::Ordinal)
    foreach ($path in $a.Keys) { [void]$names.Add($path) }
    foreach ($path in $b.Keys) { [void]$names.Add($path) }
    $delta = @(foreach ($path in $names) {
        $left = if ($a.ContainsKey($path)) { $a[$path] } else { $null }
        $right = if ($b.ContainsKey($path)) { $b[$path] } else { $null }
        $kind = if ($null -eq $left) { 'solo-B' }
          elseif ($null -eq $right) { 'solo-A' }
          elseif ($left.sha256 -ceq $right.sha256) { continue }
          elseif ($left.bytes -eq $right.bytes) { 'contenido-tamano-igual' }
          else { 'contenido-y-tamano' }
        [ordered]@{ path=$path; kind=$kind; layer=(Layer $path); A=$left; B=$right }
    })
    $sameInputs = ($runs.A.sdk_inputs | ConvertTo-Json -Depth 5 -Compress) -ceq
      ($runs.B.sdk_inputs | ConvertTo-Json -Depth 5 -Compress)
    [ordered]@{ source_sha=$sha; same_restored_package_digests=$sameInputs;
        same_inventory=($delta.Count -eq 0); differences=$delta } |
        ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $evidenceDir 'comparacion.json')
    foreach ($change in $delta) {
        Write-Host "C24 DELTA $($change.kind) $($change.layer) $($change.path) A=$($change.A.bytes) B=$($change.B.bytes)"
    }
    Write-Host "C24 COMPARACION two_clean_exports=True input_package_digests_equal=$sameInputs files_distintos=$($delta.Count)"
    if ($InspectMetadata) {
        $ma = Get-Content -LiteralPath (Join-Path $evidenceDir 'A-metadata.json') -Raw | ConvertFrom-Json -AsHashtable
        $mb = Get-Content -LiteralPath (Join-Path $evidenceDir 'B-metadata.json') -Raw | ConvertFrom-Json -AsHashtable
        function Compact($value) { ConvertTo-Json -InputObject $value -Depth 20 -Compress }
        $entryNames = @($ma.pack.entries.Keys) + @($mb.pack.entries.Keys) | Sort-Object -Unique
        $payload = @($entryNames | Where-Object {
            $ma.pack.entries[$_].sha256 -cne $mb.pack.entries[$_].sha256
        })
        foreach ($entry in $payload) { Write-Host "C24 PAYLOAD $entry" }
        $packEvidence = [ordered]@{ pathmap=[bool]$PathMapExperiment; entriesA=$ma.pack.entries.Count; entriesB=$mb.pack.entries.Count;
            sameEntryOrder=((Compact $ma.pack.order) -ceq (Compact $mb.pack.order)); differentPayloads=$payload }
        Write-Host "C24 PCK $((Compact $packEvidence))"
        $peEvidence = @(
            foreach ($name in @('Ors.Core','Ors.Game')) {
                $pa = $ma.managed[$name]
                $pb = $mb.managed[$name]
                $case = [ordered]@{ assembly=$name; methodBodiesA=$pa.pe.methods.Count; methodBodiesB=$pb.pe.methods.Count;
                    sameMethodTokenSignaturesAndIlBytes=((Compact $pa.pe.methods) -ceq (Compact $pb.pe.methods));
                    sameMvid=($pa.pe.mvid -ceq $pb.pe.mvid);
                    sameCodeView=((Compact $pa.pe.codeview) -ceq (Compact $pb.pe.codeview));
                    samePdbDocumentPathsAndChecksums=((Compact $pa.pdb) -ceq (Compact $pb.pdb));
                    samePdbDocumentChecksums=((Compact @($pa.pdb.documentChecksum)) -ceq (Compact @($pb.pdb.documentChecksum)));
                    documentExampleA=$pa.pdb[0].name; documentExampleB=$pb.pdb[0].name }
                Write-Host "C24 MANAGED $((Compact $case))"
                $case
            }
        )
        [ordered]@{ pack=$packEvidence; managed=$peEvidence } |
            ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $evidenceDir 'atribucion.json')
    }
    if ($SceneUidProbe) {
        $probeProject = (New-Item -ItemType Directory -Path (Join-Path $root 'scene-probe')).FullName
        $probeName = 'c24-scene-uid-probe.gd'
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot $probeName) -Destination $probeProject
        Set-Content -LiteralPath (Join-Path $probeProject 'project.godot') -Value 'config_version=5'
        $packA = Join-Path $root 'A/export/OrbitalRocketSimulator.pck'
        $packB = Join-Path $root 'B/export/OrbitalRocketSimulator.pck'
        $metaA = Join-Path $evidenceDir 'A-metadata.json'
        $metaB = Join-Path $evidenceDir 'B-metadata.json'
        $sceneReport = Join-Path $evidenceDir 'escenas-comparadas.json'
        & $Godot --headless --path $probeProject --script ("res://" + $probeName) -- $packA $packB $metaA $metaB $sceneReport |
            Tee-Object -FilePath (Join-Path $evidenceDir 'escenas-comparadas.log')
        if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $sceneReport)) {
            throw 'El lector no validó el formato oficial de las cuatro escenas; no se atribuyen los bytes'
        }
        if ($DisposableFixture) {
            $sceneData = @(Get-Content -LiteralPath $sceneReport -Raw | ConvertFrom-Json)
            foreach ($scene in $fixtureSceneIds.Keys) {
                $found = @($sceneData | Where-Object { $_.path -clike "*-$scene.scn" })
                if ($found.Count -ne 1 -or !$found[0].comparable -or
                    $found[0].node_id_a.value -ne $fixtureSceneIds[$scene] -or $found[0].node_id_b.value -ne $fixtureSceneIds[$scene]) {
                    throw "El export no conserva el ID fixture de $scene"
                }
            }
        }
    }
    if (!$sameInputs) { throw 'Cambió el inventario de paquetes restaurados: comparación controlada no válida' }
} finally {
    foreach ($key in $envNames) { [Environment]::SetEnvironmentVariable($key, $previousEnv[$key]) }
    foreach ($source in $worktrees) {
        & git -C $repo worktree remove --force $source
        if ($LASTEXITCODE -ne 0) { throw "No se pudo retirar el checkout temporal $source" }
    }
    Remove-Item -LiteralPath $root -Recurse -Force
}

                if ([regex]::Matches($text, $pattern).Count -ne 1 -or $text -match '(?m)^\[node .*unique_id=') {
                    throw "Fuente de escena $scene no coincide con la forma de un nodo sin ID"
                }
                $uid = $fixtureSceneIds[$scene]
                $patched = [regex]::Replace($text, $pattern, { param($match)
                    $match.Groups[1].Value + " unique_id=$uid" + $match.Groups[2].Value
                })
                [IO.File]::WriteAllText($file, $patched)
                $fixtureHashes[$id][$rel] = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash
                $rel
            })
            $changed = @(git -C $source diff --name-only)
            if ($LASTEXITCODE -ne 0 -or (($changed | Sort-Object) -join ',') -cne (($allowed | Sort-Object) -join ',')) {
                throw "Cambios inesperados en la copia desechable $id"
            }
        }

        $env:APPDATA = (New-Item -ItemType Directory -Path (Join-Path $work 'appdata')).FullName
        $env:TEMP = (New-Item -ItemType Directory -Path (Join-Path $work 'temp')).FullName
        $env:TMP = $env:TEMP
        $env:NUGET_PACKAGES = (New-Item -ItemType Directory -Path (Join-Path $work 'nuget')).FullName
        $env:DOTNET_CLI_HOME = (New-Item -ItemType Directory -Path (Join-Path $work 'dotnet-home')).FullName
        $env:DOTNET_ROLL_FORWARD = 'LatestMajor'
        $env:DOTNET_NOLOGO = 'true'
        # No conservar un VBCSCompiler con DLL de analizadores en el TEMP A/B.
        $env:UseSharedCompilation = 'false'
        $env:MSBUILDDISABLENODEREUSE = '1'
        $env:DOTNET_CLI_USE_MSBUILD_SERVER = '0'
        if ($PathMapExperiment) { $env:PathMap = "$source=/_/ors" }
        $templates = (New-Item -ItemType Directory -Path (Join-Path $env:APPDATA "Godot/export_templates/$templateVersion") -Force).FullName
        Copy-Item -LiteralPath @($releaseTemplate,(Join-Path $sourceTemplates 'version.txt')) -Destination $templates
        if ((Get-FileHash -LiteralPath (Join-Path $templates $templateFile) -Algorithm SHA512).Hash -cne $expectedTemplateSha) {
            throw "Copia de plantilla $id no coincide"
        }

        $bin = Join-Path $out 'OrbitalRocketSimulator.exe'
        Push-Location -LiteralPath $source
        try {
            $sdk = (& dotnet --version).Trim()
            if ($LASTEXITCODE -ne 0 -or $sdk -cne '11.0.100') { throw "SDK inesperado en $id : $sdk" }
            & dotnet build Ors.slnx --configuration Release --nologo --disable-build-servers |
                Tee-Object -FilePath (Join-Path $evidenceDir "$id-build.log")
            if ($LASTEXITCODE -ne 0) { throw "Compilación $id falló" }
            & $Godot --headless --path game --editor --import |
                Tee-Object -FilePath (Join-Path $evidenceDir "$id-import.log")
            if ($LASTEXITCODE -ne 0) { throw "Importación $id falló" }
            & $Godot --headless --path game --export-release 'Windows Desktop' $bin 2>&1 |
                Tee-Object -FilePath (Join-Path $evidenceDir "$id-export.log")
            if ($LASTEXITCODE -ne 0) { throw "Exportación $id falló" }
        } finally { Pop-Location }

        $files = File-Inventory $out
        $data = 'data_Ors.Game_windows_x86_64/'
        foreach ($name in @('OrbitalRocketSimulator.exe','OrbitalRocketSimulator.pck',
            "${data}Ors.Game.dll","${data}Ors.Core.dll","${data}GodotSharp.dll","${data}coreclr.dll",
            "${data}hostfxr.dll","${data}hostpolicy.dll","${data}clrjit.dll",
            "${data}Ors.Game.runtimeconfig.json","${data}Ors.Game.deps.json")) {
            if (!$files.ContainsKey($name) -or $files[$name].bytes -le 0) { throw "Falta $name en exportación $id" }
        }
        $pe = [IO.BinaryReader]::new([IO.File]::OpenRead($bin))
        try {
            if ($pe.ReadUInt16() -ne 0x5A4D) { throw "EXE $id no es MZ" }
            $pe.BaseStream.Position = 0x3C
            $pe.BaseStream.Position = $pe.ReadUInt32()
            if ($pe.ReadUInt32() -ne 0x4550 -or $pe.ReadUInt16() -ne 0x8664) { throw "EXE $id no es PE x64" }
        } finally { $pe.Dispose() }
        $runtime = (Get-Content -LiteralPath (Join-Path $out "${data}Ors.Game.runtimeconfig.json") -Raw | ConvertFrom-Json).runtimeOptions
        $framework = @($runtime.includedFrameworks | Where-Object { $_.name -eq 'Microsoft.NETCore.App' })
        if ($runtime.tfm -ne 'net11.0' -or $framework.Count -ne 1 -or $framework[0].version -cne '11.0.0') {
            throw "Runtime integrado inesperado en $id"
        }

        $menu = Join-Path $evidenceDir "$id-menu.log"
        $p = Start-Process -FilePath $bin -WorkingDirectory $out -PassThru -ArgumentList @(
            '--audio-driver','Dummy','--log-file',('"{0}"' -f $menu),'--','--menu-test')
        try {
            if (!$p.WaitForExit(45000)) { throw "El menú exportado $id no cerró" }
            $p.Refresh()
            if ($p.ExitCode -ne 0 -or !(Test-Path -LiteralPath $menu)) { throw "El menú exportado $id falló" }
            $logged = Get-Content -LiteralPath $menu -Raw
            if ($logged -notmatch '(?m)^MENUTEST OK\r?$' -or
                $logged -match '(?mi)^\s*(ERROR:|SCRIPT ERROR:)|ObjectDB instances were leaked' -or
                $logged -notmatch ('(?m)^Godot Engine v' + [regex]::Escape($expectedEngine) + '(?:\s|$)')) {
                throw "Menu $id sin evidencia limpia de arranque con el motor esperado"
            }
        } finally {
            if (!$p.HasExited) { $p.Kill($true); $p.WaitForExit() }
            $p.Dispose()
        }

        $restored = @(Get-ChildItem -LiteralPath $env:NUGET_PACKAGES -Filter '*.nupkg' -Recurse -File |
            Sort-Object FullName | ForEach-Object {
                [ordered]@{ path = [IO.Path]::GetRelativePath($env:NUGET_PACKAGES, $_.FullName).Replace('\','/'); sha256 = (Get-FileHash -LiteralPath $_.FullName).Hash }
            })
        if (!$restored.Count) { throw "No se acreditó la restauración aislada $id" }
        $runs[$id] = [ordered]@{
            source_sha=$sha; engine=$engine; sdk=$sdk; preset='Windows Desktop'; template_sha512=$expectedTemplateSha;
            arch='x86_64'; runtime='11.0.0'; menu='MENUTEST OK'; sdk_inputs=$restored;
            count=$files.Count; bytes=($files.Values.bytes | Measure-Object -Sum).Sum; files=$files
        }
        if ($InspectMetadata) {
            $probe = Join-Path $PSScriptRoot 'c24-export-probe.cs'
            $metadata = Join-Path $evidenceDir "$id-metadata.json"
            & dotnet run --file $probe -- $out $metadata
            if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $metadata)) { throw "Falló el lector de metadatos $id" }
        }
        $runs[$id] | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $evidenceDir "$id-inventario.json")
        Write-Host "C24 EXPORT $id sha=$sha files=$($files.Count) bytes=$($runs[$id].bytes) packages=$($restored.Count) MENUTEST OK"
    }

    $a = $runs.A.files
    $b = $runs.B.files
    $names = [Collections.Generic.SortedSet[string]]::new([StringComparer]::Ordinal)
    foreach ($path in $a.Keys) { [void]$names.Add($path) }
    foreach ($path in $b.Keys) { [void]$names.Add($path) }
    $delta = @(foreach ($path in $names) {
        $left = if ($a.ContainsKey($path)) { $a[$path] } else { $null }
        $right = if ($b.ContainsKey($path)) { $b[$path] } else { $null }
        $kind = if ($null -eq $left) { 'solo-B' }
          elseif ($null -eq $right) { 'solo-A' }
          elseif ($left.sha256 -ceq $right.sha256) { continue }
          elseif ($left.bytes -eq $right.bytes) { 'contenido-tamano-igual' }
          else { 'contenido-y-tamano' }
        [ordered]@{ path=$path; kind=$kind; layer=(Layer $path); A=$left; B=$right }
    })
    $sameInputs = ($runs.A.sdk_inputs | ConvertTo-Json -Depth 5 -Compress) -ceq
      ($runs.B.sdk_inputs | ConvertTo-Json -Depth 5 -Compress)
    [ordered]@{ source_sha=$sha; same_restored_package_digests=$sameInputs;
        same_inventory=($delta.Count -eq 0); differences=$delta } |
        ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $evidenceDir 'comparacion.json')
    foreach ($change in $delta) {
        Write-Host "C24 DELTA $($change.kind) $($change.layer) $($change.path) A=$($change.A.bytes) B=$($change.B.bytes)"
    }
    Write-Host "C24 COMPARACION two_clean_exports=True input_package_digests_equal=$sameInputs files_distintos=$($delta.Count)"
    if ($InspectMetadata) {
        $ma = Get-Content -LiteralPath (Join-Path $evidenceDir 'A-metadata.json') -Raw | ConvertFrom-Json -AsHashtable
        $mb = Get-Content -LiteralPath (Join-Path $evidenceDir 'B-metadata.json') -Raw | ConvertFrom-Json -AsHashtable
        function Compact($value) { ConvertTo-Json -InputObject $value -Depth 20 -Compress }
        $entryNames = @($ma.pack.entries.Keys) + @($mb.pack.entries.Keys) | Sort-Object -Unique
        $payload = @($entryNames | Where-Object {
            $ma.pack.entries[$_].sha256 -cne $mb.pack.entries[$_].sha256
        })
        foreach ($entry in $payload) { Write-Host "C24 PAYLOAD $entry" }
        $packEvidence = [ordered]@{ pathmap=[bool]$PathMapExperiment; entriesA=$ma.pack.entries.Count; entriesB=$mb.pack.entries.Count;
            sameEntryOrder=((Compact $ma.pack.order) -ceq (Compact $mb.pack.order)); differentPayloads=$payload }
        Write-Host "C24 PCK $((Compact $packEvidence))"
        $peEvidence = @(
            foreach ($name in @('Ors.Core','Ors.Game')) {
                $pa = $ma.managed[$name]
                $pb = $mb.managed[$name]
                $case = [ordered]@{ assembly=$name; methodBodiesA=$pa.pe.methods.Count; methodBodiesB=$pb.pe.methods.Count;
                    sameMethodTokenSignaturesAndIlBytes=((Compact $pa.pe.methods) -ceq (Compact $pb.pe.methods));
                    sameMvid=($pa.pe.mvid -ceq $pb.pe.mvid);
                    sameCodeView=((Compact $pa.pe.codeview) -ceq (Compact $pb.pe.codeview));
                    samePdbDocumentPathsAndChecksums=((Compact $pa.pdb) -ceq (Compact $pb.pdb));
                    samePdbDocumentChecksums=((Compact @($pa.pdb.documentChecksum)) -ceq (Compact @($pb.pdb.documentChecksum)));
                    documentExampleA=$pa.pdb[0].name; documentExampleB=$pb.pdb[0].name }
                Write-Host "C24 MANAGED $((Compact $case))"
                $case
            }
        )
        [ordered]@{ pack=$packEvidence; managed=$peEvidence } |
            ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $evidenceDir 'atribucion.json')
    }
    if ($SceneUidProbe) {
        $probeProject = (New-Item -ItemType Directory -Path (Join-Path $root 'scene-probe')).FullName
        $probeName = 'c24-scene-uid-probe.gd'
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot $probeName) -Destination $probeProject
        Set-Content -LiteralPath (Join-Path $probeProject 'project.godot') -Value 'config_version=5'
        $packA = Join-Path $root 'A/export/OrbitalRocketSimulator.pck'
        $packB = Join-Path $root 'B/export/OrbitalRocketSimulator.pck'
        $metaA = Join-Path $evidenceDir 'A-metadata.json'
        $metaB = Join-Path $evidenceDir 'B-metadata.json'
        $sceneReport = Join-Path $evidenceDir 'escenas-comparadas.json'
        & $Godot --headless --path $probeProject --script ("res://" + $probeName) -- $packA $packB $metaA $metaB $sceneReport |
            Tee-Object -FilePath (Join-Path $evidenceDir 'escenas-comparadas.log')
        if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $sceneReport)) {
            throw 'El lector no validó el formato oficial de las cuatro escenas; no se atribuyen los bytes'
        }
    }
    if (!$sameInputs) { throw 'Cambió el inventario de paquetes restaurados: comparación controlada no válida' }
} finally {
    foreach ($key in $envNames) { [Environment]::SetEnvironmentVariable($key, $previousEnv[$key]) }
    foreach ($source in $worktrees) {
        & git -C $repo worktree remove --force $source
        if ($LASTEXITCODE -ne 0) { throw "No se pudo retirar el checkout temporal $source" }
    }
    Remove-Item -LiteralPath $root -Recurse -Force
}
