// Read-only maintainer check. No downloaded code, network, writes, imported
// approvals or assumed outcomes. This replays only bounded Rust requests.
import {createHash} from 'node:crypto';
import {readFileSync,statSync} from 'node:fs';
import {resolve} from 'node:path';
import {fileURLToPath} from 'node:url';
import {FILE_LIMIT} from '../scripts/arena/inbox/files.mjs';
import {enginePath} from './sim/build.mjs';
import {runStudio} from './sim/bridge.mjs';
import {decodePacket,previewRequest,matchRequest,reviewIssues,changedKeys,indexEvidence,trialNotes,maxProposalBytes} from './shared/proposal.mjs';
import {studioReviews} from './art-index.mjs';

const identityNotes=indexEvidence(Object.entries(studioReviews()));

const digest = bytes => createHash('sha256').update(bytes).digest('hex');
function bytesFor(file,limit) {
    const info=statSync(file);
    if (!info.isFile() || !info.size || info.size>limit) throw Error('Tệp rỗng, không phải tệp thường hoặc vượt giới hạn.');
    return readFileSync(file);
}
export async function review(file,{photo,recheck=false}={}) {
    const json=new TextDecoder('utf8',{fatal:true}).decode(bytesFor(file,maxProposalBytes));
    const packet=decodePacket(json);
    const hints=identityNotes(packet);
    if (packet.purpose!=='review') throw Error(['Đây là nháp. Hãy xuất đề xuất để đội phát triển xem.',...hints].join(' '));
    const bytes=readFileSync(enginePath);
    const engine=digest(bytes);
    if (engine!==packet.engine && !recheck)
        throw Error('Khác phiên bản WASM. Dùng cùng bản hoặc thêm --recheck để so với bộ thử hiện tại.');
    const wasm=await WebAssembly.compile(bytes);
    const view=await runStudio(wasm,previewRequest(packet));
    const errors=reviewIssues(packet,view);
    if (errors.length) throw Error([...errors,...(view.issues||[]).map(i=>i.message),...hints].join(' '));
    const {code,intent,draft,source,trial,art}=packet;
    const fields=draft?changedKeys(view.base,draft):[];
    const changes=Object.fromEntries(fields.map(k=>[k,[view.base[k],draft[k]]]));
    const result={
        code,intent,engine,originalEngine:packet.engine,sameBuild:engine===packet.engine,
        label:view.base.name,proposedName:view.card.name,changes,source,rule:view.card.text,
        art,photoHashMatches:null,trial,notices:[...view.warnings],
        decision:'Cần người duyệt kiểm tra meme, quyền dùng và cân bằng.'
    };
    if (intent==='new') result.notices.push(code+' là mã mẫu thử. Lá đề xuất chưa được cấp mã.');
    result.notices.push(...hints,...trialNotes(packet,view));
    if (!result.sameBuild) result.notices.push('Đã chạy lại trên bản khác. Không coi kết quả này là tái hiện bản cũ.');
    if (photo) {
        if (!art) throw Error('Đề xuất không khai báo ảnh.');
        if (digest(bytesFor(photo,FILE_LIMIT))!==art.sha256) throw Error('SHA-256 ảnh khác bản đề xuất.');
        result.photoHashMatches=true;
    } else if (art) result.notices.push('Chưa nhận tệp ảnh gốc để đối chiếu SHA-256.');
    if (trial) {
        const report=await runStudio(wasm,matchRequest(packet));
        if (!report.ok || report.before?.errors || report.after?.errors)
            throw Error(report.issues?.map(i=>i.message).join(' ')||'Có ván lỗi, bỏ kết quả.');
        result.report={before:report.before,after:report.after,changed:report.changed};
        for (const note of report.warnings || []) {
            if (!result.notices.includes(note)) result.notices.push(note);
        }
    }
    return result;
}
if (process.argv[1] && resolve(process.argv[1])===fileURLToPath(import.meta.url)) {
    const args=process.argv.slice(2);
    const recheck=args.includes('--recheck');
    const paths=args.filter(v=>v!=='--recheck');
    try {
        if (!paths.length || paths.length>2 || paths.some(v=>v.startsWith('--')))
            throw Error('node studio/review.mjs de-xuat.json [anh-goc.jpg] [--recheck]');
        console.log(JSON.stringify(await review(paths[0],{photo:paths[1],recheck}),null,2));
    } catch(e) {
        console.error(JSON.stringify({error:e.message}));
        process.exitCode=1;
    }
}
