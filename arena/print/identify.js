'use strict'
const get = id => document.getElementById(id)
const create = (tag, text, css='') => {
  const el=document.createElement(tag)
  el.textContent=text
  el.className=css
  return el
}
const button = (title, action) => {
  const el=create('button',title)
  el.type='button'
  el.onclick=action
  return el
}
const fmt = input => input.toLowerCase().normalize('NFD').replace(/\p{M}/gu,'').replaceAll('đ','d')
const narrow = matchMedia('(max-width: 1019px)')
const slides=18
const seals=['X1','X2','X3','X4','X5','X6']
const {cards,labels,prints}=library
const codes=new Map(cards.map(c=>[c.code,c]))
const oldNames=new Map()
for(const c of cards) if(c.alias){
  const name=fmt(c.alias)
  oldNames.set(name,c.code)
  oldNames.set(name.replace(' cua ',' '),c.code)
}
// Every displayed relationship is bound to the two reviewed files by the
// exporter. A meme name in common alone does not make two prints the same.
const pairs=library.groups.flatMap(g=>g.flatMap((a,i)=>g.slice(i+1).map(b=>[a,b])))
const linkedCodes=new Set(pairs.flat())
let comparing=0
function showPair(position) {
  if(!pairs[position])return
  comparing=position
  const dialog=get('compare')
  const [left,right]=pairs[position].map(code=>codes.get(code))
  get('origin-match').textContent=left.sha256===right.sha256?
    'Hai lá dùng cùng tệp WebP. Chọn từng lá để kiểm tra tên và cách dùng.':
    'Hai tệp chứa cùng khung hình. Độ nét hoặc cách căn có thể khác nhau.'
  const host=get('twins')
  host.replaceChildren()
  for(const item of [left,right]) {
    const side=create('div','')
    const image=create('img','')
    image.src=prints+item.code+'.jpg'
    image.alt='Bản in '+item.code+' · '+item.name
    const jump=button('Xem '+item.code,()=>{
      dialog.close()
      if(subset.some(x=>x.code===item.code))select(item.code,true)
      else reset(item.code,true)
      get('detail').focus({preventScroll:true})
    })
    const verdict=item.status==='confirmed'&&item.art==='match'?'Đã khớp':
      item.status!=='confirmed'?labels.status[item.status]:labels.art[item.art]
    const tag=create('span',verdict,verdict==='Đã khớp'?'ok':'flag')
    const blurb=create('p',item.name)
    side.append(image,jump,tag,blurb)
    host.append(side)
  }
  get('pair-position').textContent='Cặp '+(position+1)+' / '+pairs.length
  get('pair-back').disabled=position===0
  get('pair-next').disabled=position+1===pairs.length
  if(!dialog.open)dialog.showModal()
  dialog.scrollTop=0
}
get('pair-back').onclick=()=>showPair(comparing-1)
get('pair-next').onclick=()=>showPair(comparing+1)
get('pair').onclick=()=>showPair(pairs.findIndex(pair=>pair.includes(active)))
get('compare').onkeydown=e=>{
  if(e.altKey||e.ctrlKey||e.metaKey)return
  const delta=e.key==='ArrowRight'?1:e.key==='ArrowLeft'?-1:0
  if(delta&&pairs[comparing+delta]){e.preventDefault();showPair(comparing+delta)}
}
const tests=[
  ['Tất cả',()=>true],
  ['Thiếu nguồn',c=>c.status==='partial'||c.status==='unresolved'],
  ['Rà ảnh',c=>c.art==='unclear'],
  ['Chờ ảnh',c=>c.art==='pending'],
  ['Đã khớp',c=>c.art==='match'&&c.status==='confirmed'],
  ['Cùng hình',c=>linkedCodes.has(c.code)],
  ['Tạm rút',c=>c.status==='held']
]
const choices=new Map(Array.from(get('kind').options,o=>[o.value,o.text]))
const marks=new Map()
const collate=new Intl.Collator('en',{numeric:true})
cards.sort((a,b)=>Number(seals.includes(b.code))-Number(seals.includes(a.code)) || collate.compare(a.code,b.code))
for (const c of cards) c.query=fmt([c.name,c.meme,c.alias,c.code,c.code.replaceAll('-',''),c.group,c.ticket].join(' '))
let active='', subset=[], tab=0, index=0, page=0, changed=false, last=0
const count=()=>Math.ceil(subset.length/slides)
const targetLink=(url,title)=>{
  const link=create('a',title)
  link.href=url
  link.target='_blank'
  link.rel='noopener noreferrer'
  return link
}
function linked(url,i,seal) {
  const u=new URL(url)
  if(seal && u.hostname==='www.youtube.com') {
    if(u.searchParams.get('v')==='S45D56BgOxI')return String(i+1).padStart(2,'0')+'　Dancin · Tham chiếu X1'
    if(u.searchParams.get('v')==='zIGbnt-3HIg')return '01　Arisu · 00:22 · Cảnh gọi bài'
    if(u.searchParams.get('v')==='pyo1KyCpa0Y')return '02　Flex Air · 05:01 · Cảnh vũ công'
  }
  if(seal && url.includes('trending.knowyourmeme')) return '03　Know Your Meme · Gốc tích meme'
  if(seal && url.includes('204619-ricardo-milos')) return '04　Know Your Meme · Bản Flex Air'
  return String(i+1).padStart(2,'0')+'　'+u.hostname.replace(/^www\./,'')
}
function list(scroll=false) {
  const host=get('result')
  host.replaceChildren()
  get('total').textContent=subset.length+' hồ sơ'
  get('back').disabled=page===0
  get('next').disabled=page+1>=count()
  get('page').textContent=count()?'Trang '+(page+1)+' / '+count():'0 / 0'
  for (const c of subset.slice(page*slides,(page+1)*slides)) {
    const b=button('',()=>select(c.code,true))
    const saved=marks.get(c.code)
    const small=saved?'Đã ghi · '+choices.get(saved.kind):c.ticket?c.ticket+' · '+labels.art[c.art]:labels.art[c.art]
    b.append(create('span',c.code,'id'),create('strong',c.name),
      create('small',small,saved||c.art!=='match'?'flag':''))
    b.dataset.code=c.code
    b.setAttribute('aria-current',String(active===c.code))
    host.append(b)
  }
  if(scroll)host.scrollTop=0
}
function center() {
  const host=get('result'),btn=host.querySelector('[aria-current=true]')
  if(!btn)return
  const r=btn.getBoundingClientRect(),s=host.getBoundingClientRect()
  if(r.bottom>s.bottom-4||r.top<s.top+4)host.scrollTop+=r.top-s.top-.38*s.height
}
function display(c) {
  document.title=c.code+' · '+c.name+' · Meme Duel'
  const seal=seals.includes(c.code),held=c.status==='held'
  get('code').textContent=c.code+'　/　'+c.group
  get('title').textContent=c.name
  get('print').hidden=held
  get('retired').hidden=!held
  if(held) {
    get('print').removeAttribute('src')
    get('retired').firstElementChild.textContent=c.code
  } else {
    get('print').alt='Bản in '+c.code+' · '+c.name
    get('print').src=prints+c.code+'.jpg'
  }
  get('tags').replaceChildren(
    create('span',labels.status[c.status],c.status==='confirmed'?'ok':'flag'),
    create('span',labels.art[c.art],c.art==='match'?'ok':'flag'))
  const pair=pairs.find(p=>p.includes(c.code))
  get('pair').hidden=!pair
  get('pair').textContent=pair?'So ảnh với '+pair.find(code=>code!==c.code)+'   ↗':''
  get('family').hidden=!seal
  for(const b of get('seals').children)b.setAttribute('aria-current',String(b.textContent===c.code))
  get('label').textContent=c.meme||'Điểm cần kiểm tra'
  get('note').textContent=c.alias?'Tên cũ · '+c.alias+'. '+c.note:c.note
  get('request').hidden=!c.ticket
  get('ticket').textContent=c.ticket+' · '+(c.art==='pending'?'Cần ảnh gốc':'Có thể thay ảnh rõ hơn')
  get('need').textContent=c.need||''
  get('refs').replaceChildren(...c.sources.map((s,i)=>targetLink(s,linked(s,i,seal))))
  if(!c.sources.length)get('refs').append(create('p','Hồ sơ chưa có nguồn công khai để xác nhận.'))
  const source=get('origin')
  source.hidden=!c.origin||c.sources.includes(c.origin)
  if(!source.hidden){
    source.textContent='Trang ghi công ảnh · '+new URL(c.origin).hostname.replace(/^www\./,'')+' ↗'
    source.href=c.origin
  }else source.removeAttribute('href')
  get('comment').textContent=marks.has(c.code)?'Sửa góp ý đã ghi':'Góp ý cho lá này'
  get('see').hidden=held
  if(held)get('see').removeAttribute('href')
  else get('see').href='Bo-bai.html#'+c.code
}
function select(code,show=false) {
  index=subset.findIndex(c=>c.code===code)
  if(index<0)return
  active=code
  page=Math.floor(index/slides)
  if(show)document.body.classList.remove('browsing')
  get('detail').hidden=false
  get('empty').hidden=true
  get('pos').textContent=(index+1)+' / '+subset.length
  get('prev').disabled=index===0
  get('forward').disabled=index===subset.length-1
  get('reopen').textContent='Xem danh sách · '+subset.length+' hồ sơ'
  display(subset[index])
  list()
  center()
  if(show&&narrow.matches)get('detail').scrollIntoView({block:'start'})
  if(show&&narrow.matches)get('detail').focus({preventScroll:true})
  if(location.hash.slice(1)!==code){
    try{history.replaceState(null,'','#'+code)}catch{}
  }
}
function filter(prefer=active,show=false) {
  const raw=fmt(get('find').value.trim())
  const code=oldNames.get(raw)??raw.toUpperCase()
  const six=raw==='ke nhay mua'||raw==='vu cong nguoi brazil'
  const number=/^#?0*([0-9]{1,3})$/.exec(raw)
  subset=cards.filter(c=>tests[tab][1](c)&&(
    six?seals.includes(c.code):codes.has(code)?c.code===code:number?!!c.ticket&&Number(c.ticket.split('/').at(-1))===Number(number[1]):
    raw.split(/\s+/).every(term=>c.query.includes(term))))
  for(const [i,el] of Array.from(get('filters').children).entries())el.setAttribute('aria-pressed',String(i===tab))
  if(subset.length) {
    select(subset.some(c=>c.code===prefer)?prefer:subset[0].code,show)
  }else{
    active=''
    page=0
    get('detail').hidden=true
    get('empty').hidden=false
    get('reopen').textContent='Thử tìm lại'
    list()
  }
}
function browse() {
  document.body.classList.toggle('browsing',narrow.matches)
  center()
}
function reset(code='X1',show=false) {
  get('find').value=''
  tab=0
  filter(code,show)
}
function cursor(step) {
  if(subset[index+step])select(subset[index+step].code)
}
for(const [i,[name,test]] of tests.entries()){
  const b=button(name,()=>{tab=i;browse();filter()})
  b.append(create('span',String(cards.filter(test).length)))
  get('filters').append(b)
}
for(const code of seals)get('seals').append(button(code,()=>reset(code)))
get('find').oninput=()=>{browse();filter()}
get('find').onkeydown=e=>{
  if(e.key==='Enter'&&active)select(active,true)
  if(e.key==='Escape')reset()
}
get('reopen').onclick=()=>{browse();get('find').focus()}
get('back').onclick=()=>{page--;list(true)}
get('next').onclick=()=>{page++;list(true)}
get('clear').onclick=get('reset').onclick=()=>reset()
get('prev').onclick=()=>cursor(-1)
get('forward').onclick=()=>cursor(1)
document.addEventListener('keydown',e=>{
  if(document.querySelector('dialog[open]')||e.target.matches('input,textarea,select')||e.altKey||e.metaKey||e.ctrlKey)return
  if(e.key==='ArrowRight'||e.key==='ArrowLeft'){e.preventDefault();cursor(e.key==='ArrowRight'?1:-1)}
})
function route() {
  const code=location.hash.slice(1).toUpperCase()
  reset(codes.has(code)?code:'X1')
}
window.addEventListener('hashchange',route)

