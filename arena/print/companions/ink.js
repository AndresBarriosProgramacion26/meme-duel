// The companion shader uses the player's vertex paint, outline extrusion,
// gloss and rim colours. A shared depth map grounds it on the Blender stand.
// Fit the projected outlines of all eight actors and all four docks. Keep
// the camera still through a gesture, even at the tallest recoil of Bit.
// The limits include rotation around the vertical axis and perspective.
function roomFrame(w,h,tilt,head,foot){
  const rise=clamp((tilt-14)/32,0,1);
  const top=1.42+.415*rise+.08*clamp((7-tilt)/16,0,1);
  const bottom=1.38-.08*clamp((tilt-35)/25,0,1);
  const side=1.26+.3*clamp((tilt-25)/35,0,1);
  const scale=Math.min(.581,.94*w/h/side,2*(1-(head+foot)/h)/(top+bottom));
  // Post-projection shift in clip space. Zooming is allowed to go outside
  // the safe area without changing where the camera is pointing.
  const shift=clamp(0,-1+2*foot/h+scale*bottom,1-2*head/h-scale*top);
  return {scale,shift};
}

// If a corner is outside the widest possible pose, that label needs no
// vertical reserve. Keep the same zoom when switching poses or spinning.
function roomHeadroom(w,h,title,controls){
  const gutter=w/2-Math.min(.47*w,.581*h*1.56/2)-10;
  const left=title.offsetLeft+title.offsetWidth>gutter?title.offsetTop+title.offsetHeight:0;
  const right=w-controls.offsetLeft>gutter?controls.offsetTop+controls.offsetHeight:0;
  return Math.max(10,left,right)+9;
}

function roomFocus(tilt){
  return 1.006-.474*clamp((tilt-14)/51,0,1);
}

function roomProjection(w,h,tilt,title,controls){
  const head=roomHeadroom(w,h,title,controls);
  return roomFrame(w,h,tilt,head,window.innerWidth<=740?35:42);
}

