from pathlib import Path
import subprocess
import sys

BASE = "a81898b9b3dd2729a00efd1c007c5b15be6dd565"
REL = "game/Scripts/Editor.AssemblyJointsAudit.cs"
ANCHOR = '        GD.Print($"JUNTASCONJUNTO OK id={id}'
root = Path(sys.argv[1]).resolve()

def git(*args):
    return subprocess.check_output(["git", "-C", str(root), *args], text=True).strip()

if git("rev-parse", "HEAD") != BASE:
    raise SystemExit("El checkout no corresponde al SHA del candidato.")
if git("status", "--porcelain"):
    raise SystemExit("Usa un checkout aislado limpio.")
file = root / REL
source = file.read_text(encoding="utf-8")
snippet = Path(__file__).with_name("isolated-audit.cs.inc").read_text(encoding="utf-8")
if source.count(ANCHOR) != 1:
    raise SystemExit("No se encontró el anclaje único del banco.")
file.write_text(source.replace(ANCHOR, snippet + ANCHOR), encoding="utf-8")
if git("diff", "--name-only") != REL:
    raise SystemExit("La superposición no está limitada al banco de auditoría.")
subprocess.run(["git", "-C", str(root), "diff", "--check"], check=True)
print("QA aislada añadida al checkout temporal: ninguna ruta de producción modificada.")
