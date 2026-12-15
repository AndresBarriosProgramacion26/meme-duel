// Only include pictures visible in this build. No calls to third-party services at build or load.
import {existsSync, readFileSync, writeFileSync} from 'node:fs';
import {join} from 'node:path';
import {fileURLToPath} from 'node:url';
const root=fileURLToPath(new URL('../../',import.meta.url));
const read=name=>JSON.parse(readFileSync(join(root,name),'utf8'));
const credits=read('public/cards/credits.json');
const edits=read('arena/data/illustrations.json');
const inbox=read('arena/data/art-inbox.json');
const requests=new Map(inbox.rows.map(r=>[r.code,r]));
const byline=read('arena/data/attribution.json');
const motion=read('arena/data/portraits.json');
const clean = text=>String(text??'').replace(/[\r\n\t ]+/g,' ').trim();
const safe = text=>clean(text).replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;').replaceAll('"','&quot;');
const columns = values=>values.map(value=>{
    let label=clean(value);
    if (/^[=+@-]/.test(label)) label="'"+label;
    return '"'+label.replaceAll('"','""')+'"';
}).join(',');

// Keep public landing pages, never embed images, logins or expiring CDN credentials.
export function pageUrl(value){
    if(!value)return '';
    let url;
    try{url=new URL(value);}catch{return '';}
    if(!['https:','http:'].includes(url.protocol)||url.username||url.password||url.port)return '';
    if(!/\.[a-z]{2,}$/i.test(url.hostname)||url.hostname.endsWith('.local'))return '';
    if(url.hash!=='#Licensing')url.hash='';
    const allowed=new Set(['v','id','p','s','q','t','title','page','article','post','story_fbid','p_p_id','k']);
    for(const key of Array.from(url.searchParams.keys()))if(!allowed.has(key))url.searchParams.delete(key);
    return url.href;
}
const link=(url,text)=>url?`<a href="${safe(url)}" target="_blank" rel="noopener noreferrer">${safe(text)} ↗</a>`:safe(text);
const notes={
    source:'Căn lại từ ảnh gốc', expanded:'Mở rộng ngoài rìa', extend:'Giữ khung gốc trên nền phẳng',
    pending:'Chờ ảnh', print:'Bản vuông'
};
export function pictures(cards,assets){
    const entries={};
    for(const {original:o} of cards){
        if(!/^[A-Z0-9-]+$/.test(o.code)||entries[o.code])throw Error('Mã in bị trùng hoặc không hợp lệ '+o.code);
        const spec=edits[o.code],mode=spec?.mode??'print';
        const raw=existsSync(join(assets,'Source',o.code+'.webp'));
        const visible=existsSync(join(assets,'Art',(o.art||o.id)+'.jpg'));
        if(visible!==(mode!=='pending')||(!visible&&raw))throw Error('Cần kiểm bản ảnh '+o.code);
        if(mode==='pending'){
            if(!spec.memo)throw Error('Thiếu mô tả hình cần bổ sung '+o.code);
            entries[o.code]={mode,label:notes[mode],memo:spec.memo};
            continue;
        }
        const source=credits[o.art]??{};
        const meta=byline[o.code];
        const page=pageUrl(meta?.page||source.page);
        entries[o.code]={mode,raw,label:notes[mode],page,domain:page?new URL(page).hostname.replace(/^www\./,''):'',
            motion:motion[o.code]??'', author:meta?.author??'', license:meta?.license??'',
            terms:pageUrl(meta?.url), detail:meta?.note??'', note:meta?'':clean(source.license)};
    }
    for(const code in motion)if(!entries[code]?.motion)throw Error('Thiếu tranh động '+code);
    return entries;
}
function frame(title,header,body,style){
    return `<!doctype html><html lang="vi"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<meta name="referrer" content="no-referrer"><title>${title} · Meme Duel</title>
<link rel="icon" href="cards/mark.png"><style>${style}
main{max-width:1180px}h1{font-size:clamp(26px,4vw,44px);margin:36px 0 12px}
h2{margin:14px 0 8px}p{max-width:79ch}p,small,td{color:var(--sub)}
input{margin-top:8px;width:min(100%,480px)}table{font-size:14px;border-spacing:0;width:100%;text-align:left;margin-block:25px}
td,th{padding:16px 12px;vertical-align:top;border-bottom:1px solid var(--line);overflow-wrap:anywhere}
td:first-child{min-width:106px}th{position:sticky;top:0;background:var(--ink);color:var(--mint)}
td em{display:block;font-style:normal;color:var(--yellow);font-size:12px}td a{overflow-wrap:anywhere}
td small,td span{display:block;margin-top:6px}td strong{color:white}small{line-height:1.6}
#n{margin-left:14px}header{margin:0}header nav{margin-left:auto}footer{margin-top:28px}
@media(max-width:680px){thead{display:none}td,tr{display:block;padding:4px 0;border:0}tr{padding:16px 0;border-top:1px solid var(--line)}td:first-child{min-width:0}header nav{margin:0}#n{display:block;margin:8px 0}}
@media print{body{background:white}body,main td,main a,main small,main strong,h1,p,td em,th{color:black!important}th{position:static}header,input,#n,footer,.action{display:none}td,th{padding:8px 3px}tr{break-inside:avoid}}
</style></head><body><main><header><a href="Bo-bai.html"><img class="logo" alt="Meme Duel" src="cards/meme-duel.svg"></a>
<nav><a href="Bo-bai.html">Kho bài</a><a href="Can-bo-sung-anh.html">Ảnh còn thiếu</a><a href="Nguon-anh.html">Ghi nguồn</a></nav></header>
<h1>${title}</h1>${header}
<input type="search" id="q" placeholder="Tìm theo tên, mã lá hoặc từ khóa…" aria-label="Tìm trong danh sách"><b id="n" aria-live="polite"></b>
${body}<footer><a href="Bo-bai.html">← Trở về kho bài</a></footer></main><script>
const rows=[...document.querySelectorAll('tbody tr')];
const fold=s=>s.normalize('NFD').toLowerCase().replace(/[\\u0300-\\u036f]/g,'').replaceAll('đ','d').replace(/[^a-z0-9]/g,'');
let seen=rows.map(r=>fold(r.textContent));let q=document.getElementById('q');
function show(){let visible=0;const term=fold(q.value);rows.forEach((row,i)=>{row.hidden=!seen[i].includes(term);visible+=Number(!row.hidden)});document.getElementById('n').textContent=visible+' / '+rows.length+' lá'}
q.oninput=show;show();
</script></body></html>`;
}
export function writeCredits(out,lib,style){
    const cards=[...lib.cards].sort((a,b)=>a.original.code.localeCompare(b.original.code,'en',{numeric:true}));
    const list=cards.map(c=>({...lib.pictures[c.original.code],o:c.original}));
    const pending=list.filter(c=>c.mode==='pending'&&!c.o.held).map(c=>{
      const ref=requests.get(c.o.code);
      if(!ref || ref.category!=='missing')throw Error('Thiếu số nhận ảnh '+c.o.code);
      return {...c,no:ref.no,memo:ref.need};
    }).sort((a,b)=>Number(a.no)-Number(b.no));
    const art=list.filter(c=>c.mode!=='pending');
    const card=({o})=>`<td><a href="Bo-bai.html#${o.code}">${o.code}</a></td><td><strong>${safe(o.name)}</strong></td>`;
    const head=title=>`<table><thead><tr><th>Mã</th><th>Tên lá</th>${title}</tr></thead><tbody>`;
    const write=(file,page)=>writeFileSync(join(out,file),page);
    write('Can-bo-sung-anh.csv','\ufeff'+[['Số','Mã lá','Tên lá','Tên tệp gợi ý','Ảnh cần tìm'],...pending.map(({o,no,memo})=>[no,o.code,o.name,no+'.jpg',memo])].map(columns).join('\r\n')+'\r\n');
    write('Can-bo-sung-anh.html',frame('Còn '+pending.length+' lá chờ ảnh',
        `<p>Để gửi ảnh cho đội Meme Duel, mở <a href="Gom-anh.html">Gom ảnh</a> và gom thành <b>một tệp ZIP</b>. Mỗi số nhận một ảnh tĩnh JPG, JPEG, PNG hoặc WebP, tối đa <b>20 MiB mỗi ảnh</b>. Giữ đúng số của đợt ${safe(inbox.batch)} và đuôi tệp gốc. Số nào chưa có ảnh cứ để trống.</p>
        <p>Riêng X1, bạn có thể thêm một clip của vũ công đeo khăn đỏ, tên <b>X1.mp4</b>, tối đa 64 MiB. Tổng dung lượng ảnh và clip trong gói tối đa <b>256 MiB</b>.</p>
        <p>Bấm <b>Ghi nguồn</b> bên từng ảnh để thêm tên tác giả, liên kết công khai hoặc mốc video nếu có. Nếu tự nén ZIP, ghi thông tin này kèm số ảnh trong tin nhắn gửi ZIP. Bạn vẫn gửi được ảnh khi chưa rõ nguồn.</p>
        <p>Để dùng <b>ảnh riêng trong game</b>, mở <b>Kho bài → Chờ ảnh → Căn ảnh</b>. Bấm <b>Chọn tệp…</b> hoặc <b>Dán đường dẫn</b> để nạp ảnh tối đa <b>32 MiB</b>. Kéo ảnh để căn rồi bấm <b>Lưu ảnh</b>. Bản in 600 × 600 px được lưu riêng trên máy.</p>
        <p>Cả hai cách đều nhận ảnh tối đa 32 triệu điểm ảnh và 12.000 px mỗi chiều. Giữ đủ khung và che thông tin cá nhân trên bình luận, giấy tờ hoặc hóa đơn. Danh sách này ghi nhận lúc đóng gói.</p>
        <p><a class="action" href="Can-bo-sung-anh.csv" download>Tải bảng CSV</a></p>`,
        head('<th>Gợi ý tên tệp</th><th>Ảnh cần tìm</th>')+pending.map(c=>`<tr>${card(c)}<td>${c.no}.jpg</td><td>${safe(c.memo)}</td></tr>`).join('')+'</tbody></table>',style));
    const tagged=art.filter(c=>c.author).length;
    write('Nguon-anh.html',frame('Nguồn của '+art.length+' tranh',
        `<p>Danh sách chỉ gồm tranh có trong bản cài. Trò chơi dùng ảnh vuông 600 × 600 px, một số ảnh được căn lại hoặc nới biên từ bản có sẵn. ${tagged} lá có dòng ghi công riêng. Những dòng ghi “Ghi chú cũ” phản ánh thông tin ban đầu của kho, chưa xác minh quyền phát hành.</p>
        <p>Bấm vào tên miền để mở trang tham chiếu trên Internet. Một số liên kết dẫn tới nơi chia sẻ. Các hình có nội dung ở rìa được kiểm riêng trước khi đóng gói. Cần đối chiếu tác giả và giấy phép trước khi phát hành rộng rãi. Ảnh có ghi CC BY-SA được chia sẻ theo chính phiên bản CC BY-SA đã nêu, kể cả phần chỉnh ảnh và hoạt ảnh phái sinh tương ứng. <a href="Licenses/Apache-2.0.txt">Apache 2.0</a>.</p>
        <p>CE1-F1-1 · Contains public sector information licensed under the Open Government Licence v3.0.</p>`,
        head('<th>Nguồn và ghi công</th><th>Thay đổi ở bản game</th>')+art.map(c=>`<tr>${card(c)}<td>${link(c.page,c.domain||'Thiếu liên kết gốc')}
            ${c.author?`<span>${safe(c.author)}</span><small>${link(c.terms,c.license)}</small>${c.detail?`<small>${safe(c.detail)}</small>`:''}`:c.note?`<small>Ghi chú cũ · ${safe(c.note)}</small>`:'<small>Chưa xác nhận giấy phép</small>'}
        </td><td>${c.label}${c.motion?`<em>Tranh động 2D</em>${safe(c.motion)}`:''}</td></tr>`).join('')+'</tbody></table>',style));
    console.log('Ảnh in',art.length,'· có gốc để căn',art.filter(c=>c.raw).length,'· chờ',pending.length,'· có tên nguồn',tagged);
}
