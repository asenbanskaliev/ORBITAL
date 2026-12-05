// Arte original de ORBITAL: perfiles de revolución en vista ortográfica.
// Las unidades de dibujo no son medidas de ingeniería.
import { readFileSync, writeFileSync } from 'node:fs';

const profiles = {
  "capsule-small": [
    9,
    27,
    16,
    30,
    100,
    49,
    108,
    52,
    114,
    54,
    120,
    54
  ],
  "tank-2x4": [
    0,
    54,
    256,
    54
  ],
  "decoupler-2x1": [
    0,
    54,
    64,
    54
  ],
  "engine-hawk": [
    47,
    18,
    54,
    19.5,
    65,
    22.7,
    76,
    26.8,
    88,
    32.8,
    101,
    40.5,
    112,
    49,
    120,
    49
  ]
};
const templates = {
  "capsule-small": "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"128\" height=\"128\" viewBox=\"0 0 128 128\">\n<defs>\n <linearGradient id=\"shell\" x1=\"0%\" y1=\"0%\" x2=\"100%\" y2=\"0%\"><stop stop-color=\"#656f73\"/><stop offset=\".14\" stop-color=\"#a7afb1\"/><stop offset=\".31\" stop-color=\"#d8d9d3\"/><stop offset=\".49\" stop-color=\"#c1c5c2\"/><stop offset=\".73\" stop-color=\"#9ca5a8\"/><stop offset=\".90\" stop-color=\"#78878e\"/><stop offset=\"1\" stop-color=\"#55646c\"/></linearGradient>\n <linearGradient id=\"rim\" x1=\"0%\" y1=\"0%\" x2=\"100%\" y2=\"0%\"><stop stop-color=\"#323d45\"/><stop offset=\".23\" stop-color=\"#818c90\"/><stop offset=\".41\" stop-color=\"#adb5b5\"/><stop offset=\".72\" stop-color=\"#647077\"/><stop offset=\"1\" stop-color=\"#333f48\"/></linearGradient>\n <linearGradient id=\"graphite\" x1=\"0%\" y1=\"0%\" x2=\"100%\" y2=\"0%\"><stop stop-color=\"#202d37\"/><stop offset=\".25\" stop-color=\"#4f5c64\"/><stop offset=\".43\" stop-color=\"#66737b\"/><stop offset=\".76\" stop-color=\"#485862\"/><stop offset=\"1\" stop-color=\"#21303b\"/></linearGradient>\n <linearGradient id=\"glass\" x2=\"0%\" y2=\"100%\"><stop stop-color=\"#638091\"/><stop offset=\".29\" stop-color=\"#2c485b\"/><stop offset=\"1\" stop-color=\"#132633\"/></linearGradient>\n</defs>\n<path fill=\"url(#shell)\" d=\"__PROFILE__\"/>\n<path fill=\"url(#graphite)\" d=\"M39 9Q42 3 49 3H79Q86 3 89 9L90 15H38Z\"/>\n<path fill=\"url(#rim)\" d=\"M43 5H84L86 9H41Z\"/>\n<path fill=\"none\" stroke=\"#f8f6df\" opacity=\".23\" stroke-width=\"1.25\" d=\"M39 18L17 102\"/>\n<path fill=\"#adb0aa\" fill-opacity=\".29\" stroke=\"#59656a\" stroke-opacity=\".77\" stroke-width=\".8\" d=\"M55 35Q63 30 72 35L82 81Q82 87 77 88H52Q48 87 48 81Z\"/>\n<path fill=\"#c6ccca\" stroke=\"#666f73\" stroke-width=\".85\" d=\"M54 43L63 41L72 43L72 54L64 57L55 55Z\"/>\n<path fill=\"url(#glass)\" d=\"M56 44L63 43L70 44V52L64 55L57 53Z\"/>\n<path fill=\"#344b56\" stroke=\"#a8b2ad\" stroke-width=\"1\" d=\"M39 40L46 36L48 39L44 51L35 53Z\"/>\n<path fill=\"#68777b\" d=\"M62 75H67V77H62Z\"/>\n<path fill=\"none\" stroke=\"#657478\" opacity=\".68\" stroke-width=\".7\" d=\"M31 49L20 99M96 35L108 98M19 93Q31 91 42 91M83 91Q98 91 108 93\"/>\n<path fill=\"none\" stroke=\"#929b92\" stroke-width=\"1\" d=\"M25 86h9m-6 3h7\"/>\n<path fill=\"url(#graphite)\" d=\"M12 108H116L118 115V122H10V115Z\"/>\n<path fill=\"url(#rim)\" d=\"M10 121H118V128H10Z\"/>\n<path stroke=\"#b6bcba\" stroke-opacity=\".58\" stroke-width=\"1\" d=\"M13 122.5H115\"/>\n<path fill=\"none\" stroke=\"#aab4ae\" stroke-width=\".7\" opacity=\".6\" d=\"M22 110l-2 7m18-7l-1 7m19-7v7m16-7v7m18-7l1 7m16-7l2 7\"/>\n</svg>\n",
  "tank-2x4": "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"128\" height=\"256\" viewBox=\"0 0 128 256\">\n<defs>\n <linearGradient id=\"shell\" x1=\"0%\" y1=\"0%\" x2=\"100%\" y2=\"0%\"><stop stop-color=\"#656f73\"/><stop offset=\".14\" stop-color=\"#a7afb1\"/><stop offset=\".31\" stop-color=\"#d8d9d3\"/><stop offset=\".49\" stop-color=\"#c1c5c2\"/><stop offset=\".73\" stop-color=\"#9ca5a8\"/><stop offset=\".90\" stop-color=\"#78878e\"/><stop offset=\"1\" stop-color=\"#55646c\"/></linearGradient>\n <linearGradient id=\"rim\" x1=\"0%\" y1=\"0%\" x2=\"100%\" y2=\"0%\"><stop stop-color=\"#323d45\"/><stop offset=\".23\" stop-color=\"#818c90\"/><stop offset=\".41\" stop-color=\"#adb5b5\"/><stop offset=\".72\" stop-color=\"#647077\"/><stop offset=\"1\" stop-color=\"#333f48\"/></linearGradient>\n <linearGradient id=\"graphite\" x1=\"0%\" y1=\"0%\" x2=\"100%\" y2=\"0%\"><stop stop-color=\"#202d37\"/><stop offset=\".25\" stop-color=\"#4f5c64\"/><stop offset=\".43\" stop-color=\"#66737b\"/><stop offset=\".76\" stop-color=\"#485862\"/><stop offset=\"1\" stop-color=\"#21303b\"/></linearGradient>\n \n</defs>\n<path fill=\"url(#shell)\" d=\"__PROFILE__\"/>\n<path fill=\"#f3f1de\" opacity=\".16\" d=\"M32 16H57V240H32Z\"/>\n<path fill=\"#243d48\" opacity=\".13\" d=\"M91 16H112V240H91Z\"/>\n<path fill=\"none\" stroke=\"#5d6871\" stroke-width=\"1.15\" opacity=\".58\" d=\"M13 21H115m-102 60h102m-102 104h102m-102 51h102M95 22V235\"/>\n<path fill=\"none\" stroke=\"#ecebe0\" stroke-width=\".9\" opacity=\".51\" d=\"M14 23H114M14 83H114M14 187H114M14 238H114\"/>\n<path fill=\"#5a676c\" opacity=\".7\" d=\"M31 98H48V100H31Z M31 102H41V103H31Z M31 106H46V107H31Z\"/>\n<path fill=\"#647a83\" d=\"M14 154H114V160H14Z\" opacity=\".46\"/>\n<path fill=\"#bc845f\" d=\"M21 151H29V160H21Z\" opacity=\".82\"/>\n<path fill=\"#738489\" stroke=\"#58676c\" stroke-width=\".7\" d=\"M89 123H102V145H89Z\"/>\n<path fill=\"none\" stroke=\"#aeb4ac\" stroke-width=\".85\" d=\"M91 126H99m-8 3h6m-6 12h8\"/>\n<path fill=\"url(#rim)\" d=\"M10 0H118V8H10ZM10 248H118V256H10Z\"/>\n<path stroke=\"#c1c6bf\" stroke-opacity=\".53\" stroke-width=\"1\" d=\"M12 2.5H116M12 249.5H116\"/>\n<path fill=\"none\" stroke=\"#4e5e67\" opacity=\".8\" stroke-width=\".8\" d=\"M13 10H115M13 246H115\"/>\n<path fill=\"none\" stroke=\"#cbd1c9\" opacity=\".44\" stroke-width=\"1.2\" stroke-linecap=\"round\" d=\"M19 5h.2m13 0h.2m13 0h.2m16 0h.2m16 0h.2m13 0h.2m13 0h.2 M19 252h.2m13 0h.2m13 0h.2m16 0h.2m16 0h.2m13 0h.2m13 0h.2\"/>\n</svg>\n",
  "decoupler-2x1": "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"128\" height=\"64\" viewBox=\"0 0 128 64\">\n<defs>\n <linearGradient id=\"shell\" x1=\"0%\" y1=\"0%\" x2=\"100%\" y2=\"0%\"><stop stop-color=\"#656f73\"/><stop offset=\".14\" stop-color=\"#a7afb1\"/><stop offset=\".31\" stop-color=\"#d8d9d3\"/><stop offset=\".49\" stop-color=\"#c1c5c2\"/><stop offset=\".73\" stop-color=\"#9ca5a8\"/><stop offset=\".90\" stop-color=\"#78878e\"/><stop offset=\"1\" stop-color=\"#55646c\"/></linearGradient>\n <linearGradient id=\"rim\" x1=\"0%\" y1=\"0%\" x2=\"100%\" y2=\"0%\"><stop stop-color=\"#323d45\"/><stop offset=\".23\" stop-color=\"#818c90\"/><stop offset=\".41\" stop-color=\"#adb5b5\"/><stop offset=\".72\" stop-color=\"#647077\"/><stop offset=\"1\" stop-color=\"#333f48\"/></linearGradient>\n <linearGradient id=\"graphite\" x1=\"0%\" y1=\"0%\" x2=\"100%\" y2=\"0%\"><stop stop-color=\"#202d37\"/><stop offset=\".25\" stop-color=\"#4f5c64\"/><stop offset=\".43\" stop-color=\"#66737b\"/><stop offset=\".76\" stop-color=\"#485862\"/><stop offset=\"1\" stop-color=\"#21303b\"/></linearGradient>\n \n</defs>\n<path fill=\"url(#graphite)\" d=\"__PROFILE__\"/>\n<path fill=\"url(#rim)\" d=\"M10 0H118V9H10ZM10 55H118V64H10Z\"/>\n<path stroke=\"#c1c6bf\" stroke-opacity=\".56\" stroke-width=\"1\" d=\"M12 2.5H116M12 57.5H116\"/>\n<path fill=\"#1b2730\" opacity=\".69\" d=\"M11 30H117V36H11Z\"/>\n<path fill=\"#78888b\" opacity=\".63\" d=\"M11 36H117V38H11Z\"/>\n<path fill=\"none\" stroke=\"#829095\" stroke-opacity=\".57\" stroke-width=\".8\" d=\"M20 11v17m16-17v17m19-17v17m19-17v17m19-17v17m15-17v17m-88 12v13m16-13v13m19-13v13m19-13v13m19-13v13m15-13v13\"/>\n<path fill=\"#c69261\" d=\"M23 27h6v3h-6ZM49 27h6v3h-6ZM73 27h6v3h-6ZM99 27h6v3h-6Z\"/>\n<path fill=\"#9ca8a9\" opacity=\".70\" d=\"M28 16h6v2h-6Zm41 29h10v2H69Z\"/>\n<path fill=\"none\" stroke=\"#c9d0c7\" stroke-width=\"1.4\" stroke-opacity=\".65\" stroke-linecap=\"round\" d=\"M18 5h.2m15 0h.2m15 0h.2m15 0h.2m15 0h.2m15 0h.2m15 0h.2 M18 61h.2m15 0h.2m15 0h.2m15 0h.2m15 0h.2m15 0h.2m15 0h.2\"/>\n</svg>\n",
  "engine-hawk": "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"128\" height=\"128\" viewBox=\"0 0 128 128\">\n<defs>\n <linearGradient id=\"shell\" x1=\"0%\" y1=\"0%\" x2=\"100%\" y2=\"0%\"><stop stop-color=\"#656f73\"/><stop offset=\".14\" stop-color=\"#a7afb1\"/><stop offset=\".31\" stop-color=\"#d8d9d3\"/><stop offset=\".49\" stop-color=\"#c1c5c2\"/><stop offset=\".73\" stop-color=\"#9ca5a8\"/><stop offset=\".90\" stop-color=\"#78878e\"/><stop offset=\"1\" stop-color=\"#55646c\"/></linearGradient>\n <linearGradient id=\"rim\" x1=\"0%\" y1=\"0%\" x2=\"100%\" y2=\"0%\"><stop stop-color=\"#323d45\"/><stop offset=\".23\" stop-color=\"#818c90\"/><stop offset=\".41\" stop-color=\"#adb5b5\"/><stop offset=\".72\" stop-color=\"#647077\"/><stop offset=\"1\" stop-color=\"#333f48\"/></linearGradient>\n <linearGradient id=\"graphite\" x1=\"0%\" y1=\"0%\" x2=\"100%\" y2=\"0%\"><stop stop-color=\"#202d37\"/><stop offset=\".25\" stop-color=\"#4f5c64\"/><stop offset=\".43\" stop-color=\"#66737b\"/><stop offset=\".76\" stop-color=\"#485862\"/><stop offset=\"1\" stop-color=\"#21303b\"/></linearGradient>\n <linearGradient id=\"bell\" x1=\"0%\" y1=\"0%\" x2=\"100%\" y2=\"0%\"><stop stop-color=\"#343943\"/><stop offset=\".19\" stop-color=\"#646c6b\"/><stop offset=\".36\" stop-color=\"#a9a59a\"/><stop offset=\".48\" stop-color=\"#929388\"/><stop offset=\".76\" stop-color=\"#606b70\"/><stop offset=\"1\" stop-color=\"#303d46\"/></linearGradient>\n</defs>\n<path fill=\"url(#rim)\" d=\"M10 0H118V9H10Z\"/>\n<path stroke=\"#bdc5be\" stroke-opacity=\".54\" stroke-width=\"1\" d=\"M12 2.5H116\"/>\n<path fill=\"url(#graphite)\" d=\"M10 9H118V21Q115 26 109 28H19Q13 26 10 21Z\"/>\n<path fill=\"none\" stroke=\"#99a39f\" stroke-opacity=\".67\" stroke-width=\"1.25\" d=\"M16 12H112M18 22H110\"/>\n<path fill=\"url(#rim)\" d=\"M36 28H92L86 36H42Z\"/>\n<path fill=\"url(#graphite)\" d=\"M45 35H83V51H45Z\"/>\n<path fill=\"none\" stroke=\"#a5a9a0\" stroke-width=\"2.8\" d=\"M29 22V37Q30 42 35 44L45 47M95 23V36Q95 41 90 44L83 47\"/>\n<path fill=\"none\" stroke=\"#b28872\" stroke-width=\"2.1\" d=\"M40 23V33L50 40M88 23V33L78 41\"/>\n<path fill=\"url(#bell)\" d=\"__PROFILE__\"/>\n<path fill=\"none\" stroke=\"#b3b0a4\" stroke-opacity=\".55\" stroke-width=\"1.25\" d=\"M45 54H83M41 65H87M37 76H91M31 88H97M24 101H104M16 114H112\"/>\n<path fill=\"none\" stroke=\"#d3cab8\" stroke-opacity=\".37\" stroke-width=\"1\" d=\"M49 51Q45 80 28 113M57 51Q55 82 45 113\"/>\n<path fill=\"url(#rim)\" d=\"M15 114H113V121H15Z\"/>\n<path fill=\"#253238\" d=\"M17 121H111L107 124H21Z\"/>\n</svg>\n"
};

