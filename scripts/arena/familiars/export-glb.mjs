// First run Unity -executeMethod MemeDuel.DuelFamiliar.ExportModels.
// node scripts/arena/familiars/export-glb.mjs [rigs.bin] [output-folder]
// An adjacent rigs.gaze from Unity also produces one optional browser sidecar per pet.
import {readFileSync, writeFileSync, mkdirSync, existsSync} from 'node:fs';
import {createHash} from 'node:crypto';
import {dirname, join, resolve} from 'node:path';
import {fileURLToPath} from 'node:url';
import assert from 'node:assert/strict';

const args=process.argv.slice(2);
if(args[0]==='--help'){
  console.log('node export-glb.mjs [rigs.bin] [output-folder]');
  process.exit(0);
}
assert(args.length<=2);
const file=resolve(args[0]??fileURLToPath(new URL('../../../arena/out/guide/companions/rigs.bin',import.meta.url)));
const output=resolve(args[1]??dirname(file));

class Reader{
  constructor(file,formats=['MDF1','MDF2']){
    this.b=readFileSync(file);
    this.format=this.b.toString('utf8',0,4);
    assert(formats.includes(this.format),file);
    this.offset=4;
  }
  byte(){return this.b.readUInt8(this.offset++);}
  int(){const n=this.b.readInt32LE(this.offset);this.offset+=4;return n;}
  float(){const n=this.b.readFloatLE(this.offset);this.offset+=4;assert(Number.isFinite(n));return n;}
  vec(){return [this.float(),this.float(),this.float()];}
  name(){
    let n=0;
    for(let shift=0;shift<=28;shift+=7){
      const v=this.byte();
      n+=(v&127)*2**shift;
      if(v<128){
        const start=this.offset;
        this.offset+=n;
        assert(n>0&&this.offset<=this.b.length);
        return new TextDecoder('utf8',{fatal:true}).decode(this.b.subarray(start,this.offset));
      }
    }
    throw Error('Invalid .NET string length');
  }
  done(){assert.equal(this.offset,this.b.length,'Trailing binary data');}
}

// Unity left-handed +Y up, front -Z. glTF right-handed +Y up, front +Z.
// Reflect both points and normals, swap winding, and conjugate rotations.
const reflect=([x,y,z])=>[x,y,-z];
const dot=(a,b)=>a.reduce((s,v,k)=>s+v*b[k],0);
const linear=n=>n<=.04045?n/12.92:((n+.055)/1.055)**2.4;
function pose(reader,previous){
  const translation=reflect(reader.vec());
  const [x,y,z]=reader.vec(), w=reader.float();
  const scale=reader.vec();
  assert(scale.every(s=>s>0),'Expected positive scale');
  const q=[-x,-y,z,w];
  const length=Math.hypot(...q);
  assert(Math.abs(length-1)<.001,'Invalid pose quaternion');
  const sign=previous&&dot(previous.rotation,q)<0?-1:1;
  return {translation,rotation:q.map(v=>v*sign/length),scale};
}

// FamiliarInk.shader uses a procedural calico mask on Mướp's face.
// Bake that pattern into the editable vertex colors. The camera-dependent
// derivatives are replaced by a narrow fixed seam in model space.
const clamp=x=>Math.min(1,Math.max(0,x));
const mix=(a,b,t)=>a.map((v,k)=>v+(b[k]-v)*t);
function smooth(a,b,x){
  const t=clamp((x-a)/(b-a));
  return t*t*(3-2*t);
}
function calico([x,y,z]){
  const u=Math.abs(x);
  const part=x+.026-.047*Math.sin(12*y)-.019*Math.sin(31*y+7*z);
  const contour=.244-.57*u**1.48+.059*Math.exp(-(((x-.023)/.066)**2));
  const t=(u+.76*y)*17.5+.72*u;
  const lock=1-Math.abs((t-Math.floor(t))*2-1);
  const h=y-contour+.68*smooth(-.22,.30,z)+.024*lock+.009*Math.cos(36*x)-.011*Math.sin(27*x);
  const stripe=Math.sin(45*u+y*32-11*z);
  const accent=smooth(.64,.84,stripe)*smooth(.08,.142,h)*smooth(.11,.19,u)*(1-smooth(.32,.42,u))*clamp(y*3.25);
  const ginger=mix([1,.544,.082],[.83,.231,.092],.76*accent);
  const shale=mix([.205,.159,.265],[.095,.068,.169],.90*accent);
  const patch=mix(ginger,shale,smooth(-.001,.001,part));
  const rosy=Math.exp(-(((u-.32)/.11)**2+((y+.079)/.058)**2));
  const fur=mix([1,.925,.814],[1,.47,.44],.62*rosy);
  return mix(fur,patch,smooth(-.001,.001,h));
}

