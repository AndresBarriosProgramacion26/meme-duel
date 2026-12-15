import {chromium,firefox,webkit} from '@playwright/test';
import {createRequire} from 'node:module';
import {readFileSync,existsSync,mkdtempSync,rmSync} from 'node:fs';
import {tmpdir} from 'node:os';
import {join,resolve} from 'node:path';
import {fileURLToPath,pathToFileURL} from 'node:url';
import assert from 'node:assert/strict';
import {decodePacket} from '../shared/proposal.mjs';
import {review} from '../review.mjs';

const root=fileURLToPath(new URL('../../',import.meta.url));
const local=process.argv.includes('--art');
const kind=process.env.STUDIO_BROWSER || 'chromium';
const tests={chromium,firefox,webkit};
const browserType=tests[kind];
assert(browserType,'Chọn chromium, firefox hoặc webkit.');
const pageFile=join(root,'arena/out/studio',local?'local':'portable','Meme-Duel-Studio.html');
const axeSource=readFileSync(createRequire(import.meta.url).resolve('axe-core/axe.min.js'),'utf8');
const temp=mkdtempSync(join(tmpdir(),'md-ui-'));
const executablePath=kind==='chromium' ? [
    process.env.MEME_CHROMIUM,
    chromium.executablePath(), 'C:/Program Files/Google/Chrome/Application/chrome.exe',
    'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'
].find(p=>p && existsSync(p)) : undefined;
const browser=await browserType.launch({headless:true,executablePath,downloadsPath:temp});
try {
    const page=await browser.newPage({viewport:{width:1440,height:900},locale:'vi-VN',reducedMotion:'reduce'});
    page.setDefaultTimeout(9500);
    const errors=[],external=[];
    page.on('pageerror',e=>errors.push(e.message.slice(0,250)));
    page.on('console',m=>{if(m.type()==='error') errors.push(m.text().slice(0,250));});
    page.on('request',r=>{if (/^https?:/i.test(r.url())) external.push(r.url());});
    page.on('dialog',d=>d.accept());
    await page.context().setOffline(true);
    await page.goto(pathToFileURL(pageFile).href);
    const q=selector=>page.locator(selector);
    const click=selector=>q(selector).click();
    const wait=()=>page.waitForFunction(()=>document.querySelector('#print .card') &&
        !document.querySelector('#save').disabled);
    const field=async(key,v)=>{
        await q('#'+key).fill(String(v));
        await wait();
    };
    const pick=async code=>{
        await field('query',code);
        await click('#results [data-code="'+code+'"]');
        await wait();
        assert.equal(await q('#code').textContent(),code);
    };
    const save=async selector=>{
        const download=page.waitForEvent('download');
        await click(selector);
        const path=await (await download).path();
        return {file:decodePacket(readFileSync(path,'utf8')),path};
    };
    const checkA11y=async label=>{
        const violations=await page.evaluate(async()=> (await window.axe.run(document,{
            runOnly:{type:'tag',values:['wcag2a','wcag2aa','wcag21a','wcag21aa','wcag22aa']}
        })).violations.map(v=>[v.id,v.nodes.slice(0,4).map(n=>n.target)]));
        assert.deepEqual(violations,[],label+' · '+JSON.stringify(violations));
    };
    const size=async(width,height)=>{
        await page.setViewportSize({width,height});
        await page.evaluate(()=>new Promise(done=>requestAnimationFrame(()=>requestAnimationFrame(()=>done()))));
        const bad=await page.evaluate(()=>{
            const selectors=['body','#top','#library','#results','#editor','#scroll','#dialog[open]','#board'];
            const res=[];
            for (const s of selectors) {
                const el=document.querySelector(s);
                if (el && el.scrollWidth-el.clientWidth>1) res.push([s,el.clientWidth,el.scrollWidth]);
            }
            const card=document.querySelector('#print .card')?.getBoundingClientRect();
            const board=document.getElementById('canvas').getBoundingClientRect();
            if (board.width && (card.width>board.width+1 || card.height>board.height+1)) res.push('print');
            return res;
        });
        assert.deepEqual(bad,[],'Tràn khung ở '+width+' · '+JSON.stringify(bad));
    };
    const snap=async name=>{
        if(process.env.STUDIO_SHOTS) await page.screenshot({path:resolve(process.env.STUDIO_SHOTS,name+'.png')});
    };
    await wait();
    assert.equal(await q('#matches').textContent(),'933 lá');
    assert.equal(await q('#results .result').count(),24);
    assert.equal(await q('#name').inputValue(),'Mèo "Hả?"');
    const count=local?1:0;
    assert.equal(await q('#print img').count(),count);
    await page.evaluate(axeSource);
    await checkA11y('Thông số');
    await snap('Studio');
    await click('#tEffects');
    await checkA11y('Hiệu ứng');
    await page.keyboard.press('ArrowRight');
    assert.equal(await q('#tTrial').getAttribute('aria-selected'),'true');
    await checkA11y('Đấu thử');
    await click('#tProposal');
    await checkA11y('Đề xuất');
    await click('#about');
    await checkA11y('Hướng dẫn');
    await page.keyboard.press('Escape');
    if (kind!=='webkit') assert.equal(await page.evaluate(()=>document.activeElement.id),'about');
    await click('#tSpecs');
    for (const [width,height] of [[1280,720],[1040,680],[1024,768],[768,1024],[390,844],[320,568]]) {
        await size(width,height);
        if (width<760) {
            await click('button[data-pane=board]');
            await size(width,height);
            await checkA11y('Xem lá '+width);
            if (width===390) await snap('Studio-Mobile');
            await click('button[data-pane=editor]');
            await size(width,height);
            await checkA11y('Soạn lá '+width);
        }
        if (width<1040) {
            await click('button[data-pane=library]');
            await size(width,height);
            await checkA11y('Kho '+width);
            await click('button[data-pane=board]');
        }
    }
    await size(1440,960);
    await click('#big');
    await checkA11y('Bản in lớn');
    await page.keyboard.press('Escape');
    await click('#nextPage');
    assert.match(await q('#page').textContent(),/^Trang 2 /);
    await click('#prevPage');
    await field('query','meo ha');
    assert(await q('#results [data-code="MM-01"]').count());
    await pick('X1');
    assert.equal(await q('#name').inputValue(),'Vũ Công Người Brazil');
    for (const key of ['atk','frame','new','run']) assert(await q('#'+key).isDisabled());
    await click('#send');
    await field('src-reason','Thử ghi chú.');
    await field('src-effect','Kiểm tra đúng sáu mã khi phát lại.');
    const notes=await save('#download');
    assert.equal(notes.file.trial,null);
    assert.equal(notes.file.draft,null);
    assert.equal((await review(notes.path)).code,'X1');
    await pick('MM-01');
    await field('atk',1150);
    await click('#base');
    assert.match(await q('#print .foot').textContent(),/600/);
    await click('#draft');
    assert.match(await q('#print .foot').textContent(),/1150/);
    await click('#results [data-code="MM-01"]');
    await field('query','MM-02');
    await click('#results [data-code="MM-02"]');
    await q('#dialog[open]').waitFor();
    await page.keyboard.press('Escape');
    assert.equal(await q('#atk').inputValue(),'1150');
    await q('#kind').selectOption('trap');
    await wait();
    assert.equal(await q('#level').inputValue(),'2');
    assert(await q('#run').isDisabled());
    await click('#problems button');
    await wait();
    assert.equal(await q('#level').inputValue(),'0');
    assert.equal(await q('#atk').inputValue(),'0');
    assert(!await q('#tuner').isChecked());
    assert(await q('#run').isEnabled());
    await click('#revert');
    await click('#dialog .next');
    await page.waitForFunction(()=>document.getElementById('kind').value==='monster');
    await field('atk',3600);
    await click('#tEffects');
    await field('findSkill','rut');
    await field('findSkill','');
    await q('#skill').selectOption('Double');
    await wait();
    await q('#route').selectOption('Chase');
    await wait();
    await click('#tTrial');
    await field('seed','123');
    await click('#run');
    await q('#simStatus .error').waitFor();
    await field('seed','0123456789abcdef');
    await click('#run');
    await q('#report table').waitFor();
    const result=await q('#report').textContent();
    assert.match(result,/8 thắng/);
    await checkA11y('Kết quả');
    await q('#report').scrollIntoViewIfNeeded();
    await snap('Dau-thu');
    await click('#tProposal');
    await field('src-reason','Thử ngưỡng sức mạnh cao để phát hiện bộ áp đảo.');
    const proposal=await save('#send');
    const replay=await review(proposal.path);
    assert.equal(replay.report.before.games,8);
    assert.equal(replay.report.after.games,8);
    assert(result.includes(replay.report.after.wins+'/8 thắng'));
    assert.equal(proposal.file.source.reason,replay.source.reason);
    await pick('MM-E1');
    assert(await q('#level').isDisabled());
    await q('#upload').setInputFiles(proposal.path);
    await page.waitForFunction(()=>document.getElementById('atk').value==='3600');
    await click('#tTrial');
    await click('#run');
    await q('#report table').waitFor();
    assert.equal(await q('#report').textContent(),result);
    await field('pairs',1);
    assert.equal(await q('#report table').count(),0);
    await click('#save');
    await click('#new');
    await page.waitForFunction(()=>document.getElementById('code').textContent==='MỚI');
    assert.equal(await q('#print img').count(),0);
    await field('name','Huh? Cat');
    await click('#send');
    assert(await q('#download').isDisabled());
    await field('src-reason','Thử nguồn của một meme có thật.');
    await field('src-meme','Huh? Cat');
    await field('src-context','Được dùng làm phản ứng ngơ ngác.');
    await field('src-example','https://example.org/?token=missing');
    assert(await q('#download').isDisabled());
    await field('src-example','https://example.org/test');
    assert(await q('#download').isEnabled());
    const photo=join(root,'public/cards/meo-ha.webp');
    await click('#frame');
    await checkA11y('Căn ảnh');
    await size(320,660);
    await size(1440,960);
    await q('#dialog [type=file]').setInputFiles({name:'bad.png',mimeType:'image/png',buffer:Buffer.from('bad')});
    await q('#dialog .error').waitFor();
    await q('#dialog [type=file]').setInputFiles(photo);
    await page.waitForFunction(()=>!document.querySelector('#confirm').disabled);
    await q('#size').fill('128');
    await q('#offsetX').fill('-46');
    await click('#confirm');
    assert(await q('#download').isDisabled());
    await field('src-credit','Ảnh cục bộ cho kiểm thử. Chưa xác nhận giấy phép.');
    const proposed=await save('#download');
    assert.equal(proposed.file.intent,'new');
    assert.equal(proposed.file.art.scale,1.28);
    assert.equal(proposed.file.art.x,-.46);
    assert.equal((await review(proposed.path,{photo})).photoHashMatches,true);
    await assert.rejects(review(proposed.path,{photo:join(root,'arena/assets/app-icon.png')}));
    const draft=await save('#save');
    assert.equal(draft.file.purpose,'draft');
    assert(!readFileSync(draft.path,'utf8').includes('meo-ha.webp'));
    await pick('MM-02');
    await q('#upload').setInputFiles(draft.path);
    await page.waitForFunction(()=>document.getElementById('code').textContent==='MỚI');
    assert(await q('#download').isDisabled());
    await click('#frame');
    await q('#dialog [type=file]').setInputFiles(join(root,'arena/assets/app-icon.png'));
    await q('#dialog .error').waitFor();
    assert(await q('#confirm').isDisabled());
    await q('#dialog [type=file]').setInputFiles(photo);
    await page.waitForFunction(()=>!document.querySelector('#confirm').disabled);
    assert.equal(await q('#size').inputValue(),'128');
    await click('#confirm');
    assert(await q('#download').isEnabled());
    const corrupt=Buffer.from(JSON.stringify({...draft.file,approved:true}));
    await q('#upload').setInputFiles({name:'reject.json',mimeType:'application/json',buffer:corrupt});
    await page.waitForFunction(()=>document.getElementById('live').textContent.includes('trường'));
    assert.equal(await q('#name').inputValue(),'Huh? Cat');
    assert.deepEqual(external,[]);
    assert.deepEqual(errors,[]);
    console.log('OK ·',kind,local?'ảnh cục bộ':'bản gọn','· 8 cỡ · axe · ngoại tuyến · sửa · đề xuất · nạp lại · khóa · căn ảnh · đấu thử');
} finally {
    await browser.close();
    rmSync(temp,{recursive:true,force:true});
}
