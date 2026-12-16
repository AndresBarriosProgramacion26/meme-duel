import assert from 'node:assert/strict';
import {createHash} from 'node:crypto';
import {readFileSync,writeFileSync,mkdtempSync,rmSync} from 'node:fs';
import {tmpdir} from 'node:os';
import {join} from 'node:path';
import {inspect} from '../../scripts/arena/inbox/files.mjs';
import {zip} from '../../scripts/arena/inbox/zip.mjs';
import {decodePacket,defaults,fromCard,matchRequest,validateShape} from '../shared/proposal.mjs';
import {enginePath} from '../sim/build.mjs';
import {runStudio} from '../sim/bridge.mjs';
import {review} from '../review.mjs';
import './art-index.mjs';

const bytes=readFileSync(enginePath);
const code='MM-01';
const {base}=await runStudio(bytes,{op:'preview',code});
const packet={
    format:'meme-duel-studio',version:1,rules:2,code,engine:createHash('sha256').update(bytes).digest('hex'),
    purpose:'review',intent:'edit',draft:{...fromCard(base),atk:800},
    source:{...defaults(),reason:'Thử một thay đổi.'},art:null,
    trial:{home:'meo',away:'ai-hoi',seed:'0123456789abcdef',bot:1,pairs:4}
};
const lab=mkdtempSync(join(tmpdir(),'md-review-'));
const name=join(lab,'test.json');
const file=p=>{writeFileSync(name,JSON.stringify(p));return name;};
try {
    const json=JSON.stringify(packet);
    assert.deepEqual(decodePacket(json),packet);
    assert.throws(()=>decodePacket(json.replace('"draft":','"draft":null,"dr\\u0061ft":')),/lặp/);
    assert.throws(()=>decodePacket(json.replace('"atk":','"atk":100,"atk":')),/lặp/);
    assert.throws(()=>decodePacket(' '.repeat(65000)+'ế'.repeat(300)),/64 KiB/);
    assert.throws(()=>decodePacket(json.replace('{"format"','{"__proto__":{},"format"')));
    for (const patch of [
        {approved:true},{won:8},{script:'run'},{rules:0},{version:99},{engine:null},{code:'../../bad'},
        {draft:{...packet.draft,atk:0.5}},{draft:{...packet.draft,tuner:1}},{source:{...packet.source,meme:'\x1b[31m'}},
        {trial:{...packet.trial,pairs:17}},{trial:{...packet.trial,seed:0}},
        {art:{sha256:'0'.repeat(64),width:8000,height:8000,x:0,y:0,scale:1,paper:'ivory'}}
    ]) assert.throws(()=>validateShape({...packet,...patch}));
    for (const name of ['bad/name','../bad','a/../b','public//test','abc\\data']) {
        assert.throws(()=>zip([{name,data:''}]));
        if (name!=='bad/name') assert.throws(()=>zip([{name,data:''}],{subfolders:true}));
    }
    const first=await review(file(packet));
    assert.equal(first.report.after.games,8);
    assert.deepEqual(first.changes,{atk:[600,800]});
    assert.deepEqual(await review(name),first);
    assert.equal(first.approved,undefined);
    // The reference build uses the modified MM-01 in only one of eight games.
    const rare={...packet,trial:{...packet.trial,seed:'000000000000001c'}};
    const simulated=await runStudio(bytes,matchRequest(rare));
    const notices=(await review(file(rare))).notices;
    for (const note of simulated.warnings) assert(notices.includes(note));
    await assert.rejects(review(file({...packet,engine:'0'.repeat(64)})),/Khác phiên bản/);
    assert.equal((await review(name,{recheck:true})).sameBuild,false);
    await assert.rejects(review(file({...packet,purpose:'draft'})),/nháp/);
    await assert.rejects(review(file({...packet,draft:{...packet.draft,atk:5000}})));
    await assert.rejects(review(file({...packet,trial:{...packet.trial,home:'aaaa'}})));
    await assert.rejects(review(file({...packet,code:'X1',draft:null,source:{...packet.source,effect:'ghi chú'}})));
    assert.equal((await review(file({...packet,code:'X1',draft:null,trial:null,source:{...packet.source,effect:'ghi chú'}}))).code,'X1');
    const fresh={...packet,intent:'new',draft:{...packet.draft,name:'Huh? Cat'},
        source:{...packet.source,meme:'Huh? Cat',context:'Mẫu phản ứng.'}};
    for (const example of ['','http://example.org','javascript:void(0)','https://127.0.0.1/x',
        'https://example.org/test','https://sample.invalid/meme','https://local.test/x','https://youtu.be/test?auth=test',
        'https://user:password@example.com','https://a.local','https://example.com?api_key=abcd']) {
        await assert.rejects(review(file({...fresh,source:{...fresh.source,example}})),/HTTPS/);
    }
    fresh.source.example='https://knowyourmeme.com/memes/huh-cat';
    // A held code stays identifiable to the reviewer even when neither the
    // submitted title nor the example matches its archived meme.
    for (const code of ['BR-12','BR-13','N4','N22']) {
        const {base}=await runStudio(bytes,{op:'preview',code});
        const edit={...packet,code,trial:null,draft:fromCard(base),
            source:{...packet.source,effect:'Giới hạn một lần mỗi lượt.'}};
        const rename={...edit,draft:{...edit.draft,name:fresh.draft.name},source:fresh.source};
        for (const entry of [edit,rename]) {
            const result=await review(file(entry));
            const hits=result.notices.filter(line=>line.includes('tạm rút'));
            assert.equal(hits.length,1,code);
            assert(hits[0].includes(code+' · '+base.name),hits[0]);
            assert.equal(result.proposedName,entry.draft.name);
            assert.equal(result.approved,undefined);
        }
    }
    const held=/BR-13 · Cá Rô Cầm Dép Lào.*tạm rút/;
    for (const intent of ['new','edit']) {
        const exact={...fresh,intent,trial:null,draft:{...fresh.draft,name:'Cá Rô Cầm Dép Lào'}};
        const draft={...exact,purpose:'draft'};
        assert.deepEqual(decodePacket(JSON.stringify(draft)),draft);
        await assert.rejects(review(file(draft)),/nháp.*BR-13.*tạm rút/);
        // Rust rejects the exact duplicate. The reviewer still needs the hold reason.
        await assert.rejects(review(file(exact)),held);
        const plain=await review(file({...exact,draft:{...exact.draft,name:'ca ro cam dep lao'}}));
        assert.match(plain.notices.join(' '),held);
        assert.equal(plain.approved,undefined);
        const other=await review(file({...fresh,intent,trial:null,source:{...fresh.source,meme:'Hoi Cau Nao Kho Cau Do'}}));
        assert.match(other.notices.join(' '),/Tên meme.*N4 · Hỏi Câu Nào Khó Câu Đó.*tạm rút/);
    }
    const checked=await review(file(fresh));
    assert.equal(checked.proposedName,'Huh? Cat');
    assert.match(checked.notices.join(' '),/chưa được cấp mã/);
    assert.doesNotMatch(checked.notices.join(' '),/chỉ để đối chứng/);
    const renamed=await review(file({...fresh,draft:{...fromCard(base),name:'Huh? Cat'}}));
    assert.match(renamed.notices.join(' '),/Đổi tên.*chỉ để đối chứng/);
    assert.equal(renamed.report.changed,0);
    const proposal={...packet,source:{...packet.source,effect:'Đề xuất một cách rút khác.'}};
    const prose=await review(file({...proposal,draft:fromCard(base)}));
    assert.match(prose.notices.join(' '),/chưa mô phỏng.*đối chứng/);
    assert.deepEqual(prose.report.before,prose.report.after);
    const mixed=(await review(file(proposal))).notices.join(' ');
    assert.match(mixed,/chưa mô phỏng/);
    assert.doesNotMatch(mixed,/đối chứng/);
    const prints=JSON.parse(readFileSync(new URL('../../arena/data/studio-art.json',import.meta.url),'utf8'));
    const art={sha256:prints[code].jpeg,width:600,height:600,scale:1,x:0,y:0,paper:'ink'};
    // Old drafts remain repairable, but private paths cannot travel in a review credit.
    for (const credit of ['"D:\\Anh\\anh-01.jpg"', 'Tên tác giả\n“D:/Anh/02.png”',
        'Ảnh (file:///anh.webp)', '«\\\\share\\01.png»', 'https://youtu.be/test?token=demo']) {
        const entry={...fresh,trial:null,art,source:{...fresh.source,credit}};
        const draft={...entry,purpose:'draft'};
        assert.deepEqual(decodePacket(JSON.stringify(draft)),draft);
        await assert.rejects(review(file(entry)),/ghi công ảnh/);
    }
    const credit='Tác giả “Tú” · O’Neil\nhttps://www.youtube.com/@gamethaudem';
    const example='https://www.youtube.com/watch?v=zIGbnt-3HIg&t=22s';
    const timed=await review(file({...fresh,trial:null,art,source:{...fresh.source,credit,example}}));
    assert.equal(timed.source.credit,credit);
    assert.equal(timed.source.example,example);
    const jpeg=await review(file({...fresh,source:{...fresh.source,credit:'Kiểm đối chiếu JPEG.'},art}));
    assert.match(jpeg.notices.join(' '),/Tệp ảnh trùng với MM-01/);
    assert.equal(jpeg.photoHashMatches,null);
    const photo=new URL('../../public/cards/ca-ro-cam-dep-lao.webp',import.meta.url);
    const archived=readFileSync(photo);
    const {width,height}=inspect(archived,'webp');
    const sha256=createHash('sha256').update(archived).digest('hex');
    const restored=await review(file({...fresh,trial:null,source:{...fresh.source,credit:'Ảnh lưu riêng.'},
        art:{...art,width,height,sha256}}),{photo});
    assert.equal(restored.photoHashMatches,true);
    assert.match(restored.notices.join(' '),/Tệp ảnh.*BR-13 · Cá Rô Cầm Dép Lào.*tạm rút/);
    for (const name of [base.name.toUpperCase(),base.name.replace(' ','  '),'Mèo Lịch Sự'.normalize('NFD')]) {
        await assert.rejects(review(file({...fresh,draft:{...fresh.draft,name}})),/tên meme khác|đã dùng/i);
    }
    const unfinished={...packet,purpose:'draft',draft:{...packet.draft,atk:'801.5'},
        trial:{...packet.trial,pairs:'',seed:'123'}};
    assert.deepEqual(decodePacket(JSON.stringify(unfinished)),unfinished);
    assert.throws(()=>validateShape({...unfinished,purpose:'review'}));
    assert.throws(()=>validateShape({...unfinished,purpose:'review',draft:packet.draft}));
    assert.throws(()=>validateShape({...unfinished,trial:{...packet.trial,seed:'\u202e'}}));
    assert.throws(()=>validateShape({...unfinished,draft:{...packet.draft,atk:'abc'}}));
    console.log('OK · đề xuất · kiểm tra tệp · mã khóa · lặp trận · đường dẫn ZIP');
} finally {
    rmSync(lab,{recursive:true,force:true});
}
