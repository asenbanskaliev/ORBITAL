"""Exploración reproducible: catálogo descriptivo y un juego de cartas ficticio."""
from __future__ import annotations

import argparse
import csv
import json
from dataclasses import dataclass
from decimal import Decimal
from itertools import product
from math import prod
from pathlib import Path
import random


@dataclass(frozen=True)
class Resultado:
    id: str
    coste: int | Decimal
    beneficio: int | Decimal
    carga: int | Decimal

    @property
    def firma(self):
        # Todas las coordenadas se minimizan; no se redondean los datos.
        return self.coste, -self.beneficio, self.carga


def domina(a: Resultado, b: Resultado) -> bool:
    return all(x <= y for x, y in zip(a.firma, b.firma)) and a.firma != b.firma


def frente(datos):
    """Retiene empates (distintos IDs con las mismas métricas)."""
    datos = tuple(datos)
    return sorted(
        (b for b in datos if not any(domina(a, b) for a in datos)),
        key=lambda r: (r.firma, r.id),
    )


def auditar_catalogo(path: Path):
    """Exporta 31 fichas en el piloto base; compara solo tanques de igual huella."""
    necesarios = {
        "id", "categoria", "ancho_rejilla", "alto_rejilla",
        "precio_nominal_creditos", "combustible_t", "masa_seca_t",
    }
    by_group = {}
    report = []
    ids = set()
    with path.open(encoding="utf-8-sig", newline="") as file:
        reader = csv.DictReader(file)
        if not necesarios.issubset(reader.fieldnames or ()):
            raise ValueError("El archivo requiere la cabecera de #454")
        for fila in reader:
            codigo = fila["id"].strip()
            if not codigo or codigo.casefold() in ids:
                raise ValueError(f"ID ausente o duplicado: {codigo!r}")
            ids.add(codigo.casefold())
            categoria = fila["categoria"]
            a, h, coste, beneficio, carga = (
                Decimal(fila[k]) for k in (
                    "ancho_rejilla", "alto_rejilla", "precio_nominal_creditos",
                    "combustible_t", "masa_seca_t",
                )
            )
            if not all(x.is_finite() for x in (a, h, coste, beneficio, carga)):
                raise ValueError(f"Métricas no finitas en {codigo}")
            if min(a, h) <= 0 or min(coste, beneficio, carga) < 0:
                raise ValueError(f"Métricas fuera de rango en {codigo}")
            grupo = categoria, a, h
            r = Resultado(codigo, coste, beneficio, carga)
            if categoria == "FuelTank":
                by_group.setdefault(grupo, []).append(r)
            report.append((codigo, grupo, r))
    rows = []
    for codigo, grupo, r in sorted(report):
        candidatos = by_group.get(grupo, [])
        testigos = sorted(a.id for a in candidatos if domina(a, r))
        if not candidatos:
            estado = "sin objetivo compartido"
        elif len(candidatos) < 2:
            estado = "sin otra ficha de igual huella"
        else:
            estado = "dominado" if testigos else "frente"
        cat, a, h = grupo
        rows.append((codigo, cat, str(a), str(h), estado, ";".join(testigos)))
    return rows


# Cartas inéditas e intencionalmente abstractas. No contienen geometría,
# masas, fuerzas, prestaciones ni datos del catálogo o de una nave.
# (créditos, puntos de objetivo, penalización de complejidad).
ROLES = (
    ((1, 2, 1), (2, 4, 2), (3, 5, 1), (4, 7, 4), (5, 8, 3)),
    ((2, 2, 0), (3, 6, 2), (4, 7, 3), (6, 8, 2), (7, 11, 5)),
    ((1, 1, 1), (3, 6, 4), (4, 6, 1), (5, 8, 2), (7, 10, 4)),
    ((1, 3, 2), (2, 3, 0), (3, 6, 2), (5, 8, 4), (6, 9, 3)),
)


def evalua(combo):
    costes, puntos, complejidad = zip(*(role[i] for role, i in zip(ROLES, combo)))
    return Resultado("-".join(map(str, combo)), sum(costes), sum(puntos), sum(complejidad))


def exacta(presupuesto):
    datos = (evalua(c) for c in product(*(range(len(r)) for r in ROLES)))
    return [r for r in datos if r.coste <= presupuesto]


