// From repository root after export, npm ci and staging. No network access.
// The optional --unlinked pass only proves pixel identity, never attribution.
import { mkdirSync, readFileSync, writeFileSync, existsSync, readdirSync } from 'node:fs';
import { resolve, join } from 'node:path';
import { pathToFileURL } from 'node:url';
import { createHash } from 'node:crypto';
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';
const { cropFilter } = await import(pathToFileURL(resolve('scripts/images/apply-approved.mjs')).href);
const run = promisify(execFile), path = 'public/cards/_candidates/';
const read = f => JSON.parse(readFileSync(f, 'utf8'));
const sha = b => createHash('sha256').update(b).digest('hex');
const unlinked=process.argv.includes('--unlinked');
const cards = read('arena/out/guide/library.json').cards.map(c=>c.original);
const credits=read('public/cards/credits.json'), rejects=read('public/cards/rejected.json');
if(unlinked)for(let i=cards.length-1;i>=0;i--){const c=credits[cards[i].art];if(!c||c.url||c.page)cards.splice(i,1)}
const byId=new Map();
for(const f of readdirSync(path).filter(f=>/^manifest.*\.json$/.test(f)).sort()){
 for(const row of read(path+f).cards){
  if(!byId.has(row.id))byId.set(row.id,new Map());
  for(const c of row.candidates??[])if(/^[a-z0-9-]+\.webp$/.test(c.file??''))byId.get(row.id).set(c.file,c)
 }
}
function size(b) {
 if(b.toString('ascii',0,4)!=='RIFF'||b.toString('ascii',8,12)!=='WEBP')throw Error('not-webp');
 switch(b.toString('ascii',12,16)){
  case 'VP8X': return [b.readUIntLE(24,3)+1,b.readUIntLE(27,3)+1];
  case 'VP8L': return [(b.readUInt32LE(21)&16383)+1,((b.readUInt32LE(21)>>>14)&16383)+1];
  case 'VP8 ': return [b.readUInt16LE(26)&16383,b.readUInt16LE(28)&16383];
  default: throw Error('unknown-webp-header')
 }
}
async function ff(src,args) {
 let {stdout}=await run('ffmpeg',['-nostdin','-hide_banner','-v','error','-threads','1','-filter_threads','1','-i',src,'-frames:v','1',...args,'pipe:1'],{encoding:'buffer',maxBuffer:12*1024*1024,windowsHide:true,timeout:30000});
 return stdout
}
const decode=f=>ff(f,['-pix_fmt','rgb24','-f','rawvideo']);
async function pixelScore(file,b,w,h){
 // Decode the reconstructed WebP through a local child, never save a transformed image.
 const raw=await decode(file);
 const reproduced=await new Promise((done,fail)=>{
  const child=execFile('ffmpeg',['-v','error','-threads','1','-filter_threads','1','-i','pipe:0','-frames:v','1','-pix_fmt','rgb24','-f','rawvideo','pipe:1'],{windowsHide:true,timeout:30000,maxBuffer:12*1024*1024,encoding:'buffer'},(e,out)=>e?fail(e):done(out));
  child.stdin.on('error',()=>{});child.stdin.end(b)
 });
 if(raw.length!==w*h*3||raw.length!==reproduced.length)throw Error('shape-mismatch');
 let max=0,diff=0,err=0;
 for(let i=0;i<raw.length;i+=3){
   const d0=Math.abs(raw[i]-reproduced[i]),d1=Math.abs(raw[i+1]-reproduced[i+1]),d2=Math.abs(raw[i+2]-reproduced[i+2]);
   if(d0||d1||d2)diff++;err+=d0+d1+d2;max=Math.max(max,d0,d1,d2);
 }
 return {diffPixels:diff,maxDelta:max,mae:+(err/raw.length).toFixed(6),score:+(100*(1-err/raw.length/255)).toFixed(6)}
}
async function assess(card){
 const stem=card.art??card.id, item={code:card.code,id:card.id,stem,name:card.name,file:null,status:'no-source',attempts:[]};
 if(!card.art)return item;
 const target='public/cards/'+stem+'.webp', credit=credits[stem];
 if(!existsSync(target)||!credit)return {...item,status:'no-credit-or-file'};
 const b=readFileSync(target), digest=sha(b), [tw,th]=size(b);
 Object.assign(item,{officialWidth:tw,officialHeight:th,crop:credit.crop,quality:credit.quality,sha256:digest,creditCode:credit.code});
 const options=Array.from(byId.get(stem)?.values()??[]);
 const eligible=options.filter(c=>existsSync(path+c.file)).filter(c=>credit.url?c.url===credit.url:credit.page?c.page===credit.page:unlinked);
 if(!eligible.length)return {...item,status:credit.url||credit.page?'no-source-candidate':'missing-credit-link'};
 for(const c of eligible){
  const p=path+c.file, source=readFileSync(p),a={file:p,rawHash:sha(source),audit:/^audit-reject/i.test(c.note??''),rejected:rejects[stem]?.includes(c.file)===true};
  item.attempts.push(a);
  try{
   [a.width,a.height]=size(source);
   const output=source.equals(b)?source:await ff(p,['-vf',cropFilter(credit.crop),'-c:v','libwebp','-quality',String(credit.quality),'-compression_level','6','-f','webp']);
   const [w,h]=size(output);
   if(w!==tw||h!==th){a.error='dimension-mismatch';continue}
   a.identical=sha(output)===digest;
   Object.assign(a,a.identical?{score:100,diffPixels:0,maxDelta:0,mae:0}:await pixelScore(target,output,w,h))
  }catch(e){a.error=e.message.split(/\r?\n/)[0].slice(0,130)}
 }
 const hits=item.attempts.filter(a=>a.diffPixels===0&&!a.rejected);
 if(!hits.length)return {...item,status:'no-pixel-match'};
 if(new Set(hits.map(a=>a.rawHash)).size!==1)return {...item,status:'ambiguous-content'};
 const chosen=hits.find(x=>!x.audit);
 if(!chosen)return {...item,status:'audit-rejected'};
 const {file,width,height,score,mae,diffPixels,maxDelta,rawHash}=chosen;
 return {...item,status:chosen.identical?'exact-sha256':'exact-rgb',file,width,height,score,mae,diffPixels,maxDelta,rawHash}
}
mkdirSync('arena/out/audit',{recursive:true});
const outPath=join('arena/out/audit',unlinked?'scan-art-unlinked':'scan-art'),results=[];
let pos=0,done=0;
const start=performance.now();
await Promise.all(Array.from({length:4},async()=>{while(pos<cards.length){
 const i=pos++;results[i]=await assess(cards[i]);
 if(++done%100===0)console.log(done,'/',cards.length,((performance.now()-start)/1000).toFixed(1)+'s');
}}));
const counts=Object.fromEntries(Object.entries(Object.groupBy(results,x=>x.status)).map(([k,v])=>[k,v.length]));
const info={counts,policy:unlinked?'Local pixel identity only. No attribution or source URL inferred.':'ID stem + exact URL (or page if no URL) + official dimensions + SHA256 of re-encoded crop or 0 changed RGB pixels. Different originals with same matching crop, rejected attempts and missing links stay unresolved. Score=100*(1-MAE/255). No tolerance.',cards:results};
writeFileSync(outPath+'.json',JSON.stringify(info,null,2)+'\n');
const fields=['code','id','stem','name','status','file','width','height','officialWidth','officialHeight','crop','quality','score','diffPixels','mae','maxDelta','sha256','rawHash','creditCode'];
const field=x=>'"'+String(x??'').replaceAll('"','""')+'"';
writeFileSync(outPath+'.csv','\ufeff'+fields.join(',')+'\r\n'+results.map(x=>fields.map(f=>field(x[f])).join(',')).join('\r\n')+'\r\n');
console.log(counts)
