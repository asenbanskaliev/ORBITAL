"""Hornea los retratos visuales de Fobos y Deimos desde el ZIP oficial PDS3."""
import argparse
import hashlib
from pathlib import Path
from zipfile import ZipFile

import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, map_coordinates, spline_filter

DATA = {
    # Nombre PDS, longitud del centro de la cara, latitud, giro pictórico.
    'phobos': ('m1phobos', 66, 13, -12, (1.00, .937, .856), 2711),
    'deimos': ('m2deimos', 152, -16, 23, (1.00, .934, .839), 4132),
}

def portrait(archive, catalog, longitude, latitude, roll, tint, seed):
    content = archive.read(f'data/{catalog}.tab')
    print(catalog, 'SHA-256', hashlib.sha256(content).hexdigest())
    ll = np.loadtxt(content.splitlines())
    rows, cols = (np.unique(ll[:, n]).size for n in (0, 1))
    grid = ll[:, 2].reshape(rows, cols)
    step = 180.0 / (rows - 1)
    theta, phi = np.deg2rad(ll[:, :2]).T
    directions = np.array([np.cos(theta) * np.cos(phi), np.cos(theta) * np.sin(phi), np.sin(theta)])
    lon, lat, angle = np.deg2rad([longitude, latitude, roll])
    right = np.array([-np.sin(lon), np.cos(lon), 0])
    up = np.array([-np.sin(lat) * np.cos(lon), -np.sin(lat) * np.sin(lon), np.cos(lat)])
    front = np.array([np.cos(lat) * np.cos(lon), np.cos(lat) * np.sin(lon), np.sin(lat)])
    basis = np.stack((right * np.cos(angle) + up * np.sin(angle),
                      -right * np.sin(angle) + up * np.cos(angle), front))
    projected = (basis @ directions) * ll[:, 2]
    scale = np.linalg.norm(projected[:2], axis=0).max() / .955
    grid /= scale
    bound = float(grid.max()) + .04
    padded = np.pad(grid[:, :-1], ((0, 0), (4, 4)), mode='wrap')
    control = spline_filter(padded, order=3, mode='nearest')

    def shape(screen_x, screen_y, screen_z):
        vx, vy, vz = [basis[0, i] * screen_x + basis[1, i] * screen_y + basis[2, i] * screen_z
                      for i in range(3)]
        length = np.sqrt(vx**2 + vy**2 + vz**2)
        theta = np.rad2deg(np.arcsin(np.clip(vz / np.maximum(length, 1e-8), -1, 1)))
        phi = np.mod(np.rad2deg(np.arctan2(vy, vx)), 360)
        radius = map_coordinates(control, [(theta + 90) / step, phi / step + 4],
                                 order=3, mode='nearest', prefilter=False)
        return length - radius

    n = 512
    samples = (np.arange(n) + .5) / n * 2 - 1
    sx, sy = np.meshgrid(samples, -samples)
    hit = np.zeros((n, n), dtype=bool)
    near = np.full((n, n), bound)
    far = near.copy()
    last = bound
    # Primer cruce sobre el rayo ortográfico; no se emplea ninguna malla de juego.
    for z in np.linspace(bound, -bound, 95)[1:]:
        found = ~hit & (shape(sx, sy, np.full_like(sx, z)) < 0)
        near[found], far[found] = last, z
        hit |= found
        last = z
    for _ in range(8):
        middle = (near + far) * .5
        inside = shape(sx, sy, middle) < 0
        near = np.where(inside, near, middle)
        far = np.where(inside, middle, far)
    z = (near + far) * .5
    e = .006
    normal = np.stack([shape(sx + a, sy + b, z + c) - shape(sx - a, sy - b, z - c)
                       for a, b, c in ((e, 0, 0), (0, e, 0), (0, 0, e))], axis=-1)
    normal /= np.maximum(np.linalg.norm(normal, axis=-1, keepdims=True), 1e-8)
    sun = np.array([-.62, .60, .51])
    sun /= np.linalg.norm(sun)
    incidence = normal @ sun
    transition = np.clip((incidence + .09) / .25, 0, 1)
    diffuse = .057 + transition * (.22 + .72 * np.maximum(incidence, 0.)**.71)
    noise = np.random.default_rng(seed).standard_normal((n, n))
    fine = gaussian_filter(noise, 1.15)
    coarse = gaussian_filter(noise, 8.0)
    # Material propio, no se distribuye el mosaico original ni el mapa del usuario.
    albedo = np.clip(.64 + .027 * fine / fine.std() + .045 * coarse / coarse.std(), .47, .77)
    rgb = np.clip((albedo * diffuse)[..., None] * np.array(tint) * 255.0, 0, 255)
    rgba = np.concatenate((rgb * hit[..., None], (hit * 255)[..., None]), axis=-1).astype('uint8')
    image = Image.fromarray(rgba).resize((256, 256), Image.Resampling.LANCZOS)
    rgba = np.asarray(image).copy()
    y, x = np.indices(rgba.shape[:2]); r = np.hypot(x - 127.5, y - 127.5)
    rgba[(r > 126.0) | (rgba[..., 3] < 2)] = 0
    return Image.fromarray(rgba)

if __name__ == '__main__':
    args = argparse.ArgumentParser(description=__doc__)
    args.add_argument('pds_zip', type=Path)
    args.add_argument('out', type=Path)
    args = args.parse_args()
    args.out.mkdir(parents=True, exist_ok=True)
    with ZipFile(args.pds_zip) as archive:
        for name, profile in DATA.items():
            portrait(archive, *profile).save(args.out / f'{name}-portrait.png', optimize=True)
