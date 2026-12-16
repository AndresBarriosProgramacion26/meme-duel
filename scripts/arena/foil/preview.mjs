// Standalone, offline reader for the four real prints. The shader functions
// come directly from the Windows game and do not fetch scripts or media.
import {readFileSync,writeFileSync,mkdirSync} from 'node:fs';
import {stripTypeScriptTypes} from 'node:module';
import {join,dirname,resolve} from 'node:path';
import {fileURLToPath} from 'node:url';
import assert from 'node:assert/strict';
const root=fileURLToPath(new URL('../../../',import.meta.url));
const local=path=>readFileSync(join(root,path),'utf8');
const b64=path=>readFileSync(join(root,path)).toString('base64');
const source=JSON.parse(local('arena/data/source.json')).cards;
const assets='unity/MemeDuel/Assets/';
const mappings=JSON.parse(local('arena/assets/foil/ur.json'));
const silver=JSON.parse(local('arena/assets/foil/sr.json'));
const examples=['CE1-MM4','MM-05','MM-01','MM-E1'].map((code,tier)=>{
  const card=source.find(c=>c.code===code);
  const grade=['N','R','SR','UR'][tier];
  assert(!card.held&&card.rarity===grade);
  return {title:card.name,code,grade,total:source.filter(c=>!c.held&&c.rarity===grade).length,
    image:'data:image/jpeg;base64,'+b64(assets+'StreamingAssets/Print/'+code+'.jpg'),
    mask:tier>1?'data:image/png;base64,'+(tier===2?silver:mappings)[card.id].payload:null};
});
const body=local(assets+'Resources/Studio/CardSurface.cginc')
  .replace(/\b(?:half|float)([234])\b/g,'vec$1')
  .replace(/\bhalf\b/g,'float')
  .replace(/\bfloat2x2\b/g,'mat2')
  .replace(/\bfloat3x3\b/g,'mat3')
  .replace(/\bfrac\b/g,'fract').replace(/\blerp\b/g,'mix').replace(/\batan2\b/g,'atan')
  .replace(/\btex2Dlod\b/g,'sampleLod').replace(/\btex2D\b/g,'texture')
  .replace('sampler2D _Subject;','uniform sampler2D _Subject;')
  .replace('float _HasSubject,_Relief;','uniform float _HasSubject,_Relief;')
  .replaceAll('return 0;','return vec4(0.);').replace('vec3 tint=0;','vec3 tint=vec3(0.);')
  .replace('all(art>0.)&&all(art<1.)','all(greaterThan(art,vec2(0.)))&&all(lessThan(art,vec2(1.)))')
  .replace('mul(mat2(.866,.5,-.5,.866),art)','(mat2(.866,-.5,.5,.866)*art)')
  .replace('float alpha=0;', 'float alpha=0.;')
  .replace(/\bsample\b/g,'pixelTap');
const tilt=stripTypeScriptTypes(local('src/ui/card/tilt.ts')).replace('export function watchTilt','function watchTilt');
let page=local('scripts/arena/foil/view.html');
for(const [key,value] of Object.entries({
  '@@LOGO@@':b64('arena/brand/meme-duel.svg'),
  '@@FACE@@':b64('arena/assets/fonts/BeVietnamPro-BlackItalic.ttf'),
  '@@BODY@@':b64('arena/assets/fonts/BeVietnamPro-Medium.ttf'),
  '@@FONT_LICENSE@@':local('arena/assets/fonts/bevietnampro-OFL.txt'),
  '@@CARDS@@':JSON.stringify(examples).replaceAll('<','\\u003c'),
  '@@TILT@@':tilt,
  '@@FRAGMENT@@':JSON.stringify(body),
  '@@PLAYER@@':local('scripts/arena/foil/reader.js')
})){
  assert(page.includes(key),key);
  page=page.replaceAll(key,()=>value);
}
const output=resolve(root,process.argv[2]||'arena/out/guide/Soi-the.html');
mkdirSync(dirname(output),{recursive:true});
writeFileSync(output,page);
console.log(output,Buffer.byteLength(page),'bytes');
