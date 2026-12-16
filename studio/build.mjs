// Build a local HTML application. No editor server and no routing to the live game.
import {createHash} from 'node:crypto';
import {readFileSync, mkdirSync, writeFileSync} from 'node:fs';
import {dirname, join, resolve} from 'node:path';
import {fileURLToPath} from 'node:url';
import {build} from 'vite';
import {checkBuildPaths} from '../scripts/arena/build-paths.mjs';
import {pictures, pageUrl} from '../scripts/arena/credits.mjs';
import {evidenceRecords} from '../scripts/arena/meme-evidence.mjs';
import {labels,printAliases} from '../scripts/arena/review.mjs';
import {studioReviews,checkedPrint} from './art-index.mjs';
import {retirePictures} from '../scripts/arena/picture-output.mjs';
import {zip} from '../scripts/arena/inbox/zip.mjs';
import {buildEngine, enginePath} from './sim/build.mjs';
import {runStudio} from './sim/bridge.mjs';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const input = process.argv.slice(2);
if (input.some(arg => !['--art', '--offline', '--reuse-engine', '--zip'].includes(arg)))
    throw Error('node studio/build.mjs [--art] [--offline] [--reuse-engine] [--zip]');
const withArt = input.includes('--art');
const out = join(root, 'arena/out/studio', withArt ? 'local' : 'portable');
const name = 'Meme-Duel-Studio';
const read = path => readFileSync(join(root, path), 'utf8').replaceAll('\r\n','\n');
const data = file => JSON.parse(read('arena/data/'+file+'.json'));
const embed = (file, mime) => 'data:'+mime+';base64,'+readFileSync(join(root,file)).toString('base64');
const hash = (bytes, type = 'hex') => createHash('sha256').update(bytes).digest(type);
const safeJSON = obj => JSON.stringify(obj).replaceAll('<', '\\u003c');
const entries = [];
function add(name, bytes) {
    const file = join(out,name);
    mkdirSync(dirname(file), {recursive:true});
    writeFileSync(file,bytes);
    // The ZIP is a manifest of this build, never an archive of the directory.
    if (input.includes('--zip')) entries.push({name, data:bytes});
}

const reviews=studioReviews();
if (!input.includes('--reuse-engine')) await buildEngine({offline:input.includes('--offline')});
const bytes = readFileSync(enginePath);
checkBuildPaths(bytes,'engine.wasm');
const engine = await WebAssembly.compile(bytes);
if (WebAssembly.Module.imports(engine).length) throw Error('WASM không được phép có hàm nhập.');
const source = data('source').cards;
if (withArt) retirePictures('studio',source.map(c=>c.code),new Set(Object.keys(data('studio-art'))));
const rules = new Map(read('arena/data/rules.tsv').trimEnd().split('\n').slice(1).map(line => {
    const [code, skill, route, style, theme, level, , name, atk, def] = line.split('\t');
    return [code, {skill, route, style, theme, level:+level, name, atk:+atk, def:+def}];
}));
const decks = data('presets').decks.map(({id, name})=>({id,name}));
const assets = join(root,'unity/MemeDuel/Assets/StreamingAssets');
const prints = withArt ? pictures(source.map(original=>({original})),assets) : {};
const cards = [];
for (const original of source) {
    const {code} = original;
    if (!/^[A-Z0-9-]{1,24}$/.test(code)) throw Error('Mã in không hợp lệ.');
    const result = await runStudio(engine,{op:'preview',code});
    const r = rules.get(code);
    if (!result.ok || result.ruleset !== 2 || !r ||
        Object.entries(r).some(([k,v])=>v!==result.base[k]) ||
        result.decks.some(d=>!decks.some(v=>v.id===d.id)))
        throw Error('Dựng lại WASM theo dữ liệu hiện tại ở mã '+code);
    const {name, familyName:family, kind, extra, theme, style, title} = result.base;
    const row = evidenceRecords.get(code);
    const {status,art:frame,note,meme,sources,sha256,jpeg,heldHashes} = reviews[code];
    if (original.held && result.decks.length) throw Error('Bộ bài còn mã đã rút '+code);
    const evidence = {
        review:{status,frame,note,meme,sources,sha256,jpeg,heldHashes},
        label:row['Ý hoặc meme ghi trong hồ sơ'], note:row['Điểm cần rà'],
        history:(printAliases[code] ? 'Tên in cũ · '+printAliases[code]+' · ' : '')+row['Dạng tư liệu'],
        pages:[...new Set(['Trang đối soát', 'Trang đối soát khác','Trang trong hồ sơ','Trang ngữ cảnh riêng']
            .flatMap(key => String(row[key] || '').split(' | ')).map(pageUrl).filter(Boolean))],
        ticket:row['Mã nhận ảnh'], need:row['Ảnh cần bổ sung'], waiting:row['Trạng thái ảnh']==='Chờ ảnh'
    };
    const pic = prints[code];
    const art = pic && pic.mode!=='pending' ? 'art/'+code+'.jpg' : '';
    if (art) add(art,checkedPrint(code,jpeg));
    cards.push({code,name,family,kind,extra,theme,style,title,art,pic,evidence,held:!!original.held,locked:!!result.locked});
}
if (cards.length!==rules.size || cards.length!==evidenceRecords.size) throw Error('Thiếu mã.');
const catalog = {engine:hash(bytes),rules:2,withArt,cards,decks,labels,printAliases};
const app = await build({
    configFile:false, publicDir:false, logLevel:'silent',
    build:{write:false, minify:false, target:'es2022',
        lib:{entry:join(root,'studio/ui/app.mjs'),name:'MemeStudio',formats:['iife']}}
});
const chunks = [app].flat().flatMap(v=>v.output);
if (chunks.length!==1 || chunks[0].type!=='chunk' || chunks[0].imports.length)
    throw Error('Studio cần đúng một tệp lệnh độc lập.');
