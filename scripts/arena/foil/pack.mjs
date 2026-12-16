// Build-time only. Keep generated coverages separate from the photographs.
// Each source hash is the shipped square print, never a player's local import.
import {readFileSync,writeFileSync,existsSync,mkdirSync} from 'node:fs';
import {join,resolve} from 'node:path';
import assert from 'node:assert/strict';
import {fileURLToPath} from 'node:url';
import {createHash} from 'node:crypto';
const root=fileURLToPath(new URL('../../../',import.meta.url));
const read=name=>JSON.parse(readFileSync(join(root,name),'utf8'));
const cards=read('arena/data/source.json').cards;
const evidence=read('arena/data/studio-art.json');
const plan=read('arena/data/illustrations.json');
const assets=join(root,'arena/assets/foil');
const out=join(root,'unity/MemeDuel/Assets/Resources/GameArt/subjects.bytes');
const cli=fileURLToPath(import.meta.url)===resolve(process.argv[1]||'');
const publish=cli&&process.argv.includes('--accept');
if(publish)assert(process.env.MD_COATING,'A local tool directory is required for new masks');
const packed=[];
for(const grade of ['UR','SR']){
  const name=grade.toLowerCase()+'.json';
  const batch=publish?{}:read('arena/assets/foil/'+name);
  const active=cards.filter(c=>c.rarity===grade&&!c.held&&plan[c.code]?.mode!=='pending');
  for (const {code,art,id} of active) {
    if(publish)batch[id]=JSON.parse(readFileSync(join(resolve(process.env.MD_COATING),'subjects',code+'.json'),'utf8'));
    const entry=batch[id];
    assert(entry&&entry.code===code&&entry.art===art,code+' missing mask or mismatched art');
    assert(entry.sha===evidence[code].jpeg,code+' needs a mask review after reframing');
    assert(['trace','scene','birefnet'].includes(entry.source)&&entry.fraction>.001&&entry.fraction<.99,code+' coverage');
    const png=Buffer.from(entry.payload,'base64');
    assert(png.length<100000&&png.subarray(0,8).toString('hex')==='89504e470d0a1a0a'&&
      png.readUInt32BE(16)===256&&png.readUInt32BE(20)===256&&png[25]===4,code+' invalid matte');
    assert(/^[A-Z0-9-]{1,30}$/.test(code));
    const header=Buffer.alloc(5+code.length);
    header.writeUInt8(code.length);header.write(code,1,'ascii'); header.writeUInt32LE(png.length,1+code.length);
    packed.push(header,png);
  }
  assert.equal(active.length,Object.keys(batch).length,'Stale masks in '+name);
  if(publish){
    mkdirSync(assets,{recursive:true});
    const body=Object.entries(batch).sort(([a],[b])=>a<b?-1:a>b?1:0).map(([id,v])=>'  '+JSON.stringify(id)+': '+JSON.stringify(v)).join(',\n');
    writeFileSync(join(assets,name),'{\n'+body+'\n}\n');
  }
}
export const subjectBytes=Buffer.concat([Buffer.from('MDF1'),...packed]);
const raw=subjectBytes;
if(cli&&process.argv.includes('--unity')){
  mkdirSync(join(out,'..'),{recursive:true});
  if(!existsSync(out)||!raw.equals(readFileSync(out)))writeFileSync(out,raw);
}
if(cli)console.log(packed.length/2,'masks',raw.length,'bytes',createHash('sha256').update(raw).digest('hex').slice(0,14));