import {by,button,block,node,normalize,catalog,types,icon} from './dom.mjs';

const pageSize=24;
const visible = new Map(catalog.cards.map(c=>{
    const terms = normalize([
        c.code,c.name,c.family,c.theme,c.title,c.evidence.label,c.evidence.review.meme,c.evidence.ticket
    ].join(' '));
    // Keep old names separate so the family “Phong Ấn” on X2–X6 cannot complete X1's old name.
    const alias = catalog.printAliases[c.code];
    return [c.code,alias ? [terms,normalize(alias)] : [terms]];
}));
const collator = new Intl.Collator('en',{numeric:true});
// Start next to the beginner example and let people compare its own family first.
const cards = [...catalog.cards].sort((a,b)=>
    Number(b.code.startsWith('MM-')) - Number(a.code.startsWith('MM-')) || collator.compare(a.code,b.code));
const activeCount = cards.filter(c=>!c.held).length;
let filtered=[],current,page=0,choose;

export function installLibrary(select) {
    choose=select;
    for (const id of ['query','kindFilter','sourceFilter']) by(id).oninput=filter;
    by('query').onkeydown=e=>{
        if (e.key==='Enter' && filtered.length) {
            e.preventDefault();
            if (filtered.length===1) choose(filtered[0].code);
            else by('results').querySelector('button')?.focus();
        }
    };
    by('prevPage').onclick=()=>{ if(page>0) { page--; list(true); } };
    by('nextPage').onclick=()=>{ if((page+1)*pageSize<filtered.length) {page++; list(true);} };
    by('results').onkeydown=e=>{
        if (!['ArrowDown','ArrowUp','Home','End'].includes(e.key)) return;
        e.preventDefault();
        const children = by('results').querySelectorAll('button');
        const idx = Array.from(children).indexOf(e.target);
        const next = {ArrowDown:idx+1,ArrowUp:idx-1,Home:0,End:children.length-1}[e.key];
        children[next]?.focus();
    };
    filter();
}
function clear() {
    for (const id of ['query','kindFilter','sourceFilter']) by(id).value='';
}
function filter() {
    page=0;
    const raw = by('query').value.trim();
    const query = normalize(raw).split(/\s+/);
    // Equipment US18 mentions the set in its source notes. Search by the
    // meme name to include that print, by the set title for the six pieces.
    const phrase = query.join(' ');
    const seal = phrase==='ke nhay mua' || phrase==='vu cong nguoi brazil';
    const exact = raw.toUpperCase();
    const byCode = cards.some(c=>c.code===exact);
    const kind = by('kindFilter').value;
    const src = by('sourceFilter').value;
    filtered=cards.filter(c=>{
        if (byCode && c.code!==exact) return false;
        if (src==='held' ? !c.held : c.held && (src || c.code!==exact)) return false;
        if (kind && kind!==(c.extra?'extra':c.kind)) return false;
        if (seal ? !/^X[1-6]$/.test(c.code) :
            !visible.get(c.code).some(line=>query.every(q=>line.includes(q)))) return false;
        const e=c.evidence;
        if (src==='locked') return c.locked;
        if (src==='held') return c.held;
        if (src==='verified') return e.review.status==='confirmed' && e.review.frame==='match';
        if (src==='research') return e.review.status!=='confirmed';
        if (src==='photo') return e.review.frame==='unclear';
        if (src==='linked') return e.review.sources.length>0;
        if (src==='no-link') return !e.review.sources.length;
        if (src==='needs') return !!e.ticket;
        if (src==='flag') return !!e.note;
        return true;
    });
    list();
}
function list(move=false) {
    const root=by('results');
    root.replaceChildren();
    const max=by('sourceFilter').value==='held'||(filtered.length&&filtered.every(c=>c.held)) ? cards.length-activeCount : activeCount;
    by('matches').textContent=filtered.length===max ? max+' lá' : filtered.length+' / '+max;
    by('prevPage').disabled=page===0;
    by('nextPage').disabled=(page+1)*pageSize>=filtered.length;
    by('page').textContent=filtered.length ? 'Trang '+(page+1)+' / '+Math.ceil(filtered.length/pageSize) : 'Trống';
    if (!filtered.length) {
        root.append(block('empty',node('p','Chưa có lá phù hợp.'),button('Xóa bộ lọc','stroke',()=>{
            clear(); filter(); by('query').focus();
        })));
        return;
    }
    for (const c of filtered.slice(page*pageSize,(page+1)*pageSize)) {
        const b=button('','result '+(c.extra?'extra':c.kind),()=>choose(c.code));
        b.dataset.code=c.code;
        b.setAttribute('aria-current',String(current===c.code));
        const pic=block('pic',icon('card'));
        pic.setAttribute('aria-hidden','true');
        if (c.art) {
            const img=node('img');
            img.alt='';img.loading='lazy';img.decoding='async';
            img.onerror=()=>pic.replaceChildren(icon('card'));
            img.src=c.art;
            pic.replaceChildren(img);
        }
        const small=node('small');
        small.append(node('em',c.code),c.held?'Tạm rút':c.extra?'Quái phụ':types[c.kind]);
        const label=node('strong',c.name);
        b.title=c.name+' · '+c.family;
        b.append(pic,block('brief',label,small));
        root.append(b);
    }
    root.scrollTop=0;
    if (move) root.firstElementChild.focus();
}
export function highlight(code,reveal=false) {
    current=code;
    const index=filtered.findIndex(c=>c.code===code);
    if (reveal && index<0) {
        const chosen=cards.find(c=>c.code===code);
        if (!chosen) return;
        clear();
        if (chosen.held) by('sourceFilter').value='held';
        filter();
        return highlight(code,true);
    }
    if (reveal && page!==Math.floor(index/pageSize)) {
        page=Math.floor(index/pageSize);
        list();
    }
    for (const el of by('results').querySelectorAll('[data-code]')) {
        const active=el.dataset.code===code;
        el.setAttribute('aria-current',String(active));
        if (active && reveal && el.offsetHeight) el.scrollIntoView({block:'nearest'});
    }
}
by('panes').querySelector('[data-pane=library]').addEventListener('click',()=>{
    by('results').querySelector('[aria-current=true]')?.scrollIntoView({block:'nearest'});
});
