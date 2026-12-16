// Offline viewer from the native rig samples and the same stereo effects
// used by the player. Run after ExportCompanionAssets and both GLB scripts.
import {readFileSync,writeFileSync} from 'node:fs';
import {gzipSync} from 'node:zlib';
import {fileURLToPath} from 'node:url';
import {join} from 'node:path';
import assert from 'node:assert/strict';

const arena=fileURLToPath(new URL('../../../arena/',import.meta.url));
const out=join(arena,'out/guide'),folder=join(out,'companions');
const assets=join(arena,'assets');
const text=f=>readFileSync(join(arena,'print/companions',f),'utf8');
const source=f=>readFileSync(join(arena,'../unity/MemeDuel/Assets/Scripts',f),'utf8');
const art=f=>readFileSync(join(assets,f)).toString('base64');
const strings=(file,pattern)=>Array.from(source(file).match(pattern)[1].matchAll(/"([^"]+)"/g),v=>v[1]);
const ids=strings('Familiars/DuelFamiliar.Export.cs',/string\[\] ids = \{([^}]+)\}/);
const notes=strings('Client/Lobby.cs',/PetNotes=\{([^}]+)\}/);
const skins=strings('Studio/FieldSurrounds.cs',/names=\{([^}]+)\}/);
const bases=strings('Studio/Podiums.cs',/dockMeshes=\{([^}]+)\}/);
assert(ids.length===8&&notes.length===8&&bases.length===4&&skins.length===4);
const sound=readFileSync(join(folder,'cues.bin'));
const rate=sound.readUInt32LE();
assert.equal(sound.readUInt32LE(4),ids.length*2+bases.length);
let offset=8;
const cues=Array.from({length:20},()=>{
  const n=sound.readUInt32LE(offset);offset+=4;
  assert(n>0&&n<rate*2);
  const samples=sound.subarray(offset,offset+4*n);offset+=samples.length;
  assert.equal(samples.length,4*n);
  return samples;
});
assert.equal(offset,sound.length);
const info=[...ids,...bases].map((model,index)=>{
  const glb=readFileSync(join(folder,model+'.glb'));
  assert.equal(glb.toString('ascii',0,4),'glTF');
  assert.equal(glb.readUInt32LE(8),glb.length);
  const doc=JSON.parse(glb.toString('utf8',20,20+glb.readUInt32LE(12)));
  const {label,sampleRate,samples}=doc.nodes[0].extras;
  const pet=index<8;
  if(pet){
    assert.equal(doc.nodes[0].name,model);
    assert(sampleRate===60&&samples===98);
    assert.deepEqual(doc.animations.map(a=>a.extras.clip),['tap','defend','knockout']);
    assert(doc.animations.slice(1).every(a=>a.extras.contactFrame===30));
  }else assert.deepEqual(doc.nodes.slice(1).map(n=>n.name),['Body','Meter','Pulse']);
  const tracks=pet?[cues[index],cues[index+8]]:[cues[index+8]];
  const gaze=pet?readFileSync(join(folder,model+'.gaze.bin')):Buffer.alloc(0);
  if(pet)assert.equal(gaze.length,3*98*doc.nodes.length*10*4);
  const payload=gzipSync(Buffer.concat([glb,gaze,...tracks]),{level:9}).toString('base64');
  return {model,label,note:pet?notes[index]:skins[index-8],frames:samples,rate,lengths:tracks.map(t=>t.length/2),payload};
});
const html=text('index.html').replace('/* STYLE */',()=>text('room.css'))
  .replace('/* SCRIPT */',()=>['models.js','ink.js','room.js'].map(f=>text(f)).join('\n'))
  .replace('/* MESHES */',()=>JSON.stringify(info).replaceAll('<','\\u003c'))
  .replace('<!-- OFL -->',()=>readFileSync(join(assets,'fonts/bevietnampro-OFL.txt'),'utf8'))
  .replace('@logo@',()=>art('meme-duel.png')).replace('@mark@',()=>art('mark.png'))
  .replace('@regular@',()=>art('fonts/BeVietnamPro-Medium.ttf'))
  .replace('@strong@',()=>art('fonts/BeVietnamPro-ExtraBold.ttf'))
  .replace('@italic@',()=>art('fonts/BeVietnamPro-BlackItalic.ttf'));
writeFileSync(join(out,'Linh-thu-3D.html'),html);
console.log('8 companions · 24 clips · 4 stands · 20 stereo cues · '+(Buffer.byteLength(html)/1048576).toFixed(2)+' MiB');
