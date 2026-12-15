// Original artwork. Everything from the desktop icon to the name on the sleeve shares these paths.
import {souvenirs} from './souvenirs.mjs';
import {chromium} from '@playwright/test';
import {existsSync,mkdirSync,writeFileSync,readFileSync,copyFileSync} from 'node:fs';
import {fileURLToPath,pathToFileURL} from 'node:url';
import {join} from 'node:path';
const root=fileURLToPath(new URL('../../',import.meta.url));
const dir=join(root,'arena/brand');
const print=join(root,'arena/out/guide/Brand');
const art=join(root,'arena/assets');
for(const d of [dir,print,art])mkdirSync(d,{recursive:true});
const ink='#070F2B', white='#FFF9EA', mint='#54FFBD', pink='#FF3978', gold='#FFE339', blue='#3757FF';
const glyphs={
 M:[116,'M0 100V0H35L58 39 81 0H116V100H84V48L59 85H56L32 48V100Z'],
 E:[85,'M0 0H85L79 25H32V37H75V61H32V75H85L79 100H0Z'],
 D:[99,'M0 0H60Q99 0 99 39V61Q99 100 60 100H0ZM31 23V77H51Q69 77 69 60V40Q69 23 51 23Z'],
 U:[100,'M0 0H34V59Q34 74 50 74T66 59V0H100V62Q100 102 50 102T0 62Z'],
 L:[83,'M0 0H34V72H83L77 100H0Z']
};
function word(s,x,y,sx=1,sy=1){
  let body='',advance=0;
  for(const g of s){
    const [w,d]=glyphs[g];
    body+='<path fill-rule="evenodd" transform="translate('+advance+')" d="'+d+'"/>';
    advance+=w+6;
  }
  return '<g transform="translate('+x+' '+y+') scale('+sx+' '+sy+') skewX(-10)">'+body+'</g>';
}
function crest(m=mint,b=ink,w=white){
  return '<path fill="'+m+'" d="M0 -48 48 0 0 48 -48 0Z"/>'+
    '<path fill="'+b+'" d="M-25 -11h19v26h-19z M6 -11h19v26H6Z"/>'+
    '<path fill="'+w+'" d="M-21 -8h8V6h-8z M10 -8h8V6h-8z"/>';
}
function badge(){
  return '<g stroke-linejoin="round" stroke="'+ink+'" stroke-width="9">'+
  '<g transform="translate(-24 6) rotate(-21)"><rect x="-53" y="-72" width="106" height="144" rx="14" fill="'+pink+'"/><path d="M-51 -34h31m-31 16h17" stroke-width="5"/></g>'+
  '<g transform="translate(14 0) rotate(11)"><rect x="-57" y="-78" width="114" height="156" rx="15" fill="'+mint+'"/><rect x="-48" y="-69" width="96" height="138" rx="10" fill="'+ink+'" stroke-width="1"/>'+
  '<g stroke="none">'+crest()+'</g><path fill="'+white+'" stroke="none" d="M-39 -59h9v9h-9zm69 109h9v9h-9z"/></g>'+
  '<path fill="'+gold+'" stroke-width="6" d="M-66 -80 -61 -104 -50 -82 -30 -87 -45 -67 -39 -48 -62 -58 -81 -47 -75 -69 -91 -82Z"/></g>';
}
function svg(w,h,b,title){
  return '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 '+w+' '+h+'" width="'+w+'" height="'+h+'" role="img"><title>Meme Duel · '+title+'</title>'+b+'</svg>\n';
}
function flat(s,c){return '<g fill="'+c+'">'+s+'</g>'}
function outline(s,c,r,x=0,y=0){return '<g transform="translate('+x+' '+y+')" fill="'+c+'" stroke="'+c+'" stroke-linejoin="round" stroke-width="'+r+'">'+s+'</g>'}
function lockup(vertical){
  const a=word('MEME',vertical?49:34,vertical?23:17), b=vertical?word('DUEL',56,130,1.014,1.04):word('DUEL',484,17);
  const shape=a+b;
  const edges=outline(shape,ink,23,-5,10)+outline(shape,ink,20)+outline(shape,vertical?pink:blue,5,-4,9)+outline(shape,ink,5,0,4);
  const details=vertical?'<path d="M8 134h37l-6 16H21zm3 25h24l-4 14H22z" fill="'+mint+'"/>'+
    '<path fill="'+mint+'" stroke="'+ink+'" stroke-width="4" d="M410 136h48l-14 16h-37zm-4 23h32l-11 14h-23z"/>':'';
  return edges+flat(a,white)+flat(b,gold)+details;
}
const logos={
 ...souvenirs({ink,white,mint,pink,gold,blue,svg,crest}),
 'meme-duel':svg(892,150,lockup(false),'wordmark'),
 'meme-duel-stack':svg(486,271,lockup(true),'stacked'),
 'meme-duel-ink':svg(889,148,flat(word('MEME',34,17)+word('DUEL',484,17),ink),'one colour'),
 'meme-duel-white':svg(889,148,flat(word('MEME',34,17)+word('DUEL',484,17),'white'),'one colour light'),
 'mark':svg(112,112,'<g transform="translate(56 56)">'+crest()+'</g>','spark'),
 'duo':svg(222,222,'<g transform="translate(118 116)">'+badge()+'</g>','double card'),
 'app-icon':svg(256,256,'<rect x="4" y="4" width="248" height="248" rx="62" fill="'+ink+'"/>'+
    '<path d="M26 115 117 24H170L26 168ZM230 139 137 232h-51l144-144Z" fill="'+blue+'"/>'+
    '<g transform="translate(139 138) scale(1.1)">'+badge()+'</g>','application')
};
const pinned=new Set();
for(const [id,s] of Object.entries(logos)){
 const master=join(dir,id+'.svg'),png=join(art,id+'.png');
 // Rasterizing the same SVG can differ by one level on a few pixels across
 // browser builds and GPUs. A normal staging pass reuses the reviewed PNG.
 if(!process.argv.includes('--refresh')&&existsSync(png)&&existsSync(master)&&
     readFileSync(master,'utf8').replaceAll('\r\n','\n')===s)pinned.add(id);
 writeFileSync(join(dir,id+'.svg'),s);
 copyFileSync(join(dir,id+'.svg'),join(print,id+'.svg'));
}
const executablePath=[process.env.MEME_CHROMIUM,chromium.executablePath(),'C:/Program Files/Google/Chrome/Application/chrome.exe','C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(p=>p&&existsSync(p));
const browser=await chromium.launch({executablePath,headless:true});
try {
 const p=await browser.newPage();
 for(const [id,svg] of Object.entries(logos)){
  if(pinned.has(id)){
   copyFileSync(join(art,id+'.png'),join(print,id+'.png'));
   continue;
  }
  const w=+svg.match(/width="(\d+)"/)[1], h=+svg.match(/height="(\d+)"/)[1];
  const scale=w>500?2:w>400?3:4;
  await p.setViewportSize({width:w*scale,height:h*scale});
  await p.setContent('<style>body{margin:0}svg{display:block;width:100%;height:auto}</style>'+svg);
  const dest=join(print,id+'.png');
  await p.screenshot({path:dest,omitBackground:true});
  if(!['meme-duel-ink','meme-duel-white'].includes(id))copyFileSync(dest,join(art,id+'.png'));
 }
 const pngs=[];
 for(const size of [16,24,32,48,64,128,256]){
   await p.setViewportSize({width:size,height:size});
   await p.setContent('<style>body{margin:0}svg{display:block;width:100%;height:auto}</style>'+(size<32?svg(112,112,'<rect fill="'+ink+'" width="112" height="112" rx="26"/><g transform="translate(56 56)">'+crest()+'</g>','compact'):logos['app-icon']));
   pngs.push([size,await p.screenshot({omitBackground:true})]);
 }
 const h=Buffer.alloc(6+16*pngs.length);
 h.writeUInt16LE(1,2);h.writeUInt16LE(pngs.length,4);
 let pos=h.length;
 pngs.forEach(([size,b],i)=>{
   const j=6+16*i;
   h[j]=h[j+1]=size%256;h.writeUInt16LE(1,j+4);h.writeUInt16LE(32,j+6);
   h.writeUInt32LE(b.length,j+8);h.writeUInt32LE(pos,j+12);pos+=b.length;
 });
 writeFileSync(join(print,'MemeDuel.ico'),Buffer.concat([h,...pngs.map(p=>p[1])]));
 const hand=pathToFileURL(join(dir,'identity.html')).href;
 if(existsSync(join(dir,'identity.html'))){
   await p.setViewportSize({width:1600,height:900});
   await p.goto(hand);await p.evaluate(async()=>{await document.fonts.ready;await Promise.all([...document.images].map(i=>i.decode()))});
   await p.screenshot({path:join(print,'Meme-Duel-Identity.png')});
   await p.pdf({path:join(print,'Meme-Duel-Identity.pdf'),preferCSSPageSize:true,printBackground:true});
 }
}finally{await browser.close()}
console.log('Meme Duel • '+Object.keys(logos).length+' master vectors • '+print);