function lathe(profile) {
  const points = Array.from({length: profile.length / 2}, (_, i) => [profile[i*2], profile[i*2+1]]);
  if (points.some(([y, r], i) => r <= 0 || r >= 64 || i > 0 && y <= points[i-1][0]))
    throw new Error('Perfil fuera de huella o en orden incorrecto.');
  return 'M' + [...points.map(([y,r]) => `${64-r} ${y}`),
    ...points.slice().reverse().map(([y,r]) => `${64+r} ${y}`)].join('L') + 'Z';
}

for (const [part, profile] of Object.entries(profiles)) {
  const path = new URL(`${part}.svg`, import.meta.url);
  const output = templates[part].replace('__PROFILE__', lathe(profile));
  // Todos los planos de unión de este conjunto cierran el mismo radio.
  const heights = {'capsule-small': 128, 'tank-2x4': 256, 'decoupler-2x1': 64, 'engine-hawk': 128};
  const h = heights[part];
  const joinAtTop = part !== 'capsule-small';
  const joinAtBottom = part !== 'engine-hawk';
  if ((joinAtTop && !output.includes('M10 0H118V')) ||
      (joinAtBottom && !output.includes(`V${h}H10Z`)))
    throw new Error(`El plano de unión de ${part} no comparte el diámetro de montaje.`);
  if (process.argv.includes('--write'))
    writeFileSync(path, output);
  else if (readFileSync(path, 'utf8').replaceAll('\r\n', '\n') !== output)
    throw new Error(`El perfil versionado de ${part} no corresponde al generador.`);
}
// El catálogo usa el mismo perfil de depósito con un encuadre cuadrado.
const tankIcon = templates['tank-2x4'].replace('__PROFILE__', lathe(profiles['tank-2x4']))
  .replace('width="128" height="256" viewBox="0 0 128 256"',
    'width="128" height="128" viewBox="-64 0 256 256"');
