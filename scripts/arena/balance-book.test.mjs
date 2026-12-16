import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {compare,render} from './balance-book.mjs';

const sample=()=>['phong-an-16-12','bot-bo-16-12','bot-16-12'].map(name=>
    readFileSync(new URL('../../docs/rust/'+name+'.csv',import.meta.url),'utf8').replaceAll('\r',''));

function change(index,before,after,pattern){
    const files=sample();
    assert(files[index].includes(before));
    files[index]=files[index].replace(before,after);
    assert.throws(()=>compare(files),pattern);
}

test('each schedule covers the field once, with the new shuffle first',()=>{
    const {seal,bot}=compare();
    assert.equal(seal.length,7);
    assert.equal(bot.length,10);
    assert.equal(seal[0].offset,914121671);
    assert.equal(seal[0].entries.length*seal[0].games_per_variant,34816);
    assert.equal(seal[0].entries.reduce((s,r)=>s+r.seals_b,0),16867);
    assert.equal(seal[0].entries.find(r=>r.opponent==='ngot').wins_b,212);
    assert.equal(seal[0].entries.find(r=>r.opponent==='lat-keo').wins_b,789);
    assert.equal(seal[0].opponent,undefined);
    assert.equal(bot[0].rounds,120);
    assert.equal(bot[0].level,1);
    assert.equal(bot[0].opponent_level,1);
    assert.equal(bot[0].entries.filter(r=>r.score_pct>=40&&r.score_pct<=60).length,35);
    assert.equal(bot[0].entries.find(r=>r.deck==='phong-an').score_pct,51.32);
});

test('rejects shifted columns, missing decks and duplicate opponents',()=>{
    change(0,'games_per_variant,variant_a','variant_a,games_per_variant',/phong-an/);
    change(0,'TG-03,N15,ca-khia,','TG-03,N15,ai-hoi,',/Trùng đối thủ/);
    const files=sample();
    files[1]=files[1].trim().split('\n').slice(0,-1).join('\n');
    assert.throws(()=>compare(files));
});

test('an alternate seat or a different baseline invalidates the comparison',()=>{
    change(0,'343184227,1,0','343184227,1,1',/Sai lịch/);
    change(0,'default,set,ngot,102,103,95,96','default,set,ngot,101,103,95,96',/đối chứng/);
    change(0,'N15,ngot,226,212,162,173','N15,ngot,226,212,162,213',/Số ván/);
});

test('rejects inconsistent totals and opponent scores even with intact row counts',()=>{
    change(2,'67.65,60.24','0,60.24',/Điểm đi trước/);
    change(1,'69.73,36.21','69.73,100',/đối chứng/);
    change(2,'0,28560,0\n','28560,0,0\n',/cặp đấu/);
    change(2,'34.02,37.88','34.03,37.88',/Tổng số ván/);
    change(2,'a248a6550f1f935d','a248a6550f1f935!',/dòng/);
});

test('the self-contained export round trips names safely into the inline script',()=>{
    const data=compare();
    data.names.ngot='</script><i>Mèo & Bạn</i>';
    const html=render(data);
    assert.equal(html.match(/<\/script>/g).length,1);
    const value=html.match(/const data=(.*);/)[1];
    assert.deepEqual(JSON.parse(value),data);
    assert.throws(()=>render(data,'Missing placeholder'),/Thiếu chỗ/);
});
