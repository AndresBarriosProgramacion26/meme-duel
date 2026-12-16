'use strict';
const $ = id=>document.getElementById(id);
const dlg=$('dialog');
const safe=value=>String(value??'').replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;').replaceAll('"','&quot;');
const fold=value=>String(value??'').normalize('NFD').toLowerCase().replace(/[\u0300-\u036f]/g,'').replaceAll('đ','d').replace(/[^\p{L}\p{N}]+/gu,' ').trim();
const byName=(a,b)=>a.localeCompare(b,'vi',{numeric:true,sensitivity:'base'});
const compact=value=>fold(value).replaceAll(' ','');
const heldCodes=new Set(library.heldCodes.map(compact));
const unique=values=>[...new Set(values)].sort(byName);
const options=(id,rows)=>rows.forEach(([key,name])=>$(id).add(new Option(name,key)));
const kind={monster:'Quái',spell:'Phép',trap:'Bẫy'};
const type={effect:'hiệu ứng',normal:'thường',quickplay:'nhanh',equip:'trang bị',field:'sân',continuous:'liên tục',counter:'phản công',
    fusion:'Dung hợp',synchro:'Đồng bộ',xyz:'Xyz',link:'Link',ritual:'Nghi lễ'};
const tag=c=>kind[c.kind]+' '+type[c.style];
const changed=c=>c.kind!==c.original.kind||c.style!==c.original.style;
const photo=c=>library.pictures[c.original.code];
const image=c=>library.prints+c.original.code+'.jpg';
const link=(url,label)=>url?`<a href="${safe(url)}" target="_blank" rel="noopener noreferrer">${safe(label)} ↗</a>`:safe(label);
const codes=new Map(), names=new Set(), fields=new Map(), oldNames=new Map();
const featured=['MM-01','Q18','LK-02','MM-E1','AH-E2','BR-E4','TG-11','N20','N5','DD9','CE1-CKG-E1','MM-E4','AE-E1','TL-E1'];
const priority=c=>featured.indexOf(c.original.code)<0?999:featured.indexOf(c.original.code);
const all=library.cards.sort((a,b)=>priority(a)-priority(b)||byName(a.original.name,b.original.name));
for(const c of all){
    names.add(fold(c.original.name));
    if(c.alias){
        const alias=fold(c.alias);
        oldNames.set(alias,c);
        oldNames.set(alias.replace(' cua ',' '),c);
    }
    codes.set(compact(c.original.code),c);
    c.words=fold([c.original.name,c.meme,c.alias,c.original.code,compact(c.original.code),c.family_name,...c.labels,c.theme,c.title,c.text,c.recipe,c.role,c.style,tag(c)].join(' '));
}
for(const field of ['theme','role']){
    const items=unique(all.map(c=>c[field]));
    options(field,items.map(name=>[name,name]));
    for(const name of items) fields.set(fold(name),c=>c[field]===name);
}
const types=[...Object.entries(kind),['extra','Bộ phụ'],['tuner','Tuner'],['pendulum','Con lắc'],['ritual','Nghi lễ'],['link','Link'],
    ['synchro','Đồng bộ'],['xyz','Xyz'],['fusion','Dung hợp'],['quickplay','Phép nhanh'],['equip','Trang bị'],['field','Phép sân'],
    ['continuous','Liên tục'],['counter','Bẫy phản công'],['normal','Thường']];
options('kind',types);
const curated = new Map(library.curated.map(row=>[row.deck.id,row]));
const choices=[...curated.values()].map(row=>row.deck).concat(library.decks);
const titleFor=d=>curated.has(d.id)?d.name+' · Đủ ảnh':d.name;
$('preset').options[0].textContent='Tất cả '+choices.length+' bộ';
for(const [name,group] of [['Đủ ảnh và nguồn',[...curated.values()].map(row=>row.deck)],['Bộ mẫu',[...library.decks].sort((a,b)=>byName(a.name,b.name))]]){
    const section=document.createElement('optgroup');
    section.label=name;
    for(const deck of group)section.append(new Option(titleFor(deck),deck.id));
    $('preset').append(section);
}
const artKinds={matched:['Đã khớp',c=>c.matched],motion:['Tranh động',c=>!!photo(c).motion],wide:['Mở rộng',c=>['extend','expanded'].includes(photo(c).mode)],
    ready:['Có ảnh',c=>photo(c).mode!=='pending'],pending:['Chờ ảnh',c=>photo(c).mode==='pending'],raw:['Còn bản gốc',c=>!!photo(c).raw]};
