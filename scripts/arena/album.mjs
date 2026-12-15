// Static guide. File URLs only, no server, no third-party code and no runtime requests.
import {readFileSync, writeFileSync, mkdirSync, copyFileSync, existsSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import {join} from 'node:path';
import {pictures,writeCredits} from './credits.mjs';
import {plan} from '../../experiments/rooms/cost/plan.mjs';
import {labels,reviews,samePicture} from './review.mjs';

const root=fileURLToPath(new URL('../../',import.meta.url));
const source=join(root,'arena/out/guide');
const player=process.argv.includes('--player');
const out=player?join(root,'arena/out/Windows'):source;
const assets=player?join(out,'MemeDuel_Data/StreamingAssets'):join(root,'unity/MemeDuel/Assets/StreamingAssets');
const dir=join(out,'cards');
const read=path=>readFileSync(join(root,path),'utf8');
const inject=(html,key,content)=>{
  if(!html.includes(key))throw new Error('Thiếu vùng nội dung '+key);
  return html.replace(key,()=>content);
};
mkdirSync(dir,{recursive:true});
mkdirSync(join(out,'Licenses'),{recursive:true});
const lib=JSON.parse(readFileSync(join(source,'library.json'),'utf8'));
const catalog=lib.cards;
lib.heldCodes=lib.cards.filter(c=>c.original.held).map(c=>c.original.code);
lib.cards=lib.cards.filter(c=>!c.original.held);
for(const c of lib.cards){
  const row=reviews[c.original.code];
  c.meme=row.meme;
  c.matched=row.status==='confirmed'&&row.art==='match';
}
lib.prints=player?'MemeDuel_Data/StreamingAssets/Print/':'cards/';
lib.aliases=read('arena/data/search.txt').trim().split(/\r?\n/).map(line=>line.split('|'));
lib.pictures=pictures(lib.cards,assets);
lib.drills=Object.fromEntries(JSON.parse(read('arena/data/practice.json')).clips.map(({key,label,tip,codes})=>[key,{label,tip,codes}]));
for(const c of lib.cards){
  const name=c.original.code+'.jpg';
  const from=join(assets,'Print',name);
  if(!existsSync(from))throw Error('Thiếu khung '+name);
  if(!player)copyFileSync(from,join(dir,name));
}
for(const name of ['BeVietnamPro-Medium.ttf','BeVietnamPro-ExtraBold.ttf','BarlowCondensed-BlackItalic.ttf','bevietnampro-OFL.txt','barlowcondensed-OFL.txt']){
  copyFileSync(join(root,'arena/assets/fonts',name),join(dir,name));
}
for(const name of ['mark.png','meme-duel.svg'])copyFileSync(join(source,'Brand',name),join(dir,name));
for(const name of ['Apache-2.0.txt','GFDL-1.2.txt'])copyFileSync(join(root,'docs/rust/credit',name),join(out,'Licenses',name));
const css=read('arena/print/guide.css');
const data=JSON.stringify(lib).replaceAll('<','\\u003c').replaceAll('\u2028','\\u2028').replaceAll('\u2029','\\u2029');
let page=inject(read('arena/print/gallery.html'),'/*__GUIDE__*/',css);
page=inject(page,'/*__SCRIPT__*/',read('arena/print/gallery.js'));
page=inject(page,'/*__LIBRARY__*/null',data);
writeFileSync(join(out,'Bo-bai.html'),page);
writeCredits(out,lib,css);
const {batch,rows}=JSON.parse(read('arena/data/art-inbox.json'));
const inbox=new Map(rows.filter(r=>r.category!=='reserved').map(r=>[r.code,r]));
const references=catalog.map(c=>{
  const code=c.original.code;
  const request=c.original.held ? null : inbox.get(code);
  return {...reviews[code],code,group:c.family_name||c.theme||c.original.family,
    ticket:request?batch+' / '+request.no:'',need:request?.need,
    origin:lib.pictures[code]?.page||''};
});
const packet=JSON.stringify({prints:lib.prints,cards:references,labels,groups:samePicture()}).replaceAll('<','\\u003c');
let detail=inject(read('arena/print/identify.html'),'/*__GUIDE__*/',css);
detail=inject(detail,'/*__STYLE__*/',read('arena/print/identify.css'));
detail=inject(detail,'/*__DATA__*/null',packet);
detail=inject(detail,'/*__SCRIPT__*/',read('arena/print/identify.js'));
writeFileSync(join(out,'Doi-chieu-meme.html'),detail);
const help=inject(inject(read('arena/print/quickstart.html'),'/*__GUIDE__*/',css),'{{PLAYABLE}}',String(lib.cards.length));
writeFileSync(join(out,'Choi-ngay.html'),help);
writeFileSync(join(out,'Phong-ban.html'),plan());
console.log('Kho bài · '+lib.cards.length+' lá · '+lib.decks.length+' bộ mẫu và '+lib.curated.length+' bộ đủ ảnh · '+(player?'Windows':'Bản xem riêng'));
