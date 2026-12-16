// The review file contains only typed data and a reproducible experiment.
// Never accept executable text as an effect, images, approval or asserted results.
import {hasPrivateCredit} from '../../scripts/arena/inbox/credit.mjs';

export const fields = ['name', 'kind', 'style', 'level', 'atk', 'def', 'tuner', 'scale', 'skill', 'route', 'theme'];
export const numeric = ['level', 'atk', 'def', 'scale'];
export const limits = {meme: 140, example: 512, credit: 260, context: 1200, reason: 1600, effect: 2000};
export const maxProposalBytes = 65536;
export const defaults = () => Object.fromEntries(Object.keys(limits).map(key => [key, '']));
export const fromCard = card => Object.fromEntries(fields.map(k => [k, card[k]]));
export const changedKeys = (base, draft) => fields.filter(k => draft[k] !== base[k]);
// A draft may contain unfinished numeric fields. Keep their input text until
// the user fixes it. Review and simulation still require typed integers.
export const readNumber = (input, lo=-99999, hi=99999) => {
    const n=input.valueAsNumber;
    return Number.isInteger(n) && n>=lo && n<=hi ? n : input.value;
};
const unfinished = value => typeof value==='string' && value.length<=48 &&
    /^(?:-?(?:\d+|\d*\.\d+)(?:[Ee][+-]?\d+)?)?$/.test(value);
const titleKey = name => name?.normalize('NFC').trim().replace(/\s+/gu,' ').toLowerCase();
// Match whole printed titles, including unaccented Vietnamese input. Keep
// this broader key out of the ordinary meme index and Rust's name rules.
const heldKey = name => titleKey(name)?.normalize('NFD').replace(/\p{M}/gu,'').replaceAll('đ','d');

// Exact matches are leads for a human review. An existing meme can have
// multiple valid variants. A file digest alone says nothing about rights.
export function indexEvidence(entries) {
    const names=new Map(), photos=new Map(), held=[];
    const add=(map,key,value)=>{
        if (!map.has(key)) map.set(key,[]);
        map.get(key).push(value);
    };
    for (const [code,r] of entries) {
        if (r.status==='held') {
            held.push({code,name:r.name,key:heldKey(r.name),hashes:r.heldHashes || []});
            continue;
        }
        if (r.status==='confirmed' && r.meme) add(names,titleKey(r.meme),code);
        if (r.sha256) {
            const label=code+' · '+r.name;
            add(photos,r.sha256,label);
            if (r.jpeg && r.jpeg!==r.sha256) add(photos,r.jpeg,label);
        }
    }
    return ({code,intent,draft,source,art})=>{
        const notes=[];
        const title=heldKey(draft?.name), meme=heldKey(source?.meme);
        for (const item of held) {
            const unchanged=intent==='edit' && code===item.code && draft?.name===item.name;
            const name=item.key && title===item.key && !unchanged;
            const label=item.key && meme===item.key;
            const image=art && item.hashes.includes(art.sha256);
            // Editing the archived record (or using it as a template) can
            // leave no title or photo match. Attribute the hold to its code.
            if (!name && !label && !image) {
                if (code===item.code) notes.push('Lá gốc '+item.code+' · '+item.name+
                    ' đang tạm rút. Gửi đề xuất không tự đưa lá này trở lại bộ chơi.');
                continue;
            }
            const what=image ? (name || label ? 'Tên và tệp ảnh' : 'Tệp ảnh') : name ? 'Tên lá' : 'Tên meme';
            notes.push(what+' khớp với '+item.code+' · '+item.name+
                '. Lá này đang tạm rút. Hãy dẫn một bản chế đã được cộng đồng sử dụng để nhóm xem xét.');
        }
        if (intent==='new') {
            const seen=names.get(titleKey(source?.meme)) || names.get(titleKey(draft?.name));
            if (seen) notes.push('Meme này đã có trong kho ở '+seen.join(', ')+
                '. Nếu đây là bản chế khác, hãy ghi điểm khác biệt và dẫn đúng ví dụ.');
        }
        const matches=art && photos.get(art.sha256);
        if (matches) notes.push('Tệp ảnh trùng với '+matches.join(', ')+'. Hãy đối chiếu lại tên meme và ghi công.');
        return notes;
    };
}

