"""Añade semáforos sólo a la exportación de diagnóstico de #413."""
import pathlib
import shutil
import subprocess
import sys

source = pathlib.Path(__file__).resolve().parent
tree = pathlib.Path(sys.argv[1]).resolve()
head = subprocess.check_output(["git", "-C", tree, "rev-parse", "HEAD"], text=True).strip()
if head != sys.argv[2]:
    raise SystemExit(f"Árbol inesperado: {head}")

def patch(name, replacements):
    path = tree / name
    text = path.read_text(encoding="utf-8-sig")
    for marker, changed in replacements:
        if text.count(marker) != 1:
            raise SystemExit(f"Marca inesperada en {name}: {marker}")
        text = text.replace(marker, changed, 1)
    path.write_text(text, encoding="utf-8")

game, core = "game/Scripts/", "src/Ors.Core/Persistence/"
shutil.copyfile(source / "ArchiveRaceEvents.cs", tree / core / "ArchiveRaceEvents.cs")
shutil.copyfile(source / "Main.AutosaveConcurrencyProbe.cs", tree / game / "Main.AutosaveConcurrencyProbe.cs")
m = '        if (SelfTest.HasFlag("--main-compact-map-test"))'
patch(game + "Main.cs", [
    (m, '        if (SelfTest.HasFlag("--autosave-concurrency-probe"))\n            CallDeferred(nameof(RunAutosaveConcurrencyProbe));\n' + m),
    ("        CompleteAutoSave(wait: true);",
     '        ArchiveRaceEvents.Mark("close-enter");\n        CompleteAutoSave(wait: true);\n        ArchiveRaceEvents.Mark("close-leave");'),
])
m = '        if (HasFlag("--catalogo-planetas-estaticos-test"))'
patch(game + "SelfTest.cs", [(m, '        if (HasFlag("--autosave-concurrency-probe"))\n            return EnsureScene("res://Scenes/Main.tscn", static scene => scene is Main);\n' + m)])

m = '        PlayerFile.Write(prepared.Path, prepared.Envelope);'
share = 'sharing' if sys.argv[3] == 'arreglo' else 'FileShare.Read'
r = f'        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, {share});'
patch(core + "FlightArchiveStore.cs", [
    (m, '        try { PlayerFile.Write(prepared.Path, prepared.Envelope); }\n        finally { ArchiveRaceEvents.Mark("finish"); }'),
    (r, r + '\n        ArchiveRaceEvents.Mark("selector");'),
])
m = '            File.Replace(temp, target, backup, ignoreMetadataErrors: true);'
patch(core + "PlayerFile.cs", [(m, '            ArchiveRaceEvents.Mark("replace");\n' + m)])
