// Rebuild the offline comparison from the three checked-in, ID-only CSVs.
// A score for a named bot against a field and a six-piece win rate against
// one opponent have different denominators. Never add the two.
import assert from 'node:assert/strict';
import {mkdirSync,readFileSync,writeFileSync} from 'node:fs';
import {join,resolve} from 'node:path';
import {fileURLToPath} from 'node:url';

const root=fileURLToPath(new URL('../../',import.meta.url));
const read=p=>readFileSync(join(root,p),'utf8');
const folder='docs/rust/';
const presetNames=Object.fromEntries(JSON.parse(read('arena/data/presets.json')).decks.map(d=>[d.id,d.name]));
const files=['phong-an-16-12','bot-bo-16-12','bot-16-12'];
const contents=()=>files.map(key=>read(folder+key+'.csv'));
const headers=[
    'offset,level,seat,games_per_variant,variant_a,variant_b,opponent,wins_a,wins_b,seals_a,seals_b',
    'rounds,offset,level,opponent_level,deck,games,wins,draws,losses,score_pct,opponent_on_this_deck_pct',
    'rounds,offset,level,opponent_level,actions,turns,fingerprint,games,wins,draws,losses,score_pct,first_pct,second_pct,paired_w,paired_d,paired_l'
];
const strings=new Set(['opponent','deck','variant_a','variant_b','fingerprint']);
function rows(text,n){
    const [header,...lines]=text.trim().split(/\r?\n/);
    assert.equal(header,headers[n],files[n]);
    const keys=header.split(',');
    return lines.map((raw,i)=>{
        const line=raw.split(',');
        const at=files[n]+' dòng '+(i+2);
        assert.equal(line.length,keys.length,at);
        return Object.fromEntries(line.map((item,j)=>{
            const key=keys[j];
            if(strings.has(key)){
                assert.match(item,/^[a-zA-Z0-9_-]+$/,at);
                return [key,item];
            }
            if(key.endsWith('_pct')){
                assert.match(item,/^\d+(\.\d{1,2})?$/,at);
                assert(+item<=100,at);
            }else{
                assert.match(item,/^\d+$/,at);
                assert(Number.isSafeInteger(+item),at);
            }
            return [key,+item];
        }));
    });
}
const score=({wins,draws,games})=>(wins+.5*draws)*100/games;
const agreement=r=>r.games>0&&r.wins+r.draws+r.losses===r.games&&Math.abs(r.score_pct-score(r))<=.00501;
const botKey=r=>[r.offset,r.level,r.opponent_level].join('-');
export const sealSchedules=[
    [914121671,1,0,1024],[215184787,1,1,1024],[343184227,1,0,384],
    [443184227,2,1,384],[543184227,3,1,384],
    [733869299,3,1,384,'default','summon'],[733869299,3,1,384,'default','set']
].map(([offset,level,seat,games_per_variant,variant_a='TG-03',variant_b='N15'])=>
    ({offset,level,seat,games_per_variant,variant_a,variant_b}));
export const botSchedules=[120,24].flatMap(rounds=>[[1,1],[2,2],[3,3],[2,1],[3,1]].map(([level,opponent_level])=>
    ({rounds,level,opponent_level,offset:rounds===120?2026121607:1926081703})));

