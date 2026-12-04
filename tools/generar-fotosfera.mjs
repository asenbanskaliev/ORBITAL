import { writeFileSync } from 'node:fs';
// Atlas original y determinista de la fotosfera de ORBITAL.
// Uso: node tools/generar-fotosfera.mjs
// No descarga imágenes; los gránulos están exagerados a escala de mapa.
function photospherePng() {
  const size = 448, cellScale = 37;
  const smooth = (a,b,x) => {const t=Math.max(0,Math.min(1,(x-a)/(b-a)));return t*t*(3-2*t)};
  const mix=(a,b,t)=>a+(b-a)*t;
  function hash(x,y,key) {
    let a=(Math.imul(x,0x1b873593)^Math.imul(y,0x85ebca6b)^Math.imul(key,0x9e3779b9))>>>0;
    a=Math.imul(a^(a>>>16),0x7feb352d)>>>0;a=Math.imul(a^(a>>>15),0x846ca68b)>>>0;
    return ((a^(a>>>16))>>>0)/4294967296;
  }
  function field(x,y,seed) {
    const ix=Math.floor(x),iy=Math.floor(y);
    let u=x-ix,v=y-iy; u*=u*(3-2*u);v*=v*(3-2*v);
    return mix(mix(hash(ix,iy,seed),hash(ix+1,iy,seed),u),
               mix(hash(ix,iy+1,seed),hash(ix+1,iy+1,seed),u),v);
  }
  function cell(x,y) {
    const ix=Math.floor(x),iy=Math.floor(y);
    let near=100, second=100, tint=0;
    for(let j=iy-1;j<=iy+1;j++) for(let i=ix-1;i<=ix+1;i++) {
      const px=i+.12+.76*hash(i,j,43), py=j+.12+.76*hash(i,j,79);
      const dx=x-px,dy=y-py, d=dx*dx+dy*dy+.21*hash(i,j,88);
      if(d<near){second=near;near=d;tint=hash(i,j,27)} else if(d<second)second=d;
    }
    const lane=smooth(.018,.29,second-near);
    return .27+(.37+.14*field(x*.23,y*.26,17))*lane+.24*tint-.13*smooth(.10,.72,near);
  }
  const pixels=new Uint8Array((size+1)*size), palette=new Uint8Array(256*3);
  const spots=[[-.32,.19,.026,.81],[-.27,.20,.012,.67],[-.35,.17,.009,.56],[.43,-.24,.018,.76],[.455,-.215,.010,.55]];
  for(let b=0;b<15;b++)for(let q=0;q<17;q++){
    const limb=b/14, t=q/16-.65, i=3*(1+b*17+q);
    const umbra=(1-smooth(0,3,q))*42;
    palette[i]=Math.round(Math.max(0,Math.min(255, mix(193,250,limb)+t*45-umbra)));
    palette[i+1]=Math.round(Math.max(0,Math.min(255, mix(71,181,limb)+t*88-umbra)));
    palette[i+2]=Math.round(Math.max(0,Math.min(255, mix(20,92,limb)+t*70-.65*umbra)));
  }
  for(let py=0;py<size;py++)for(let px=0;px<size;px++){
    const u=(px+.5)*2/size-1,v=(py+.5)*2/size-1,r2=u*u+v*v;
    if(r2>=1)continue;
    const r=Math.sqrt(r2);
    const bend=r>1e-5?.75+.25*Math.asin(r)/r:1;
    const x=u*bend*cellScale + 1.15*(field(u*12+4,v*12+10,29)-.5);
    const y=v*bend*cellScale + 1.20*(field(u*11+19,v*13+2,37)-.5);
    const flowX=x+2.6*(field(x*.107+4,y*.118+5,81)-.5)+.57*(field(x*.58+2,y*.64-1,31)-.5);
    const flowY=y+2.2*(field(x*.108+8,y*.112+6,91)-.5)+.54*(field(x*.60+7,y*.71+2,57)-.5);
    const lanes=cell(flowX,flowY);
    const quiet=field(x*.155,y*.16,50);
    const knots=smooth(.53,.82,field(x*.075+3,y*.082+4,67));
    const large=cell(flowX*.41+4,flowY*.45+9);
    const fines=cell(flowX*1.89+15,flowY*1.70+2);
    let bright=mix(.78*lanes+.12*fines+.10*quiet,.43*lanes+.51*large+.06*quiet,.68*knots);
    for(const [sx,sy,sz,dark] of spots) {
      const du=(u-sx)/sz,dv=(v-sy)/(sz*.66);
      const noise=field(u*170+5,v*162+3,47)-.5;
      const d=Math.hypot(du+.28*dv,dv)+noise*.30;
      bright-=dark*(.25*(1-smooth(.6,1.3,d))+.75*(1-smooth(.25,.61,d)));
    }
    const limb=Math.pow(1-r2,.30);
    const b=Math.max(0,Math.min(14,Math.floor(limb*14+hash(px,py,11))));
    const q=Math.max(0,Math.min(16,Math.round(bright*16)));
    pixels[py*(size+1)+px+1]=1+b*17+q;
  }
  const be=n=>[n>>>24,n>>>16&255,n>>>8&255,n&255];
  const crcTable=Uint32Array.from({length:256},(_,c)=>{
    for(let i=0;i<8;i++)c=(c>>>1)^((c&1)?0xedb88320:0);
    return c>>>0;
  });
  const chunk=(type,data)=>{
    const label=Array.from(type,c=>c.charCodeAt(0));
    let crc=0xffffffff;
    for(const i of label)crc=(crc>>>8)^crcTable[(crc^i)&255];
    for(const i of data)crc=(crc>>>8)^crcTable[(crc^i)&255];
    return [...be(data.length),...label,...data,...be((crc^0xffffffff)>>>0)];
  };
  const compressed=[120,1];
  let s1=1,s2=0;
  for(let i=0;i<pixels.length;i+=65535){
    const len=Math.min(65535,pixels.length-i);
    compressed.push(i+len===pixels.length?1:0,len&255,len>>>8,~len&255,(~len>>>8)&255);
    for(let j=0;j<len;j++){const v=pixels[i+j];compressed.push(v);s1=(s1+v)%65521;s2=(s2+s1)%65521;}
  }
  compressed.push(...be(((s2<<16)|s1)>>>0));
  return Uint8Array.from([137,80,78,71,13,10,26,10,
    ...chunk("IHDR",[...be(size),...be(size),8,3,0,0,0]),...chunk("PLTE",palette),
    ...chunk("tRNS",[0]),...chunk("IDAT",compressed),...chunk("IEND",[])]);
}
writeFileSync(new URL('../game/Assets/PlanetMaps/sun_photosphere.png', import.meta.url), photospherePng());
