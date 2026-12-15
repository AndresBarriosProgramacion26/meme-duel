import {by,block,dialog,catalog} from './dom.mjs';
import {place} from './placement.mjs';

const {renderCard,fitCard} = window.MemePrint;
const frameWidth=440,frameHeight=708;
let last;
function resize(host,width,height) {
    const scale=Math.max(.1,Math.min(width/frameWidth,height/frameHeight,1.5));
    host.style.width=scale*frameWidth+'px';
    host.style.height=scale*frameHeight+'px';
    if (host.firstElementChild) host.firstElementChild.style.transform='scale('+scale+')';
}
function fit() {
    const canvas=by('canvas');
    const root=by('print');
    if (canvas.clientWidth && canvas.clientHeight) resize(root,canvas.clientWidth-34,canvas.clientHeight-4);
    else resize(root,frameWidth,frameHeight);
}
new ResizeObserver(()=>{
    fit();
    const shown=by('print').firstElementChild;
    if (shown?.offsetWidth) fitCard(shown);
}).observe(by('canvas'));

function mount(root,{card,src,placement,why,artTicket}) {
    // Only render the Rust-validated card or its explicit suggestion. Game
    // renderCard escapes free text. src is a build-time path or a local blob.
    root.innerHTML=renderCard({...card,original:card,previewArt:src,waiting:!src,artTicket});
    const shown=root.firstElementChild;
    const img=shown.querySelector('img');
    if (img) {
        img.alt=card.name;
        img.onerror=()=>{
            const notice=document.createElement('span');
            notice.className='pending';
            notice.textContent='Không mở được ảnh. Kiểm tra thư mục art.';
            img.replaceWith(notice);
        };
        if (placement) place(shown.querySelector('.art'),img,placement);
    } else shown.querySelector('.pending span').textContent=why;
    return shown;
}
export function print(record,card,{fresh,art,localURL,original}) {
    const override=art && !original;
    const src=override ? localURL : (fresh && !original ? '' : record.art);
    const why=override ? 'Chọn lại tệp gốc để xem bản căn' : fresh && !original ? 'Chọn ảnh cho meme mới'
        : record.held ? 'Tạm rút khỏi bộ chơi' : catalog.withArt ? 'Chờ ảnh đúng meme' : 'Chọn ảnh để xem thử';
    const ticket=!override&&(!fresh||original)&&!record.held&&record.evidence.waiting;
    const artTicket=ticket ? record.evidence.ticket.replace('/', ' / ') : '';
    const shownCard=fresh && !original ? {...card,code:'MỚI'} : card;
    last={card:shownCard,src,placement:override ? art : null,why,artTicket};
    by('code').textContent=shownCard.code;
    for (const [id,on] of [['base',original],['draft',!original]]) by(id).setAttribute('aria-pressed',String(on));
    const root=by('print'), shown=mount(root,last);
    fit();
    // A non-visible mobile preview is measured again when its pane opens.
    if (root.getBoundingClientRect().width) return !!fitCard(shown);
    return false;
}
export function zoom() {
    if (!last) return;
    const root=block('mount');
    const shown=mount(root,last);
    const rescale =()=>resize(root,by('content').clientWidth-(innerWidth>759?48:32),Infinity);
    const observer=new ResizeObserver(rescale);
    dialog(last.card.code+' · '+last.card.name,'proof',root,()=>observer.disconnect());
    observer.observe(by('content'));
    rescale();fitCard(shown);
}
by('big').onclick=zoom;