export function compare([seals,byDeck,all]=contents()){
    const names=Object.keys(presetNames);
    const field=names.filter(id=>id!=='phong-an');
    assert.equal(names.length,35);
    const cases=new Map(),experiments=new Map();
    for(const r of rows(seals,0)){
        assert(field.includes(r.opponent)&&[1,2,3].includes(r.level)&&r.seat<=1,'Sai đối thủ, ghế hoặc cấp');
        const n=r.games_per_variant;
        assert(n>0&&n%2===0&&r.seals_a<=r.wins_a&&r.wins_a<=n&&r.seals_b<=r.wins_b&&r.wins_b<=n,'Số ván Phong Ấn');
        const id=[r.offset,r.level,r.seat,r.variant_a,r.variant_b].join('-');
        if(!experiments.has(id)){
            const schedule=sealSchedules.find(fields=>Object.keys(fields).every(k=>r[k]===fields[k]));
            assert(schedule,'Sai lịch Phong Ấn');
            experiments.set(id,{...schedule,entries:[]});
        }
        const s=experiments.get(id);
        assert(n===s.games_per_variant&&!s.entries.some(x=>x.opponent===r.opponent),'Trùng đối thủ hoặc lệch cỡ mẫu');
        s.entries.push(r);
    }
    for(const v of experiments.values())assert.equal(v.entries.length,field.length,'Thiếu cặp Phong Ấn');
    const novice=[...experiments.values()].filter(v=>v.variant_a==='default');
    if(novice.length===2){
        const baseline=v=>v.entries.map(r=>[r.opponent,r.wins_a,r.seals_a]).sort();
        assert.deepEqual(baseline(novice[0]),baseline(novice[1]),'Hai đối chứng Tập sự dùng lại cùng lượt xào');
    }
    for(const r of rows(all,2)){
        const id=botKey(r);
        assert(!cases.has(id)&&[1,2,3].includes(r.level)&&[1,2,3].includes(r.opponent_level),'Trùng lịch hoặc sai cấp');
        assert.match(r.fingerprint,/^[0-9a-f]{16}$/);
        assert(agreement(r)&&r.games===r.rounds*names.length*field.length*2&&
            2*(r.paired_w+r.paired_d+r.paired_l)===r.games,'Tổng số ván');
        assert(botSchedules.some(s=>s.rounds===r.rounds&&botKey(s)===id),'Sai lịch đấu máy');
        assert(Math.abs((r.first_pct+r.second_pct)/2-score(r))<=.00501,'Điểm đi trước và đi sau');
        assert(Math.abs(2*(r.paired_w-r.paired_l)-(r.wins-r.losses))<=r.draws&&
            (r.level!==r.opponent_level||2*r.paired_d===r.games),'Điểm cặp đấu');
        cases.set(id,{...r,entries:[]});
    }
    for(const r of rows(byDeck,1)){
        const group=cases.get(botKey(r));
        assert(group&&r.rounds===group.rounds&&names.includes(r.deck)&&!group.entries.some(x=>x.deck===r.deck),'Trùng bộ hoặc sai lịch');
        assert(agreement(r)&&r.games===r.rounds*field.length*2,'Sai số ván hoặc điểm theo bộ');
        assert(r.level!==r.opponent_level||r.score_pct===r.opponent_on_this_deck_pct,'Điểm cùng cấp');
        group.entries.push(r);
    }
    for(const group of cases.values()){
        assert.equal(group.entries.length,names.length);
        const reference=group.entries.reduce((n,r)=>n+r.opponent_on_this_deck_pct,0)/names.length;
        assert(Math.abs(reference+score(group)-100)<=.00501,'Điểm đối chứng theo bộ');
        for(const key of ['games','wins','draws','losses'])
            assert.equal(group.entries.reduce((n,d)=>n+d[key],0),group[key],key);
    }
    assert.equal(experiments.size,7);
    assert.equal(cases.size,10);
    const seal=sealSchedules.map(s=>[...experiments.values()].find(r=>r.offset===s.offset&&r.variant_b===s.variant_b));
    return {names:presetNames,seal,bot:botSchedules.map(s=>cases.get(botKey(s)))};
}

export function render(data=compare(),template=read('arena/print/balance.html')){
    assert.equal(template.split('/*DATA*/null').length,2,'Thiếu chỗ nhúng dữ liệu');
    const html=template.replace('/*DATA*/null',()=>JSON.stringify(data).replaceAll('<','\\u003c'));
    return html;
}

if(process.argv[1]&&resolve(process.argv[1])===fileURLToPath(import.meta.url)){
    const html=render();
    const out=join(root,'arena/out/guide');
    mkdirSync(out,{recursive:true});
    writeFileSync(join(out,'Can-bang.html'),html);
    console.log('Phong Ấn · 7 đối chứng × 34 đối thủ · 10 lịch × 35 bộ · Can-bang.html');
}
