from pathlib import Path
from random import Random
R=Path(__file__).parent
def rect(x,y,w,h,fill,extra=''):
 return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{fill}" {extra}/>'
def path(d,f,s='none',w=1):
 return f'<path d="{d}" fill="{f}" stroke="{s}" stroke-width="{w}" stroke-linejoin="round"/>'
def circle(x,y,r,f,extra=''):
 return f'<circle cx="{x}" cy="{y}" r="{r}" fill="{f}" {extra}/>'
def text(x,y,t,size,color='#e7e8e2',weight=400):
 return f'<text x="{x}" y="{y}" font-family="DejaVu Sans,sans-serif" font-size="{size}" fill="{color}" font-weight="{weight}">{t}</text>'
head='''<svg xmlns="http://www.w3.org/2000/svg" width="1280" height="938" viewBox="0 0 1280 938">
<title>Dirección visual para la rampa adaptable de ORBITAL</title>
<desc>Boceto original: sujeción, apertura y ascenso; variante ancha y asimétrica al anochecer. No es una captura del juego.</desc>
<defs>
<linearGradient id="sky" x2="0" y2="1"><stop stop-color="#556d7a"/><stop offset="1" stop-color="#a8a99a"/></linearGradient>
<linearGradient id="dusk" x2="0" y2="1"><stop stop-color="#253646"/><stop offset="1" stop-color="#766e65"/></linearGradient>
<linearGradient id="floor" x2="0" y2="1"><stop stop-color="#59574b"/><stop offset="1" stop-color="#343732"/></linearGradient>
<linearGradient id="shell"><stop stop-color="#adada0"/><stop offset=".35" stop-color="#ebe7d7"/><stop offset="1" stop-color="#727b77"/></linearGradient>
<linearGradient id="face" x2="0" y2="1"><stop stop-color="#727971"/><stop offset="1" stop-color="#454b47"/></linearGradient>
<linearGradient id="fire" x2="0" y2="1"><stop stop-color="#fbf4d0"/><stop offset="1" stop-color="#d39261" stop-opacity="0"/></linearGradient>
<radialGradient id="smoke"><stop stop-color="#ded9c8" stop-opacity=".48"/><stop offset=".72" stop-color="#bfb9aa" stop-opacity=".35"/><stop offset="1" stop-color="#aca394" stop-opacity="0"/></radialGradient>
</defs>'''
def ship(cx,bottom,half,extra=False):
 x=cx
 s=f'<g transform="translate({x},{bottom})">'
 s+=path(f'M {-half+2} -16 L {-half} -25 L {-half} -125 L {-half+8} -145 Q 0 -170 {half-8} -145 L {half} -125 V -25 L {half-2} -16 Z','url(#shell)','#3d4846',1.8)
 s+=path(f'M {-half} -115 H {half} M {-half} -34 H {half}','none','#525f5b')
 s+=rect(-half,-51,2*half,13,'#6d7770', 'opacity=".48"')
 s+=rect(-8,-142,16,12,'#293c45','rx="4" stroke="#525d56"')
 for u in (-half+4,half-4):
  for v in (-48,-42,-37): s+=circle(u,v,.85,'#d7d4be')
 for k in ([-half//2,half//2] if extra else [0]):
  s+=path(f'M {k-9} -17 H {k+9} L {k+13} -1 H {k-13} Z','#313936','#101815')
  s+=path(f'M {k-12} -3 H {k+12} M {k-8} -12 H {k+8}','none','#8d9787')
 if extra:
  s+=path(f'M {half} -110 L {half+9} -125 Q {half+23} -128 {half+29} -113 L {half+31} -39 H {half} Z','url(#shell)','#41494a',1.5)
  s+=path(f'M {half+5} -39 H {half+26} L {half+28} -18 H {half+3} Z','#434b48','#262c2a')
 return s+'</g>'
def panel(x,y,k,title,note,phase,wide=False):
 w,h=608,374
 cx=287 if wide else 302
 half=50 if wide else 28
 l=cx-half-102; r=cx+half+(151 if wide else 102)
 ground=281; nozzle=265 if phase<2 else 224
 p=[f'<g transform="translate({x},{y})">',rect(0,0,w,h,'#22282b','rx="8"')]
 p += [rect(0,64,w,220,'url(#dusk)' if wide else 'url(#sky)'),
       path('M0 235 L62 217 121 227 174 211 215 231 272 217 356 229 427 210 507 228 608 219 V286 H0Z','#8a8b7c' if not wide else '#60635c'),
       path('M0 247 L48 240 110 252 185 239 248 252 301 237 351 248 431 236 518 251 608 239 V285 H0Z','#666e64' if not wide else '#515954'),
       rect(0,267,w,72,'url(#floor)')]
 rng=Random(72)
 for _ in range(225):
  a,b=rng.uniform(3,w-3),rng.uniform(267,336)
  p.append(circle(round(a,2),round(b,2),rng.choice([.35,.55,.85]),rng.choice(['#c4b8a0','#1b2620']), 'opacity=".19"'))
 p += [path(f'M{l-16} 283 H{r+12} L{r+49} 322 H{l+35} Z','#262c29'),
       path(f'M{l} 273 L{l+21} 264 H{r-19} L{r} 273 V300 H{l} Z','url(#face)','#313c37'),
       path(f'M{l} 273 H{r} M{l} 295 H{r}','none','#a0a18d',1.2)]
 slot=half+9
 p += [path(f'M{cx-slot} 267 H{cx+slot} L{cx+slot+6} 273 V299 H{cx-slot-6} V273Z','#222a29'),
       path(f'M{cx-slot} 267 L{cx-slot+4} 273 V292 H{cx-slot-6} V273Z','#5d6459'),
       path(f'M{cx+slot} 267 L{cx+slot+6} 273 V292 H{cx+slot-1} V273Z','#454f48')]
 for a,b in [(l+17,cx-slot-16),(cx+slot+18,r-18)]:
  for t in range(int(a),int(b),22):
   p.extend([path(f'M{t} 275 v20','none','#505a50'),circle(t+5,291,1.1,'#aaa992'),path(f'M{t+3} 270 h8','none','#bbb394',1.1)])
 if phase:
  p.append(path(f'M{cx-8} {nozzle-3} H{cx+8} Q{cx+9} {nozzle+23} {cx+16} 290 H{cx-12}Z','url(#fire)'))
  for j in range(14):
   a=cx+((j*37)%140)-24; b=295+((j*19)%23)
   p.append(f'<ellipse cx="{a}" cy="{b}" rx="{16+j*1.6}" ry="{9+j*.75}" fill="url(#smoke)"/>')
 p.append(ship(cx,nozzle,half,wide))
 for side in (-1,1):
  base=cx+side*(half+(76 if wide and side==1 else 57))
  tip=cx+side*half+side*(0 if phase==0 else (24 if phase==1 else 39))
  top=229 if phase==0 else (236 if phase==1 else 248)
  if wide and side==1:
   tip+=31
   top=220
  p += [path(f'M{base-13} 273 L{base-10} 247 H{base+11} L{base+15} 273Z','#4a544b','#292f2b',1.5),
        path(f'M{base} 253 L{base-side*11} {top+8} L{tip} {top}','none','#2f3a34',8.7),
        path(f'M{base} 251 L{base-side*11} {top+6} L{tip} {top-2}','none','#879182',2.4),
        circle(base,251,5,'#252d29'),circle(base,251,2.1,'#a6ab96'),
        rect(tip-2,top-5,4,10,'#b3b19a','rx="1"'),
        circle(base+side*6,263,1.7,'#c7c293' if phase==0 else '#aacdb7')]
 if phase==0 and not wide:
  p+= [path(f'M{cx-half} 229 H{cx-half-58} L{cx-half-76} 209 H{cx-half-119}','none','#d2d6c6',1),
       text(cx-half-124,203,'Apoyo al casco',13)]
 if phase==1:
  p+=[path(f'M{cx+half+26} 236 H{cx+half+52} L{cx+half+75} 208 H{cx+half+120}','none','#e3e1cb',1),text(cx+half+76,200,'Brazo replegado',13)]
 p+=[rect(0,338,w,36,'#242b2a'),text(17,361,note,13,'#bfc9bf'),text(17,27,k,12,'#a8b8ac',700),text(17,51,title,22),'</g>']
 return ''.join(p)
svg=head+rect(0,0,1280,938,'#151c1d')+text(22,38,'ORBITAL  /  ESTUDIO DE RAMPA',24,weight=700)+text(22,65,'Boceto 2D original · contacto, apertura y lectura en pantalla',16,'#a7b6ac')
svg+=panel(22,85,'01  ·  DÍA','Sujeta','Los apoyos tocan la estructura. La salida queda libre.',0)
svg+=panel(650,85,'02  ·  DÍA','Abriendo','La nave no sube durante el recorrido de los brazos.',1)
svg+=panel(22,479,'03  ·  DÍA','Liberada','Se ve aire entre la nave y los apoyos. El humo queda abajo.',2)
svg+=panel(650,479,'04  ·  ANOCHECER','Variante asimétrica','La base gana ancho solo donde lo pide la geometría baja.',0,True)
svg+=text(22,894,'Hormigón mate · juntas discretas · pivotes legibles · luz de inspección tenue',16,'#d1d9cb',700)
svg+=text(22,920,'Propuesta de arte, no captura de Windows ni prueba de colisión.',14,'#a7b6ac')+'</svg>'
(R/'launch-pad-visual-study.svg').write_text(svg,encoding='utf-8')
