// The same rings, camera distance and optical centring as the game in CardStage.cs.
const height=1062/660, focal=2.36;
function stockMesh() {
  const vertices=[],faces=[],steps=10,loop=4*(steps+1),r=.052;
  const rings=[[.0018,0,1],[.0018,0,1],[.00038,.077,.63],[0,.184,0],[0,.816,0],[.00038,.923,-.63],[.0018,1,-1]];
  rings.forEach(([inset,d,nz],j)=>{
    const lat=Math.sqrt(Math.max(0,1-nz*nz));
    for(let c=0;c<4;c++)for(let k=0;k<=steps;k++){
      const a=(c+k/steps)*Math.PI*.5, u=Math.cos(a), v=Math.sin(a);
      const x=(c===0||c===3?1:-1)*(.5-r)+u*(r-inset);
      const y=(c<2?1:-1)*(height*.5-r)+v*(r-inset);
      vertices.push(x,y,-d*.0105,u*lat,v*lat,nz,x+.5,y/height+.5,j?1:0,d);
    }
  });
  for(let k=1;k<loop-1;k++)faces.push(0,k,k+1,6*loop,6*loop+k+1,6*loop+k);
  for(let row=1;row<6;row++)for(let i=0;i<loop;i++){
    const a=row*loop+i, b=row*loop+(i+1)%loop;
    faces.push(a,a+loop,b,b,a+loop,b+loop);
  }
  return {vertices:new Float32Array(vertices),faces:new Uint16Array(faces)};
}
function camera(x,y) {
  const rad=Math.PI/180, a=42*x*rad,b=-30*y*rad,c=-1.25*x*rad;
  const rotate=(u,v,w)=>{
    const d=u*Math.cos(c)-v*Math.sin(c),e=u*Math.sin(c)+v*Math.cos(c);
    const f=e*Math.cos(b)-w*Math.sin(b),g=e*Math.sin(b)+w*Math.cos(b);
    return [d*Math.cos(a)+g*Math.sin(a),f,g*Math.cos(a)-d*Math.sin(a)];
  };
  const xs=[],ys=[];
  for(const u of [-.5,.5])for(const v of [-.5,.5]){
    const [s,t,w]=rotate(u,v*height,0);
    xs.push(s*focal/(focal-w));ys.push(t*focal/(focal-w));
  }
  const lowX=Math.min(...xs),highX=Math.max(...xs),lowY=Math.min(...ys),highY=Math.max(...ys);
  return {turn:[...rotate(1,0,0),...rotate(0,1,0),...rotate(0,0,1)],
    center:[(highX+lowX)/2,(highY+lowY)/2], zoom:1/Math.max(1,(highX-lowX)/1.074,(highY-lowY)/(height*1.012))};
}
const vertex=`#version 300 es
precision highp float;
layout(location=0) in vec3 point;
layout(location=1) in vec3 normal;
layout(location=2) in vec2 coords;
layout(location=3) in vec2 tags;
uniform mat3 turn;
uniform vec4 lens;
uniform vec2 extent;
out vec2 uv;
out vec2 wall;
out vec3 N;
out vec3 eye;
void main(){
 vec3 p=turn*point;
 float w=2.36-p.z;
 vec2 projected=(p.xy*2.36-lens.xy*w)*lens.z;
 gl_Position=vec4(projected*extent,-p.z,w);
 uv=coords;
 wall=tags;
 N=turn*normal;
 eye=vec3(-p.xy,w);
}`;
const fragment=`#version 300 es
precision highp float;
precision highp sampler2D;
uniform sampler2D faceTex;
uniform vec4 viewData;
in vec2 uv;
in vec2 wall;
in vec3 N;
in vec3 eye;
out vec4 result;
float saturate(float x){return clamp(x,0.,1.);}
vec3 saturate(vec3 x){return clamp(x,0.,1.);}
vec4 sampleLod(sampler2D src,vec4 tap){return textureLod(src,tap.xy,tap.w);}
vec3 LinearToGammaSpace(vec3 p){return mix(p*12.92,1.055*pow(max(p,vec3(0.)),vec3(1./2.4))-.055,step(vec3(.0031308),p));}
vec3 GammaToLinearSpace(vec3 p){return mix(p/12.92,pow(max((p+.055)/1.055,vec3(0.)),vec3(2.4)),step(vec3(.04045),p));}
${inkShader}
void main(){
 vec3 lamp=normalize(vec3(-.47,.76,1.16)),direction=normalize(eye),n=normalize(N);
 float spec=pow(saturate(dot(n,normalize(lamp+direction))),36.);
 float grade=viewData.x;
 if(wall.x>.5){
   float t=wall.y;
   vec3 core=mix(vec3(.09,.11,.19),vec3(.81,.77,.68),smoothstep(.19,.27,t)*(1.-smoothstep(.76,.88,t)));
   if(grade>1.5&&t<.22)core=grade>2.5?vec3(.97,.71,.22):vec3(.51,.78,.98);
   result=vec4(saturate(core*(.46+.54*saturate(dot(n,lamp)))+spec*.47),1.);
   return;
 }
 vec3 colour=texture(faceTex,uv).rgb;
 float d=MDDistance(uv);
 if(grade>1.5){
   vec4 border=MDTrim(uv,d,grade-1.);
   colour=mix(colour,border.rgb,border.a);
 }
 if(grade>.5){
   vec4 optics=viewData;
   optics.yz+=direction.xy*.19;
   vec4 cover=MDSurface(uv,d,optics,1.,colour);
   colour=mix(colour,cover.rgb,cover.a);
 }
 colour*=1.+saturate(length(viewData.yz))*((dot(n,lamp)-.78)*.143+dot(direction.xy,n.xy)*.19);
 colour+=MDScreen(vec3(.36,.29,.18))*(1.-smoothstep(.0001,.0058,d))*spec;
 result=vec4(LinearToGammaSpace(saturate(colour)),1.);
}`;
function renderer(canvas,prints,masks){
  const gl=canvas.getContext('webgl2',{antialias:true,alpha:true,premultipliedAlpha:false,powerPreference:'low-power'});
  if(!gl)throw Error('WebGL 2');
  function compile(kind,code){
    const shader=gl.createShader(kind);gl.shaderSource(shader,code);gl.compileShader(shader);
    if(!gl.getShaderParameter(shader,gl.COMPILE_STATUS))throw Error(gl.getShaderInfoLog(shader));
    return shader;
  }
  const program=gl.createProgram();
  for(const [kind,code] of [[gl.VERTEX_SHADER,vertex],[gl.FRAGMENT_SHADER,fragment]]){
    const shader=compile(kind,code);
    gl.attachShader(program,shader);gl.deleteShader(shader);
  }
  gl.linkProgram(program);
  if(!gl.getProgramParameter(program,gl.LINK_STATUS))throw Error(gl.getProgramInfoLog(program));
  gl.useProgram(program);
  const keys=['turn','extent','lens','faceTex','_Subject','_HasSubject','_Relief','viewData'];
  const loc=Object.fromEntries(keys.map(k=>[k,gl.getUniformLocation(program,k)]));
  const model=stockMesh();
  for(const [target,values] of [[gl.ARRAY_BUFFER,model.vertices],[gl.ELEMENT_ARRAY_BUFFER,model.faces]]){
    gl.bindBuffer(target,gl.createBuffer());gl.bufferData(target,values,gl.STATIC_DRAW);
  }
  for(const [attr,len,offset] of [[0,3,0],[1,3,3],[2,2,6],[3,2,8]]){
    gl.vertexAttribPointer(attr,len,gl.FLOAT,false,40,offset*4);gl.enableVertexAttribArray(attr);
  }
  const makeTexture=(img,mask)=>{
    const tex=gl.createTexture();
    gl.bindTexture(gl.TEXTURE_2D,tex);
    gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL,true);
    gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL,false);
    gl.texImage2D(gl.TEXTURE_2D,0,mask?gl.RGBA8:gl.SRGB8_ALPHA8,gl.RGBA,gl.UNSIGNED_BYTE,img);
    gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_WRAP_S,gl.CLAMP_TO_EDGE);
    gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_WRAP_T,gl.CLAMP_TO_EDGE);
    gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MIN_FILTER,gl.LINEAR_MIPMAP_LINEAR);
    gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MAG_FILTER,gl.LINEAR);
    gl.generateMipmap(gl.TEXTURE_2D);return tex;
  };
  const faces=prints.map(img=>makeTexture(img,false)),shapes=masks.map(img=>img&&makeTexture(img,true));
  gl.uniform1i(loc.faceTex,0);gl.uniform1i(loc._Subject,1);
  gl.enable(gl.DEPTH_TEST);gl.enable(gl.CULL_FACE);gl.clearColor(0,0,0,0);
  const max=gl.getParameter(gl.MAX_RENDERBUFFER_SIZE);
  return slots=>{
    const box=canvas.getBoundingClientRect();
    if(!box.width||!box.height)return;
    const ratio=Math.min(2,Math.max(devicePixelRatio,1.35),Math.sqrt(3350000/(box.width*box.height)),max/box.width,max/box.height);
    const width=Math.round(box.width*ratio),height=Math.round(box.height*ratio);
    if(canvas.width!==width||canvas.height!==height){canvas.width=width;canvas.height=height;}
    gl.clear(gl.COLOR_BUFFER_BIT|gl.DEPTH_BUFFER_BIT);
    for(const slot of slots){
      if(slot.node.hidden)continue;
      const rect=slot.handle.getBoundingClientRect();
      const {time,x,y,grade,index}=slot;
      const {turn,center,zoom}=camera(x,y);
      const left=Math.round((rect.left-box.left)*ratio),bottom=Math.round((box.bottom-rect.bottom)*ratio);
      const w=Math.round(rect.width*ratio),h=Math.round(rect.height*ratio),pad=Math.ceil(.07*w);
      if(!w||!h)continue;
      gl.viewport(left-pad,bottom-pad,w+pad*2,h+pad*2);
      gl.uniform2f(loc.extent,w*2/(w+2*pad),w*2/(h+2*pad));
      gl.uniformMatrix3fv(loc.turn,false,turn);
      gl.uniform4f(loc.lens,center[0],center[1],zoom,0);
      gl.uniform4f(loc.viewData,options.foil?grade:0,x,y,time);
      gl.uniform1f(loc._HasSubject,shapes[index]?1:0); gl.uniform1f(loc._Relief,options.subject?1:0);
      gl.activeTexture(gl.TEXTURE0);gl.bindTexture(gl.TEXTURE_2D,faces[index]);
      gl.activeTexture(gl.TEXTURE1);gl.bindTexture(gl.TEXTURE_2D,shapes[index]||shapes[3]);
      gl.drawElements(gl.TRIANGLES,model.faces.length,gl.UNSIGNED_SHORT,0);
    }
  };
}
const q=id=>document.getElementById(id),stage=q('stage'),canvas=document.querySelector('canvas');
const traits=['Giấy lì','Tên bạc · ngọc trai','Nhũ lam · khắc mảnh','Cầu vồng · kim tuyến'];
const colours=['#ccd2e0','#68efcb','#80c4ff','#ffda70'];
const options={same:false,motion:!matchMedia('(prefers-reduced-motion: reduce)').matches,foil:true,subject:true};
let chosen=matchMedia('(max-width:730px)').matches?3:-1;
let draw=null,pending=0;
const schedule=()=>{
  if(!pending&&draw&&!document.hidden)pending=requestAnimationFrame(()=>{
    pending=0;
    if(document.hidden||!draw)return;
    draw(slots);
    stage.classList.add('live');
  });
};
const slots=examples.map((example,grade)=>{
  const node=document.createElement('section');
  node.className='slot';node.style.setProperty('--grade',colours[grade]);
  node.innerHTML='<div class="handle" tabindex="0" role="img"><img alt="" draggable="false"></div><div class="label"><strong></strong><span></span></div><small></small>';
  const handle=node.querySelector('.handle');
  const img=handle.querySelector('img');
  const slot={node,handle,grade,index:grade,x:0,y:0,time:.72,img};
  stage.append(node);
  node.querySelector('strong').textContent=example.grade;
  node.querySelector('span').textContent=traits[grade];
  slot.tilt=watchTilt(handle,(time,x,y)=>{
    Object.assign(slot,{time,x,y});
    schedule();
  },()=>!!draw&&grade!==0&&options.foil,()=>{slot.x=slot.y=0;schedule();});
  return slot;
});
const set=(id,on)=>q(id).setAttribute('aria-pressed',String(on));
function update(){
  const one=chosen>=0;
  stage.toggleAttribute('data-single',one);
  document.querySelectorAll('nav button').forEach(b=>b.setAttribute('aria-pressed',String(+b.dataset.grade===chosen)));
  Object.keys(options).forEach(key=>set(key,options[key]));
  q('foil').disabled=!draw;
  q('motion').disabled=!draw||!options.foil||matchMedia('(prefers-reduced-motion: reduce)').matches||chosen===0;
  q('subject').disabled=!draw||!options.foil||chosen===0||chosen===1;
  let description='Chọn bậc để soi từng lá. Bạn cũng có thể nhấn Tab đến thẻ rồi giữ một phím mũi tên.';
  for(const s of slots){
    s.node.hidden=one&&s.grade!==chosen;
    s.index=options.same?3:s.grade;
    const model=examples[s.index],example=examples[s.grade];
    if(s.img.getAttribute('src')!==model.image)s.img.src=model.image;
    s.handle.setAttribute('aria-label',model.title+' · '+example.grade+'. Dùng các phím mũi tên để nghiêng.');
    s.node.querySelector('small').textContent=options.same?'Mẫu so sánh · '+model.code:model.code+' · '+example.total+' lá '+example.grade;
    s.tilt.pause(!options.motion);
  }
  if(one){
    const c=examples[options.same?3:chosen];
    description=c.title+' · '+c.code+' · '+traits[chosen]+'. '+[
      'Mặt giấy chỉ đổi độ sáng khi nghiêng.',
      'Ánh bạc nằm trên tên và mép thẻ.',
      'Ánh trên chủ thể dịu hơn các vân nhũ của nền.',
      'Thử tắt ánh trên quái để so lớp bóng với nền đa sắc.'
    ][chosen];
  }
  if(options.same)description='Cùng tranh Hoàng Thượng để so chất liệu. Tên, ký hiệu in và chỉ số trên ảnh giữ nguyên theo lá UR gốc.';
  if(!options.foil)description='Đang xem bản in gốc. Kéo để soi độ dày hoặc bật Lớp nhũ để xem lại hiệu ứng.';
  q('description').textContent=description;
  schedule();
}
document.querySelectorAll('nav button').forEach(b=>b.onclick=()=>{chosen=+b.dataset.grade;update();});
for(const id of Object.keys(options))q(id).onclick=()=>{options[id]=!options[id];update();};
const media=matchMedia('(prefers-reduced-motion: reduce)');
media.addEventListener('change',()=>{options.motion=!media.matches;update();});
document.addEventListener('visibilitychange',schedule);
new ResizeObserver(schedule).observe(stage);
async function loadImage(src){
  if(!src)return null;
  const image=new Image();
  image.src=src;await image.decode();
  return image;
}
function fallback(){
  draw=null;stage.classList.remove('live');canvas.hidden=true;
  q('info').hidden=false;
  q('info').textContent='Đang hiển thị bản in tĩnh. Hãy mở bằng trình duyệt có hỗ trợ WebGL 2 để soi nhũ.';
  for(const id of ['motion','foil','subject'])q(id).disabled=true;
  for(const s of slots)s.tilt.pause(true);
}
async function start(){
  try{
    const faces=await Promise.all(examples.map(c=>loadImage(c.image)));
    const masks=await Promise.all(examples.map(c=>loadImage(c.mask)));
    draw=renderer(canvas,faces,masks);
    canvas.hidden=false;q('info').hidden=true;q('foil').disabled=false;
    update();
  }catch(error){console.warn(error);fallback();}
}
canvas.addEventListener('webglcontextlost',e=>{e.preventDefault();fallback();});
canvas.addEventListener('webglcontextrestored',start);
update();
start();