const iconPath = new URL('tank-2x4-icon.svg', import.meta.url);
if (process.argv.includes('--write'))
  writeFileSync(iconPath, tankIcon);
else if (readFileSync(iconPath, 'utf8').replaceAll('\r\n', '\n') !== tankIcon)
  throw new Error('El encuadre de catálogo no corresponde al perfil de depósito.');
const tank = templates['tank-2x4'].replace('__PROFILE__', lathe(profiles['tank-2x4']));
const narrowTank = tank.replace('width="128" height="256"', 'width="64" height="128"');
const narrowIcon = narrowTank.replace('width="64" height="128" viewBox="0 0 128 256"',
  'width="128" height="128" viewBox="-64 0 256 256"');
for (const [file, svg] of Object.entries({
  'tank-1x2.svg': narrowTank,
  'tank-1x2-icon.svg': narrowIcon,
  'engine-kolibri.svg': "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"64\" height=\"64\" viewBox=\"0 0 64 64\"><defs>\n<linearGradient id=\"frame\" x1=\"0%\" y1=\"0%\" x2=\"0%\" y2=\"100%\"><stop stop-color=\"#b3bcb8\"/><stop offset=\".34\" stop-color=\"#677982\"/><stop offset=\"1\" stop-color=\"#303e49\"/></linearGradient>\n<linearGradient id=\"bell\" x1=\"0%\" y1=\"0%\" x2=\"100%\" y2=\"0%\"><stop stop-color=\"#35434c\"/><stop offset=\".30\" stop-color=\"#a1a39a\"/><stop offset=\".55\" stop-color=\"#848983\"/><stop offset=\"1\" stop-color=\"#303d44\"/></linearGradient></defs>\n<path d=\"M5 0H59V5H5Z\" fill=\"url(#bell)\"/>\n<path d=\"M5 6H59V12L55 15H9L5 12Z\" fill=\"url(#frame)\"/>\n<path d=\"M20 14H44V31H20Z\" fill=\"url(#bell)\"/>\n<path d=\"M13 11V21L20 26m24 0 7-5v-6\" fill=\"none\" stroke=\"#958571\" stroke-width=\"1.5\"/>\n<path d=\"M23 27L21 34L18.6 43L15.6 50L12 56L12 60L52 60L52 56L48.4 50L45.4 43L43 34L41 27Z\" fill=\"url(#bell)\"/>\n<path d=\"M21 34H43M18 45H46M16 50H48M12 57H52\" fill=\"none\" stroke=\"#afa79b\" stroke-opacity=\".68\" stroke-width=\".7\"/>\n<path d=\"M12 59H52L50 62H14Z\" fill=\"#222e37\"/>\n</svg>\n",
  'strut-1x1.svg': "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"64\" height=\"64\" viewBox=\"0 0 64 64\"><defs>\n<linearGradient id=\"frame\" x1=\"0%\" y1=\"0%\" x2=\"0%\" y2=\"100%\"><stop stop-color=\"#b3bcb8\"/><stop offset=\".34\" stop-color=\"#677982\"/><stop offset=\"1\" stop-color=\"#303e49\"/></linearGradient>\n<linearGradient id=\"bell\" x1=\"0%\" y1=\"0%\" x2=\"100%\" y2=\"0%\"><stop stop-color=\"#35434c\"/><stop offset=\".30\" stop-color=\"#a1a39a\"/><stop offset=\".55\" stop-color=\"#848983\"/><stop offset=\"1\" stop-color=\"#303d44\"/></linearGradient></defs>\n<path d=\"M0 21H8L12 24H52L56 21H64V43H56L52 40H12L8 43H0Z\" fill=\"url(#frame)\"/>\n<path d=\"M9 29H55V35H9Z\" fill=\"#273743\"/>\n<path d=\"M10 26H54M10 38H54\" fill=\"none\" stroke=\"#a1ada9\" stroke-opacity=\".65\" stroke-width=\".7\"/>\n<path d=\"M4 23V41M60 23V41\" fill=\"none\" stroke=\"#b3b9ab\" stroke-width=\"1.1\"/>\n<path d=\"M3 27h3m-3 10h3m52-10h3m-3 10h3\" stroke=\"#3b4950\" stroke-width=\"1\"/>\n<path d=\"M19 30L23 34L27 30M35 30L39 34L43 30\" fill=\"none\" stroke=\"#869398\" stroke-width=\"1\"/>\n</svg>\n",
})) {
  const path = new URL(file, import.meta.url);
  if (process.argv.includes('--write')) writeFileSync(path, svg);
  else if (readFileSync(path, 'utf8').replaceAll('\r\n', '\n') !== svg)
    throw new Error(`El perfil de ${file} no corresponde al generador.`);
}
const profileDefs = templates['tank-2x4'].split('<defs>')[1].split('</defs>')[0];
function longTank(w,h){
 const c=w/2,x=10*w/128,r=w-x;
 const bands=[36,129,257,386,h-36];
 return `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="0 0 ${w} ${h}">
<defs>${profileDefs}</defs>
<path fill="url(#shell)" d="M${x} 0H${r}V${h}H${x}Z"/>
<path fill="#f3f1de" opacity=".14" d="M${w*.27} 18H${w*.45}V${h-18}H${w*.27}Z"/>
<path fill="#334551" opacity=".14" d="M${w*.72} 18H${r-3}V${h-18}H${w*.72}Z"/>
<path fill="none" stroke="#64717a" opacity=".7" stroke-width="1.25" d="${bands.map(y=>`M${x+4} ${y}H${r-4}`).join("")}M${w*.74} 37V${h-37}"/>
<path fill="none" stroke="#edeadf" opacity=".48" stroke-width=".8" d="${bands.map(y=>`M${x+4} ${y+1.6}H${r-4}`).join("")}"/>
<path fill="url(#graphite)" opacity=".55" d="M${x} 251H${r}V256H${x}Z"/>
<path fill="#647b83" opacity=".58" d="M${x+3} 198H${r-3}V203H${x+3}Z"/>
<path fill="#a87352" d="M${x+9} 192h8v11h-8Z"/>
<path fill="#6d797c" opacity=".62" d="M${x+15} 79h18v2h-18Zm0 4h13v1h-13Zm0 4h16v1h-16Z"/>
<path fill="#839196" stroke="#55666f" stroke-width="1" d="M${w*.69} 311h15v23h-15Z"/>
<path d="M${w*.69+2} 314h11m-11 3h7m-7 11h10" stroke="#b1bab6" stroke-width=".82" fill="none"/>
<path fill="url(#rim)" d="M${x} 0H${r}V9H${x}ZM${x} ${h-9}H${r}V${h}H${x}Z"/>
<path stroke="#bfc6c3" opacity=".65" d="M${x+3} 2.5H${r-3}M${x+3} ${h-6.5}H${r-3}"/>
</svg>
`;
}
for (const [id,w] of [['tank-2x8',128],['tank-4x8',256]]) {
  const shape = longTank(w,512);
  const icon = shape.replace(`width="${w}" height="512" viewBox="0 0 ${w} 512"`, 
    `width="128" height="128" viewBox="${(w-512)/2} 0 512 512"`);
  for (const [name,svg] of [[id,shape],[id+'-icon',icon]]) {
    const path = new URL(`${name}.svg`,import.meta.url);
    if (process.argv.includes('--write')) writeFileSync(path, svg);
    else if (readFileSync(path, 'utf8').replaceAll('\r\n', '\n') !== svg)
      throw new Error(`El perfil de ${name} no corresponde al generador.`);
  }
}
console.log('GEOMETRIA SVG OK piezas=9 montaje=axial,lateral,depositos');
