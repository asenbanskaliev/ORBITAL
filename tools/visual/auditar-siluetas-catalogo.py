#!/usr/bin/env python3
"""Audita recortes SVG del catálogo del juego, no colisiones ni el render de Godot."""
import argparse
import csv
from pathlib import Path
import re
import subprocess
import tempfile
import xml.etree.ElementTree as ET

from PIL import Image, ImageChops

GRID_PIXELS = 24
ALPHA_THRESHOLD = 48

def specs(root):
    catalog = (root / "src/Ors.Core/Parts/PartCatalog.cs").read_text(encoding="utf-8")
    art_path = root / "game/Scripts/Editor.PieceArt.cs"
    art = art_path.read_text(encoding="utf-8")
    sizes = {name: (int(w), int(h)) for name, w, h in re.findall(
        r'Id\s*=\s*"([^"]+)"(?:(?!Id\s*=)[\s\S])*?Width\s*=\s*(\d+),\s*Height\s*=\s*(\d+)', catalog)}
    if len(sizes) != len(set(re.findall(r'\bId\s*=\s*"([^"]+)"', catalog))):
        raise ValueError("No se pudieron leer todas las huellas compiladas; revisar el formato del catálogo.")
    regions = {}
    for ids, x, y, w, h in re.findall(r'((?:"[^"]+"(?: or )?)+)\s*=>\s*new Rect2\((\d+), (\d+), (\d+), (\d+)\)', art):
        for id_ in re.findall(r'"([^"]+)"', ids):
            regions[id_] = tuple(map(int, (x, y, w, h)))
    for id_, size in sizes.items():
        p = root / "game/Assets/Editor/Parts" / (id_.replace("_", "-") + ".svg")
        yield id_, p, size, regions.get(id_), "editor"
    if 'CentralRecoveryModule.' not in catalog or "parachute_2x1" not in sizes:
        raise ValueError("La relación del módulo central no está disponible.")
    yield ("recovery_cluster_central_2x1", root / "game/Assets/Flight/Recovery/cluster-central.svg",
           sizes["parachute_2x1"], None, "perfil de vuelo, no icono de editor")

def source_image(svg, out):
    svg_root = ET.parse(svg).getroot()
    if svg_root.tag != "{http://www.w3.org/2000/svg}svg":
        raise ValueError(f"No es SVG: {svg}")
    subprocess.run(["inkscape", str(svg), "--export-area-page", "--export-type=png",
                    f"--export-filename={out}"], check=True, capture_output=True)
    with Image.open(out) as rendered:
        return rendered.convert("RGBA")

def raster_report(img, box, size):
    if box is None:
        crop = (0, 0, img.width, img.height)
    else:
        x, y, w, h = box
        crop = (x, y, x + w, y + h)
        if x < 0 or y < 0 or x + w > img.width or y + h > img.height or min(w, h) <= 0:
            raise ValueError(f"Recorte {crop} fuera de textura de tamaño {img.size}")
    cropped = img.crop(crop)
    resized = cropped.resize(tuple(c * GRID_PIXELS for c in size), Image.Resampling.LANCZOS)
    mask = resized.getchannel("A").point(lambda x: 255 if x >= ALPHA_THRESHOLD else 0)
    if mask.getbbox() is None:
        raise ValueError("Recorte vacío después de aplicar el umbral alfa.")
    expected = (size[0] * GRID_PIXELS, size[1] * GRID_PIXELS)
    for quarter in (1, 2, 3):
        rotated = mask.rotate(90 * quarter, expand=True)
        if rotated.size != (expected[::-1] if quarter % 2 else expected) or rotated.getbbox() is None:
            raise ValueError(f"La máscara no coincide con la huella al girar {quarter * 90}°.")
    bounds = mask.getbbox()
    apparent = tuple(round(v / GRID_PIXELS, 3) for v in (bounds[2]-bounds[0], bounds[3]-bounds[1]))
    occupancy = round(mask.histogram()[255] / (mask.width * mask.height), 4)
    native_mask = img.getchannel("A").point(lambda x: 255 if x >= ALPHA_THRESHOLD else 0)
    retained = cropped.getchannel("A").point(lambda x: 255 if x >= ALPHA_THRESHOLD else 0)
    lost = native_mask.histogram()[255] - retained.histogram()[255]
    return mask, apparent, occupancy, lost

def changed_ratio(mask, reference):
    with Image.open(reference) as old:
        old_mask = old.convert("L")
    if old_mask.size != mask.size:
        return "tamaño distinto"
    return round(ImageChops.difference(mask, old_mask).histogram()[255] / (mask.width * mask.height), 4)

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[2])
    parser.add_argument("--out", type=Path, required=True)
    parser.add_argument("--baseline", type=Path, help="Carpeta anterior de máscaras binarizadas.")
    args = parser.parse_args()
    args.out.mkdir(parents=True, exist_ok=True)
    rows = []
    with tempfile.TemporaryDirectory() as work:
        for i, svg, size, region, scope in specs(args.root):
            try:
                mask, apparent, occupancy, lost = raster_report(
                    source_image(svg, Path(work) / "render.png"), region, size)
            except Exception as error:
                raise RuntimeError(f"No se pudo auditar {i}: {error}") from error
            mask.save(args.out / f"{i}.png")
            diff = (changed_ratio(mask, args.baseline / f"{i}.png")
                    if args.baseline and (args.baseline / f"{i}.png").is_file() else "")
            rows.append((i, scope, *size, *apparent, occupancy, lost, diff))
    with (args.out / "siluetas.csv").open("w", newline="", encoding="utf-8") as file:
        w = csv.writer(file)
        w.writerow(("ID", "alcance", "huella_ancho", "huella_alto", "silueta_ancho", "silueta_alto",
                    "fraccion_alfa", "pixeles_descarte_recorte", "fraccion_pixeles_distintos"))
        w.writerows(rows)
    print(f"{len(rows)} siluetas auditadas, cuatro giros por fila; no valida puntos de unión ni hitboxes reales.")

if __name__ == "__main__":
    main()
