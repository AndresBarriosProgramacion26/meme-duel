let renderer,models,mate,stand,pinnedStand=false,playhead=0,action=0,running=false,last=0,rate=1,raf;
const buttons=[],downloads={};
const initial={yaw:-9,tilt:14,zoom:1};
const cam={...initial};
const camera=()=>renderer?.draw(mate,stand,action,Math.floor(playhead),cam);
const number=x=>String(x).padStart(2,'0');
const total=98;
function seek(value){
  playhead=clamp(value,0,total-1);
  const key=Math.floor(playhead);
  $('time').value=key;
  $('frame').value=number(key+1)+' / '+total;
  $('time').setAttribute('aria-valuetext','Khung '+(key+1)+' trên '+total);
  camera();
}
function state(playing){
  running=playing;
  $('play').dataset.run=String(playing);
  const label=playing?'Tạm dừng':playhead>=total-1?'Phát lại':'Phát';
  $('play').setAttribute('aria-label',label);$('play').title=label+' · Space';
  cancelAnimationFrame(raf);
  if(playing){last=performance.now();raf=requestAnimationFrame(next);}
}
function pause(){
  state(false);silence();
}
function next(now){
  if(!running)return;
  const to=playhead+Math.max(0,now-last)*.060*rate;
  last=now;
  if((action===1||action===2)&&playhead<30&&to>=30)sound(mate.tracks[1]);
  seek(to);
  if(to>=total-1)state(false);
  else raf=requestAnimationFrame(next);
}
function launch(index,fromStart=true){
  if(!mate)return;
  unlockAudio();pause();
  action=index;
  for(const b of document.querySelectorAll('[data-act]'))b.setAttribute('aria-pressed',String(Number(b.dataset.act)===index));
  if(fromStart||playhead>=total-1)seek(0);
  if(!playhead){
    if(index===0)sound(mate.tracks[0]);
    if(index===3)sound(stand.tracks[0]);
  }
  state(true);
}
function saveLink(id,object){
  if(downloads[id])URL.revokeObjectURL(downloads[id]);
  const link=$(id);
  link.href=downloads[id]=URL.createObjectURL(object.file);
  link.download=db[object.id].model+'.glb';
}
function choose(id,board,activate=-1){
  pause();
  const style=board-8;
  mate=models[id];stand=models[board];
  for(let i=0;i<buttons.length;i++)buttons[i].setAttribute('aria-pressed',String(i===id||i===board));
  $('name').textContent=db[id].label;
  $('set').textContent=db[board].note;
  $('pair').textContent=db[board].label;
  $('note').textContent=db[id].note;
  $('match').disabled=id===style+4;
  $('match').textContent=id===style+4?'Đang dùng trọn bộ':'Dùng trọn bộ · '+db[style+4].label;
  document.documentElement.style.setProperty('--hue',accent[id]);
  saveLink('petfile',mate);saveLink('basefile',stand);
  canvas.setAttribute('aria-label',db[id].label+' trên '+db[board].label+'. Kéo để xoay. Bấm để chào.');
  if(activate>=0)launch(activate);
  else seek(0);
}
function pressItem(i){
  if(!models)return;
  unlockAudio();
  if(i<8)choose(i,i>=4&&!pinnedStand?i+4:stand.id,0);
  else{pinnedStand=true;choose(mate.id,i,3);}
}
function view(yaw,tilt,zoom){
  cam.yaw=yaw;cam.tilt=clamp(tilt,-9,78);cam.zoom=clamp(zoom,.68,2.3);
  $('angle').setAttribute('aria-pressed',String(cam.tilt>=47));
  $('hint').hidden=cam.zoom>1.08;
  camera();
}
function reset(){view(initial.yaw,initial.tilt,initial.zoom);}
function resize(){if(mate)camera();}
function buildPick(id){
  const item=db[id],b=document.createElement('button'),img=document.createElement('img');
  b.className='pick';
  b.style.setProperty('--color',accent[id<8?id:id-4]);
  b.title=item.label;b.type='button';
  img.alt='';img.draggable=false;
  const name=document.createElement('span');
  if(id<8)name.textContent=item.label;
  else{
    name.textContent=item.note;
    const subtitle=document.createElement('small');subtitle.textContent=item.label;name.append(subtitle);
  }
  b.append(img,name);
  b.onclick=()=>pressItem(id);
  $(id<8?'mates':'stands').append(b);
  buttons.push(b);
}
function portrait(object){
  const pet=object.id<8;
  renderer.draw(pet?object:null,pet?null:object,0,pet?16:0,
    {yaw:pet?-9:11,tilt:pet?12:35,zoom:pet?1.37:1.15},true);
  buttons[object.id].querySelector('img').src=canvas.toDataURL('image/webp',.93);
}
const down=new Map();
let drag;
const distance=()=>{
  const [a,b]=Array.from(down.values());
  return Math.max(1,Math.hypot(a.x-b.x,a.y-b.y));
};
function startDrag(p){
  drag={x:p.x,y:p.y,...cam,move:down.size>1,gap:down.size>1?distance():0};
}
canvas.addEventListener('pointerdown',e=>{
  if(!mate||e.button!==0)return;
  const pos={x:e.clientX,y:e.clientY};
  down.set(e.pointerId,pos);
  canvas.setPointerCapture(e.pointerId);startDrag(pos);
});
canvas.addEventListener('pointermove',e=>{
  if(!drag||!down.has(e.pointerId))return;
  down.set(e.pointerId,{x:e.clientX,y:e.clientY});
  if(down.size>1){
    view(cam.yaw,cam.tilt,drag.zoom*distance()/drag.gap);return;
  }
  const dx=e.clientX-drag.x,dy=e.clientY-drag.y;
  if(!drag.move&&Math.hypot(dx,dy)<5)return;
  drag.move=true;
  view(drag.yaw-dx*.45,drag.tilt-dy*.33,cam.zoom);
});
function release(e){
  if(!down.delete(e.pointerId))return;
  if(down.size===0){
    if(e.type==='pointerup'&&drag&&!drag.move){
      const r=canvas.getBoundingClientRect();
      const x=(e.clientX-r.left)/r.width,y=(e.clientY-r.top)/r.height;
      if(renderer&&x>=0&&x<1&&y>=0&&y<1){
        const picked=renderer.draw(mate,stand,action,Math.floor(playhead),cam,false,{x,y});
        if(picked>=0)launch(picked);
      }
    }
    drag=null;
  }else{
    startDrag(down.values().next().value);
    drag.move=true;
  }
}
for(const type of ['pointercancel','pointerup','lostpointercapture'])canvas.addEventListener(type,release);
canvas.addEventListener('wheel',e=>{
  e.preventDefault();view(cam.yaw,cam.tilt,cam.zoom*Math.exp(-e.deltaY*.001));
},{passive:false});
canvas.addEventListener('dblclick',reset);
$('angle').onclick=()=>cam.tilt>=47?reset():view(0,60,1);
$('minus').onclick=()=>view(cam.yaw,cam.tilt,cam.zoom/1.16);
$('plus').onclick=()=>view(cam.yaw,cam.tilt,cam.zoom*1.16);
$('reset').onclick=reset;
$('match').onclick=()=>{if(stand){pinnedStand=false;choose(stand.id-4,stand.id,0);}};
$('sound').onclick=()=>{
  const on=$('sound').getAttribute('aria-pressed')==='false';
  $('sound').setAttribute('aria-pressed',String(on));
  $('sound').querySelector('span').textContent=on?'Đang bật tiếng':'Đã tắt tiếng';
  if(on){unlockAudio();if(mate)sound(mate.tracks[0]);}else silence();
};
$('time').oninput=e=>{if(mate){pause();seek(Number(e.currentTarget.value));}};
$('play').onclick=()=>running?pause():launch(action,false);
$('speed').onclick=()=>{
  rate=rate===1?.5:rate===.5?.25:1;
  $('speed').textContent=String(rate).replace('.',',')+'×';
};
for(const b of document.querySelectorAll('[data-act]'))b.onclick=()=>launch(Number(b.dataset.act));
document.addEventListener('keydown',e=>{
  if(!mate||e.altKey||e.ctrlKey||e.metaKey||e.target.closest('button,a,input'))return;
  if(e.key===' ')$('play').click();
  else if(e.key==='ArrowRight'||e.key==='ArrowLeft'){
    pause();seek(Math.floor(playhead)+(e.key==='ArrowRight'?1:-1));
  }else if(e.key==='Home')reset();
  else if(/^[1-8]$/.test(e.key))pressItem(Number(e.key)-1);
  else return;
  e.preventDefault();
});
document.addEventListener('visibilitychange',()=>{if(document.hidden)pause();});
new ResizeObserver(resize).observe($('scene'));
canvas.addEventListener('webglcontextlost',e=>{
  e.preventDefault();pause();renderer=null;
  $('status').textContent='Đang kết nối lại bộ dựng hình…';$('status').hidden=false;
});
canvas.addEventListener('webglcontextrestored',()=>{
  renderer=makeRenderer();$('status').hidden=true;resize();
});
function openSelection(){
  if(!models)return;
  const [id,base]=location.hash.slice(1).split('/');
  const which=db.findIndex(d=>d.model===id),board=db.findIndex(d=>d.model===base);
  const i=which>=0&&which<8?which:5;
  pinnedStand=board>=8;
  choose(i,pinnedStand?board:i>=4?i+4:8);
  if(!matchMedia('(prefers-reduced-motion: reduce)').matches)state(true);
}
window.addEventListener('hashchange',openSelection);
async function openRoom(){
  renderer=makeRenderer();
  db.forEach((entry,i)=>buildPick(i));
  models=await Promise.all(db.map((entry,id)=>asset(id)));
  for(const model of models)portrait(model);
  $('status').hidden=true;
  openSelection();
}
openRoom().catch(err=>{
  console.error(err);
  $('status').hidden=false;
  $('status').textContent='Chưa mở được mô hình. Hãy dùng Chrome hoặc Edge có WebGL 2.';
});
