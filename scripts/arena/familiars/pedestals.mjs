// node scripts/arena/familiars/pedestals.mjs [Studio-folder] [output-folder]
// Export only the four rigged bases. The viewer drives Meter and Pulse like Podiums.cs.
import {readFileSync, writeFileSync, mkdirSync} from 'node:fs';
import {join, resolve} from 'node:path';
import {fileURLToPath} from 'node:url';
import assert from 'node:assert/strict';

const repo=fileURLToPath(new URL('../../../',import.meta.url));
const studio=resolve(process.argv[2]??join(repo,'unity/MemeDuel/Assets/Resources/Studio'));
const output=resolve(process.argv[3]??join(repo,'arena/out/guide/companions'));
const bases=[['ArcadeDock','Bệ máy thùng'],['SilkDock','Trống hội'],['CoralDock','Bệ vỏ sò'],['OrbitDock','Bệ quỹ đạo']];
const joints=['Body','Meter','Pulse'];
const linear=n=>(n/=255)<=.04045?n/12.92:((n+.055)/1.055)**2.4;

function convert([model,label],style){
  const file=readFileSync(join(studio,model+'.bytes'));
  assert.equal(file.toString('ascii',0,4),'MDA1',model);
  let cursor=4;
  const byte=()=>file.readUInt8(cursor++);
  function int(){const v=file.readInt32LE(cursor);cursor+=4;return v;}
  function float(){const v=file.readFloatLE(cursor);cursor+=4;assert(Number.isFinite(v));return v;}
  const vec=()=>[float(),float(),-float()]; // Unity -Z faces the camera. glTF faces +Z.
  function text(){
    let n=0;
    for(let shift=0;shift<=28;shift+=7){
      const v=byte();
      n+=(v&127)*2**shift;
      if(v<128){
        const start=cursor;
        cursor+=n;
        assert(n>0&&cursor<=file.length);
        return new TextDecoder('utf8',{fatal:true}).decode(file.subarray(start,cursor));
      }
    }
    throw Error('Bad MDA1 name in '+model);
  }

  const nodes=[{name:model,children:[1,2,3],extras:{label,style,sampleRate:60,samples:1}}];
  const meshes=joints.map((name,mesh)=>{
    nodes.push({name,mesh,rotation:[0,0,0,1],scale:[1,1,1]});
    return {name:model+' · '+name,primitives:[]};
  });
  const materials=[],ids=new Map(),bufferViews=[],accessors=[],chunks=[];
  let size=0,vertices=0,triangles=0;
  function material(finish,rgb){
    const key=finish+'|'+rgb;
    if(ids.has(key))return ids.get(key);
    const base=rgb.map(linear);
    const mat={name:model+' · '+finish,
      pbrMetallicRoughness:{baseColorFactor:[...base,1],metallicFactor:0,roughnessFactor:.40},
      extras:{sourceRGB:rgb.join(','),seatTrim:finish==='Beam'}};
    if(['Beam','Acid','Core','Home','Away','FestPaper','FestHoney'].includes(finish))
      mat.emissiveFactor=base.map(v=>v*.17);
    ids.set(key,materials.length);
    return materials.push(mat)-1;
  }
  function accessor(data,componentType=5126,bounds={}){
    const index=componentType!==5126;
    const view={buffer:0,byteOffset:size,byteLength:data.length,target:index?34963:34962};
    const count=data.length/(index?(componentType===5123?2:4):12);
    const record={bufferView:bufferViews.push(view)-1,componentType,count,type:index?'SCALAR':'VEC3',...bounds};
    const pad=(-data.length)&3;
    chunks.push(data,Buffer.alloc(pad));
    size+=data.length+pad;
    return accessors.push(record)-1;
  }
  const sections=int();
  for(let section=0;section<sections;section++){
    const joint=text(),finish=text(),rgb=[byte(),byte(),byte()];
    const origin=vec(),nv=int(),ni=int(),k=joints.indexOf(joint);
    assert(k>=0&&nv>=3&&ni>0&&ni%3===0&&cursor+nv*24+ni*4<=file.length,model+' · '+joint);
    // Vertex positions are relative to the MDA1 pivot. Do not add its offset twice.
    nodes[k+1].translation??=origin;
    assert.deepEqual(nodes[k+1].translation,origin);
    const p=Buffer.alloc(nv*12),n=Buffer.alloc(nv*12);
    const min=Array(3).fill(Infinity),max=Array(3).fill(-Infinity);
    for(let i=0;i<nv;i++){
      const v=vec(),normal=vec(),length=Math.hypot(...normal);
      assert(Math.abs(length-1)<.001,'Invalid normal on '+joint);
      for(let a=0;a<3;a++){
        min[a]=Math.min(min[a],v[a]);
        max[a]=Math.max(max[a],v[a]);
        p.writeFloatLE(v[a],i*12+a*4);
        n.writeFloatLE(normal[a]/length,i*12+a*4);
      }
    }
    const width=nv<=65535?2:4;
    const idx=Buffer.alloc(ni*width);
    for(let i=0;i<ni;i+=3){
      const a=int(),b=int(),c=int();
      assert(Math.min(a,b,c)>=0&&Math.max(a,b,c)<nv);
      idx.writeUIntLE(a,i*width,width);
      idx.writeUIntLE(c,(i+1)*width,width);
      idx.writeUIntLE(b,(i+2)*width,width);
    }
    meshes[k].primitives.push({attributes:{POSITION:accessor(p,5126,{min,max}),NORMAL:accessor(n)},
      indices:accessor(idx,width===2?5123:5125),material:material(finish,rgb),mode:4});
    vertices+=nv;triangles+=ni/3;
  }
  assert.equal(cursor,file.length,model);
  assert(meshes.every(m=>m.primitives.length>0),model+' lacks a joint');
  const doc={asset:{version:'2.0',generator:'Meme Duel · MDA1'},scene:0,scenes:[{name:model,nodes:[0]}],
    nodes,meshes,materials,buffers:[{byteLength:size}],bufferViews,accessors};
  const json=Buffer.from(JSON.stringify(doc));
  const pad=(-json.length)&3,header=Buffer.alloc(20),bin=Buffer.alloc(8);
  header.write('glTF');header.writeUInt32LE(2,4);
  header.writeUInt32LE(28+json.length+pad+size,8);
  header.writeUInt32LE(json.length+pad,12);header.write('JSON',16);
  bin.writeUInt32LE(size);bin.write('BIN\0',4);
  const glb=Buffer.concat([header,json,Buffer.alloc(pad,32),bin,...chunks]);
  return {model,glb,vertices,triangles};
}

const models=bases.map(convert);
mkdirSync(output,{recursive:true});
for(const {model,glb,vertices,triangles} of models){
  writeFileSync(join(output,model+'.glb'),glb);
  console.log(model+'.glb',vertices,'vertices',triangles,'triangles',glb.length,'bytes');
}
