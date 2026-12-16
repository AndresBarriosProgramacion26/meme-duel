// Portable builds carry only digests. The maintainer's Art directory is
// required only for --write, --check-art and the optional illustrated build.
import {createHash} from 'node:crypto';
import {existsSync,lstatSync,readFileSync,realpathSync,renameSync,writeFileSync} from 'node:fs';
import {join,relative,resolve} from 'node:path';
import {fileURLToPath} from 'node:url';
import {reviews} from '../scripts/arena/review.mjs';
import {inspect} from '../scripts/arena/inbox/files.mjs';
import {signature} from './shared/proposal.mjs';

const root=realpathSync(fileURLToPath(new URL('../',import.meta.url)));
const file=join(root,'arena/data/studio-art.json');
const json=path=>JSON.parse(readFileSync(path,'utf8'));
const data=name=>json(join(root,'arena/data/'+name+'.json'));
const digest=bytes=>createHash('sha256').update(bytes).digest('hex');
const plan=data('illustrations'), originals=data('originals');
const refused=json(join(root,'public/cards/rejected.json'));
// reviews has already verified the published WebP and hidden-card policy.
const cards=new Map(data('source').cards
    .filter(c=>!c.held && plan[c.code]?.mode!=='pending' && reviews[c.code].sha256)
    .map(c=>[c.code,c]));
const stale=code=>{throw Error(code+' · Cần dựng lại ảnh và chạy node studio/art-index.mjs --write.');};

function bytes(name) {
    const path=join(root,name);
    if (relative(path,realpathSync(path)) || !lstatSync(path).isFile())
        throw Error('Ảnh phải là tệp thường trong thư mục đã duyệt.');
    return readFileSync(path);
}

// A manifest may describe a crop, but can't supply an arbitrary input path.
// Only the approved counterpart of this WebP and its own border are read.
export function printInputs(card,webp,spec,approved,rejected,read) {
    const {code,art}=card;
    if (typeof code!=='string' || !/^[A-Z0-9-]{1,24}$/.test(code) ||
        typeof art!=='string' || !/^[a-z0-9-]+$/.test(art) ||
        typeof webp!=='string' || !/^[0-9a-f]{64}$/.test(webp) || card.held || spec?.mode==='pending')
        throw Error('Mã hoặc ảnh chưa được duyệt '+code);
    if (!spec) return {code,art,webp};
    const {memo,...frame}=spec;
    const path=spec.mode==='source'?spec.file:spec.original;
    if (!['source','extend','expanded'].includes(spec.mode) ||
        typeof approved?.file!=='string' || !/^[a-z0-9-]+\.webp$/.test(approved.file) ||
        rejected?.includes(approved.file) || approved.printed!==webp ||
        path!=='public/cards/_candidates/'+approved.file ||
        (spec.mode==='expanded' && spec.file!=='arena/assets/retouched/'+code+'.png') ||
        (spec.mode==='extend' && spec.file))
        throw Error('Cần kiểm tra ảnh nguồn '+code);
    const original=digest(read(path));
    if (original!==approved.original) throw Error('Tệp gốc đã đổi '+code);
    const border=spec.mode==='expanded'?digest(read(spec.file)):null;
    return {code,art,webp,frame,original,border};
}

function inputs(code) {
    const c=cards.get(code);
    return printInputs(c,reviews[code].sha256,plan[code],originals[code],refused[c.art],bytes);
}

function print(code) {
    const c=cards.get(code);
    if (typeof c?.art!=='string' || !/^[a-z0-9-]+$/.test(c.art)) throw Error('Mã ảnh không hợp lệ '+code);
    const jpg=bytes('unity/MemeDuel/Assets/StreamingAssets/Art/'+c.art+'.jpg');
    const {width,height}=inspect(jpg,'jpg');
    if (width!==600 || height!==600) throw Error('Cần JPEG 600 × 600 cho '+code);
    return jpg;
}

// Bind the input fingerprint to this exact output. Swapped JPEG digests must
// also fail when the reviewer has no local copy of the printed cards.
export function pin(input,jpeg,previous) {
    if (typeof jpeg!=='string' || !/^[a-f0-9]{64}$/.test(jpeg)) stale(input.code);
    const stamp=digest(signature({input,jpeg}));
    if (previous?.jpeg===jpeg && previous.stamp!==stamp)
        throw Error(input.code+' · Nguồn đã đổi nhưng JPEG vẫn là bản cũ. Hãy kiểm lại bản in.');
    return {jpeg,stamp};
}

export function checkPin(input,entry) {
    if (!entry || entry.stamp!==pin(input,entry.jpeg).stamp) stale(input.code);
    return entry.jpeg;
}

export function checkedPrint(code,jpeg) {
    const jpg=print(code);
    if (digest(jpg)!==jpeg) stale(code);
    return jpg;
}

export function studioReviews(checkArt=false) {
    const index=json(file);
    for (const code of Object.keys(index)) if (!cards.has(code)) stale(code);
    const rows={...reviews};
    // Archived WebPs remain hidden. Carry their pinned hashes separately
    // from active print references, without reading or bundling the images.
    for (const [code,row] of Object.entries(reviews)) {
        if (row.status!=='held' || !originals[code]) continue;
        const {original,printed}=originals[code];
        const heldHashes=[...new Set([original,printed])];
        if (!heldHashes.every(h=>typeof h==='string' && /^[0-9a-f]{64}$/.test(h)))
            throw Error('Kiểm tra dấu vân tay của ảnh đã lưu riêng cho '+code);
        rows[code]={...row,heldHashes};
    }
    for (const code of cards.keys()) {
        const jpeg=checkPin(inputs(code),index[code]);
        if (checkArt) checkedPrint(code,jpeg);
        rows[code]={...reviews[code],jpeg};
    }
    return rows;
}

function regenerate() {
    const previous=existsSync(file)?json(file):{};
    const lines=[...cards.keys()].sort().map(code=>{
        const entry=pin(inputs(code),digest(print(code)),previous[code]);
        return '  '+JSON.stringify(code)+': '+JSON.stringify(entry);
    });
    // Finish validation of the whole batch before replacing the derived file.
    const temp=file+'.'+process.pid+'.tmp';
    writeFileSync(temp,'{\n'+lines.join(',\n')+'\n}\n',{flag:'wx'});
    renameSync(temp,file);
}

if (process.argv[1] && resolve(process.argv[1])===fileURLToPath(import.meta.url)) {
    const [op,...extra]=process.argv.slice(2);
    if (extra.length || !['--write','--check','--check-art'].includes(op))
        throw Error('node studio/art-index.mjs --write | --check | --check-art');
    if (op==='--write') regenerate();
    else studioReviews(op==='--check-art');
    console.log(op,'·',cards.size,'mã JPEG ·',op==='--check'?'đã kiểm nguồn':'đã kiểm cả bản in');
}
