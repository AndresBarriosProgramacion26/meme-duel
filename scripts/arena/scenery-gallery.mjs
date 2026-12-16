// Build an offline, single-file viewer from the GLBs and the player's PCM.
// No installation, imports from a CDN or local web server at review time.
import {readFileSync,writeFileSync} from 'node:fs';
import {gzipSync} from 'node:zlib';
import {fileURLToPath} from 'node:url';
import {join} from 'node:path';
import assert from 'node:assert/strict';

const arena=fileURLToPath(new URL('../../arena/',import.meta.url));
const out=join(arena,'out/guide');
const assets=join(arena,'assets');
const view=file=>readFileSync(join(arena,'print/scenery',file),'utf8');
const art=file=>readFileSync(join(assets,file)).toString('base64');
const source=readFileSync(join(arena,'../unity/MemeDuel/Assets/Scripts/Studio/FieldScenery.cs'),'utf8');
const models=[...source.match(/propMeshes=\{([^}]+)\}/)[1].matchAll(/"([\w]+)"/g)].map(m=>m[1]);
const sound=readFileSync(join(out,'scenery-audio.bin'));
const rate=sound.readInt32LE(0);
assert.equal(sound.readInt32LE(4),models.length);
assert.equal(models.length,24);
let offset=8;
const info=models.map((model,id)=>{
  const n=sound.readInt32LE(offset);
  offset+=4;
  assert(n>0&&n<=rate*2);
  const samples=sound.subarray(offset,offset+4*n);
  offset+=samples.length;
  const glb=readFileSync(join(out,'models',model+'.glb'));
  assert.equal(glb.toString('ascii',0,4),'glTF');
  assert.equal(glb.readUInt32LE(8),glb.length);
  const json=JSON.parse(glb.toString('utf8',20,20+glb.readUInt32LE(12)));
  const {label,sampleRate,samples:steps}=json.nodes[0].extras;
  assert.equal(json.nodes[0].name,model);
  assert(json.nodes.length>1&&json.animations.length===1&&steps>1&&sampleRate>0);
  const payload=gzipSync(Buffer.concat([glb,samples]),{level:9}).toString('base64');
  return {id,model,label,rate,payload};
});
assert.equal(offset,sound.length);
const ofl=readFileSync(join(assets,'fonts/bevietnampro-OFL.txt'),'utf8');
const html=view('index.html').replace('/* STYLE */',()=>view('viewer.css'))
  .replace('/* SCRIPT */',()=>view('viewer.js'))
  .replace('/* MESHES */',()=>JSON.stringify(info))
  .replace('<!-- OFL -->',()=>ofl)
  .replace('@logo@',()=>art('meme-duel.png')).replace('@mark@',()=>art('mark.png'))
  .replace('@regular@',()=>art('fonts/BeVietnamPro-Medium.ttf'))
  .replace('@strong@',()=>art('fonts/BeVietnamPro-ExtraBold.ttf'))
  .replace('@italic@',()=>art('fonts/BeVietnamPro-BlackItalic.ttf'));
writeFileSync(join(out,'Mo-hinh-3D.html'),html);
console.log(info.length+' objects · '+(Buffer.byteLength(html)/1048576).toFixed(2)+' MiB · Mo-hinh-3D.html');