function makeRenderer(){
  if(!gl)throw Error('Trình duyệt chưa bật WebGL 2');
  const shader=(type,src)=>{
    const s=gl.createShader(type);gl.shaderSource(s,src);gl.compileShader(s);
    if(!gl.getShaderParameter(s,gl.COMPILE_STATUS))throw Error(gl.getShaderInfoLog(s));
    return s;
  };
  const program=gl.createProgram();
  gl.attachShader(program,shader(gl.VERTEX_SHADER,`#version 300 es
    precision highp float;
    layout(location=0) in vec3 position;
    layout(location=1) in vec3 normal;
    layout(location=2) in vec3 source;
    layout(location=3) in vec2 finish;
    uniform mat4 pose;
    uniform mat3 view,light;
    uniform vec3 zoom;
    uniform bool shadow,outline;
    uniform float center;
    out vec3 n,sun,point,ink;
    out float enamel;
    void main(){
      vec3 v=position+(outline?normal*finish.x:vec3(0.));
      point=(pose*vec4(v,1.)).xyz-vec3(0.,center,0.);
      n=normalize(transpose(inverse(mat3(pose)))*normal);
      sun=light*point*.48;
      vec3 p=view*point;
      ink=mix(12.92*source,1.055*pow(source,vec3(1./2.4))-.055,step(vec3(.0031308),source));
      enamel=finish.y;
      gl_Position=shadow?vec4(sun.xy,-sun.z,1.):vec4(p.xy*zoom.xy,-p.z*.34,1.-p.z*.107);
      if(!shadow)gl_Position.y+=zoom.z*gl_Position.w;
    }`));
  gl.attachShader(program,shader(gl.FRAGMENT_SHADER,`#version 300 es
    precision highp float;
    precision highp sampler2DShadow;
    uniform vec4 paint;
    uniform vec3 accent,eye,ray;
    uniform mat3 view;
    uniform float hit,flash;
    uniform sampler2DShadow depths;
    uniform bool shadow,outline,mate,pick;
    in vec3 n,sun,point,ink;
    in float enamel;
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
      if(pick){color=mate?vec4(1.,0.,0.,1.):vec4(0.,1.,0.,1.);return;}
      if(outline){color=vec4(.055,.047,.13,1.);return;}
      vec3 N=normalize(n);
      vec3 V=normalize(eye-point*.107);
      if(mate){
        N=view*N;V=view*V;
        vec3 key=normalize(vec3(-.474,.695,.541));
        float d=dot(N,key);
        float rim=pow(1.-clamp(dot(N,V),0.,1.),2.5);
        vec3 dark=ink*vec3(.63,.55,.71)+vec3(.024,.009,.038);
        vec3 lit=ink*vec3(1.07,1.03,.98)+vec3(.023,.018,.018);
        vec3 c=mix(dark,lit,.44*smoothstep(-.19,.13,d)+.56*clamp(.45+.66*d,0.,1.));
        float gloss=clamp(enamel,0.,1.);
        float h=max(dot(N,normalize(key+V)),0.);
        c+=(.16*pow(h,12.)+.39*smoothstep(.976,.992,h))*gloss;
        c+=mix(vec3(.24,.85,1.),vec3(1.,.22,.61),smoothstep(-.7,.55,N.x))*rim*(.28+.38*gloss);
        c+=vec3(.045,.034,.084)*max(-N.y,0.);
        c=mix(c,ink,clamp(enamel-1.,0.,1.));
        color=vec4(mix(c,vec3(1.,.5,.38),flash),1.);return;
      }
      float facing=max(0.,dot(N,ray));
      float block=shade(facing);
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
  for(const name of ['view','light','pose','zoom','depths','center','outline','mate','flash','shadow','pick','paint','eye','ray','hit','accent'])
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
  const slots=[0,1].map(()=>({body:gl.createBuffer(),indices:gl.createBuffer()}));
  function bind(slot,item){
    if(slot.asset!==item){
      gl.bindBuffer(gl.ARRAY_BUFFER,slot.body);gl.bufferData(gl.ARRAY_BUFFER,item.bin,gl.STATIC_DRAW);
      gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER,slot.indices);gl.bufferData(gl.ELEMENT_ARRAY_BUFFER,item.bin,gl.STATIC_DRAW);
      slot.asset=item;
    }
  }
  const title=document.querySelector('#scene .title'),controls=$('camera');
  function draw(mate,stand,cue,step,cam,mini=false,pointer=null){
    const w=mini?216:canvas.clientWidth,h=mini?216:canvas.clientHeight;
    if(w<1||h<1)return;
    const dpr=mini?1:Math.min(Math.max(1.5,window.devicePixelRatio||1),2.25,1900/Math.max(w,h));
    const width=Math.floor(w*dpr),height=Math.floor(h*dpr);
    if(canvas.width!==width||canvas.height!==height){canvas.width=width;canvas.height=height;}
    const view=mat(cam.yaw,cam.tilt);
    gl.uniformMatrix3fv(u.view,false,view);
    gl.uniform3fv(u.eye,facing(view));
    gl.uniform3fv(u.accent,accent[mate?.id??stand.id-4].slice(1).match(/../g).map(x=>parseInt(x,16)/255));
    const {scale,shift}=mini?{scale:.73,shift:0}:roomProjection(w,h,cam.tilt,title,controls);
    const zoom=cam.zoom*scale;
    const aim=mate?roomFocus(cam.tilt):.18;
    gl.uniform1f(u.center,mini&&mate?1.38:aim);
    gl.uniform3f(u.zoom,zoom*h/w,zoom,shift);
    const actor=mate?poseAt(mate,cue,step,cam.tilt):null;
    const dock=stand?poseAt(stand,cue,step):null;
    gl.uniform1f(u.flash,cue===1||cue===2?Math.max(0,1-Math.abs(step-30)/7)*.44:0);
    gl.uniform1f(u.hit,dock?.flash||0);
    if(mate)bind(slots[0],mate);
    if(stand)bind(slots[1],stand);
    const render=(slot,item,poses,actor,outline)=>{
      gl.uniform1i(u.mate,actor?1:0);gl.uniform1i(u.outline,outline?1:0);
      gl.bindBuffer(gl.ARRAY_BUFFER,slot.body);
      gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER,slot.indices);
      if(actor){
        gl.enable(gl.CULL_FACE);gl.cullFace(outline?gl.FRONT:gl.BACK);
        gl.enableVertexAttribArray(2);gl.enableVertexAttribArray(3);
      }else{
        gl.disable(gl.CULL_FACE);
        gl.disableVertexAttribArray(2);gl.disableVertexAttribArray(3);
      }
      for(const {index,primitives} of item.parts){
        if(!poses[index])continue;
        gl.uniformMatrix4fv(u.pose,false,poses[index]);
        for(const piece of primitives){
          gl.vertexAttribPointer(0,3,gl.FLOAT,false,12,piece.pos);
          gl.vertexAttribPointer(1,3,gl.FLOAT,false,12,piece.normal);
          if(actor){
            gl.vertexAttribPointer(2,3,gl.FLOAT,false,12,piece.paint);
            gl.vertexAttribPointer(3,2,gl.FLOAT,false,8,piece.finish);
          }else gl.uniform4fv(u.paint,piece.colors);
          gl.drawElements(gl.TRIANGLES,piece.count,piece.type,piece.start);
        }
      }
    };
    // A single depth-tested sample on pointer release distinguishes the
    // actual rim from feet, curled tails and empty space at any view angle.
    let picked=-1;
    if(pointer){
      const x=clamp(Math.floor(pointer.x*width),0,width-1);
      const y=clamp(height-1-Math.floor(pointer.y*height),0,height-1);
      gl.bindFramebuffer(gl.FRAMEBUFFER,null);
      gl.bindTexture(gl.TEXTURE_2D,lightMap);
      gl.viewport(0,0,width,height);
      gl.enable(gl.SCISSOR_TEST);gl.scissor(x,y,1,1);
      gl.clear(gl.COLOR_BUFFER_BIT|gl.DEPTH_BUFFER_BIT);
      gl.uniform1i(u.shadow,0);gl.uniform1i(u.pick,1);
      render(slots[1],stand,dock,false,false);
      render(slots[0],mate,actor,true,false);
      const pixel=new Uint8Array(4);
      gl.readPixels(x,y,1,1,gl.RGBA,gl.UNSIGNED_BYTE,pixel);
      gl.disable(gl.SCISSOR_TEST);
      gl.uniform1i(u.pick,0);
      if(pixel[3]>0)picked=pixel[0]>=pixel[1]?0:3;
    }
    for(const shadow of [true,false]){
      gl.bindTexture(gl.TEXTURE_2D,shadow?null:lightMap);
      gl.bindFramebuffer(gl.FRAMEBUFFER,shadow?target:null);
      gl.viewport(0,0,shadow?1024:width,shadow?1024:height);
      gl.clear(gl.COLOR_BUFFER_BIT|gl.DEPTH_BUFFER_BIT);
      gl.uniform1i(u.shadow,shadow?1:0);
      if(stand)render(slots[1],stand,dock,false,false);
      if(mate){
        if(!shadow)render(slots[0],mate,actor,true,true);
        render(slots[0],mate,actor,true,false);
      }
    }
    return picked;
  }
  return {draw};
}