function readPart(r){
  const name=r.name(),nv=r.int(),ni=r.int();
  const start=r.offset;
  // 6 floats (local XYZ and normal), 3 sRGB bytes and 2 floats (outline, gloss).
  assert(nv>=3&&ni>0&&ni%3===0&&start+35*nv+4*ni<=r.b.length,'Invalid geometry '+name);
  r.offset+=35*nv;
  const used=new Int32Array(nv).fill(-1),indices=[];
  for(let i=0;i<ni;i+=3){
    const a=r.int(),b=r.int(),c=r.int();
    assert(Math.min(a,b,c)>=0&&Math.max(a,b,c)<nv,'Invalid triangle '+name);
    indices.push(a,c,b);
    used[a]=used[b]=used[c]=0;
  }
  // The procedural grid can contain unused pole vertices. Omit only these.
  const end=r.offset;
  r.offset=start;
  const pos=[],norm=[],colors=[],finish=[],avg=[0,0,0];
  for(let i=0;i<nv;i++){
    if(used[i]<0){r.offset+=35;continue;}
    used[i]=pos.length/3;
    const p=r.vec(),n=reflect(r.vec()),len=Math.hypot(...n);
    const paint=[r.byte()/255,r.byte()/255,r.byte()/255];
    const width=r.float(),gloss=r.float();
    assert(len>.0001,'Missing normal on '+name+' vertex '+i);
    pos.push(...reflect(p));
    norm.push(...n.map(v=>v/len));
    finish.push(width,gloss);
    const color=gloss<-.5?calico(p):paint;
    for(let k=0;k<3;k++){
      avg[k]+=color[k];
      colors.push(linear(color[k]));
    }
  }
  r.offset=end;
  const rgb=avg.map(v=>Math.round(v*255/(pos.length/3)));
  return {name,pos,norm,colors,finish,rgb,indices:indices.map(i=>used[i]),track:[]};
}