options('art',Object.entries(artKinds).map(([k,[name,fn]])=>[k,name+' · '+all.filter(fn).length]));
function fieldMatch(c,key,n=null){
    const eq=x=>n===null||x===n;
    switch(key){
        case 'monster':case 'spell':case 'trap':return c.kind===key;
        case 'tuner':return c.tuner;
        case 'main':return !c.extra;
        case 'extra':return c.extra;
        case 'scale':case 'pendulum':return c.scale>0 && eq(c.scale);
        case 'level':return c.kind==='monster'&&!['link','xyz'].includes(c.style)&&eq(c.level);
        case 'rank':return c.style==='xyz'&&eq(c.level);
        case 'speed':return eq(c.speed);
        case 'atk':return c.kind==='monster'&&(n===null?c.words.includes('cong'):eq(c.atk));
        case 'def':return c.kind==='monster'&&c.style!=='link'&&(n===null?c.words.includes('thu'):eq(c.def));
        default:return c.style===key&&eq(c.level);
    }
}
const sixPieces=term=>term==='ke nhay mua'||term==='vu cong nguoi brazil';
function matcher(input){
    const term=fold(input.replace(/(\d)[.,](?=\d{3}(?!\d))/gu,'$1'));
    if(term==='thang'&&input.trim().normalize().toLowerCase()==='thắng')
        return c=>c.original.name.normalize().toLowerCase().includes('thắng');
    if(!term)return ()=>true;
    if(sixPieces(term))return c=>/^X[1-6]$/.test(c.original.code);
    const code=compact(input);
    if(heldCodes.has(code))return ()=>false;
    const exact=codes.get(code)??oldNames.get(term);
    if(exact)return c=>c===exact;
    if(fields.has(term))return fields.get(term);
    if(names.has(term))return c=>fold(c.original.name)===term;
    let q=' '+term+' ';
    for (const [key,...phrases] of library.aliases)for (const phrase of phrases)q=q.replaceAll(' '+fold(phrase)+' ',' @'+key+' ');
    const words=q.trim().split(' '),tests=[];
    for(let i=0;i<words.length;i++){
        const word=words[i];
        if(!word.startsWith('@')){tests.push(c=>c.words.includes(word));continue;}
        const key=word.slice(1);
        const number=!['monster','trap','spell'].includes(key)&&/^\d+$/.test(words[i+1]??'')?Number(words[++i]):null;
        tests.push(c=>fieldMatch(c,key,number));
    }
    return c=>tests.every(test=>test(c));
}
function reason(a,b){
    if(a.theme===b.theme)return 'Chủ đề '+a.theme;
    if(a.original.family!=='trung-lap'&&a.original.family===b.original.family)return 'Hệ '+a.family_name;
    const i=a.original.tags.findIndex(t=>t!=='trung-lap'&&b.original.tags.includes(t));
    return i<0?'':'Nhóm '+(a.labels[i]||a.original.tags[i]);
}

