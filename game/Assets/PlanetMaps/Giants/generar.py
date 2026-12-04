"""Regenera los albedos atmosféricos originales. Python 3 + NumPy + Pillow (solo herramientas de autoría)."""
from pathlib import Path
import numpy as np
from PIL import Image

W, H = 1024, 512
u = (np.arange(W)[None, :] + .5) / W
v = (np.arange(H)[:, None] + .5) / H
lat0 = 90 - v * 180
d2r = np.pi / 180
tau = 2*np.pi
out = Path(__file__).parent

def field(u, lat, seed, start=1):
    """Ondas longitudinales periódicas: continuidad a ambos lados de la costura."""
    rng = np.random.default_rng(seed)
    q = np.zeros(np.broadcast_shapes(u.shape, lat.shape))
    for k in range(24):
        phase = rng.uniform(-np.pi, np.pi)
        a = int(rng.integers(start, start + 13))
        b = rng.uniform(2, 14)
        q += np.sin(tau*a*u + b*lat*d2r + phase) / (1 + k/3)
    return q * .39

def rgbhex(value):
    return [int(value[i:i+2],16)/255 for i in (0,2,4)]

def scale_color(x, values):
    knots, colors = zip(*values)
    radiance = np.array([rgbhex(c) for c in colors])
    return np.stack([np.interp(x,knots,radiance[:, i]) for i in range(3)], axis=-1)

def mix(a, b, t):
    return a * (1 - t[..., None]) + np.asarray(b) * t[..., None]

def shelf(x, a, b):
    t = np.clip((x-a)/(b-a), 0, 1)
    return t*t*(3-2*t)

def vortex(lon, lat, u0, latc, w, h, spin):
    x = ((lon-u0+.5)%1-.5)/w; y = (lat-latc)/h
    radius = x*x + y*y
    angle = spin*np.exp(-radius*.84)
    t = np.arctan2(y, x)-angle
    return (u0+np.sqrt(radius)*np.cos(t)*w, latc+np.sqrt(radius)*np.sin(t)*h, radius, t)

def render(name, seed, bands, palette, amplitude, sharpness, spot=None):
    if spot:
        pu, plat, r, angle = vortex(u, lat0, *spot)
    else:
        pu, plat = u, lat0
    cap = np.cos(np.clip(np.abs(plat)/90, 0, 1)*np.pi/2)
    broad = field(pu,plat,seed)
    fine = field(pu+.012*broad,plat,seed+17, start=16)
    edge = field(pu+.021*broad,plat*2,seed+11,start=6)
    y = plat + (broad + .34*fine)*amplitude*cap
    jet = .02 + 0.02*np.sin(y*.31)
    for center, width, depth in bands:
        jet += depth*np.exp(-np.power(np.abs(y-center)/width, sharpness))
    color = scale_color(jet + .05*broad*cap + fine*.025*cap, palette)
    if name == 'jupiter':
        perimeter = np.exp(-2.2*(np.sqrt(r)-.74)**2)
        swirls = np.sin( angle*2 + 19*np.sqrt(r) + 2.4*edge)
        eye = mix(np.array(rgbhex('C77555')),rgbhex('D99572'),shelf(swirls,-.7,.76)*.55)
        color = mix(color,eye,.97*(1-shelf(r,.49,1.15)))
        color = mix(color,rgbhex('DFB697'), .105*perimeter*(1-shelf(r,1,1.8))*(.5+.5*swirls))
    elif name == 'uranus':
        # Bruma polar estacional, no casquete terrestre ni hielo superficial.
        color = mix(color,rgbhex('C4D8C6'),.64*shelf(plat + broad*3,45,75))
    elif name == 'neptune':
        # Rasgo atmosférico ilustrativo; no se presenta como tormenta permanente.
        color = mix(color,rgbhex('66839B'),.40*(1-shelf(r,.28,1.35)))
        flecks = shelf(.4 + .44*broad + .38*fine,.77,1.17)
        color = mix(color,rgbhex('CDDFE4'),flecks*.43*np.exp(-((y+27)/11)**2))
    arr = np.uint8(np.clip(color*255+.5,0,255))
    Image.fromarray(arr,'RGB').save(out/f'{name}-nubes.webp',quality=89,method=6)

render('jupiter',82,[(-62,9,.17),(-50,3,.29),(-40,11,.10),(-27,6.8,.89),
    (-16,3.8,.31),(-12,3,.41),(0,7,.14),(11,4.2,.89),(19,4.0,.62),
    (34,3.8,.41),(44,7.5,.20),(55,4.3,.31),(65,8,.13)],
    [(-.09,'EFE3D0'),(.15,'E9D1B4'),(.36,'D1B7A1'),(.55,'BE9A85'),(.91,'9E725C'),(1.4,'875A4D')],
    2.5, 2.35, (.545,-22,.052,6.7,2.4))

render('saturn',12,[(-58,7,.2),(-38,6,.12),(-27,7,.21),(-16,3,.22),(-4,7,.09),(12,5,.16),
    (20,3,.13),(34,6,.17),(49,5,.21),(62,8,.13),(77,8,.26)],
    [(-.1,'EFDFC2'),(.05,'E5D2A9'),(.22,'CDAD85'),(.40,'B09D87')], .92, 1.65)

render('uranus',59,[(-55,9,.05),(-30,4,.055),(-14,8,.023),(16,7,.04),(31,8,.035),(51,6,.04)],
    [(-.10,'B2D7CF'),(.09,'A0CBCB'),(.24,'91B9BF'),(.40,'83B3BC')], .58, 2.)

render('neptune',314,[(-55,11,.10),(-34,4,.065),(-25,7,.055),(-9,6,.055),(15,5,.08),(35,8,.08),(57,9,.10)],
    [(-.10,'ABCED6'),(.09,'93BAC9'),(.26,'82A7BE'),(.42,'7295AC')], 1.2, 2.2, (.565,-24,.049,8,2.15))
