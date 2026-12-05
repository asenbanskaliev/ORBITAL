"""Inyecta exclusivamente la sonda de diagnóstico en un árbol descartable."""
import pathlib
import shutil
import subprocess
import sys

source = pathlib.Path(__file__).resolve().parent
tree = pathlib.Path(sys.argv[1]).resolve()
version = sys.argv[2]
assert version in ("base", "candidato")
head = subprocess.check_output(["git", "-C", tree, "rev-parse", "HEAD"], text=True).strip()
if head != sys.argv[3]:
    raise SystemExit(f"Árbol inesperado: {head}")

def patch(name, replacements):
    path = tree / name
    text = path.read_text(encoding="utf-8-sig")
    for marker, changed in replacements:
        if text.count(marker) != 1:
            raise SystemExit(f"La marca de diagnóstico ha cambiado en {name}: {marker}")
        text = text.replace(marker, changed, 1)
    path.write_text(text, encoding="utf-8")

game = "game/Scripts/"
core = "src/Ors.Core/Persistence/"
shutil.copyfile(source / "AutosaveProbeEvents.cs", tree / core / "AutosaveProbeEvents.cs")
shutil.copyfile(source / "Main.AutosaveWindowProbe.cs", tree / game / "Main.AutosaveWindowProbe.cs")
m = '        if (SelfTest.HasFlag("--main-compact-map-test"))'
patch(game + "Main.cs", [(m, '        if (SelfTest.HasFlag("--autosave-window-probe"))\n            CallDeferred(nameof(RunAutosaveWindowProbe));\n' + m)])
m = '        if (HasFlag("--catalogo-planetas-estaticos-test"))'
patch(game + "SelfTest.cs", [(m, '        if (HasFlag("--autosave-window-probe"))\n            return EnsureScene("res://Scenes/Main.tscn", static scene => scene is Main);\n' + m)])

cap = '        string flight = SaveSlotService.CaptureJson(simulator, fleet, tutorials, careerMissions);'
replacements = [(cap, '        AutosaveProbeEvents.Mark("captura");\n' + cap + '\n        AutosaveProbeEvents.Mark("json");')]
if version == "base":
    m = '        PlayerFile.Write(path, envelope);'
    replacements.append((m, '        AutosaveProbeEvents.Mark("preparado");\n        AutosaveProbeEvents.Mark("escritura");\n' + m + '\n        AutosaveProbeEvents.Mark("publicado");'))
else:
    m = '        return Task.Run(() => Publish(prepared));'
    replacements.append((m, '        AutosaveProbeEvents.Mark("preparado");\n' + m))
    m = '        PlayerFile.Write(prepared.Path, prepared.Envelope);'
    replacements.append((m, '        AutosaveProbeEvents.Mark("escritura");\n' + m + '\n        AutosaveProbeEvents.Mark("publicado");'))
patch(core + "FlightArchiveStore.cs", replacements)