const js = [
    '(()=>{\n'+read('arena/print/card.js')+'\n})();',
    chunks[0].code
].join('\n').replaceAll('\r\n','\n').replace(/<\/script/gi,'<\\/script');
const worker = `const run = ${runStudio.toString()};
let engine;
self.onmessage = async ({data}) => {
  if (data.engine) engine = data.engine;
  const result = await run(engine,data.request);
  self.postMessage({id:data.id,result});
};`;
const css = read('arena/print/card.css')
    .replace(/url\('\.\.\/assets\/fonts\/([A-Za-z0-9-]+\.ttf)'\)/g,
        (_,file)=>'url('+embed('arena/assets/fonts/'+file,'font/ttf')+')')
    +'\n'+ read('studio/ui/studio.css');
const licenses = ['barlowcondensed-OFL.txt','bevietnampro-OFL.txt'];
for (const file of licenses) add('licenses/'+file, read('arena/assets/fonts/'+file));
add('licenses/AGPL-3.0.txt', read('LICENSE'));
if (withArt) for (const file of ['Apache-2.0.txt','GFDL-1.2.txt'])
    add('licenses/'+file,read('docs/rust/credit/'+file));
const parts = {
    HASH:hash(js,'base64'), CSS:css, JS:js, CATALOG:safeJSON(catalog),
    ENGINE:bytes.toString('base64'), WORKER:safeJSON(worker),
    LOGO:embed('arena/brand/meme-duel.svg','image/svg+xml'),
    LICENSES:licenses.map(file=>read('arena/assets/fonts/'+file)).join('\n')
       .replaceAll('&','&amp;').replaceAll('<','&lt;')
};
const html = read('studio/ui/index.html').replace(/\{\{([A-Z]+)\}\}/g, (_,id)=>{
    if (!parts[id]) throw Error('Thiếu thành phần '+id);
    return parts[id];
});
add(name+'.html',html);
add('DOC-TRUOC.txt',read('studio/ui/DOC-TRUOC.txt'));
if (input.includes('--zip')) {
    const pack = zip(entries,{subfolders:true});
    const path = join(root, 'arena/out/'+name+(withArt ? '-Local' : '')+'.zip');
    writeFileSync(path,new Uint8Array(await pack.arrayBuffer()));
    console.log(pack.size, 'bytes ·',path);
}
console.log(cards.length,'mã ·',cards.filter(c=>c.art).length,'ảnh ·',catalog.engine.slice(0,12),
    '·',join(out,name+'.html'));
