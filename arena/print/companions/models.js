'use strict';
// The embedded GLBs come from the same C# pose functions and Blender files
// as the player. No external network, runtime or saved game is required.
const $=id=>document.getElementById(id);
const db=JSON.parse($('data').textContent);
$('data').remove();
const rad=Math.PI/180;
const clamp=(x,min,max)=>Math.max(min,Math.min(max,x));
const accent=['#5af5cb','#ff8ec6','#ffc367','#80cfff','#ceff64','#ff9161','#ffa6ba','#c6b0ff'];
const canvas=$('stage');
const gl=canvas.getContext('webgl2',{alpha:true,antialias:true,powerPreference:'low-power'});
const cache=[];
let mixer,voice;
function unlockAudio(){
  if(!window.AudioContext||$('sound').getAttribute('aria-pressed')!=='true')return;
  mixer??=new AudioContext();
  if(mixer.state==='suspended')mixer.resume().catch(()=>{});
}
function silence(){if(voice){voice.stop();voice=null;}}
function sound(track){
  silence();
  if(!mixer||$('sound').getAttribute('aria-pressed')!=='true')return;
  const pcm=track.samples;
  if(!track.buffer){
    track.buffer=mixer.createBuffer(2,pcm.length/2,track.rate);
    for(let i=0;i<2;i++){
      const a=track.buffer.getChannelData(i);
      for(let j=0;j<a.length;j++)a[j]=pcm[2*j+i]/32768;
    }
  }
  voice=mixer.createBufferSource();voice.buffer=track.buffer;voice.connect(mixer.destination);voice.start();
}
const asset=id=>cache[id]??=decode(id);
async function decode(id){
  const entry=db[id],pet=id<8;
  const raw=Uint8Array.from(atob(entry.payload),x=>x.charCodeAt(0));
  const data=await new Response(new Blob([raw]).stream().pipeThrough(new DecompressionStream('gzip'))).arrayBuffer();
  const head=new DataView(data);
  const length=head.getUint32(8,true),size=head.getUint32(12,true);
  const doc=JSON.parse(new TextDecoder().decode(new Uint8Array(data,20,size)));
  const bin=new Uint8Array(data,size+28,length-size-28);
  const offset=i=>(doc.bufferViews[doc.accessors[i].bufferView].byteOffset||0)+(doc.accessors[i].byteOffset||0);
  const read=i=>new Float32Array(bin.buffer,bin.byteOffset+offset(i),doc.bufferViews[doc.accessors[i].bufferView].byteLength/4);
  const poses=(doc.animations||[null]).map(anim=>{
    const nodes=doc.nodes.map(n=>({translation:n.translation||[0,0,0],rotation:n.rotation||[0,0,0,1],scale:n.scale||[1,1,1]}));
    if(anim)for(const {sampler,target} of anim.channels)nodes[target.node][target.path]=read(anim.samplers[sampler].output);
    return nodes;
  });
  const parts=doc.nodes.slice(1).map((node,i)=>{
    const primitives=doc.meshes[node.mesh].primitives.map(({attributes,material,indices})=>{
      const paint=doc.materials[material];
      const glow=paint.extras.seatTrim?1:paint.emissiveFactor?.length ? .47 : 0;
      return {pos:offset(attributes.POSITION),normal:offset(attributes.NORMAL),
        colors:[...paint.extras.sourceRGB.split(',').map(v=>Number(v)/255),glow],
        paint:pet?offset(attributes.COLOR_0):0,finish:pet?offset(attributes._FINISH):0,
        start:offset(indices),count:doc.accessors[indices].count,type:doc.accessors[indices].componentType};
    });
    return {index:i+1,name:node.name,primitives};
  });
  const gaze=pet?new Float32Array(data,length,3*98*doc.nodes.length*10):null;
  let cursor=length+(gaze?.byteLength||0);
  const tracks=entry.lengths.map(n=>{
    const samples=new Int16Array(data,cursor,n);cursor+=2*n;
    return {samples,rate:entry.rate};
  });
  return {id,parts,poses,gaze,tracks,bin,file:new Blob([data.slice(0,length)],{type:'model/gltf-binary'})};
}
function matrix({translation:p,scale:s,rotation:q},frame){
  const r=q.length>4?frame*4:0,t=p.length>3?frame*3:0,k=s.length>3?frame*3:0;
  const x=q[r],y=q[r+1],z=q[r+2],w=q[r+3],a=s[k],b=s[k+1],c=s[k+2];
  return [(1-2*y*y-2*z*z)*a,(2*x*y+2*z*w)*a,(2*x*z-2*y*w)*a,0,
    (2*x*y-2*z*w)*b,(1-2*x*x-2*z*z)*b,(2*z*y+2*x*w)*b,0,
    (2*x*z+2*y*w)*c,(2*y*z-2*x*w)*c,(1-2*x*x-2*y*y)*c,0,
    p[t],p[t+1],p[t+2],1];
}

function product(a,b){
  const m=new Float32Array(16);
  for(let j=0;j<4;j++)for(let i=0;i<4;i++)
    m[4*j+i]=a[i]*b[4*j]+a[i+4]*b[4*j+1]+a[i+8]*b[4*j+2]+a[i+12]*b[4*j+3];
  return m;
}
// Reflect Unity yaw for glTF. The meter rim rotates independently from the
// animal's root even on an impact, exactly as on the two player's halves.
function poseAt(item,cue,step,tilt=22){
  const out=[];
  if(item.id<8){
    const action=cue===3?0:cue,nodes=item.poses[action];
    const k=cue===3?95:step;
    // Pair identical frames sampled by the Unity rig looking at 22° and 60°.
    // The exporter keeps corresponding quaternions in the same hemisphere.
    const h=clamp((tilt-22)/38,0,1),gaze=item.gaze;
    const pose=i=>{
      if(!h)return matrix(nodes[i],k);
      const {translation:p,rotation:q,scale:s}=nodes[i];
      const base=((action*98+k)*nodes.length+i)*10;
      const blend=(v,start,n)=>{
        const j=v.length>n?k*n:0,out=[];
        for(let a=0;a<n;a++)out.push(v[j+a]*(1-h)+gaze[base+start+a]*h);
        return out;
      };
      const rotation=blend(q,3,4),norm=Math.hypot(...rotation);
      for(let a=0;a<4;a++)rotation[a]/=norm;
      return matrix({translation:blend(p,0,3),rotation,scale:blend(s,7,3)},0);
    };
    const root=pose(0);
    root[13]+=.285;
    for(const {index} of item.parts){
      const m=product(root,pose(index));
      if(Math.hypot(m[0],m[1],m[2])>.00012)out[index]=m;
    }
  }else{
    const style=item.id-8,t=Math.max(0,(step-((cue===1||cue===2)?30:0))/60);
    const duration=style===1?.61:.83,u=clamp(t/duration,0,1);
    const lift=style===1?Math.abs(Math.sin(10.9*u))*(1-u):style===2?Math.sin(Math.PI*u)*(.8+.2*Math.cos(13*u)):
      Math.sin(Math.PI*Math.min(1,u*1.12))*(1-u)*1.26;
    const angle=-rad*[19,6,-10,14][style]*(t+2.1*(1-Math.pow(1-u,2)));
    for(const {name,index} of item.parts){
      let m=matrix(item.poses[0][index],0);
      if(name==='Meter')m=product(m,matrix({translation:[0,0,0],scale:[1,1,1],rotation:[0,Math.sin(angle/2),0,Math.cos(angle/2)]},0));
      if(name==='Pulse')m[13]+=.04*lift;
      out[index]=m;
    }
    out.flash=lift;
  }
  return out;
}
