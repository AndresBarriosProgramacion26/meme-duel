'use strict';
// Only the standalone GLBs created by mda-to-glb.mjs are read here.
// They have one root and a flat list of joints sampled on the same timeline.
const $=s=>document.getElementById(s);
const origin=JSON.parse($('data').textContent);
$('data').remove();
const themes=[
  ['Toàn cầu','#54ffd0',[20,0,1,2,3,8]],
  ['Phố đèn lồng','#ffb256',[21,4,5,6,7,9]],
  ['Vịnh san hô','#56ecff',[22,10,11,12,13,18]],
  ['Trạm quỹ đạo','#d3a7ff',[23,14,15,16,17,19]]
];
const rad=Math.PI/180;
const clamp=(v,a,b)=>Math.min(b,Math.max(a,v));
const num=n=>String(n).padStart(2,'0');
const canvas=document.querySelector('canvas');
const gl=canvas.getContext('webgl2',{alpha:true,antialias:true,powerPreference:'low-power'});
const audioOn=()=>$('sound').getAttribute('aria-pressed')==='true';
let audio,source,clip;
function silence(){if(source){source.stop();source=null;}}
function playSound(){
  if(!audioOn()||!window.AudioContext||!clip)return;
  silence();
  audio??=new AudioContext();
  if(audio.state==='suspended')audio.resume().catch(()=>{});
  const samples=clip.samples;
  const buffer=audio.createBuffer(2,samples.length/2,clip.rate);
  for(let k=0;k<2;k++){
    const a=buffer.getChannelData(k);
    for(let i=0;i<a.length;i++)a[i]=samples[i*2+k]/32768;
  }
  source=audio.createBufferSource();source.buffer=buffer;
  source.connect(audio.destination);source.start();
}
async function loadClip(meta){
  const bytes=Uint8Array.from(atob(meta.payload),x=>x.charCodeAt(0));
  const data=await new Response(new Blob([bytes]).stream().pipeThrough(new DecompressionStream('gzip'))).arrayBuffer();
  const head=new DataView(data);
  const length=head.getUint32(8,true),jsonSize=head.getUint32(12,true);
  const doc=JSON.parse(new TextDecoder().decode(new Uint8Array(data,20,jsonSize)));
  const bin=new Uint8Array(data,28+jsonSize,length-28-jsonSize);
  const view=i=>doc.bufferViews[doc.accessors[i].bufferView];
  const read=i=>new Float32Array(bin.buffer,bin.byteOffset+view(i).byteOffset,view(i).byteLength/4);
  const {sampleRate:fps,samples:steps}=doc.nodes[0].extras;
  const anim=doc.animations[0];
  for(const {sampler,target:{node,path}} of anim.channels)doc.nodes[node][path]=read(anim.samplers[sampler].output);
  const parts=doc.nodes.slice(1).map(node=>{
    const primitives=doc.meshes[node.mesh].primitives.map(({attributes,material,indices})=>{
      const paint=doc.materials[material];
      const glow=paint.extras.seatTrim?1:paint.emissiveFactor?.length ? .47 : 0;
      return {pos:view(attributes.POSITION).byteOffset,normal:view(attributes.NORMAL).byteOffset,
        colors:[...paint.extras.sourceRGB.split(',').map(v=>Number(v)/255),glow],
        start:view(indices).byteOffset,indices:doc.accessors[indices],vertices:read(attributes.POSITION)};
    });
    return {node,primitives};
  });
  // Use one stable focal point across a whole tap, including lifts above the base.
  let hi=0,lo=0,radius=0,extent=0;
  for(let k=0;k<steps;k+=3)for(const part of parts){
    const m=matrix(part.node,k);
    for(const {vertices:v} of part.primitives){
      for(let i=0;i<v.length;i+=3){
        const x=v[i],y=v[i+1],z=v[i+2];
        const a=m[0]*x+m[4]*y+m[8]*z+m[12];
        const b=m[1]*x+m[5]*y+m[9]*z+m[13];
        const c=m[2]*x+m[6]*y+m[10]*z+m[14];
        hi=Math.max(hi,b);lo=Math.min(lo,b);
        radius=Math.max(radius,a*a+c*c);
        if(!k)extent=Math.max(extent,Math.abs(a),Math.abs(c));
      }
    }
  }
  const center=(hi+lo)*.5;
  const scale=1/Math.max(Math.sqrt(radius),extent*1.11,(hi-lo)*.65);
  const compressedHeight=scale*(hi-lo);
  return {parts,bin,scale,center,base:lo,steps,fps,compressedHeight,rate:meta.rate,
    samples:new Int16Array(data,length),file:new Blob([data.slice(0,length)],{type:'model/gltf-binary'})};
}
function matrix({translation:p,scale:s,rotation:q},frame){
  const r=q.length>4?frame*4:0,t=p.length>3?frame*3:0,k=s.length>3?frame*3:0;
  const x=q[r],y=q[r+1],z=q[r+2],w=q[r+3],a=s[k],b=s[k+1],c=s[k+2];
  return [(1-2*y*y-2*z*z)*a,(2*x*y+2*z*w)*a,(2*x*z-2*y*w)*a,0,
    (2*x*y-2*z*w)*b,(1-2*x*x-2*z*z)*b,(2*z*y+2*x*w)*b,0,
    (2*x*z+2*y*w)*c,(2*y*z-2*x*w)*c,(1-2*x*x-2*y*y)*c,0,
    p[t],p[t+1],p[t+2],1];
}

