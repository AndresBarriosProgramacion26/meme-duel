import {by,block,para,options,decks,node,issueList} from './dom.mjs';
import {matchRequest,readNumber,validateShape} from '../shared/proposal.mjs';
import {queue} from './engine.mjs';

const worker=queue();
const controls=['home','away','bot','pairs','seed'];
let busy=false;
const score=r=>Math.round(r.wins*1000/r.games)/10;
const format=n=>n.toLocaleString('vi-VN',{maximumFractionDigits:2});

export function suggestTrial(view) {
    return !view.locked && view.decks.length ? {
        home:view.decks[0].id,away:view.decks[0].id==='ai-hoi'?'meo':'ai-hoi',
        bot:1,pairs:4,seed:'0123456789abcdef'
    } : null;
}
export function setTrial(view,trial) {
    options('home',view.decks.map(d=>[d.id,decks.get(d.id)+' · '+d.copies+' bản']),trial?.home);
    options('away',[...decks],trial?.away);
    for (const key of ['bot','pairs','seed']) by(key).value=trial?.[key]??'';
    total();
}
function total() {
    const n=Number(by('pairs').value);
    by('total').textContent=Number.isInteger(n) && n>=1 && n<=16 ?
        n*4+' ván · Mỗi cặp dùng cùng mã xáo cho hai thứ tự đi trước trên cả hai bản.' :
        'Chọn từ 1 đến 16 cặp.';
}
export function updateTrial(view,ready) {
    const allowed=!view.locked && !!view.decks.length;
    // Keep the author's choice until they explicitly switch decks. Changing
    // a skill must not silently change the experiment or a saved draft.
    const home=by('home'), reasons=new Map(view.decks.map(d=>[d.id,d.blocked]));
    const blocked=reasons.get(home.value);
    for (const option of home.options) option.disabled=!!reasons.get(option.value);
    home.setAttribute('aria-invalid',String(!!blocked));
    home.setAttribute('aria-describedby','trialHint');
    for (const key of controls) by(key).disabled=!allowed;
    by('run').disabled=!allowed || !ready || !!blocked;
    by('total').hidden=!allowed;
    by('trialHint').textContent=view.locked ? 'Điều kiện gắn với mã riêng. Hãy ghi tình huống ở Đề xuất để đội phát triển kiểm tra trong game.'
        : !allowed ? 'Chưa có bộ mẫu chứa mã này. Hãy nêu tình huống ở Đề xuất.'
        : blocked ? blocked+' Hãy chọn '+view.decks.filter(d=>!d.blocked).map(d=>decks.get(d.id)).join(' hoặc ')+'.'
        : 'Thay từng bản '+view.code+' trong bộ thử. Đối thủ dùng nguyên bộ gốc. Lời đề xuất chưa viết thành luật sẽ không chạy.';
}
function reset() {
    by('run').textContent='So sánh hai bản';
    busy=false;
}
export function invalidate() {
    if (busy) {worker.cancel(); reset();}
    by('report').replaceChildren();
    by('simStatus').replaceChildren();
}
function draw({before,after,changed,warnings}) {
    const root=by('report');
    const title=block('',node('h3','Kết quả của bộ thử'));
    for (const [label,r] of [['Gốc',before],['Bản thử',after]]) {
        const bar=block('scorebar'+(r===after?' new':''),node('i'));
        bar.style.setProperty('--pct',score(r)+'%');
        title.append(block('between',label,node('span',r.wins+'/'+r.games+' thắng · '+format(score(r))+'%')),bar);
    }
    const table=node('table');
    const head=table.createTHead().insertRow();
    for (const label of ['Mỗi bản','Gốc','Thử']) head.append(node('th',label));
    const tbody=table.createTBody();
    for (const [key,label] of [
        ['losses','Thua'],['draws','Hòa'],['firstWins','Thắng khi đi trước'],
        ['secondWins','Thắng khi đi sau'],['turn1Wins','Thắng lượt 1'],
        ['meanTurns','Lượt trung bình'],['playedGames','Ván có dùng lá'],
        ['plays','Lần dùng lá'],['sets','Lần úp lá']
    ]) {
        const row=tbody.insertRow();
        const th=node('th',label);
        th.scope='row';
        row.append(th,node('td',format(before[key])),node('td',format(after[key])));
    }
    const brief=para(changed+' / '+before.games+' kết quả đổi khi so cùng thứ tự đi trước. Mẫu nhỏ, cần kiểm tra thêm trước khi cân bằng.');
    root.replaceChildren(title,table,brief);
    if (warnings?.length) root.append(block('warning',issueList(warnings)));
    for (const [i,match] of after.examples.entries()) {
        const details=node('details');
        details.append(node('summary',match.first===0?'Khi bộ thử đi trước':'Khi bộ thử đi sau'));
        details.append(node('code',match.seed));
        for (const [label,r] of [['Gốc',before],['Thử',after]]) {
            const game=r.examples[i];
            details.append(node('h4',label+' · '+game.turns+' lượt · '+game.moves+' nước'),
                issueList(game.log));
        }
        root.append(details);
    }
    const help=node('details');
    help.append(node('summary','Đọc kết quả'),
        para('Máy đếm lệnh gọi, lật, đặt thang, kích hoạt hoặc đáp trả, kể cả khi bị chặn. Úp tính riêng. Làm nguyên liệu, được gọi gián tiếp và đánh thường không tăng số lần dùng.'),
        para('Đổi loại hoặc cấp có thể làm đổi tay đầu do quy tắc bảo đảm quái nhỏ. Nhật ký chỉ trích các nước liên quan và kết quả.'));
    root.append(help);
}

export function installTrial(getPacket,changed) {
    for (const id of controls) by(id).oninput=()=>{
        invalidate();
        total();
        const obj=getPacket();
        obj.trial=Object.fromEntries(controls.map(k=>[k,k==='pairs'?readNumber(by(k),1,16):
            k==='bot'?Number(by(k).value):by(k).value]));
        changed();
    };
    by('run').onclick=async()=>{
        if (busy) {invalidate();by('simStatus').textContent='Đã dừng đấu thử.';return;}
        try {
            const data=validateShape({...getPacket(),purpose:'review'});
            if (!data.trial) throw Error('Chọn một bộ có chứa mã mẫu.');
            busy=true;
            by('run').textContent='Dừng đấu thử';
            by('simStatus').textContent='Đang thử '+data.trial.pairs*4+' ván trên máy…';
            by('report').replaceChildren();
            const result=await worker.request(matchRequest(data));
            if (!result) return;
            reset();
            if (!result.ok || result.before?.errors || result.after?.errors) {
                const issues=(result.issues||[]).map(i=>i.message);
                throw Error(issues.join(' ')||'Ván gặp lỗi. Đã bỏ kết quả so sánh.');
            }
            by('simStatus').textContent='Xong '+(result.before.games+result.after.games)+' ván.';
            draw(result);
            by('simStatus').scrollIntoView({block:'nearest'});
        } catch (e) {
            reset();
            by('simStatus').replaceChildren(block('error',e.message));
        }
    };
}
