"""Verifica que al iluminar la corona no cambien sus máscaras originales."""
import io
from pathlib import Path
import subprocess
import sys

import numpy as np
from PIL import Image

root = Path(__file__).parent
base = sys.argv[1]
for name in ("anillo-lejano.webp", "anillo-cercano.webp", "sombra-en-disco.webp"):
    path = root / name
    relative = path.relative_to(root.parents[4]).as_posix()
    baseline = subprocess.check_output(["git", "show", f"{base}:{relative}"])
    before = np.asarray(Image.open(io.BytesIO(baseline)).convert("RGBA"))
    current = np.asarray(Image.open(path).convert("RGBA"))
    assert before.shape == current.shape, f"Resolución alterada: {name}"
    assert np.array_equal(before[..., 3], current[..., 3]), f"Silueta alterada: {name}"
    solid = current[..., 3] >= 100
    differences = np.max(np.abs(current[..., :3].astype(int) - before[..., :3]), axis=-1)
    if name != "sombra-en-disco.webp":
        assert np.count_nonzero(solid & (differences >= 8)) >= 600, f"Cambio imperceptible: {name}"
        assert np.max(differences[solid]) <= 55, f"Cambio demasiado fuerte: {name}"
    else:
        assert np.array_equal(current, before), f"Sombra sobre el disco alterada: {name}"
    print(f"{name}: alfa idéntico, {np.count_nonzero(solid & (differences >= 8))} píxeles sólidos con cambio")
