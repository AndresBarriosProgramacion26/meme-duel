// Each release is a fresh Unity build. Pin the loose media *before* Unity
// imports it, then compare all bytes that will be visible to the player.
import assert from 'node:assert/strict';
import {createHash} from 'node:crypto';
import {mkdirSync,readFileSync,lstatSync,readdirSync,realpathSync,writeFileSync} from 'node:fs';
import {join,relative} from 'node:path';
import {fileURLToPath} from 'node:url';
import {checkBuildPaths} from './build-paths.mjs';
import {subjectBytes} from './foil/pack.mjs';

const root=realpathSync(fileURLToPath(new URL('../../',import.meta.url)));
const assets=join(root,'unity/MemeDuel/Assets');
const out=join(root,'arena/out');
const read=(file)=>JSON.parse(readFileSync(file,'utf8'));
const data=(name)=>read(join(root,'arena/data',name+'.json'));
const hash=file=>createHash('sha256').update(readFileSync(file)).digest('hex');
const [step,pkg,...extra]=process.argv.slice(2);
assert(!extra.length && ['stage','player'].includes(step) && /^Release-[a-f0-9]{32}$/.test(pkg),'Tên bản dựng không hợp lệ.');
const releases=join(out,'Releases');
const build=join(releases,pkg);
if(step==='stage')mkdirSync(releases,{recursive:true});
assert(!relative(releases,realpathSync(releases))&&lstatSync(releases).isDirectory(),'Thư mục bản dựng không hợp lệ.');
if(step==='stage')mkdirSync(build);
assert(!relative(build,realpathSync(build))&&lstatSync(build).isDirectory(),'Thư mục bản dựng không hợp lệ.');
const proof=join(build,'media.json');
const target=join(build,'Windows');
const output=join(build,'manifest.json');
const stream='MemeDuel_Data/StreamingAssets/';

function collect(dir,withMeta=false){
  const files=new Map();
  function visit(path,prefix) {
    assert(!relative(path,realpathSync(path)) && lstatSync(path).isDirectory(),'Chỉ dùng thư mục thường. '+path);
    for(const entry of readdirSync(path,{withFileTypes:true})){
      const name=prefix+entry.name;
      const child=join(path,entry.name);
      assert(!entry.isSymbolicLink() && !relative(child,realpathSync(child)),'Không đóng gói liên kết '+name);
      if(entry.isDirectory()){
        assert(!/(^|\/)Local(\/|$)|DoNotShip/i.test(name),'Thư mục riêng trong bản dựng '+name);
        visit(child,name+'/');
      } else {
        assert(entry.isFile(),'Tệp không hợp lệ '+name);
        if(withMeta && name.endsWith('.meta'))continue;
        files.set(name,child);
      }
    }
  }
  visit(dir,'');
  return files;
}

