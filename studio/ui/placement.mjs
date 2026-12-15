import {FILE_LIMIT,inspect} from '../../scripts/arena/inbox/files.mjs';
import {crc32} from '../../scripts/arena/inbox/zip.mjs';
import {by,dialog,node,block,para,button} from './dom.mjs';

const inks = {ivory:'#fff9e9',ink:'#080d26'};
const reset = {scale:1,x:0,y:0,paper:'ivory'};
function geometry(art) {
    const factor = art.scale/Math.max(art.width,art.height);
    const width=art.width*factor, height=art.height*factor;
    return {width,height,dx:Math.abs(1-width)/2,dy:Math.abs(1-height)/2};
}
export function place(box,img,art) {
    const {width,height,dx,dy}=geometry(art);
    box.style.backgroundColor=inks[art.paper];
    Object.assign(img.style,{
        position:'absolute',width:width*100+'%',height:height*100+'%',
        left:((1-width)/2+dx*art.x)*100+'%',top:((1-height)/2+dy*art.y)*100+'%',
        maxWidth:'none',objectFit:'fill'
    });
}
async function loadPhoto(file) {
    if (!file.size || file.size>FILE_LIMIT) throw Error('Chọn ảnh tĩnh từ 1 byte đến 20 MiB.');
    const ext=file.name.split('.').at(-1).toLowerCase();
    if (!['jpg','jpeg','png','webp'].includes(ext)) throw Error('Cần ảnh PNG, JPEG hoặc WebP.');
    const bytes=new Uint8Array(await file.arrayBuffer());
    const photo=inspect(bytes,ext,crc32);
    const digest=await crypto.subtle.digest('SHA-256',bytes);
    const sha256=Array.from(new Uint8Array(digest),n=>n.toString(16).padStart(2,'0')).join('');
    const url=URL.createObjectURL(new Blob([bytes],{type:'image/'+(ext==='jpg'?'jpeg':ext)}));
    const img=new Image();
    img.src=url;
    try {
        await img.decode();
        const width=img.naturalWidth,height=img.naturalHeight;
        if (!(width*height>0 && width*height===photo.width*photo.height)) throw Error();
        return {url,sha256,width,height,warnings:photo.warnings};
    } catch {
        URL.revokeObjectURL(url);
        throw Error('Trình duyệt không mở được ảnh này.');
    }
}
function meter(id,label,min,max) {
    const el=node('label');
    const input=node('input');
    input.id=id;
    Object.assign(input,{type:'range',min,max,step:1});
    el.append(node('span',label),input);
    return el;
}
export function adjustPhoto(previous,previousURL,apply,credited=false) {
    const area=block('placement');
    const square=block('',para('Chọn ảnh hoặc thả vào đây.'));
    square.id='square';
    const info=para('Ảnh tĩnh PNG, JPEG, WebP · Tối đa 20 MiB. Chỉ dùng ảnh gốc đúng meme.');
    info.id='fileInfo';
    const err=block('error');
    err.setAttribute('role','alert');
    err.hidden=true;
    const input=node('input');
    input.type='file'; input.hidden=true;
    input.accept='.jpg,.jpeg,.png,.webp';
    const select=button('Chọn ảnh…','plain',()=>input.click());
    const restore=button('Giữ trọn ảnh','plain',()=>{Object.assign(art,reset);draw();});
    const palette=node('select');
    palette.append(new Option('Giấy ngà','ivory'),new Option('Xanh mực','ink'));
    const field=node('label','Nền phần dư');
    field.append(palette);
    const controls=block('controls',input,select,
        meter('size','Phóng to',100,1000),meter('offsetX','Ngang',-100,100),
        meter('offsetY','Dọc',-100,100),field,restore);
    area.append(block('',square,info),controls);
    const img=new Image();
    img.draggable=false;
    img.alt='Căn khung 600 × 600';
    let art=previous && {...previous}, url=previousURL, token=0, warnings=[], busy=false;
    function release() {
        if (url && url!==previousURL) URL.revokeObjectURL(url);
    }
    const confirm=button('Dùng bản căn','next',()=>{
        const next=url;
        url='';
        modal.close();
        apply(art,next);
    });
    confirm.id='confirm';
    const remove=button(credited?'Gỡ ảnh và ghi công':'Gỡ ảnh thử','remove',()=>{modal.close();apply(null,'');});
    remove.hidden=!previous;
    const cancel=button('Hủy','plain',()=>modal.close());
    const tip=para('Kéo ảnh hoặc dùng các thanh trượt. Studio lưu vị trí và mã kiểm tra. Giữ lại tệp gốc để mở lần sau.');
    tip.className='extras';
    const modal=dialog('Căn ảnh · 600 × 600','photo',
        block('',area,tip,err,block('duo',remove,cancel,confirm)),()=>{token++;release();});
    function draw() {
        const ready=!!url && !busy;
        const replacing=credited && previous?.sha256!==art?.sha256;
        confirm.textContent=replacing?'Đổi ảnh và gỡ ghi công cũ':'Dùng bản căn';
        confirm.disabled=restore.disabled=palette.disabled=!ready;
        select.disabled=busy;
        for (const [id,label,k] of [['size','Phóng to','scale'],['offsetX','Ngang','x'],['offsetY','Dọc','y']]) {
            const el=by(id);
            el.value=Math.round(100*(art?.[k]??reset[k]));
            el.previousElementSibling.textContent=label+' · '+el.value+'%';
            el.setAttribute('aria-valuetext',el.value+'%');
            el.disabled=!ready || (k!=='scale' && geometry(art)['d'+k]<0.0001);
        }
        square.classList.toggle('ready',ready);
        if (url) {
            if (img.src!==url) {
                img.src=url;
                square.replaceChildren(img);
            }
            place(square,img,art);
            palette.value=art.paper;
            info.textContent=[art.width+' × '+art.height+' px',...warnings,
                ...(replacing?['Ảnh mới cần ghi công lại. Bấm Hủy để giữ ảnh và ghi công cũ.']:[])].join(' · ');
        } else if (art) {
            info.textContent='Chọn lại đúng ảnh '+art.width+' × '+art.height+' px · SHA-256 '+art.sha256.slice(0,12)+'…';
        }
    }
    async function load(file) {
        if (!file || busy) return;
        const id=++token;
        busy=true;
        err.hidden=true;
        draw();
        try {
            const data=await loadPhoto(file);
            if (id!==token || !modal.open) { URL.revokeObjectURL(data.url); return; }
            const exact=art && art.sha256===data.sha256 && art.width===data.width && art.height===data.height;
            if (!previousURL && previous && !exact) {
                URL.revokeObjectURL(data.url);
                throw Error('Ảnh khác tệp đã lưu. Nếu muốn dùng ảnh khác, hãy gỡ ảnh thử trước.');
            }
            release();
            const {width,height,sha256}=data;
            url=data.url;
            warnings=data.warnings;
            if (!exact) art={width,height,sha256,...reset};
        } catch (e) {
            if (id===token) {err.textContent=e.message;err.hidden=false;}
        } finally {
            busy=false;
            if (id===token && modal.open) draw();
        }
    }
    input.onchange=()=>{load(input.files[0]);input.value='';};
    square.ondragover=e=>e.preventDefault();
    square.ondrop=e=>{e.preventDefault();load(e.dataTransfer.files[0]);};
    palette.onchange=()=>{art.paper=palette.value;draw();};
    for (const [id,k] of [['size','scale'],['offsetX','x'],['offsetY','y']])
        by(id).oninput=e=>{art[k]=Number(e.target.value)/100;draw();};
    const clamp=x=>Math.max(-1,Math.min(1,Math.round(x*100)/100));
    let drag;
    square.onpointerdown=e=>{
        if (!url || busy || e.button!==0 || !e.isPrimary) return;
        square.setPointerCapture(e.pointerId);
        drag={id:e.pointerId,x:e.clientX,y:e.clientY,art:{...art}};
    };
    square.onpointermove=e=>{
        if (drag?.id!==e.pointerId || busy) return;
        const {dx,dy}=geometry(art);
        const size=square.getBoundingClientRect().width;
        if (dx) art.x=clamp(drag.art.x+(e.clientX-drag.x)/(size*dx));
        if (dy) art.y=clamp(drag.art.y+(e.clientY-drag.y)/(size*dy));
        draw();
    };
    square.onlostpointercapture=()=>{drag=null;};
    draw();
    select.focus();
}
