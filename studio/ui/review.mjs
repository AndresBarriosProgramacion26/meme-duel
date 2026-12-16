import {catalog,by,node,para,block,issueList,link,types,subtypes} from './dom.mjs';
import {limits,changedKeys,reviewIssues,indexEvidence,trialNotes,validateShape} from '../shared/proposal.mjs';

const identityNotes=indexEvidence(catalog.cards.map(c=>[c.code,{name:c.name,...c.evidence.review}]));

const sourceFields = {
    reason:['Lý do và tình huống cần sửa','Nước nào khó đối phó? Đối thủ còn cách nào chặn?',3],
    meme:['Tên meme gốc','Tên mà cộng đồng dùng để tìm meme'],
    example:['Ví dụ cộng đồng dùng meme','https://…'],
    context:['Bối cảnh và cách dùng','Nêu chi tiết dễ nhận ra và câu đùa được dùng lại.',3],
    credit:['Tác giả, nguồn và quyền dùng ảnh','Nguồn của đúng tệp bạn chọn, giấy phép nếu có.',2],
    effect:['Đề nghị cơ chế mới · chỉ lưu mô tả','Khi nào? Chi phí gì? Nhắm tới ai? Giới hạn và cách phản đòn?',4]
};
export function installSource(change) {
    for (const [key,[caption,placeholder,rows]] of Object.entries(sourceFields)) {
        const label=node('label',caption);
        const input=node(rows?'textarea':'input');
        if (rows) input.rows=rows;
        else input.type=key==='example'?'url':'text';
        input.id='src-'+key;
        input.autocomplete='off';
        input.placeholder=placeholder;
        input.maxLength=limits[key];
        input.oninput=()=>change(key,input.value);
        label.append(input);
        by('contributor').append(label);
    }
}
const fieldNames={name:'Tên',kind:'Loại',style:'Phân loại',level:'Cấp',atk:'Công',def:'Thủ',
    scale:'Thang',tuner:'Tuner',skill:'Hiệu ứng',route:'Phối hợp',theme:'Chủ đề'};
function format(card,key) {
    if (key==='kind') return types[card.kind]||card.kind;
    if (key==='style') return subtypes[card.style]||card.style;
    if (key==='tuner') return card.tuner?'Có':'Không';
    if (key==='skill' && card.title) return card.title;
    if (key==='route' && card.routeTitle) return card.routeTitle;
    return String(card[key]??'');
}
export function sourceRecord(c,packet) {
    const {evidence:e,pic}=c;
    const root=by('record');
    const r=e.review;
    const status=catalog.labels.status[r.status]+' · '+catalog.labels.art[r.frame];
    root.replaceChildren(node('h3','Hồ sơ gốc · '+c.code+' · '+(r.meme||c.name)),
        block(r.status==='confirmed'&&r.frame==='match'?'notice':'warning',status),para(r.note));
    if (!c.held && e.ticket) root.append(para(e.ticket+' · '+e.need));
    const detail=node('div',null,'sources');
    for (const [n,url] of r.sources.entries()) {
        const frame=url==='https://www.youtube.com/watch?v=S45D56BgOxI'?'Dancin · Tham chiếu X1':
            url.endsWith('&t=301s')?'Flex Air · 05∶01':url.endsWith('&t=22s')?'Arisu · 00∶22':'';
        detail.append(link(url,frame||'Nguồn '+(n+1)+' · '+new URL(url).hostname.replace(/^www\./,'')));
    }
    root.append(detail);
    if (!r.sources.length) root.append(para('Chưa có dẫn chứng độc lập cho mẫu này.'));
    const details=node('details');
    details.append(node('summary','Hồ sơ cũ và ghi công ảnh'),para(e.label),para(e.history));
    if (e.note) details.append(para(e.note));
    for (const url of e.pages.filter(u=>!r.sources.includes(u))) details.append(link(url,'Tư liệu cũ · '+new URL(url).hostname));
    if (pic && !e.waiting && !c.held) {
        details.append(node('b',pic.label));
        if (pic.page) details.append(link(pic.page,'Nguồn ảnh · '+pic.domain));
        if (pic.author) {
            details.append(para(pic.author));
            if (pic.terms) details.append(link(pic.terms,pic.license));
            if (pic.detail) details.append(para(pic.detail));
        } else details.append(para(pic.note?'Ghi chú cũ · '+pic.note:'Chưa xác nhận giấy phép ảnh.'));
    }
    root.append(details);
    for (const key of Object.keys(sourceFields)) by('src-'+key).value=packet.source[key];
}
export function showReview(packet,view,additional=[]) {
    const root=by('delta');
    const fresh=packet.intent==='new';
    root.replaceChildren(node('strong',(fresh?'Lá mới từ mẫu ':'Chỉnh lá ')+packet.code));
    const keys=packet.draft?changedKeys(view.base,packet.draft):[];
    const lines=keys.map(key=>{
        const from=format(view.base,key), to=format(view.ok?view.card:packet.draft,key);
        return fieldNames[key]+' · '+from+' → '+to;
    });
    if (packet.art) lines.push('Ảnh riêng · SHA-256 '+packet.art.sha256.slice(0,12)+'…');
    if (lines.length) root.append(issueList(lines));
    else root.append(para('Đang giữ nguyên chỉ số và luật.'));
    if (fresh || packet.art || keys.includes('name')) root.append(para(
        (fresh?'Lá mới chưa được cấp mã. ':'')+
        'Hồ sơ dưới đây chỉ đối chiếu lá gốc. Tên và ảnh bạn đề xuất vẫn cần được xác minh.'));
    const notes=trialNotes(packet,view);
    if (notes.length) root.append(block('notice',...notes.map(para)));
    const hints=identityNotes(packet);
    const inline=by('identity'), message=hints.join(' ');
    inline.hidden=!message;
    if (inline.textContent!==message) inline.textContent=message;
    const errors=reviewIssues(packet,view).concat(additional);
    try {validateShape({...packet,purpose:'review'});} catch(e) {errors.push(e.message);}
    const status=by('approval');
    status.replaceChildren();
    if (hints.length) status.append(block('warning',node('b','Cần đối chiếu'),issueList(hints)));
    if (errors.length) status.append(block('warning',node('b','Trước khi xuất'),issueList(errors)));
    else if (!hints.length) status.append(block('notice','Đã đủ thông tin để gửi người duyệt.'));
    by('download').disabled=errors.length>0;
    for (const key of ['example','meme','context','credit','reason']) {
        const need = key==='reason' || (key==='credit'?!!packet.art : fresh || !!packet.art || keys.includes('name'));
        by('src-'+key).required=need;
        const label=by('src-'+key).parentElement;
        label.firstChild.textContent=sourceFields[key][0]+(need?' *':'');
    }
    return errors;
}