export function trialNotes(packet,view) {
    const notes=[];
    const prose=packet.source.effect.trim();
    if (prose) notes.push('Đề nghị cơ chế mới chỉ được lưu bằng chữ. Máy chưa mô phỏng phần này.');
    if (packet.trial && packet.draft && view?.ok) {
        const edits=changedKeys(view.base,packet.draft);
        if (edits.length===1 && edits[0]==='name')
            notes.push('Đổi tên chỉ thay chữ trên lá và trong nhật ký. Hai bản dùng cùng luật nên loạt đấu chỉ để đối chứng.');
        else if (!edits.length && prose)
            notes.push('Hai bản dùng cùng luật. Kết quả trùng nhau chỉ giúp kiểm tra phép thử đối chứng.');
    }
    return notes;
}

export const signature = obj => JSON.stringify(obj, (_, val) =>
    val && typeof val === 'object' && !Array.isArray(val) ?
        Object.fromEntries(Object.keys(val).sort().map(k => [k, val[k]])) : val);

function need(test, message) {
    if (!test) throw Error(message);
}
function shape(v, keys, where) {
    need(v && Object.getPrototypeOf(v) === Object.prototype &&
         Object.keys(v).length === keys.length && keys.every(k => Object.hasOwn(v, k)),
         'Thiếu hoặc thừa trường trong ' + where + '.');
}
function text(s, limit, label) {
    need(typeof s === 'string' && s.length <= limit &&
         !/[\x00-\x08\x0b\x0c\x0e-\x1f\x7f\u202a-\u202e\u2066-\u2069]/u.test(s),
         'Nội dung không hợp lệ hoặc quá dài ở ' + label + '.');
}
function publicPage(s) {
    if (!/^https:\/\/[^\s<>"\\\u0000-\u001f\u007f]+$/i.test(s) || hasPrivateCredit(s)) return false;
    try {
        const url = new URL(s);
        if (url.protocol !== 'https:' || !/\.(?:[a-z]{2,}|xn--[a-z0-9-]{2,})$/i.test(url.hostname) ||
            url.username || url.password || url.port ||
            /\.(?:local|internal|invalid|test|example|localhost)$/.test(url.hostname) ||
            /(?:^|\.)example\.(?:com|net|org)$/.test(url.hostname)) return false;
        return !Array.from(url.searchParams.keys()).some(k => /token|secret|signature|password|api.?key|credential/i.test(k));
    } catch { return false; }
}

export function validateShape(packet) {
    shape(packet, ['format', 'version', 'rules', 'engine', 'code', 'purpose', 'intent', 'draft', 'source', 'art', 'trial'], 'tệp');
    need(packet.format === 'meme-duel-studio' && packet.version === 1 && packet.rules === 2,
        'Studio chưa hỗ trợ định dạng hoặc phiên bản luật này.');
    need(typeof packet.code === 'string' && /^[A-Z0-9-]{1,24}$/.test(packet.code) &&
         typeof packet.engine === 'string' && /^[0-9a-f]{64}$/.test(packet.engine), 'Thiếu mã mẫu hoặc phiên bản bộ thử.');
    need(['draft','review'].includes(packet.purpose) && ['edit','new'].includes(packet.intent), 'Loại đề xuất không hợp lệ.');
    const {draft, art, trial, source} = packet;
    const saving = packet.purpose==='draft';
    shape(source, Object.keys(limits), 'nguồn và ghi chú');
    for (const [k, max] of Object.entries(limits)) text(source[k], max, k);
    if (draft !== null) {
        shape(draft, fields, 'nội dung lá');
        for (const k of fields) {
            if (numeric.includes(k)) need((Number.isInteger(draft[k]) && Math.abs(draft[k]) < 100000) ||
                (saving && unfinished(draft[k])), 'Chỉ số cần là số nguyên.');
            else if (k === 'tuner') need(typeof draft[k] === 'boolean', 'Sai loại Tuner.');
            else text(draft[k], k === 'name' ? 160 : 80, k);
        }
    }
    if (art !== null) {
        shape(art, ['sha256','width','height','scale','x','y','paper'], 'căn ảnh');
        need(typeof art.sha256 === 'string' && /^[0-9a-f]{64}$/.test(art.sha256) &&
             [art.width,art.height].every(n=>Number.isInteger(n) && n>0 && n<=12000) &&
             art.width*art.height<=32000000 && Number.isFinite(art.scale) && art.scale>=1 && art.scale<=10 &&
             [art.x,art.y].every(n=>Number.isFinite(n) && Math.abs(n)<=1) &&
             ['ivory','ink'].includes(art.paper), 'Vùng ảnh không hợp lệ.');
    }
    if (trial !== null) {
        shape(trial, ['home','away','bot','pairs','seed'], 'trận thử');
        text(trial.seed,16,'mã xáo');
        need([trial.home,trial.away].every(v=>typeof v==='string' && /^[a-z0-9-]{1,48}$/.test(v)) &&
            Number.isInteger(trial.bot) && trial.bot>=0 && trial.bot<=3 &&
            ((Number.isInteger(trial.pairs) && trial.pairs>=1 && trial.pairs<=16) ||
                (saving && unfinished(trial.pairs))) &&
            (saving ? !/[\r\n\t]/.test(trial.seed) : /^[\da-f]{16}$/i.test(trial.seed)),
            'Đấu thử cần từ 1 đến 16 cặp và mã xáo đủ 16 ký tự từ 0–9 hoặc a–f.');
    }
    return packet;
}

// A file may have been edited by hand. Reject duplicate keys (including escaped
// spellings) across the whole tree so tools cannot disagree on what was sent.
export function decodePacket(json) {
    need(typeof json === 'string' && json.length <= maxProposalBytes &&
        new TextEncoder().encode(json).length <= maxProposalBytes, 'Tệp vượt 64 KiB.');
    json = json.replace(/^\uFEFF/,'');
    let v;
    try { v = JSON.parse(json); } catch { throw Error('Không đọc được JSON của Studio.'); }
    const stack = [];
    for (const m of json.matchAll(/"(?:[^"\\]|\\.)*"|[{}]/g)) {
        if (m[0]==='{') {
            need(stack.length < 6, 'Quá nhiều cấp dữ liệu.');
            stack.push(new Set());
        } else if (m[0]==='}') stack.pop();
        else if (/^\s*:/.test(json.slice(m.index+m[0].length))) {
            const k=JSON.parse(m[0]);
            need(stack.length && !stack.at(-1).has(k), 'Có tên trường bị lặp trong JSON.');
            stack.at(-1).add(k);
        }
    }
    if (typeof v?.draft?.name==='string') v.draft.name=v.draft.name.normalize('NFC');
    return validateShape(v);
}

export function reviewIssues(packet, view) {
    const errors = [];
    const s = packet.source;
    if (!view?.ok) errors.push('Sửa các trường được đánh dấu trên lá.');
    if (view && Boolean(view.locked) !== (packet.draft===null)) errors.push('Lá có luật riêng chỉ nhận ghi chú.');
    if (view?.locked && (packet.art || packet.trial)) errors.push('Lá có luật riêng chỉ nhận ghi chú. Không nhận bản căn hay trận thử.');
    const fresh = packet.intent === 'new';
    if (fresh && (view?.locked || !packet.draft || titleKey(packet.draft.name)===titleKey(view?.base?.name)))
        errors.push('Cần tên meme khác tên mẫu cho lá mới.');
    if (packet.trial && view?.ok && !view.locked) {
        const home=view.decks.find(d=>d.id===packet.trial.home);
        if (!home) errors.push('Bộ thử không chứa mã mẫu. Chọn lại bộ ở Đấu thử.');
        else if (home.blocked) errors.push(home.blocked+' Hãy đổi bộ ở Đấu thử.');
    }
    if (!s.reason.trim()) errors.push('Mô tả lý do và tình huống bạn muốn thay đổi.');
    if (fresh || packet.art || (packet.draft && packet.draft.name !== view?.base?.name)) {
        if (!s.meme.trim() || !s.context.trim()) errors.push('Ghi tên gốc và cách cộng đồng dùng meme.');
        if (!publicPage(s.example.trim())) errors.push('Cần liên kết HTTPS công khai tới một ví dụ dùng meme.');
    } else if (s.example && !publicPage(s.example.trim())) errors.push('Kiểm tra đường dẫn công khai của ví dụ.');
    if (packet.art && !s.credit.trim()) errors.push('Ghi tác giả, nguồn và tình trạng quyền dùng ảnh.');
    // An old draft can still be opened and corrected before sharing.
    if (hasPrivateCredit(s.credit)) errors.push('Gỡ đường dẫn trên máy hoặc thông tin riêng khỏi ghi công ảnh.');
    if (!packet.art && !fresh && !s.effect.trim() && (!packet.draft ||
        !view?.base || !changedKeys(view.base,packet.draft).length) && !s.context.trim() && !s.example.trim())
        errors.push('Chưa có thay đổi. Hãy điều chỉnh lá hoặc ghi cụ thể đề xuất ở phần nguồn và hiệu ứng.');
    return errors;
}

export function previewRequest(packet) {
    return {op: 'preview', code: packet.code, ...(packet.draft && {draft: packet.draft})};
}
export function matchRequest(packet) {
    return {...previewRequest(packet), op: 'simulate', ...packet.trial};
}