def muestreo(semilla, limite, presupuesto):
    """Control aleatorio, sin duplicados y con una cuota de evaluación explícita."""
    if limite < 0:
        raise ValueError("El límite no puede ser negativo")
    grid = tuple(product(*(range(len(r)) for r in ROLES)))
    rng = random.Random(semilla)
    muestra = rng.sample(grid, min(len(grid), limite))
    evaluados = [evalua(c) for c in muestra]
    return [r for r in evaluados if r.coste <= presupuesto], len(muestra)


def genetica(semilla, limite, presupuesto):
    """Evolución de cartas: torneo, cruce uniforme, mutación y reinicios."""
    if limite < 0:
        raise ValueError("El límite no puede ser negativo")
    grid = list(product(*(range(len(r)) for r in ROLES)))
    rng = random.Random(semilla)
    rng.shuffle(grid)
    objetivo = min(len(grid), limite)
    visitadas = {}
    poblacion = []

    def calidad(c):
        r = visitadas[c]
        return max(0, r.coste - presupuesto), -r.beneficio, r.carga, r.coste, c

    def registrar(c):
        visitadas[c] = evalua(c)
        poblacion.append(c)
        poblacion.sort(key=calidad)
        del poblacion[8:]

    for c in grid[:min(8, objetivo)]:
        registrar(c)
    while len(visitadas) < objetivo:
        for _ in range(20):
            padres = [min(rng.choices(poblacion, k=3), key=calidad) for _ in range(2)]
            hijo = [rng.choice(padres)[i] for i in range(len(ROLES))]
            if rng.randrange(3) != 0:
                locus = rng.randrange(len(ROLES))
                hijo[locus] = rng.randrange(len(ROLES[locus]))
            combo = tuple(hijo)
            if combo not in visitadas:
                break
        else:
            combo = next(c for c in grid if c not in visitadas)
        registrar(combo)
    return [r for r in visitadas.values() if r.coste <= presupuesto], len(visitadas)


def compara(presupuesto, semillas, limite):
    factibles = exacta(presupuesto)
    oracle = frente(factibles)
    firmas = {r.firma for r in oracle}
    resultados = []
    for semilla in semillas:
        for metodo, buscador in (("aleatorio", muestreo), ("genetico", genetica)):
            datos, evaluaciones = buscador(semilla, limite, presupuesto)
            hallado = frente(datos)
            firmas_muestra = {r.firma for r in hallado}
            mejor = max((r.beneficio for r in datos), default=None)
            optimo = max((r.beneficio for r in factibles), default=None)
            resultados.append({
                "metodo": metodo, "semilla": semilla, "evaluados": evaluaciones,
                "factibles": len(datos),
                "firmas_exactas_recuperadas": len(firmas.intersection(firmas_muestra)),
                "firmas_solo_en_el_frente_muestreado": len(firmas_muestra - firmas),
                "firmas_frente_exacto": len(firmas), "mejor_muestra": mejor,
                "mejor_exacto": optimo,
                "brecha_puntos": None if mejor is None else optimo - mejor,
            })
    return oracle, len(factibles), resultados


def volcar_csv(path, encabezado, rows):
    with path.open("w", encoding="utf-8", newline="") as f:
        writer = csv.writer(f, lineterminator="\n")
        writer.writerow(encabezado)
        writer.writerows(rows)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--catalogo", type=Path, help="CSV nominal de #454 (opcional)")
    parser.add_argument("--salida", type=Path, required=True)
    parser.add_argument("--presupuesto", type=int, default=13)
    parser.add_argument("--evaluaciones", type=int, default=96)
    args = parser.parse_args()
    args.salida.mkdir(parents=True, exist_ok=True)
    oraculo, factibles, resultados = compara(args.presupuesto, (7, 23, 101), args.evaluaciones)
    volcar_csv(args.salida / "frente-cartas.csv", ("combinacion", "creditos", "puntos", "complejidad"),
               ((r.id, r.coste, r.beneficio, r.carga) for r in oraculo))
    (args.salida / "benchmark-cartas.json").write_text(json.dumps({
        "presupuesto_creditos": args.presupuesto,
        "espacio_total": prod(map(len, ROLES)),
        "combinaciones_factibles": factibles,
        "benchmark": resultados,
    }, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    if args.catalogo:
        filas = auditar_catalogo(args.catalogo)
        volcar_csv(args.salida / "comparabilidad-catalogo.csv",
                   ("id", "categoria", "ancho", "alto", "estado", "dominado_por"), filas)


if __name__ == "__main__":
    main()
