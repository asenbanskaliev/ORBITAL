"""Instrumentación idéntica en dos copias efímeras, nunca en el juego distribuido."""
from pathlib import Path
import sys

root, variant = Path(sys.argv[1]), sys.argv[2]
assert variant in ("base", "candidato")


def edit(path, substitutions):
    path = root / path
    source = path.read_text(encoding="utf-8")
    for old, new in substitutions:
        if source.count(old) != 1:
            raise RuntimeError(f"Ancla ambigua o ausente: {path} {old!r}")
        source = source.replace(old, new)
    path.write_text(source, encoding="utf-8")


edit("game/Scripts/Main.cs", [
    ('        if (SelfTest.HasFlag("--main-compact-map-test"))',
     '        if (SelfTest.HasFlag("--autosave-window-probe")) CallDeferred(nameof(RunAutosaveWindowProbe));\n\n'
     '        if (SelfTest.HasFlag("--main-compact-map-test"))'),
])
edit("game/Scripts/SelfTest.cs", [
    ('        if (HasFlag("--catalogo-planetas-estaticos-test"))',
     '        if (HasFlag("--autosave-window-probe")) return EnsureScene("res://Scenes/Main.tscn", static scene => scene is Main);\n\n'
     '        if (HasFlag("--catalogo-planetas-estaticos-test"))'),
])


def before(line, label):
    return line, f'        AutosaveProbeEvents.Mark("{label}");\n{line}'


def after(line, label):
    return line, f'{line}\n        AutosaveProbeEvents.Mark("{label}");'


write = "        PlayerFile.Write(path, envelope);" if variant == "base" else "        PlayerFile.Write(prepared.Path, prepared.Envelope);"
edit("src/Ors.Core/Persistence/FlightArchiveStore.cs", [
    before("        string flight = SaveSlotService.CaptureJson(simulator, fleet, tutorials, careerMissions);", "captura"),
    after("        string flight = SaveSlotService.CaptureJson(simulator, fleet, tutorials, careerMissions);", "json"),
    after("        _ = FleetSaveService.Restore(FleetSaveService.FromJson(flight), simulator.World);", "vuelo_validado"),
    before("        using var document = JsonDocument.Parse(flight);", "sobre_inicio"),
    after("        FlightArchive archive = Decode(id, envelope);", "sobre_listo"),
    before(write, "escritura"),
    after(write, "publicado"),
])
