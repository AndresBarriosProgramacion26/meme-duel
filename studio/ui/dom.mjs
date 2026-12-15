export const by = id => document.getElementById(id);
export const catalog = JSON.parse(by('catalog').textContent);
by('catalog').remove();
export const records = new Map(catalog.cards.map(c=>[c.code,c]));
export const decks = new Map(catalog.decks.map(d=>[d.id,d.name]));
export const normalize = s => s.toLowerCase().normalize('NFD').replace(/\p{M}/gu,'').replaceAll('đ','d');
export const {types,subtypes} = window.MemePrint;
export const node = (tag, text, css) => {
    const el = document.createElement(tag);
    if (text != null) el.textContent = text;
    if (css) el.className = css;
    return el;
};
export const para = text => node('p',text);
export const block = (css, ...kids) => {
    const el = node('div',null,css);
    el.append(...kids);
    return el;
};
export const button = (label,css,click) => {
    const el = node('button',label,css);
    el.type = 'button';
    el.addEventListener('click',click);
    return el;
};
export const issueList = messages => {
    const el = node('ul');
    for (const text of messages) el.append(node('li',text));
    return el;
};
export function link(url, title) {
    // URLs shipped with the catalog are already sanitized at build time.
    const a = node('a',title+' ↗');
    a.href = url;
    a.target = '_blank';
    a.rel = 'noopener noreferrer';
    return a;
}
export function options(id, entries, value, label = s=>s) {
    const el = by(id);
    const rows = entries.map(entry=>Array.isArray(entry) ? entry : [entry,label(entry)]);
    if (value!=null && !rows.some(([key])=>key===value)) rows.unshift([value,'Cần đổi · '+label(value)]);
    const key = JSON.stringify(rows);
    if (key!==el.items) {
        el.replaceChildren(...rows.map(([id,name])=>new Option(name,id)));
        el.items=key;
    }
    if (value!=null) el.value = value;
}

const paths = {
    help:'M12 22a10 10 0 1 0 0-20 10 10 0 1 0 0 20 M9 9a3 3 0 1 1 4.5 2.6C12.5 12.1 12 13 12 14 M12 17h.01',
    folder:'M2 19V5c0-1 1-1 2-1h5l3 3h8c1.2 0 2 .8 2 2v2H6L2 19h17l3-8',
    save:'M4 3h13l4 4v14H3V3h1M8 3v6h8V3M7 21v-8h10v8',
    export:'M12 14V3M7 8l5-5 5 5M4 12v8h16v-8',
    stack:'M3 7l9-4 9 4-9 4zM3 12l9 4 9-4M3 17l9 4 9-4',
    card:'M5 3h14v18H5z M8 6h8v8H8z M8 17h5',
    tune:'M3 7h3m4 0h11M3 17h10m4 0h4M8 4v6M15 14v6',
    search:'M10 17a7 7 0 1 1 0-14 7 7 0 1 1 0 14M15.2 15.2 21 21',
    left:'M15 6l-6 6 6 6', right:'M9 6l6 6-6 6',
    add:'M12 4v16M4 12h16', zoom:'M3 9V3h6m6 0h6v6m0 6v6h-6m-6 0H3v-6',
    crop:'M6 2v16h16M2 6h16v16M14 10l-4 4',
    undo:'M8 4 3 9l5 5M4 9h10a6 6 0 0 1 0 12H9',
    power:'M5 20 19 6l1-3-4 1L4 16m6 2L4 12M3 21l3-3',
    shield:'M12 22q8-4 8-12V5l-8-3-8 3v5q0 8 8 12zM12 6v11',
    bolt:'M14 2 4 14h7l-1 8L20 10h-7z',close:'M5 5l14 14M19 5 5 19'
};
export function icon(name) {
    const ns = 'http://www.w3.org/2000/svg';
    const svg = document.createElementNS(ns,'svg');
    const d = document.createElementNS(ns,'path');
    d.setAttribute('d',paths[name]);
    svg.append(d);
    for (const [k,v] of Object.entries({
        viewBox:'0 0 24 24',fill:'none',stroke:'currentColor','stroke-width':'2',
        'stroke-linejoin':'round','stroke-linecap':'round','aria-hidden':'true'
    })) svg.setAttribute(k,v);
    return svg;
}
for (const el of document.querySelectorAll('[data-icon]')) el.prepend(icon(el.dataset.icon));

