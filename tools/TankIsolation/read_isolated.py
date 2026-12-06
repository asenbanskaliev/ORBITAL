"""Verifica evidencia de un eje. No es una puerta automática de rendimiento."""
import math
import re
import statistics
import sys
from pathlib import Path

log, lane = sys.argv[1:3]
order = sys.argv[3] if len(sys.argv) > 3 else 'ABBABAAB'
if order not in ('ABBABAAB', 'BAABABBA'):
    raise SystemExit('Orden de bloques desconocido.')
masks = {'tank':1,'separator':2,'hawk':4,'seat':8}
source = Path(log).read_text(encoding="utf-8-sig")
control = re.findall(r'JUNTASAISLADO control id=(\S+) size=(\S+) eje=(\S+) pixeles=(\d+) vecinosIguales=True', source)
points = re.findall(r'JUNTASAISLADO bloque id=(\S+) size=(\S+) eje=(\S+) bloque=(\d+) modo=([AB]) mask=(\d+) n=(\d+) p95=([\d.]+) ms=([\d.,]+)', source)
if len(control) != 1 or len(points) != 8 or control[0][2] != lane or int(control[0][3]) <= 0:
    raise SystemExit('Falta el control o faltan los ocho bloques.')
values = {'A': [], 'B': []}
for i, (part, size, axis, block, mode, mask, n, p95, samples) in enumerate(points):
    bits = masks[lane] if mode == 'A' else 0
    frames = list(map(float, samples.split(',')))
    if (part,size,axis) != control[0][:3] or int(block) != i or mode != order[i] or int(mask) != bits:
        raise SystemExit(f'Bloque {i}: identidad, orden o máscara incorrectos.')
    if int(n) != 96 or len(frames) != 96 or not all(math.isfinite(x) and x >= 0 for x in frames):
        raise SystemExit(f'Bloque {i}: muestras incorrectas.')
    if abs(sorted(frames)[91] - float(p95)) > 1e-4:
        raise SystemExit(f'Bloque {i}: el p95 no coincide.')
    values[mode].append(float(p95))
a,b = values['A'],values['B']
print(f'{control[0][0]} {control[0][1]} {lane}; A={a!r}; B={b!r}; '
      f'delta_medianas={100*(statistics.median(b)/statistics.median(a)-1):+.3f}%; '
      f'delta_maximos={100*(max(b)/max(a)-1):+.3f}%; diagnóstico, no aprobación del 2 %.')