// The frame and the base are built from vertices, including the bevel and
// lower ring. The same off-screen depth map shades the model and the base.
function makeRenderer(){
  if(!gl)throw new Error('WebGL 2 chưa được bật');
  const shader=(type,src)=>{
    const s=gl.createShader(type);gl.shaderSource(s,src);gl.compileShader(s);
    if(!gl.getShaderParameter(s,gl.COMPILE_STATUS))throw Error(gl.getShaderInfoLog(s));
    return s;
  };
  const program=gl.createProgram();
  gl.attachShader(program,shader(gl.VERTEX_SHADER,`#version 300 es
    precision highp float;
    layout(location=0) in vec3 pos;
    layout(location=1) in vec3 normal;
    uniform mat4 pose;
    uniform vec3 focus;
    uniform mat3 view,light;
    uniform vec2 zoom;
    uniform bool shadow,base;
    out vec3 n,sun,point;
    void main(){
      if(base){point=pos+vec3(0.,focus.z,0.);n=normal;}
      else {
        point=((pose*vec4(pos,1.)).xyz-vec3(0.,focus.y,0.))*focus.x;
        n=normalize(transpose(inverse(mat3(pose)))*normal);
      }
      sun=light*point*.49;
      vec3 p=view*point;
      gl_Position=shadow?vec4(sun.xy,-sun.z,1.):vec4(p.xy*zoom,-p.z*.34,1.-p.z*.135);
    }`));
  gl.attachShader(program,shader(gl.FRAGMENT_SHADER,`#version 300 es
    precision highp float;
    precision highp sampler2DShadow;
    uniform vec4 paint;
    uniform vec3 accent,eye,ray;
    uniform float hit;
    uniform sampler2DShadow depths;
    uniform bool shadow,base;
    in vec3 n,sun,point;
    out vec4 color;
    float shade(float slope){
      vec3 uv=vec3(sun.xy,-sun.z)*.5+.5;
      uv.z-=.00036+.00125*(1.-slope);
      float lit=0.;
      for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)
        lit+=texture(depths,uv+vec3(vec2(x,y)*(1./1024.),0.));
      return 1.-lit/9.;
    }
    void main(){
      if(shadow){color=vec4(0.);return;}
      vec3 N=normalize(n);
      vec3 V=normalize(eye-point*.135);
      float facing=max(0.,dot(N,ray));
      float block=shade(facing);
      if(base){
        float r=length(point.xz);
        float energy=.68+hit*.31;
        vec3 c=N.y>.96 ? mix(vec3(.067,.104,.21),vec3(.14,.187,.337),smoothstep(.34,.94,r)) :
            vec3(.065,.10,.19)*(.55+facing*.9);
        if(N.y>.96){
          c+=accent*.19*smoothstep(.76,1.07,r);
          float ring=1.-smoothstep(.002,.008,abs(r-.926));
          if(r>.88&&r<.91)ring+=smoothstep(.90,.99,cos(atan(point.z,point.x)*60.))*.55;
          c=mix(c,accent,ring*energy);
        }else if(abs(N.y)>.01)c=mix(c,accent,.24+.62*facing);
        color=vec4(c*(1.-.57*block),1.);return;
      }
      float edge=1.-clamp(dot(V,N),0.,1.);
      float fill=max(0.,dot(N,vec3(.57,.32,-.75)));
      float h=max(0.,dot(N,normalize(ray+V)));
      float spec=(pow(h,38.)*.27+pow(h,8.)*.062)*(1.-block*.92);
      vec3 rgb=paint.a>.99?accent:paint.rgb;
      vec3 c=rgb*(.39+.77*facing+.21*fill)*(1.-vec3(.54,.49,.40)*block);
      c+=vec3(1.,.96,.9)*spec+vec3(.013,.035,.069)*fill*fill*fill;
      c=mix(c,rgb*1.1+spec*.35,paint.a*.83);
      float rim=edge*edge*edge;
      c+=vec3(.042,.086,.16)*rim;
      c+=hit*((rim*.56+.02+.14*paint.a)*mix(accent,vec3(1.,.96,.6),.42)+rgb*(.25+.22*paint.a));
      color=vec4(c,1.);
    }`));
  gl.linkProgram(program);
  if(!gl.getProgramParameter(program,gl.LINK_STATUS))throw Error(gl.getProgramInfoLog(program));
  gl.useProgram(program);
  const u={};
  for(const name of ['view','light','focus','pose','zoom','depths','base','shadow','paint','eye','ray','hit','accent'])
    u[name]=gl.getUniformLocation(program,name);
  const lightMap=gl.createTexture();
  gl.bindTexture(gl.TEXTURE_2D,lightMap);
  gl.texStorage2D(gl.TEXTURE_2D,1,gl.DEPTH_COMPONENT24,1024,1024);
  for(const [key,value] of [[gl.TEXTURE_COMPARE_MODE,gl.COMPARE_REF_TO_TEXTURE],[gl.TEXTURE_COMPARE_FUNC,gl.LEQUAL],
    [gl.TEXTURE_MAG_FILTER,gl.LINEAR],[gl.TEXTURE_MIN_FILTER,gl.LINEAR],[gl.TEXTURE_WRAP_S,gl.CLAMP_TO_EDGE],[gl.TEXTURE_WRAP_T,gl.CLAMP_TO_EDGE]])
    gl.texParameteri(gl.TEXTURE_2D,key,value);
  const target=gl.createFramebuffer();
  gl.bindFramebuffer(gl.FRAMEBUFFER,target);
  gl.framebufferTexture2D(gl.FRAMEBUFFER,gl.DEPTH_ATTACHMENT,gl.TEXTURE_2D,lightMap,0);
  gl.drawBuffers([gl.NONE]);gl.readBuffer(gl.NONE);
  if(gl.checkFramebufferStatus(gl.FRAMEBUFFER)!==gl.FRAMEBUFFER_COMPLETE)throw Error('Không tạo được bóng đổ');
  gl.bindFramebuffer(gl.FRAMEBUFFER,null);
  gl.enable(gl.DEPTH_TEST);gl.depthFunc(gl.LEQUAL);
  gl.enableVertexAttribArray(0);gl.enableVertexAttribArray(1);
  const mat=(az,el)=>{
    const s=Math.sin(az*rad),c=Math.cos(az*rad),h=Math.sin(el*rad),a=Math.cos(el*rad);
    return [c,-s*h,s*a,0,a,h,-s,-c*h,c*a];
  };
  const facing=m=>[m[2],m[5],m[8]];
  const light=mat(-46,55);
  gl.uniformMatrix3fv(u.light,false,light);gl.uniform3fv(u.ray,facing(light));
  const body=gl.createBuffer(),indices=gl.createBuffer(),plinth=gl.createBuffer();
  const vertices=[];
  for(const [ra,ya,rb,yb] of [[0,-.01,.96,-.01],[.96,-.01,1,-.055],[1,-.055,1,-.117],[1,-.117,.958,-.137]]){
    const a=Math.atan2(ya-yb,rb-ra);
    for(let j=0;j<96;j++){
      const put=(i,r,y)=>{
        const angle=Math.PI*i/48,c=Math.cos(angle),s=Math.sin(angle);
        vertices.push(c*r,y,s*r,Math.sin(a)*c,Math.cos(a),Math.sin(a)*s);
      };
      put(j,ra,ya);put(j,rb,yb);put(j+1,rb,yb);
      put(j,ra,ya);put(j+1,rb,yb);put(j+1,ra,ya);
    }
  }
  gl.bindBuffer(gl.ARRAY_BUFFER,plinth);
  gl.bufferData(gl.ARRAY_BUFFER,new Float32Array(vertices),gl.STATIC_DRAW);
  function set(item,accent){
    gl.bindBuffer(gl.ARRAY_BUFFER,body);
    gl.bufferData(gl.ARRAY_BUFFER,item.bin,gl.STATIC_DRAW);
    gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER,indices);
    gl.bufferData(gl.ELEMENT_ARRAY_BUFFER,item.bin,gl.STATIC_DRAW);
    gl.uniform3fv(u.accent,accent.slice(1).match(/../g).map(x=>parseInt(x,16)/255));
    gl.uniform3f(u.focus,item.scale,item.center,(item.base-item.center)*item.scale);
  }
  function draw(frame,cam,flash){
    const {clientWidth:w,clientHeight:h}=canvas;
    if(w<1||h<1)return;
    const dpr=Math.min(window.devicePixelRatio||1,2,1920/Math.max(w,h));
    const width=Math.floor(w*dpr),height=Math.floor(h*dpr);
    if(canvas.width!==width||canvas.height!==height){canvas.width=width;canvas.height=height;}
    const view=mat(cam.yaw,cam.tilt);
    gl.uniformMatrix3fv(u.view,false,view);
    gl.uniform3fv(u.eye,facing(view));
    const v=clip.compressedHeight*.5;
    const fit=Math.cos(cam.tilt*rad)*(v+.13)+Math.sin(cam.tilt*rad);
    const edge=h<410?.65:.746;
    const zoom=cam.zoom*Math.min(edge/fit,.88*w/h);
    gl.uniform2f(u.zoom,zoom*h/w,zoom);gl.uniform1f(u.hit,flash);
    for(const shadow of [true,false]){
      gl.bindTexture(gl.TEXTURE_2D,shadow?null:lightMap);
      gl.bindFramebuffer(gl.FRAMEBUFFER,shadow?target:null);
      gl.viewport(0,0,shadow?1024:width,shadow?1024:height);
      gl.clear(gl.COLOR_BUFFER_BIT|gl.DEPTH_BUFFER_BIT);
      gl.uniform1i(u.shadow,shadow?1:0);
      if(!shadow){
        gl.uniform1i(u.base,1);
        gl.bindBuffer(gl.ARRAY_BUFFER,plinth);
        gl.vertexAttribPointer(0,3,gl.FLOAT,false,24,0);gl.vertexAttribPointer(1,3,gl.FLOAT,false,24,12);
        gl.drawArrays(gl.TRIANGLES,0,vertices.length/6);
      }
      gl.uniform1i(u.base,0);gl.bindBuffer(gl.ARRAY_BUFFER,body);
      for(const {node,primitives} of clip.parts){
        gl.uniformMatrix4fv(u.pose,false,matrix(node,frame));
        for(const item of primitives){
          gl.uniform4fv(u.paint,item.colors);
          gl.vertexAttribPointer(0,3,gl.FLOAT,false,12,item.pos);
          gl.vertexAttribPointer(1,3,gl.FLOAT,false,12,item.normal);
          gl.drawElements(gl.TRIANGLES,item.indices.count,item.indices.componentType,item.start);
        }
      }
    }
  }
  return {set,draw};
}