let messageTimer;
export function say(text) {
    clearTimeout(messageTimer);
    by('live').textContent=text;
    messageTimer=setTimeout(()=>by('live').replaceChildren(),5200);
}
const modal = by('dialog');
by('close').onclick=()=>modal.close();
let cleanup;
modal.addEventListener('close',()=>{
    cleanup?.(); cleanup=undefined;
    by('content').replaceChildren();
});
export function dialog(title,css,content,dispose) {
    by('dialogTitle').textContent=title;
    modal.className=css;
    cleanup=dispose;
    by('content').replaceChildren(content);
    modal.showModal();
    modal.scrollTop=0;
    return modal;
}
by('about').onclick=()=>dialog('Hướng dẫn và ghi công','',by('guide').content.cloneNode(true));
export function confirmEdit(title,description,next) {
    const cancel = button('Quay lại','plain',()=>modal.close());
    const ok = button('Bỏ bản nháp','next',()=>{
        modal.addEventListener('close',next,{once:true});
        modal.close();
    });
    dialog(title,'',block('',para(description),block('duo',cancel,ok)));
    cancel.focus();
}
export function pane(target) {
    const small = matchMedia('(max-width:759px)').matches;
    const compact = matchMedia('(max-width:1039px)').matches;
    document.body.dataset.pane=target;
    for (const b of by('panes').querySelectorAll('button')) {
        const active=b.dataset.pane===(!small && target==='editor'?'board':target);
        b.setAttribute('aria-pressed',String(active));
    }
    if (compact && target==='library') by('query').focus();
    else if (!small && compact && target==='editor') by('editTabs').focus();
}
for (const b of by('panes').querySelectorAll('button')) b.onclick=()=>pane(b.dataset.pane);
matchMedia('(max-width:759px)').addEventListener('change',()=>pane(document.body.dataset.pane));
const tabs=[...document.querySelectorAll('[role="tab"]')];
export function tab(name, focus=true) {
    for (const b of tabs) {
        const id=b.getAttribute('aria-controls'), on=id===name;
        b.setAttribute('aria-selected',String(on));
        b.tabIndex=on ? 0 : -1;
        by(id).hidden=!on;
    }
    by('scroll').scrollTop=0;
    if (focus) {
        pane('editor');
        tabs.find(b=>b.getAttribute('aria-controls')===name).focus({preventScroll:true});
    }
}
tabs.forEach((b,i)=>{
    b.onclick=()=>tab(b.getAttribute('aria-controls'));
    b.onkeydown=e=>{
        const j={Home:0,End:tabs.length-1,ArrowRight:(i+1)%tabs.length,ArrowLeft:(i+tabs.length-1)%tabs.length}[e.key];
        if (typeof j==='number') { e.preventDefault(); tabs[j].click(); }
    };
});
for (const b of document.querySelectorAll('[data-tab]')) b.onclick=()=>tab(b.dataset.tab);
export function download(packet) {
    const a=node('a');
    a.download=(packet.purpose==='draft'?'Nhap-':'De-xuat-')+(packet.intent==='new'?'moi-':'')+packet.code+'.json';
    a.href=URL.createObjectURL(new Blob([JSON.stringify(packet,null,2)+'\n'],{type:'application/json'}));
    document.body.append(a);
    a.click();
    a.remove();
    setTimeout(()=>URL.revokeObjectURL(a.href),30000);
    say('Đã tạo '+a.download+' · Kiểm tra tệp tải về.');
}