function encode(model,label,hz,frames,parts,clips,root){
  const multi=clips.length>1;
  const gltf={
    asset:{version:'2.0',generator:'Meme Duel · Familiar '+(multi?'MDF2':'MDF1')},
    scene:0,scenes:[{name:model,nodes:[0]}],
    nodes:[{name:model,children:[],extras:{label,sampleRate:hz,samples:frames,clip:'tap'}}],
    meshes:[],materials:[],animations:[],buffers:[],bufferViews:[],accessors:[]
  };
  const chunks=[];
  let bytes=0;
  function add(buffer,fill=0){
    chunks.push(buffer);bytes+=buffer.length;
    const pad=(-bytes)&3;
    if(pad){chunks.push(Buffer.alloc(pad,fill));bytes+=pad;}
  }
  function accessor(arr,type,target=0,bounds=false){
    const size={SCALAR:1,VEC2:2,VEC3:3,VEC4:4}[type];
    const count=arr.length/size;
    assert(Number.isInteger(count)&&count>0);
    const index=target===34963;
    const u16=index&&arr.every(v=>v<65535);
    const componentType=index?(u16?5123:5125):5126;
    const data=Buffer.alloc(arr.length*(u16?2:4));
    for(let k=0;k<arr.length;k++){
      if(u16)data.writeUInt16LE(arr[k],k*2);
      else if(index)data.writeUInt32LE(arr[k],k*4);
      else data.writeFloatLE(arr[k],k*4);
    }
    const view={buffer:0,byteOffset:bytes,byteLength:data.length};
    if(target)view.target=target;
    const a={bufferView:gltf.bufferViews.length,componentType,type,count};
    if(bounds){
      a.min=Array(size).fill(Infinity);a.max=Array(size).fill(-Infinity);
      arr.forEach((v,i)=>{
        const axis=i%size;
        v=Math.fround(v);
        a.min[axis]=Math.min(a.min[axis],v);a.max[axis]=Math.max(a.max[axis],v);
      });
    }
    add(data);gltf.bufferViews.push(view);gltf.accessors.push(a);
    return gltf.accessors.length-1;
  }
  const timeline=accessor(Array.from({length:frames},(_,i)=>i/hz),'SCALAR',0,true);
  if(multi)Object.assign(gltf.nodes[0],root.track[0]);
  let triangles=0,vertices=0;
  for(const {name,pos,norm,colors,finish,rgb,indices,track} of parts){
    const node=gltf.nodes.length;
    const material=gltf.materials.length;
    gltf.materials.push({
      name:model+' · '+name,
      pbrMetallicRoughness:{metallicFactor:0,roughnessFactor:.46},
      extras:{sourceRGB:rgb.join(','),seatTrim:false}
    });
    const attributes={
      POSITION:accessor(pos,'VEC3',34962,true),
      NORMAL:accessor(norm,'VEC3',34962),
      COLOR_0:accessor(colors,'VEC3',34962),
      _FINISH:accessor(finish,'VEC2',34962)
    };
    const primitive={attributes,indices:accessor(indices,'SCALAR',34963),material,mode:4};
    const base=track[0];
    gltf.nodes[0].children.push(node);
    gltf.nodes.push({name,mesh:gltf.meshes.length,...base});
    gltf.meshes.push({name:model+' · '+name,primitives:[primitive]});
    triangles+=indices.length/3;vertices+=pos.length/3;
  }
  // For impact, apply node 0's non-uniform squash before the child rotations.
  // Key the same properties in every action to avoid retaining the previous pose.
  for(const [index,clip] of clips.entries()){
    const animation={name:model+' · '+clip.name,channels:[],samplers:[]};
    if(multi)animation.extras={clip:clip.name.toLowerCase(),sampleRate:hz,samples:frames,...clip.meta};
    const nodes=[root,...parts];
    for(const [node,{track}] of nodes.entries()){
      if(!track.length)continue;
      const slice=track.slice(index*frames,(index+1)*frames);
      for(const path of ['translation','rotation','scale']){
        if(track.every(p=>p[path].every((v,i)=>v===track[0][path][i])))continue;
        const values=accessor(slice.flatMap(p=>p[path]),path==='rotation'?'VEC4':'VEC3');
        // Snap visibility changes so two expressions never appear together.
        const mask=path==='scale'&&slice.some(p=>Math.max(...p.scale)<.0001);
        animation.channels.push({sampler:animation.samplers.length,target:{node,path}});
        animation.samplers.push({input:timeline,output:values,interpolation:mask?'STEP':'LINEAR'});
      }
    }
    assert(animation.channels.length,model+' has no motion');
    gltf.animations.push(animation);
  }
  gltf.buffers.push({byteLength:bytes});
  const bin=Buffer.concat(chunks);
  const json=Buffer.from(JSON.stringify(gltf),'utf8');
  const padded=(json.length+3)&~3;
  const header=Buffer.alloc(20), binaryHeader=Buffer.alloc(8);
  header.write('glTF');header.writeUInt32LE(2,4);
  header.writeUInt32LE(28+padded+bin.length,8);
  header.writeUInt32LE(padded,12);header.write('JSON',16);
  binaryHeader.writeUInt32LE(bin.length);binaryHeader.write('BIN\0',4);
  const glb=Buffer.concat([header,json,Buffer.alloc(padded-json.length,32),binaryHeader,bin]);
  assert.equal(glb.length,header.readUInt32LE(8));
  return {glb,stats:{model,vertices,triangles,joints:parts.length,channels:gltf.animations[0].channels.length,bytes:glb.length}};
}

