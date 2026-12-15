// Offline print template. Playwright renders this HTML in an isolated local browser.
const svg=(body,cls='')=>'<svg class="'+cls+'" viewBox="0 0 32 32" fill="currentColor" aria-hidden="true">'+body+'</svg>';
const mascot=svg('<path fill="#72ffd4" d="M16 0 32 16 16 32 0 16z"/><path fill="#07152f" d="M7 12h7v9H7zm11 0h7v9h-7z"/><path fill="#fff" d="M9 13h3v5H9zm11 0h3v5h-3z"/>');
const star=svg('<path d="m16 0 5 10 11 2-8 8 2 11-10-5-10 5 2-11-8-8 11-2z"/>');
const spell=svg('<path d="M19 1h10l-9 12h9L8 32l6-14H5L16 1zM5 3h3v3h3v3H8v3H5V9H2V6h3z"/>','glyph');
const trap=svg('<path fill-rule="evenodd" d="M16 0 32 28H0zM14 10h4v9h-4zm0 11h4v4h-4z"/>','glyph');
const power=svg('<path d="M4 16 17 2h8l-9 11h13L13 30H5l10-11H4z"/>');
const guard=svg('<path fill-rule="evenodd" d="m16 1 13 5v9q-2 11-13 16Q5 26 3 15V6zm0 5v20q9-6 9-13V9z"/>');
const escapeHTML=s=>String(s??'').replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;').replaceAll('"','&quot;');
const types={monster:'Quái',trap:'Bẫy',spell:'Phép'};
const subtypes={normal:'Thường',effect:'Hiệu ứng',counter:'Phản công',equip:'Trang bị',quickplay:'Nhanh',ritual:'Nghi lễ',field:'Sân',continuous:'Liên tục',fusion:'Dung hợp',synchro:'Đồng bộ',link:'Link',xyz:'Xyz'};
const pos=['topLeft','top','topRight','left','center','right','bottomLeft','bottom','bottomRight'];
const labels=['↖','↑','↗','←','◆','→','↙','↓','↘'];
const E=escapeHTML;
function renderCard(c){
 if(!c)return '<article class="sleeve"><img class="wordmark" src="../brand/meme-duel.svg">'+mascot+'<img class="wordmark" src="../brand/meme-duel.svg"></article>';
 const o=c.original,unit=c.kind==='monster';
 const metric=c.style==='link'?'LINK':c.style==='xyz'?'HẠNG':'';
 const icon=metric?'<span class="rating"><small>'+metric+'</small>'+c.level+'</span>':unit?star+c.level:c.kind==='spell'?spell:trap;
 const type=types[c.kind]+' '+subtypes[c.style]+(c.tuner?' • Tuner':'')+(c.scale?' • Thang '+c.scale:'');

 const url=c.previewArt||'../../unity/MemeDuel/Assets/StreamingAssets/'+ 'Art/'+encodeURIComponent(o.art||o.id)+'.jpg';
 const tag=c.artTicket?'<b>'+E(c.artTicket)+'</b>':'';
 const face=c.waiting?'<div class="pending">'+tag+'<strong>'+E(o.code)+'</strong><span>'+(o.held?'Lưu để đối chiếu':'Chờ ảnh gốc')+'</span></div>':'<img class="image" alt="" src="'+E(url)+'">';
 const arrows=c.style==='link'?'<div class="link-arrows">'+pos.map((a,i)=>'<b class="'+(o.arrows.includes(a)?'on':'')+'">'+labels[i]+'</b>').join('')+'</div>':'';
 const credit='<div class="brand">MEME DUEL</div>';
 const foot=unit?'<div class="stat">'+power+'<small>ATK</small>'+c.atk+'</div><hr/><div class="stat">'+(arrows||guard+'<small>DEF</small>'+c.def)+'</div>':
 credit+'<hr/><div class="speed">TỐC ĐỘ '+c.speed+'</div>';
 return '<article class="card '+c.kind+' '+c.style+(c.extra?' extra':'')+'"><div class="shell">'+
 '<div class="head row"><div class="name">'+E(o.name)+'</div><div class="icon">'+icon+'</div></div>'+
 '<div class="art">'+face+'</div>'+
 '<div class="type row"><h3>'+E(c.title)+'</h3><span>'+E(type)+'</span></div>'+
 '<div class="body"><div class="desc">'+E(c.text)+'</div>'+(c.recipe?'<div class="req">'+E(c.recipe)+'</div>':'')+'</div><div class="foot">'+foot+'</div></div></article>';
}
function fitCard(c){
 const name=c.querySelector('.name'),d=c.querySelector('.desc'),box=c.querySelector('.body');
 let sz=29;
 while ((name.offsetHeight>57||name.scrollWidth>309)&&sz>10){
   name.style.fontSize=(--sz)+'px';
   name.style.letterSpacing=(sz>22?'-.75px':'-.25px');
 }
 const factor=c.getBoundingClientRect().width/440;
 const limit=box.getBoundingClientRect().bottom-6*factor,tail=box.lastElementChild;
 let p=16.5;
 while (tail.getBoundingClientRect().bottom>limit && p>11){
   p-=.25;
   d.style.fontSize=p+'px';
   if(p<=13){box.style.gap='3px';d.style.lineHeight=1.2}
 }
 if(c.querySelector(".foot").getBoundingClientRect().bottom>c.querySelector(".shell").getBoundingClientRect().bottom ||
    c.querySelector(".type").scrollWidth>401 || c.querySelector(".icon").scrollWidth>71 ||
    c.querySelector(".icon").scrollHeight>55 || name.offsetHeight>58 || tail.getBoundingClientRect().bottom>limit+factor ||
    name.scrollWidth>310)return [name.textContent,sz,p];
 return null;
}
async function fit(){
 await Promise.all([...document.images].map(img=>img.decode()));
 await document.fonts.ready;
 const faults=[];
 for(const c of document.querySelectorAll('.card')){
   const picture=c.querySelector(".image"), art=c.querySelector(".art").getBoundingClientRect();
   if((picture&&(picture.naturalWidth!==600||picture.naturalHeight!==600))||art.width!==400||art.height!==400)
     faults.push(["art",picture?.src,art.width,art.height]);
   if(c.parentElement.id==='rack'&&devicePixelRatio===1.5){
     const box=c.getBoundingClientRect();
     const pixels=[(art.left-box.left)*devicePixelRatio,(art.top-box.top)*devicePixelRatio,
       art.width*devicePixelRatio,art.height*devicePixelRatio,box.width*devicePixelRatio,box.height*devicePixelRatio];
     if([30,122,600,600,660,1062].some((v,i)=>Math.abs(pixels[i]-v)>.001))
       faults.push(["unaligned print",picture?.src,pixels]);
   }
   const fault=fitCard(c);
   if(fault)faults.push(fault);
 }
 return faults;
}
// The standalone Studio uses the same frame, type choices and fitting limits.
window.MemePrint=Object.freeze({renderCard,fitCard,types,subtypes});
window.printCards=async function(cards,show){
 const rack=document.querySelector('#rack');
 rack.innerHTML=show?'<div id="show"><header class="row header"><img class="logo" alt="Meme Duel" src="../brand/meme-duel.svg"><div class="dash"></div><div style="text-align:right"><small>GLOBAL FEED &nbsp; / &nbsp; 01</small><h2>Bộ khung thẻ bài</h2></div></header>'+
 '<div class="row">'+cards.map(c=>'<div class="plate">'+renderCard(c)+'<div class="chip" style="--accent:'+({monster:c.extra?'#a4edff':'#ffdc45',spell:'#63f4c5',trap:'#ff71aa'}[c.kind])+'"><b>'+E(c.original.code)+'</b>'+E(c.role)+'</div></div>').join('')+'</div></div>':cards.map(renderCard).join('');
 return fit();
};
