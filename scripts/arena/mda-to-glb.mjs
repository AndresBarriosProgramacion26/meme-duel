// Portable Node.js converter. No npm packages or network connection required.
// node mda-to-glb.mjs <repo> [output-folder]
// node mda-to-glb.mjs --files <Studio-folder> <scenery-motion.bin> [output-folder]
import {readFileSync, writeFileSync, mkdirSync} from 'node:fs';
import {join, resolve} from 'node:path';
import path from 'node:path';
import assert from 'node:assert/strict';

const argv=process.argv.slice(2);
const usage='node mda-to-glb.mjs <repo> [output]  |  node mda-to-glb.mjs --files <Studio> <motion.bin> [output]';
const direct=argv[0]==='--files';
if(!argv.length || argv[0]==='--help'){console.log(usage); process.exit(argv.length?0:1);}
assert(direct?argv.length>=3 && argv.length<=4:argv.length<=2,usage);
const studio=resolve(direct?argv[1]:join(argv[0],'unity/MemeDuel/Assets/Resources/Studio'));
const motion=resolve(direct?argv[2]:join(argv[0],'arena/out/guide/scenery-motion.bin'));
const output=resolve(argv[direct?3:1]??join(path.dirname(motion),'models'));
mkdirSync(output,{recursive:true});

class Reader{
  constructor(file,magic){
    this.b=readFileSync(file);
    assert.equal(this.b.toString('utf8',0,4),magic,file);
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
const linear=n=>(n/=255)<=.04045?n/12.92:((n+.055)/1.055)**2.4;
function pose(reader,previous){
  const translation=reflect(reader.vec());
  const [x,y,z]=reader.vec(), w=reader.float();
  const scale=reader.vec();
  assert(scale.every(s=>s>0),'Expected positive scale');
  const q=[-x,-y,z,w];
  const length=Math.hypot(...q);
  assert(Math.abs(length-1)<.001,'Bad quaternion in MDP1');
  const sign=previous&&dot(previous.rotation,q)<0?-1:1;
  return {translation,rotation:q.map(v=>v*sign/length),scale};
}

function encode(model,label,hz,frames,paths){
  const gltf={
    asset:{version:'2.0',generator:'Meme Duel · MDA1 / MDP1'},
    scene:0,scenes:[{name:model,nodes:[0]}],
    nodes:[{name:model,children:[],extras:{label,sampleRate:hz,samples:frames}}],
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
    const size={SCALAR:1,VEC3:3,VEC4:4}[type];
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
  const materials=new Map();
  function color(joint,finish,rgb){
    const glow=joint==='Lights'||['Beam','Acid','Core','Home','Away','FestPaper','FestHoney'].includes(finish)
      ||joint.startsWith('Lantern')&&finish==='FestLight';
    const key=[finish,...rgb,glow].join('|');
    if(materials.has(key))return materials.get(key);
    const base=rgb.map(linear);
    const mat={name:model+' · '+finish,pbrMetallicRoughness:{baseColorFactor:[...base,1],metallicFactor:0,roughnessFactor:.40},
      extras:{sourceRGB:rgb.join(','),seatTrim:finish==='Beam'}};
    if(glow)mat.emissiveFactor=base.map(c=>.17*c);
    const id=gltf.materials.push(mat)-1;
    materials.set(key,id);
    return id;
  }
  const animation={name:model+' · Tap',channels:[],samplers:[]};
  const timeline=accessor(Array.from({length:frames},(_,i)=>i/hz),'SCALAR',0,true);
  const meshes=new Map();
  for(const [name,track] of paths){
    const node=gltf.nodes.length;
    const mesh={name:model+' · '+name,primitives:[]};
    const base=track[0];
    meshes.set(name,mesh);
    gltf.nodes[0].children.push(node);
    gltf.nodes.push({name,mesh:gltf.meshes.length,...base});
    gltf.meshes.push(mesh);
    // Static channels remain editable as regular transforms without redundant keys.
    for(const path of ['translation','rotation','scale']){
      if(track.every(p=>p[path].every((v,i)=>v===base[path][i])))continue;
      const values=accessor(track.flatMap(p=>p[path]),path==='rotation'?'VEC4':'VEC3');
      animation.channels.push({sampler:animation.samplers.length,target:{node,path}});
      animation.samplers.push({input:timeline,output:values,interpolation:'LINEAR'});
    }
  }
  assert(animation.channels.length,model+' has no motion');
  gltf.animations.push(animation);
  const r=new Reader(join(studio,model+'.bytes'),'MDA1');
  const sections=r.int();
  let triangles=0,vertices=0;
  const origins=new Map();
  for(let s=0;s<sections;s++){
    const joint=r.name(),finish=r.name(),rgb=[r.byte(),r.byte(),r.byte()];
    const origin=r.vec(),nv=r.int(),ni=r.int();
    assert(meshes.has(joint)&&nv>=3&&ni>0&&ni%3===0);
    // MDP1 gives absolute joint transforms; MDA1 vertices are pivot-local.
    // Adding MDA1 origin to these positions would translate moving parts twice.
    if(origins.has(joint))assert.deepEqual(origins.get(joint),origin);
    origins.set(joint,origin);
    const p=[],n=[],idx=[];
    for(let i=0;i<nv;i++){
      p.push(...reflect(r.vec()));
      const v=reflect(r.vec()),length=Math.hypot(...v);
      assert(Math.abs(length-1)<.001);
      n.push(...v.map(c=>c/length));
    }
    for(let i=0;i<ni;i+=3){
      const a=r.int(),b=r.int(),c=r.int();
      assert(Math.min(a,b,c)>=0&&Math.max(a,b,c)<nv);
      idx.push(a,c,b);
    }
    meshes.get(joint).primitives.push({
      attributes:{POSITION:accessor(p,'VEC3',34962,true),NORMAL:accessor(n,'VEC3',34962)},
      indices:accessor(idx,'SCALAR',34963),material:color(joint,finish,rgb),mode:4
    });
    triangles+=ni/3;vertices+=nv;
  }
  r.done();
  for(const mesh of meshes.values())assert(mesh.primitives.length>0);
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
  writeFileSync(join(output,model+'.glb'),glb);
  return {model,vertices,triangles,joints:paths.size,channels:animation.channels.length,bytes:glb.length};
}

const r=new Reader(motion,'MDP1');
const hz=r.int(),frames=r.int(),count=r.int();
assert(hz>0&&frames>1&&count>0);
const names=new Set(),models=[];
for(let i=0;i<count;i++){
  const name=r.name(),label=r.name(),parts=r.int();
  assert(/^[A-Za-z][A-Za-z0-9_-]*$/.test(name)&&!names.has(name)&&parts>0);
  names.add(name);
  const tracks=new Map();
  for(let j=0;j<parts;j++)tracks.set(r.name(),[]);
  assert.equal(tracks.size,parts);
  for(let f=0;f<frames;f++)for(const track of tracks.values())track.push(pose(r,track.at(-1)));
  models.push(encode(name,label,hz,frames,tracks));
}
r.done();
console.table(models);
console.log(count+' models · '+frames+' samples @ '+hz+' Hz · '+output);
