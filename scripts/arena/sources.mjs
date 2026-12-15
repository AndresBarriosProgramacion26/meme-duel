// Pin the exact registered source found by matching the original published WebP byte for byte.
// All originals stay local. Never pass unreviewed search candidates to the Windows player.
import {createHash} from 'node:crypto';
import {execFileSync} from 'node:child_process';
import {readFileSync,writeFileSync,mkdirSync,existsSync,readdirSync,unlinkSync} from 'node:fs';
import {join} from 'node:path';
import {fileURLToPath} from 'node:url';
const root=fileURLToPath(new URL('../../',import.meta.url));
const read=name=>JSON.parse(readFileSync(join(root,name),'utf8'));
const hash=buf=>createHash('sha256').update(buf).digest('hex');
const inputsOnly=process.argv.includes('--inputs-only');
const catalog=inputsOnly ? read('arena/data/source.json').cards.map(original=>({original}))
                         : read('arena/out/guide/library.json').cards;
const inputs=read('arena/data/originals.json');
const plan=read('arena/data/illustrations.json');
const refused=read('public/cards/rejected.json');
const out=join(root,'unity/MemeDuel/Assets/StreamingAssets/Source');
const check=process.argv.includes('--check');
const lab=join(process.env.CARGO_TARGET_DIR||join(root,'target'),'release',process.platform==='win32'?'meme-lab.exe':'meme-lab');
const problems=[],safe=new Map();
let restricted=0;
for(const {original:c} of catalog){
 const code=c.code;
 const active=plan[code];
 if(active?.mode==='pending')continue;
 const row=inputs[code];
 if(!row){
   if(active)problems.push(code+' chưa có đối chứng cho tệp gốc.');
   continue;
 }
 if(!/^[a-zA-Z0-9-]+$/.test(code)||!/^[a-z0-9-]+\.webp$/.test(row.file)||refused[c.art]?.includes(row.file)){
   problems.push(code+' có tên tệp không hợp lệ hoặc đã bị từ chối.');
   continue;
 }
 const file='public/cards/_candidates/'+row.file;
 if(active && (active.mode==='source'?active.file:active.original)!==file){
   problems.push(code+' đang trỏ tới tệp khác với bản đối chứng.');
   continue;
 }
 const raw=readFileSync(join(root,file));
 if(hash(raw)!==row.original || hash(readFileSync(join(root,'public/cards/'+c.art+'.webp')))!==row.printed){
   problems.push(code+' đổi nội dung, cần kiểm nguồn lại.');
   continue;
 }
 // Only the approved native image belongs in the manual framing room.
 // Some candidate files contain an entire phone UI or unrelated comments.
 if(active?.sourceRegion){
   restricted++;
   if(!inputsOnly) {
     if(!existsSync(lab))throw Error('Cần build meme-lab trước khi xuất ảnh cho trình căn.');
     const framed=execFileSync(lab,['framing-input',code],{cwd:root,windowsHide:true,maxBuffer:32*1024*1024});
     if(framed.toString('ascii',0,4)!=='RIFF'||framed.toString('ascii',8,12)!=='WEBP')
       throw Error('Không tạo được vùng đã duyệt '+code);
     safe.set(code+'.webp',framed);
     continue;
   }
 }
 safe.set(code+'.webp',raw);
}
if(problems.length) throw Error(problems.join('\n'));
if(inputsOnly) {
 console.log('Đã kiểm chứng tệp gốc',safe.size,'/',catalog.length);
 process.exit(0);
}
if(!check)mkdirSync(out,{recursive:true});
for(const [name,raw] of safe){
 const path=join(out,name);
 if(existsSync(path)&&readFileSync(path).equals(raw))continue;
 if(check)throw Error('Cần cập nhật bản gốc '+name);
 writeFileSync(path,raw);
}
for(const f of readdirSync(out)){
 if(!/^[A-Za-z0-9-]+\.webp$/.test(f)||safe.has(f))continue;
 if(check)throw Error('Tệp dư '+f);
 unlinkSync(join(out,f));
}
console.log('Cho phép căn từ nguồn',safe.size,'/',catalog.length,'· vùng giới hạn',restricted);
