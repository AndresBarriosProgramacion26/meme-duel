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
const plan=read('illustrations'), originals=read('originals');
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
console.log('OK · chỉ mục WebP và JPEG · thay nguồn · căn ảnh · bỏ qua ảnh chờ');