let page=0,current=0,list=all,anchor=null;
const size=42;
function paint(){
    const items=list.slice(page*size,(page+1)*size);
    $('shelf').innerHTML=items.map((c,i)=>{
        const o=c.original,p=photo(c),wait=p.mode==='pending';
        const note=wait?'Chờ ảnh':anchor?reason(c,anchor):p.motion?'Tranh động':c.role;
        return `<button class="tile" data-index="${page*size+i}" aria-label="${safe(o.code+' · '+o.name)}">
        <img src="${image(c)}" alt="${safe(o.name)}" width="660" height="1062" loading="lazy">
        <small class="${wait?'wait':''}"><b>${o.code}</b><span title="${safe(note)}">${safe(note)}</span></small></button>`;
    }).join('');
    $('empty').hidden=list.length>0;
    $('position').textContent=(page+1)+' / '+Math.ceil(list.length/size);
    $('position').parentElement.hidden=list.length<=size;
    $('back').disabled=page===0;
    $('forward').disabled=(page+1)*size>=list.length;
}
function filter(){
    const query=matcher($('search').value),k=$('kind').value;
    const deck=choices.find(d=>d.id===$('preset').value);
    const ids=deck?new Set([...deck.main,...deck.extra]):null;
    const plan=deck&&(curated.get(deck.id)?.plan??library.plans.find(p=>p.id===deck.id));
    const lesson=deck&&library.drills?.[deck.id];
    $('deck').hidden=!deck;
    $('deck').innerHTML=deck?`<b>${safe(titleFor(deck))} · ${deck.main.length} lá chính + ${deck.extra.length} lá phụ</b>
        <p>${safe(plan.plan)} ${safe(plan.backup)}</p>${lesson?`<small>${safe(lesson.label)} · ${safe(lesson.tip)}</small><br>${lesson.codes.map(code=>`<button data-code="${code}">${code}</button>`).join('')}`:''}`:'';
    if(curated.has(deck?.id)){
        const intro=document.createElement('small');
        intro.textContent='Đã kiểm từng ảnh và nguồn meme. Chọn “4 bộ đủ ảnh” ở sảnh hoặc trong phòng LAN.';
        $('deck').append(intro);
    }
    $('explain').hidden=!anchor;
    if(anchor)$('explain').innerHTML=`<button id="drop">Bỏ liên kết ×</button><b>Phối hợp với ${anchor.original.code} · ${safe(anchor.original.name)}</b><br>
        Hai lá có chung chủ đề, hệ hoặc nhãn nhóm. Hệ Trung lập không tự tạo liên kết. Đọc điều kiện của từng lá trước khi ghép.`;
    list=all.filter(c=>query(c)&&(!k||fieldMatch(c,k))&&(!deck||ids.has(c.original.id))&&
        (!anchor||c!==anchor&&reason(c,anchor))&&(!$('changes').checked||changed(c))&&
        (!$('art').value||artKinds[$('art').value][1](c))&&['theme','role'].every(f=>!$(f).value||$(f).value===c[f]));
    if(sixPieces(fold($('search').value)))
        list.sort((a,b)=>a.original.code.localeCompare(b.original.code));
    $('total').textContent=list.length+' / '+all.length+' lá';
    $('counts').textContent=Object.entries(kind).map(([key,name])=>name+' '+list.filter(c=>c.kind===key).length).join('   ·   ');
    page=0;
    paint();
}
function movePage(delta){page+=delta;paint();window.scrollTo({top:0});}
function stats(c){
    if(c.kind!=='monster')return 'Tốc độ '+c.speed;
    const parts=[(c.style==='link'?'Link ':c.style==='xyz'?'Hạng ':'Cấp ')+c.level,'Công '+c.atk];
    if(c.style!=='link')parts.push('Thủ '+c.def);
    if(c.tuner)parts.push('Tuner');
    if(c.scale)parts.push('Thang '+c.scale);
    return parts.join('   ·   ');
}
function view(i){
    if(!list.length)return;
    current=(i+list.length)%list.length;
    const c=list[current],o=c.original,p=photo(c);
    $('hero').src=image(c);$('hero').alt=o.name;
    const slot=choices.filter(d=>d.main.includes(o.id)||d.extra.includes(o.id));
    const connection=anchor?reason(c,anchor):'';
    const links=all.filter(b=>c!==b&&reason(c,b)).length;
    const photoText=p.mode==='pending'?`<p id="note">${safe(p.memo)}</p>`:
        `<details><summary>${safe(p.label)} · Nguồn ảnh</summary>
        <p>${link(p.page,p.domain||'Không có liên kết nguồn')} ${p.author?' · '+safe(p.author):''}
        ${p.license?' · '+link(p.terms,p.license):' · Chưa xác nhận giấy phép'}</p>
        <p>${p.raw?'Bạn có thể căn lại từ bản trước khi cắt.':'Trong game chỉ có bản vuông. Bạn có thể nạp ảnh khác từ máy.'}</p></details>`;
    $('number').textContent=(current+1)+' / '+list.length;
    $('text').innerHTML=`<span class="eyebrow">${o.code}　/　${safe(o.rarity)}　/　${safe(c.role)}</span>
        <h2 id="name">${safe(o.name)}</h2>
        <p id="mix">${safe([tag(c),c.theme,...(c.labels.length?c.labels:[c.family_name]),'Tối đa '+o.limit+' bản'].join(' · '))}</p>
        <p id="stats">${stats(c)}</p>${connection?`<p>Cùng ${safe(connection.toLowerCase())} với ${anchor.original.code}.</p>`:''}
        <h3>${safe(c.title)}</h3><p>${safe(c.text)}</p>
        ${c.recipe?`<h3>Cách gọi</h3><p>${safe(c.recipe)}</p>`:''}
        ${p.motion?`<h3>Tranh động 2D</h3><p>${safe(p.motion)}</p>`:''}
        <button id="group" class="accent">Lá phối hợp · ${links}</button>
        <a href="Doi-chieu-meme.html#${safe(o.code)}">Xem nguồn meme</a>
        <h3>Có trong bộ</h3>
        ${slot.map(d=>`<button class="deckChoice" data-deck="${safe(d.id)}">${safe(titleFor(d))} · ${[...d.main,...d.extra].filter(x=>x===o.id).length}</button>`).join('')||'<p>Dùng trong bộ tự xếp.</p>'}
        <details><summary>So với bản web${changed(c)?' · Đã đổi loại':''}</summary>
        <p>${safe(tag(o))}${o.kind==='monster'?' · '+o.atk+' / '+o.def:''}</p><p>${safe(o.reference||'Không có mô tả gốc.')}</p></details>
        ${photoText}`;
    if(!dlg.open)dlg.showModal();
    dlg.scrollTop=0;
    history.replaceState(null,'','#'+o.code);
}
function resetInputs(){
    for(const el of document.querySelectorAll('#filters input,#filters select'))el.value='';
    $('changes').checked=false;
    anchor=null;
}
function reset(){resetInputs();filter();}
function openCode(code){
    const c=codes.get(compact(code));
    if(!c)return;
    if(!list.includes(c))reset();
    view(list.indexOf(c));
}
$('shelf').onclick=e=>{const b=e.target.closest('button');if(b)view(Number(b.dataset.index));};
$('deck').onclick=e=>{if(e.target.dataset.code)openCode(e.target.dataset.code);};
$('text').onclick=e=>{
    const b=e.target.closest('button');
    if(!b)return;
    const c=list[current];dlg.close();resetInputs();
    if(b.id==='group')anchor=c;
    else if(b.dataset.deck)$('preset').value=b.dataset.deck;
    filter();window.scrollTo({top:0});
};
$('explain').onclick=e=>{if(e.target.id==='drop'){anchor=null;filter();}};
$('close').onclick=()=>dlg.close();
dlg.addEventListener('close',()=>history.replaceState(null,'',location.href.split('#')[0]));
dlg.addEventListener('click',e=>{if(e.target===dlg)dlg.close();});
$('prev').onclick=()=>view(current-1);
$('next').onclick=()=>view(current+1);
$('back').onclick=()=>movePage(-1);
$('forward').onclick=()=>movePage(1);
$('clear').onclick=reset;
$('filters').onreset=e=>{e.preventDefault();reset();};
$('filters').onsubmit=e=>{e.preventDefault();if(list.length)view(0);};
for(const el of document.querySelectorAll('input,select'))el.oninput=filter;
window.addEventListener('keydown',e=>{
    if(dlg.open&&(e.key==='ArrowLeft'||e.key==='ArrowRight')){
        e.preventDefault();view(current+(e.key==='ArrowRight'?1:-1));
    }else if(!dlg.open&&e.key==='/'&&!['INPUT','SELECT'].includes(e.target.tagName)){
        e.preventDefault();$('search').focus();
    }
});
function navigate(){
    const key=location.hash.slice(1);
    if(key.startsWith('deck=')&&choices.some(d=>d.id===key.slice(5))){
        resetInputs();$('preset').value=key.slice(5);filter();
    }else if(key)openCode(key);
}
window.addEventListener('hashchange',navigate);
filter();navigate();