let renderer,active=-1,request=0,drag,action,frame=0,download;
const cam={};
const redraw=()=>{if(clip&&renderer)renderer.draw(frame,cam,action?Math.max(0,1-frame/clip.fps*1.65):0);};
function reset(yaw=21,tilt=31){
  Object.assign(cam,{yaw,tilt,zoom:1});
  redraw();
}
function seek(v){
  frame=clamp(Math.round(v),0,clip.steps-1);
  $('scrub').value=frame;
  $('frame').textContent=num(frame)+' / '+(clip.steps-1);
  redraw();
}
function stop(){
  if(action)cancelAnimationFrame(action);
  action=undefined;
  silence();
}
function play(){
  if(!clip||!renderer)return;
  stop();playSound();
  const start=performance.now();
  function tick(t){
    const k=Math.max(0,Math.round((t-start)*clip.fps/1000));
    action=k<clip.steps-1?requestAnimationFrame(tick):undefined;
    seek(k);
  }
  tick(start);
}
function button(text,callback){
  const b=document.createElement('button');
  b.type='button';b.textContent=text;b.onclick=callback;return b;
}
themes.forEach(([title,tint,ids])=>{
  const b=button(title,()=>choose(ids[0]));b.style.setProperty('--theme',tint);
  $('themes').appendChild(b);
});
function fail(e){
  $('message').hidden=false;
  $('message').textContent='Chưa mở được mô hình. Hãy dùng Chrome hoặc Edge có WebGL 2. Bạn vẫn có thể xem video trong thư mục bản thử.';
  console.error(e);
}
async function choose(id){
  stop();
  const serial=++request;
  const meta=origin[id];
  const group=themes.findIndex(t=>t[2].includes(id));
  const [title,tint,ids]=themes[group];
  document.documentElement.style.setProperty('--accent',tint);
  document.title=meta.label+' · '+title+' · Meme Duel';
  $('title').textContent=meta.label;
  $('theme').textContent=title;
  $('number').textContent=num(ids.indexOf(id)+1)+' / 06';
  const tabs=$('themes').children;
  for(let i=0;i<tabs.length;i++)tabs[i].setAttribute('aria-pressed',String(i===group));
  if($('list').dataset.category!==title){
    $('list').dataset.category=title;
    $('list').replaceChildren(...ids.map(k=>button(origin[k].label,()=>choose(k))));
  }
  Array.from($('list').children).forEach((b,i)=>b.setAttribute('aria-pressed',String(ids[i]===id)));
  $('save').removeAttribute('href');
  $('message').hidden=false;
  $('message').textContent='Đang mở mô hình…';
  active=id;clip=undefined;
  if(download)URL.revokeObjectURL(download);
  try{
    const item=await loadClip(meta);
    if(request!==serial)return;
    download=URL.createObjectURL(item.file);
    $('save').href=download;
    $('save').download=meta.model+'.glb';
    if(!renderer)renderer=makeRenderer();
    renderer.set(item,tint);clip=item;
    $('scrub').max=clip.steps-1;
    $('message').hidden=true;
    reset();seek(0);
    const url='#'+meta.model;
    if(location.hash!==url)history.replaceState(null,'',url);
  }catch(e){fail(e);}
}
const ordinal=themes.flatMap(o=>o[2]);
function step(d){choose(ordinal[(ordinal.indexOf(active)+ordinal.length+d)%ordinal.length]);}
function hashChoice(){choose(origin.find(m=>m.model===location.hash.slice(1))?.id??21);}
$('prev').onclick=()=>step(-1);
$('next').onclick=()=>step(1);
$('sound').onclick=()=>{
  $('sound').setAttribute('aria-pressed',String(!audioOn()));
  if(!audioOn())silence();else playSound();
};
$('play').onclick=play;
$('home').onclick=()=>reset();
$('back').onclick=()=>reset(179,23);
$('low').onclick=()=>reset(-40,14);
$('scrub').oninput=e=>{if(clip){stop();seek(+e.target.value);}};
const contacts=new Map();
let pinch;
const spacing=()=>{
  const [a,b]=contacts.values();
  return Math.max(1,Math.hypot(a.x-b.x,a.y-b.y));
};
canvas.addEventListener('pointerdown',e=>{
  if(e.button!==0||contacts.size>=2)return;
  contacts.set(e.pointerId,{x:e.clientX,y:e.clientY});
  if(contacts.size===2){
    canvas.setPointerCapture(e.pointerId);
    pinch={distance:spacing(),zoom:cam.zoom};drag=null;return;
  }
  canvas.setPointerCapture(e.pointerId);
  drag={x:e.clientX,y:e.clientY,moved:false,cam:{...cam},id:e.pointerId};
});
canvas.addEventListener('pointermove',e=>{
  if(!contacts.has(e.pointerId))return;
  contacts.set(e.pointerId,{x:e.clientX,y:e.clientY});
  if(pinch){
    cam.zoom=clamp(pinch.zoom*spacing()/pinch.distance,.55,2.1);redraw();return;
  }
  if(!drag||e.pointerId!==drag.id)return;
  const dx=e.clientX-drag.x,dy=e.clientY-drag.y;
  if(!drag.moved&&dx*dx+dy*dy<25)return;
  drag.moved=true;
  cam.yaw=drag.cam.yaw-dx*.47;
  cam.tilt=clamp(drag.cam.tilt+dy*.28,6,85);redraw();
});
canvas.addEventListener('pointerup',e=>{
  contacts.delete(e.pointerId);
  pinch=undefined;
  if(drag?.id!==e.pointerId)return;
  if(!drag.moved&&Math.hypot(e.clientX-drag.x,e.clientY-drag.y)<5)play();
  drag=undefined;
});
canvas.onpointercancel=canvas.onlostpointercapture=e=>{
  if(contacts.delete(e.pointerId)){drag=undefined;pinch=undefined;}
};
canvas.addEventListener('wheel',e=>{
  if(e.ctrlKey||e.metaKey)return;
  e.preventDefault();
  cam.zoom=clamp(cam.zoom*Math.exp(-e.deltaY*.0011),.55,2.1);redraw();
},{passive:false});
canvas.addEventListener('keydown',e=>{
  switch(e.key){
    case 'Home':reset();break;
    case 'ArrowLeft':cam.yaw-=12;break;
    case 'ArrowRight':cam.yaw+=12;break;
    case 'ArrowUp':cam.tilt=clamp(cam.tilt+9,6,85);break;
    case 'ArrowDown':cam.tilt=clamp(cam.tilt-9,6,85);break;
    case ' ':case 'Enter':play();break;
    default:return;
  }
  e.preventDefault();redraw();
});
canvas.addEventListener('webglcontextlost',e=>{e.preventDefault();stop();renderer=null;});
canvas.addEventListener('webglcontextrestored',()=>choose(active));
document.addEventListener('visibilitychange',()=>{if(document.hidden)stop();else redraw();});
new ResizeObserver(redraw).observe(canvas);
window.addEventListener('hashchange',hashChoice);
if(matchMedia('(pointer:coarse)').matches)
  document.querySelector('.caption').lastChild.textContent='Kéo để xoay · Chụm hai ngón để thu nhỏ';
hashChoice();