// Comments stay in this tab until explicitly exported. No automatic writes.
function validPage(s) {
  if(!s)return true
  try {
    const u=new URL(s)
    return s.length<=1300 && /^https:\/\//.test(s) && !/[\s<>"\\]/.test(s) && !u.username&&!u.password&&!u.port &&
      /\.[a-z]{2,}$/i.test(u.hostname)&&!/\.(local|internal|invalid|test|localhost)$/i.test(u.hostname)
  } catch {return false}
}
function error(msg){get('report').textContent=msg}
function notify(text) {
  get('message').textContent=text
  clearTimeout(last)
  last=setTimeout(()=>get('message').textContent='',4500)
}
function refresh() {
  get('n').textContent=marks.size
  get('save').disabled=!marks.size
  list()
  if(active)display(codes.get(active))
}
function edit() {
  const existing=marks.get(active)
  get('dialogTitle').textContent=active+' · '+codes.get(active).name
  get('kind').value=existing?.kind||'photo'
  get('body').value=existing?.body||''
  get('url').value=existing?.url||''
  get('remove').hidden=!existing
  get('url').setCustomValidity('')
  get('write').showModal()
}
function clearChanges() {
  refresh()
  changed=marks.size>0
  get('write').close()
}
get('comment').onclick=edit
get('url').oninput=()=>get('url').setCustomValidity('')
get('input').onsubmit=e=>{
  e.preventDefault()
  const url=get('url').value.trim(),kind=get('kind').value
  if(!validPage(url)||(kind==='source'&&!url)){
    get('url').setCustomValidity('Hãy điền liên kết https:// tới trang nguồn.')
    get('url').reportValidity()
    return
  }
  const c=codes.get(active)
  marks.set(active,{code:active,name:c.name,sha256:c.sha256,kind,body:get('body').value.trim(),url})
  clearChanges()
  notify('Đã ghi cho '+active+' · Xuất tệp ở Góp ý đã ghi')
}
get('remove').onclick=()=>{marks.delete(active);clearChanges();notify('Đã bỏ góp ý cho '+active)}
for(const el of document.querySelectorAll('dialog .x'))el.onclick=()=>el.closest('dialog').close()
function ledger() {
  const host=get('list')
  host.replaceChildren()
  if(!marks.size)host.append(create('p','Chưa có góp ý. Chọn lá và bấm Góp ý cho lá này.'))
  for(const r of marks.values()) {
    const b=button('',()=>{get('ledger').close();reset(r.code,true);edit()})
    b.append(create('span',r.code,'id'),create('strong',choices.get(r.kind)+' · '+r.name))
    host.append(b)
  }
  get('save').disabled=!marks.size
}
get('notes').onclick=()=>{
  error('')
  ledger()
  get('ledger').showModal()
}
get('save').onclick=()=>{
  const doc={format:'meme-duel-review',version:1,rows:Array.from(marks.values())}
  const a=document.createElement('a')
  a.href=URL.createObjectURL(new Blob([JSON.stringify(doc,null,2)+'\n'],{type:'application/json'}))
  a.download='Gop-y-meme.json'
  a.click()
  setTimeout(()=>URL.revokeObjectURL(a.href),30000)
  changed=false
  error('Đã yêu cầu tải '+doc.rows.length+' góp ý. Kiểm tra tệp trước khi đóng.')
}
get('read').onclick=()=>get('file').click()
get('file').onchange=async e=>{
  const f=e.target.files[0]
  if(!f)return
  e.target.value=''
  try {
    if(f.size>7000000)throw Error('Tệp lớn hơn giới hạn 7 MB.')
    const doc=JSON.parse(await f.text())
    if(!doc||doc.format!=='meme-duel-review'||doc.version!==1||!Array.isArray(doc.rows)||doc.rows.length>cards.length)
      throw Error('Cần tệp Gop-y-meme.json do trang này xuất.')
    const staged=new Map()
    for(const r of doc.rows) {
      const c=codes.get(r?.code)
      if(!c||c.name!==r.name||c.sha256!==r.sha256||staged.has(r.code)||!choices.has(r.kind)||
        typeof r.body!=='string'||r.body.length>1200||typeof r.url!=='string'||!validPage(r.url)||(r.kind==='source'&&!r.url))
        throw Error('Có dòng không hợp lệ, trùng mã hoặc khác bản in. Chưa thêm góp ý nào.')
      const {code,name,sha256,kind,body,url}=r
      staged.set(code,{code,name,sha256,kind,body,url})
    }
    let added=0
    for(const [code,r] of staged)if(!marks.has(code)){marks.set(code,r);added++}
    refresh()
    ledger()
    error('Đã đọc '+added+' dòng mới. Giữ lại '+(staged.size-added)+' ghi chú trùng mã trong thẻ này.')
  } catch (err){error(err instanceof SyntaxError?'Tệp góp ý hỏng hoặc không phải JSON.':err.message)}
}
window.addEventListener('beforeunload',e=>{
  if(changed){e.preventDefault();e.returnValue=true}
})
route()