if(step==='stage'){
  const cards=data('source').cards;
  const art=data('studio-art'),originals=data('originals');
  const names=new Map([['Print/back.jpg',null],['CardThumbs.bin',null]]);
  for(const {code,art:id} of cards) {
    names.set('Print/'+code+'.jpg',null);
    if(!Object.hasOwn(art,code))continue;
    names.set('Art/'+id+'.jpg',art[code].jpeg);
    // sources.mjs --check also verifies the eight approved crops, which
    // must not be replaced with the corresponding raw originals.
    if(originals[code])names.set('Source/'+code+'.webp',null);
  }
  const paths=collect(join(assets,'StreamingAssets'),true);
  const media={};
  for(const [name,path] of paths) {
    assert(names.has(name),'Tệp thừa trong StreamingAssets '+name);
    const digest=hash(path);
    if(names.get(name))assert.equal(digest,names.get(name),'JPEG đã thay đổi '+name);
    media[name]=digest;
    names.delete(name);
  }
  assert.equal(names.size,0,'Thiếu tệp '+[...names.keys()].slice(0,5).join(', '));
  assert(subjectBytes.equals(readFileSync(join(assets,'Resources/GameArt/subjects.bytes'))),'Mặt nạ chưa khớp với ảnh công khai.');
  // A movie put in Resources would be packed into sharedassets by Unity.
  for(const name of collect(join(assets,'Resources'),true).keys()){
    if(name==='GameArt/subjects.bytes')continue;
    assert(/^(?:GameArt\/[A-Za-z0-9-]+\.(?:png|ttf|txt|json)|Season\.json|(?:Headliner|Familiars|Illustrations|Studio)\/[A-Za-z0-9-]+\.(?:shader|cginc|fbx|bytes))$/.test(name),'Tệp thừa trong Resources '+name);
  }
  writeFileSync(proof,JSON.stringify(media),{flag:'wx'});
  console.log('Trước khi dựng ·',paths.size,'tệp ảnh, mặt bài và dữ liệu ảnh nhỏ.');
} else {
  const required=new Set([
    'MemeDuel.exe','UnityPlayer.dll','UnityCrashHandler64.exe','D3D12/D3D12Core.dll',
    'MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll','MonoBleedingEdge/EmbedRuntime/MonoPosixHelper.dll',
    'Bo-bai.html','Choi-ngay.html','Can-bo-sung-anh.csv','Can-bo-sung-anh.html','Danh-sach-anh.csv',
    'Doi-chieu-meme.html','Gom-anh.html','Nguon-anh.html','Phong-ban.html','Thu-muc-anh.zip',
    'LUAT.md','CHOI-NGAY.md','GOI-Y-CHUONG.md',
    ...['Apache-2.0.txt','barlowcondensed-OFL.txt','bevietnampro-OFL.txt','CJK-OFL.txt','GFDL-1.2.txt','LICENSE.txt'].map(f=>'Licenses/'+f),
    ...['BarlowCondensed-BlackItalic.ttf','barlowcondensed-OFL.txt','BeVietnamPro-ExtraBold.ttf',
      'BeVietnamPro-Medium.ttf','bevietnampro-OFL.txt','mark.png','meme-duel.svg'].map(f=>'cards/'+f),
    ...['clip','core','image','lan'].map(k=>'MemeDuel_Data/Plugins/x86_64/meme_duel_'+k+'.dll'),
    'MemeDuel_Data/Managed/Assembly-CSharp.dll','MemeDuel_Data/Managed/mscorlib.dll',
    'MemeDuel_Data/Resources/unity default resources','MemeDuel_Data/Resources/unity_builtin_extra',
    ...['app.info','boot.config','globalgamemanagers','level0','RuntimeInitializeOnLoads.json','ScriptingAssemblies.json',
        'globalgamemanagers.assets','resources.assets','sharedassets0.assets'].map(k=>'MemeDuel_Data/'+k)
  ]);
  const runtime=[
    /^MemeDuel_Data\/Managed\/[A-Za-z0-9_.-]+\.dll$/,
    /^MemeDuel_Data\/(?:globalgamemanagers|resources|sharedassets0)\.assets\.resS$/,
    /^MonoBleedingEdge\/etc\/mono\/(?:config|browscap\.ini|mconfig\/config\.xml|(?:2\.0|4\.0|4\.5)\/(?:DefaultWsdlHelpGenerator\.aspx|machine\.config|settings\.map|web\.config|Browsers\/Compat\.browser))$/
  ];
  const media=new Map(Object.entries(read(proof)));
  const paths=collect(target);
  const records=[];
  for(const [name,path] of paths) {
    const raw=name.startsWith(stream)?name.slice(stream.length):'';
    const wanted=required.delete(name);
    assert(wanted||media.has(raw)||runtime.some(re=>re.test(name)),'Tệp ngoài danh sách phát hành '+name);
    if(name.startsWith('MemeDuel_Data/Plugins/') || name==='MemeDuel_Data/Managed/Assembly-CSharp.dll')
      checkBuildPaths(readFileSync(path),name);
    const sha256=hash(path);
    if(raw) {
      assert.equal(sha256,media.get(raw),'Unity đã thay đổi tệp '+name);
      media.delete(raw);
    }
    if(name.startsWith('MemeDuel_Data/Plugins/'))assert.equal(sha256,hash(join(assets,name.slice('MemeDuel_Data/'.length))),name);
    if(['Thu-muc-anh.zip','Gom-anh.html','Danh-sach-anh.csv'].includes(name))
      assert.equal(sha256,hash(join(out,'guide',name)),name);
    records.push({name,sha256});
  }
  assert.equal(media.size,0,'Thiếu ảnh trong game '+[...media.keys()].slice(0,5));
  assert.equal(required.size,0,'Thiếu tệp phát hành '+[...required]);
  const {names}=read(paths.get('MemeDuel_Data/ScriptingAssemblies.json'));
  assert(Array.isArray(names)&&names.length>0,'Thiếu danh sách thư viện của Unity.');
  for(const name of names)assert(paths.has('MemeDuel_Data/Managed/'+name),'Thiếu thư viện Unity '+name);
  writeFileSync(output,JSON.stringify(records),{flag:'wx'});
  console.log('Đủ',records.length,'tệp phát hành. Đã kiểm từng ảnh và thư viện Rust.');
}
