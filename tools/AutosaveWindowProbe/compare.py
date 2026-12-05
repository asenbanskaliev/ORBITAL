"""Resumen por bloque; no decide si una versión mejora ni promete un umbral."""
import csv
import math
import pathlib
import sys

out = pathlib.Path(sys.argv[1])

def rows(path):
    with path.open(newline="", encoding="utf-8-sig") as file:
        return list(csv.DictReader(file))

def quantile(values, q):
    return sorted(values)[math.ceil(len(values) * q) - 1]

summary = []
for number, version in enumerate(("base", "candidato", "candidato", "base"), 1):
    tag = f"{number}-{version}"
    frames = rows(out / tag / "fotogramas.csv")
    phases = rows(out / tag / "fases.csv")
    for run in range(1, 13):
        window = [int(f["fotograma_relativo"]) for f in frames if int(f["disparo"]) == run]
        assert window == list(range(-8, 25)), (tag, run, window)
    assert len(phases) == 12
    assert all((p["hilo_captura"] != p["hilo_escritura"]) == (version == "candidato") for p in phases)
    measures = {
        "fotograma_disparo": [float(f["ms"]) for f in frames if f["fotograma_relativo"] == "0"],
        "fotogramas_ventana": [float(f["ms"]) for f in frames],
        "fotogramas_antes": [float(f["ms"]) for f in frames if int(f["fotograma_relativo"]) < 0],
    }
    for phase in ("json_ms", "validacion_ms", "preparacion_ms", "escritura_ms", "total_ms"):
        measures[phase] = [float(p[phase]) for p in phases]
    for metric, values in measures.items():
        assert all(math.isfinite(v) and v > 0 for v in values), (tag, metric)
        summary.append({"ronda": number, "version": version, "metrica": metric, "n": len(values),
                        "p50_ms": quantile(values, .50), "p95_ms": quantile(values, .95),
                        "p99_ms": quantile(values, .99), "peor_ms": max(values)})
with (out / "comparacion.csv").open("w", newline="", encoding="utf-8") as file:
    writer = csv.DictWriter(file, fieldnames=summary[0].keys())
    writer.writeheader()
    writer.writerows(summary)
for row in summary:
    print(" ".join(f"{key}={value}" for key, value in row.items()))
