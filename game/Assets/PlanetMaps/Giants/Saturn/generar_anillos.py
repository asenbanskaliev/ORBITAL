"""Mantiene las siluetas y separa tres planos. No contiene mapas ajenos.

Coordenadas del renderer: +X derecha, +Y arriba, +Z cámara.
El plano estable comparte eje proyectado con saturn.gdshader.
"""
from pathlib import Path
import math
import numpy as np
from PIL import Image

ROOT = Path(__file__).parent
ROLL, TILT = -.21, .40  # orientación de la vista, no geometría orbital
INNER, OUTER = 1.20, 2.30  # PlanetFeatures, radios propios del juego
EXTENT_X, EXTENT_Y = 2.34, 1.31
WIDTH, HEIGHT = 960, 538
CR, SR, CT, ST = math.cos(ROLL), math.sin(ROLL), math.cos(TILT), math.sin(TILT)
S = np.array([-.56,.63,.60]); S /= np.linalg.norm(S)
N = np.array([-CT*SR,CT*CR,ST])
RADII = np.array([1.20,1.235,1.277,1.348,1.405,1.456,1.508,
                  1.566,1.646,1.705,1.76,1.804,1.89,1.933,1.964,
                  1.989,2.025,2.066,2.145,2.207,2.245,2.269,2.293,2.30])
DENSITIES = np.array([0,.09,.16,.22,.21,.36,.33,.51,.68,.78,.62,.75,.81,.76,.53,
                      .085,.065,.51,.68,.60,.29,.45,.17,0])

def smooth(a,b,t):
    v=np.clip((t-a)/(b-a),0,1)
    return v*v*(3-2*v)

def rho(r):
    # Perfil diseñado para el juego. La depresión grande evoca la división de
    # Cassini; la serie de números no representa radios ni albedos observados.
    grain = .94 + .020*np.sin(265*r) + .017*np.sin(103*r) + .015*np.cos(53*r)
    return np.interp(r,RADII,DENSITIES,left=0,right=0)*grain

def save(name, c, opacity):
    image = np.empty((*opacity.shape,4),dtype=np.uint8)
    image[...,:3] = np.clip(c * 255+.5,0,255).astype(np.uint8)
    image[...,3] = np.clip(opacity*255+.5,0,255).astype(np.uint8)
    Image.fromarray(image,'RGBA').save(ROOT/name,quality=82, alpha_quality=87, method=6)
    return image

x = ((np.arange(WIDTH)[None,:]+.5)/WIDTH*2-1)*EXTENT_X
y = (1-(np.arange(HEIGHT)[:,None]+.5)/HEIGHT*2)*EXTENT_Y
u = CR*x + SR*y
w = (-SR*x+CR*y)/ST
z = -w*CT
r = np.sqrt(u*u+w*w)
theta = np.arctan2(w,u)
# Oscilación radial no geométrica: tonos de partículas distintas por banda.
tone = .963+.043*np.cos(r*21)+.026*np.cos(r*68) + .011*np.sin(theta*5+r*13)
dsun = x*S[0] + y*S[1] + z*S[2]
miss = np.sqrt(np.maximum(r*r-dsun*dsun,0))
shadow = (1-smooth(.975,1.035,miss)) * (1-smooth(-.04,.02,dsun))
# Separa opacidad geométrica y luz: las zonas densas dispersan más luz
# visible fuera de la sombra. Dentro, queda un reflejo tenue y más neutro.
# Es un modelo visual propio, no una calibración fotométrica de Cassini.
density = np.clip(rho(r) / .81, 0, 1)
side_light = np.clip(.5 + .5 * dsun / np.maximum(r, INNER), 0, 1)
sunlit = tone[..., None] * (
    np.array([.87,.80,.69]) + density[..., None] * np.array([.055,.052,.045])
    + side_light[..., None] * np.array([.045,.040,.030])
)
indirect = tone[..., None] * (
    np.array([.19,.18,.17]) + density[..., None] * np.array([.035,.030,.025])
)
color = sunlit * (1-shadow[..., None]) + indirect * shadow[..., None]
# El medio texel de filtrado lineal se amplía con la inclinación.
# Reservar su margen dentro de los dos bordes para no teñir fuera.
edge = smooth(INNER+.011, INNER+.025, r) * (1-smooth(OUTER-.025, OUTER-.011, r))
opacity = np.clip(rho(r)*.87,0,.92)*edge
# Suavizar una costura de subpíxel sin duplicar la opacidad. Las dos
# fracciones solo coinciden sobre el eje común fuera del disco.
an = opacity * smooth(-.035,.035,z)
af = (opacity-an) / (1-an)
assert np.allclose(an + af*(1-an), opacity), 'el ecuador cambia alfa'
assert not np.any((an>0)&(af>0)&((x*x+y*y)<1)), 'corona ambigua sobre disco'
back = save('anillo-lejano.webp',color,af)
front = save('anillo-cercano.webp',color,an)
assert front[...,3].max()>150 and back[...,3].max()>150
assert not np.any((front[...,3]>0)&((r<INNER)|(r>OUTER))), 'anillo fuera de rango'

# Sombra inversa independiente del lienzo del anillo: rayos desde el disco
# hacia la misma luz ilustrativa del shader estático de Saturno.
width = 560
a = ((np.arange(width)[None,:]+.5)/width*2-1)
b = (1-(np.arange(width)[:,None]+.5)/width*2)
d2=a*a+b*b
c=np.sqrt(np.maximum(0,1-d2))
toward = a*S[0]+b*S[1]+c*S[2]
t = -(a*N[0]+b*N[1]+c*N[2])/np.dot(S,N)
h = np.sqrt((a+t*S[0])**2 + (b+t*S[1])**2 + (c+t*S[2])**2)
sat_alpha = .30*rho(h)*smooth(.0,.13,toward)*smooth(0,.023,t)*(1-smooth(.972,.997,d2))
save('sombra-en-disco.webp',np.array([.102,.067,.041]),sat_alpha)
assert float(sat_alpha.max())>.05 and not np.any(sat_alpha[d2>=1]>0)
