import assert from 'node:assert/strict';
import {createHash} from 'node:crypto';
import {readFileSync} from 'node:fs';
import {checkPin,pin,printInputs,studioReviews} from '../art-index.mjs';
import {indexEvidence} from '../shared/proposal.mjs';

const hash=data=>createHash('sha256').update(data).digest('hex');
const read=name=>JSON.parse(readFileSync(new URL('../../arena/data/'+name+'.json',import.meta.url),'utf8'));
const cards=read('source').cards;
const table=read('studio-art');
const rows=studioReviews();
const notes=indexEvidence(Object.entries(rows));
const originals=read('originals');
const heldNames={
    'BR-12':'Banh Mi Ten Lua','BR-13':'Ca Ro Cam Dep Lao',
    N4:'Hoi Cau Nao Kho Cau Do',N22:'Ban Nhau Thieu Mot Nguoi'
};
assert.deepEqual(cards.filter(c=>c.held).map(c=>c.code).sort(),Object.keys(heldNames).sort());
for (const {code,art,name,held} of cards) {
    const row=rows[code];
    if (!held) {
        assert.equal(row.heldHashes,undefined);
        const regular=notes({intent:'new',draft:{name},source:{meme:row.meme},art:{sha256:row.sha256}});
        assert.doesNotMatch(regular.join(' '),/tạm rút/,code);
        continue;
    }
    assert.equal(row.sha256,null);
    const match=packet=>{
        const hits=notes({code:'MM-01',...packet});
        assert.equal(hits.length,1,code);
        assert(hits[0].includes(code+' · '+name) && hits[0].includes('tạm rút'),hits[0]);
    };
    match({intent:'edit',code,draft:{name}});
    match({intent:'edit',code,draft:{name:name+' 2'}});
    match({intent:'new',code,draft:{name:name+' 2'}});
    const plain=heldNames[code].toUpperCase().replaceAll(' ','  ');
    for (const intent of ['new','edit']) {
        for (const title of [name,name.normalize('NFD'),plain]) match({intent,draft:{name:title}});
        match({intent,source:{meme:plain}});
        assert.deepEqual(notes({intent,draft:{name:plain+' 2'}}),[]);
    }
    const {file,original,printed}=originals[code];
    assert.deepEqual(row.heldHashes,[original,printed]);
    for (const [input,sha256] of [[art+'.webp',printed],['_candidates/'+file,original]]) {
        assert.equal(hash(readFileSync(new URL('../../public/cards/'+input,import.meta.url))),sha256);
        match({intent:'edit',art:{sha256}});
        match({intent:'edit',code,draft:{name},art:{sha256}});
        match({intent:'new',draft:{name},source:{meme:plain},art:{sha256}});
    }
}
for (const {code} of cards) {
    const r=rows[code];
    if (!r.sha256) {
        assert.equal(table[code],undefined);
        assert.equal(r.jpeg,undefined);
        continue;
    }
    assert.equal(table[code].jpeg,r.jpeg);
    for (const sha256 of [r.sha256,r.jpeg]) {
        const hits=notes({intent:'edit',art:{sha256}});
        assert(hits.some(line=>line.includes(code+' · '+r.name)),code);
    }
}

// Use a real approved pair, but exercise all I/O failures with in-memory
// inputs. No Unity folder or copies of the original pictures are needed.
const plan=read('illustrations');
const card=cards.find(c=>plan[c.code]?.mode==='extend' && rows[c.code].jpeg);
const code=card.code, spec=plan[code], original=originals[code], webp=rows[code].sha256;
assert.match(original.file,/^[a-z0-9-]+\.webp$/);
assert.equal(spec.original,'public/cards/_candidates/'+original.file);
const raw=readFileSync(new URL('../../'+spec.original,import.meta.url));
const input=(override={},reader=()=>raw)=>printInputs(card,webp,
    {...spec,...override},original,[],reader);
const entry=table[code];
assert.equal(checkPin(input({memo:'Ghi chú khác'}),entry),entry.jpeg);
const reversed=Object.fromEntries(Object.entries(spec).reverse());
assert.equal(checkPin(printInputs(card,webp,reversed,original,[],()=>raw),entry),entry.jpeg);
assert.throws(()=>checkPin(input(),undefined));
assert.throws(()=>checkPin(input(),{...entry,jpeg:hash('another JPEG')}));
assert.throws(()=>checkPin(input({at:[13,37]}),entry));
assert.throws(()=>checkPin({...input(),webp:hash('new WebP')},entry));
assert.throws(()=>pin(input({matte:[7,8,9]}),entry.jpeg,entry),/JPEG vẫn là bản cũ/);
assert.throws(()=>input({},()=>Buffer.from('changed')),/Tệp gốc đã đổi/);
const never=()=>assert.fail('Không được đọc tệp này');
for (const change of [{mode:'pending'},{original:'../x.webp'},{mode:'expanded',file:'x.png'}])
    assert.throws(()=>input(change,never),/chưa được duyệt|kiểm tra ảnh nguồn/);
assert.throws(()=>printInputs(card,webp,spec,original,[original.file],never),/kiểm tra ảnh nguồn/);
assert.throws(()=>printInputs({...card,held:true},webp,spec,original,[],never),/chưa được duyệt/);
const expanded={mode:'expanded',file:'arena/assets/retouched/'+code+'.png'};
const border=s=>input(expanded,path=>path===spec.original?raw:Buffer.from(s));
assert.throws(()=>checkPin(border('b'),pin(border('a'),entry.jpeg)));
console.log('OK · chỉ mục WebP và JPEG · thay nguồn · căn ảnh · mã tạm rút và ảnh lưu riêng');
