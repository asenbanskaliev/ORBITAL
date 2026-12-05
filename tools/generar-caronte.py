from pathlib import Path
import numpy as np
from PIL import Image
from scipy import ndimage
import hashlib

w, h = 2048, 1024
n = 768
mvic = np.memmap('mvic-charon.img', dtype='<f4', mode='r', shape=(4, 1904, 3808))
verified = np.ones((1904, 3808), dtype=bool)
for b in (2, 3):
    channel = mvic[b]
    verified &= np.isfinite(channel) & (channel > 0.01) & (channel < 2)
# Se reserva margen frente al borde suavizado de la fuente web (4°) y
# frente al muestreo bilineal. No se usa un umbral de color de la imagen.
mask = np.array(Image.fromarray(verified.astype('float32')).resize((w,h), Image.Resampling.BOX)) > .999
safe_distance = ndimage.distance_transform_edt(np.concatenate((mask,mask,mask), axis=1))[:,w:2*w]
# Segunda evidencia independiente: LORRI/MVIC pancromático PDS.
# Los ceros no son superficie. Nunca se muestra crominancia donde sólo hay LORRI.
lorri = np.memmap('lorri-charon.img', dtype='uint8', mode='r', shape=(6347,12693))
mono_ok = np.array(Image.fromarray((lorri > 0).astype('float32'))
                   .resize((w,h), Image.Resampling.BOX)) > .999
safe_mono = ndimage.distance_transform_edt(np.concatenate((mono_ok,mono_ok,mono_ok), axis=1))[:,w:2*w]
tex = np.asarray(Image.open('fuente-charon.webp').convert('RGB'), dtype='float32') / 255.
# Vista ortográfica fija de la cara bien observada: 5° este / 35° norte.
span = (np.arange(n, dtype='float64')+.5 - n/2) / (n*.491)
x, y = np.meshgrid(span, -span)
r = np.hypot(x, y)
z = np.sqrt(np.maximum(0., 1-x*x-y*y))
lon0, lat0 = np.deg2rad((5.,35.))
lat = np.arcsin(np.clip(y * np.cos(lat0) + z * np.sin(lat0), -1., 1.))
lon = lon0 + np.arctan2(x,z * np.cos(lat0) - y*np.sin(lat0))
u = ((lon / (2*np.pi) + .5) % 1.) * w - .5
v = (.5 - lat / np.pi) * h - .5
coords = (v,u)
safe = ndimage.map_coordinates(safe_distance, coords, order=1, mode='grid-wrap')
# Borde cromático corto y suave: no induce un salto de color.
def suave(t):
    t = np.clip(t, 0., 1.)
    return t * t * (3. - 2. * t)
colour_weight = suave((safe - 30.) / 20.)
mono = ndimage.map_coordinates(safe_mono, coords, order=1, mode='grid-wrap')
coverage_distance = np.maximum(mono, safe)
# Factor ilustrativo suave para dar forma al albedo; no es solar/medido.
light = np.array([-.48,.67,.56]); light /= np.linalg.norm(light)
signed_angle = x*light[0]+y*light[1]+z*light[2]
angle = np.maximum(0., signed_angle)
# Se funde sólo hacia el interior observado, no se añade color ni terreno.
# La transición es más ancha en la zona inferior en penumbra, donde un
# corte duro parecía dibujar un creciente negro donde faltan datos.
blend_width = 28. + 48. * suave((-signed_angle + .06) / .34)
mask_weight = suave((coverage_distance - 30.) / blend_width)
illumination = np.sqrt(.015 + .985 * angle)
rgb = np.stack([ndimage.map_coordinates(tex[:,:,i],coords, order=1,mode='grid-wrap') for i in range(3)],axis=-1)
gray = rgb @ np.array([.2126,.7152,.0722])
rgb = gray[:,:,None] + (rgb - gray[:,:,None]) * colour_weight[:,:,None]
rgba = np.concatenate((rgb * illumination[:,:,None], (mask_weight * np.clip((1-r)*n*.491+.5, 0., 1.))[:,:,None]),axis=2)
rgba8 = np.round(np.clip(rgba,0,1)*255).astype('uint8')
rgba8[rgba8[:,:,3] == 0, :3] = 0  # También borra los píxeles no representados del archivo.
img = Image.fromarray(rgba8)
img.save('caronte-observado.webp', lossless=True, quality=80, exact=True)
preview = Image.new('RGBA', img.size,(7,9,16,255))
preview.alpha_composite(img)
preview.convert('RGB').resize((512,512)).save('caronte-estudio.png')
print(f'Cobertura RAW equirectangular {verified.mean():.5f}; fracción útil del disco {(rgba8[:,:,3]>0).sum()/(r<1).sum():.5f}; zonas excluidas {( (r<1)&(rgba8[:,:,3]==0)).sum()}')
for f in ('fuente-charon.webp','mvic-charon.img','lorri-charon.img','caronte-observado.webp'):
    print(hashlib.sha256(Path(f).read_bytes()).hexdigest(),f)