// Browser sidecar, no header. Little-endian float32 in glTF (+Y up) space.
// [Tap, Defend, Knockout] × frame × GLB node (including root) ×
// [px,py,pz,qx,qy,qz,qw,sx,sy,sz]. One frame spans doc.nodes.length * 40 bytes.
function gazeBuffer(reader,model,label,nodes,samples){
  assert.equal(reader.name(),model);
  assert.equal(reader.name(),label);
  assert.equal(reader.int(),nodes.length-1);
  for(const part of nodes.slice(1))assert.equal(reader.name(),part.name);
  const bytes=Buffer.alloc(samples*nodes.length*40);
  let offset=0;
  for(let k=0;k<samples;k++)for(const {track} of nodes){
    // Pick the quaternion hemisphere of this same frame at 22° for short-arc blending.
    const {translation,rotation,scale}=pose(reader,track[k]);
    for(const n of [...translation,...rotation,...scale])offset=bytes.writeFloatLE(n,offset);
  }
  return bytes;
}

const r=new Reader(file);
const hz=r.int(),frames=r.int(),count=r.int();
assert(hz>0&&frames>1&&count>0);
const multi=r.format==='MDF2';
const clips=[{name:'Tap'}];
const gazeFile=file.replace(/\.bin$/i,'')+'.gaze';
const gaze=multi&&existsSync(gazeFile)?new Reader(gazeFile,['MDG1']):null;
if(multi){
  const contactFrame=r.int();
  assert(contactFrame>0&&contactFrame<frames);
  if(gaze){
    assert.deepEqual([gaze.int(),gaze.int(),gaze.int(),gaze.int()],[hz,frames,count,contactFrame]);
    const source=createHash('sha256').update(r.b).digest();
    const hash=gaze.b.subarray(gaze.offset,gaze.offset+source.length);
    assert(hash.equals(source),'The gaze poses are from a different rigs.bin. Re-export both from Unity.');
    gaze.offset+=source.length;
  }
  clips.push({name:'Defend',meta:{contactFrame,lethal:false}},
             {name:'Knockout',meta:{contactFrame,lethal:true}});
}
const names=new Set(),models=[];
for(let i=0;i<count;i++){
  const model=r.name(),label=r.name(),n=r.int();
  assert(/^[A-Za-z][A-Za-z0-9_-]*$/.test(model)&&!names.has(model.toLowerCase())&&n>0);
  names.add(model.toLowerCase());
  const parts=[],root={track:[]};
  for(let j=0;j<n;j++)parts.push(readPart(r));
  const nodes=multi?[root,...parts]:parts;
  for(let clip=0;clip<clips.length;clip++)for(let f=0;f<frames;f++){
    for(const {track} of nodes)track.push(pose(r,f?track.at(-1):null));
  }
  const result=encode(model,label,hz,frames,parts,clips,root);
  if(gaze)result.gaze=gazeBuffer(gaze,model,label,nodes,frames*clips.length);
  models.push(result);
}
r.done();
gaze?.done();
mkdirSync(output,{recursive:true});
for(const {glb,stats,gaze} of models){
  writeFileSync(join(output,stats.model+'.glb'),glb);
  if(gaze)writeFileSync(join(output,stats.model+'.gaze.bin'),gaze);
}
if(gaze)console.log('60° gaze sidecars · '+models.reduce((sum,m)=>sum+m.gaze.length,0)+' bytes');
console.table(models.map(m=>m.stats));
console.log(count+' familiars · '+clips.length+' clips × '+frames+' samples @ '+hz+' Hz · '+output);
