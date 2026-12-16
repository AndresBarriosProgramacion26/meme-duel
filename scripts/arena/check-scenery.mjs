// Validate the same MDA1 stream StudioModel.Decode reads, before Unity imports it.
// Order matters: FieldScenery.Code also selects a motion and a sound by this id.
import assert from 'node:assert/strict';
import {readFileSync, readdirSync} from 'node:fs';
import {join, resolve} from 'node:path';
import {fileURLToPath} from 'node:url';
import {parseArgs} from 'node:util';

const assets=fileURLToPath(new URL('../../unity/MemeDuel/Assets/',import.meta.url));
const studio=join(assets,'Resources/Studio');
const {values}=parseArgs({options:{staged:{type:'string'}}});
const staged=values.staged && resolve(values.staged);

// Limits in metres (Unity X, Y up, Z), then triangle budget if the exporter sets one.
const small=[.65,.84,.60], toy=[1.20,1.10,1.13,3500], festival=[1.42,1.30,1.21];
const street=[2.301,1.251,1.151,1200], corner=[2.16,1.65,2.46,14000];
const specs=[
  ['ArcadeCabinet','Stick',small], ['PixelHeart','Icon',small],
  ['EmotePod','Head Drop',toy], ['CursorKey','Key Cursor',toy],
  ['SilkLantern','Tassel',small], ['LotusLight','Fire',small],
  ['MoonPavilion','Roof Lamp',festival], ['LotusPool','Fish Lotus Ripple',festival],
  ['ArcadeBlock','Lights',street], ['CanalEaves','Lights',street],
  ['SeaPearl','Lid Pearl',[1.10,.90,1.03,2400]], ['ClawCrab','Left Right',[1.16,.86,1.04,2400]],
  ['RubberDuck','Duck Flipper',toy], ['TreasureChest','Lid Gem',toy],
  ['RadarDish','Dish',[1.07,.975,1.01,2500]], ['RingPlanet','Planet Ring Moon',[1.09,.90,1,2500]],
  ['Saucer','Ship Ring Ray',toy], ['MiniRocket','Rocket Fire',toy],
  ['ReefLine','Lights',[2.301,1.251,1.13,1500]], ['OrbitStation','Lights',[2.301,1.252,1.13,1500]],
  ['PrizeArcade','Cable Claw Prize Sign',[2.16,1.60,2.46,13000]],
  ['SilkEaves','LanternL LanternC LanternR',[2.16,1.60,2.46,14000]],
  ['WaterMill','Wheel Flow Foam',corner], ['StarGate','Rotor Gimbal Core',corner]
];

const utf8=new TextDecoder('utf-8',{fatal:true});
const dot=(a,b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2];
const sub=(a,b)=>[a[0]-b[0],a[1]-b[1],a[2]-b[2]];
const cross=([x,y,z],[u,v,w])=>[y*w-z*v,z*u-x*w,x*v-y*u];
const near=(a,b)=>Math.hypot(...sub(a,b))<1e-5;
const zero=[0,0,0];

function decode(data) {
  let pos=0, triangles=0;
  const joints=new Map();
  const lo=[Infinity,Infinity,Infinity], hi=[-Infinity,-Infinity,-Infinity];
  const int=()=>data.readInt32LE((pos+=4)-4);
  const float=()=>data.readFloatLE((pos+=4)-4);
  function vector(){
    const p=[float(),float(),float()];
    assert(p.every(Number.isFinite),'Tọa độ hoặc pháp tuyến không hữu hạn');
    return p;
  }
  // BinaryReader.ReadString counts UTF-8 bytes, encoded seven bits per byte.
  function token(){
    let size=0;
    for(let shift=0;shift<=28;shift+=7){
      const octet=data.readUInt8(pos++);
      size+=(octet&127)*2**shift;
      if(octet<128){
        assert(size>0 && size<=data.length-pos,'Độ dài tên sai');
        const text=utf8.decode(data.subarray(pos,pos+size));
        pos+=size;
        assert(text.trim() && !text.includes('\0'),'Tên khớp hoặc màu rỗng');
        return text;
      }
    }
    throw Error('Độ dài tên vượt 5 byte');
  }
  assert.equal(int(),0x3141444d,'Thiếu chữ ký MDA1');
  const sections=int();
  assert(sections>0,'Không có khối lưới');
  for(let s=0;s<sections;s++){
    const name=token(), tag=name+'/'+token();
    pos+=3; // RGB
    const origin=vector(), nv=int(), ni=int();
    assert(nv>=3 && ni>0 && ni%3===0 && 24*nv+4*ni<=data.length-pos,tag+' • thiếu dữ liệu đỉnh hoặc chỉ số');
    const joint=joints.get(name)??{o:origin,points:[],inside:Infinity};
    assert(near(joint.o,origin),tag+' • cùng khớp có nhiều tâm xoay');
    joints.set(name,joint);
    const points=[], normals=[];
    for(let i=0;i<nv;i++){
      const p=vector(), n=vector();
      assert(Math.abs(dot(n,n)-1)<.002,tag+' • pháp tuyến không có độ dài 1');
      for(let k=0;k<3;k++){
        lo[k]=Math.min(lo[k],p[k]+origin[k]);
        hi[k]=Math.max(hi[k],p[k]+origin[k]);
      }
      points.push(p);
      joint.points.push(p);
      normals.push(n);
    }
    for(let i=0;i<ni;i+=3){
      const a=int(),b=int(),c=int();
      const x=points[a], y=points[b], z=points[c];
      if(!x||!y||!z)throw Error(tag+' • chỉ số ngoài lưới ở tam giác '+i/3);
      const face=cross(sub(y,x),sub(z,x));
      if(dot(face,face)<4e-24)throw Error(tag+' • tam giác suy biến '+i/3);
      if(Math.min(dot(face,normals[a]),dot(face,normals[b]),dot(face,normals[c]))<=0)
        throw Error(tag+' • chiều mặt ngược pháp tuyến ở tam giác '+i/3);
      if(name==='Rotor'||name==='Gimbal'){
        // Project all three vertices onto the centroid direction. The smallest
        // projection bounds the entire face from below, including its interior.
        const axis=x.map((v,k)=>v+y[k]+z[k]);
        joint.inside=Math.min(joint.inside,Math.min(dot(axis,x),dot(axis,y),dot(axis,z))/Math.hypot(...axis));
      }
    }
    triangles+=ni/3;
  }
  assert.equal(pos,data.length,'Có dữ liệu thừa sau lưới');
  return {joints,lo,hi,triangles};
}

// Conservative travel envelopes in metres, using the amplitudes in PropMotion.
// Keep the fine-grained triangle overlap checks in the Blender exporters.
const extent=(part,fn)=>part.points.reduce((m,p)=>Math.max(m,fn(p)),0);
const radius=part=>extent(part,p=>Math.hypot(...p));
function clearance(name,j){
  const center=(a,b)=>assert(near(j[a].o,j[b].o),a+' và '+b+' lệch tâm xoay');
  switch(name){
    case 'MiniRocket': center('Rocket','Fire');break;
    case 'Saucer': center('Ship','Ring');break;
    case 'RingPlanet': center('Planet','Moon');center('Planet','Ring');break;
    case 'PrizeArcade': {
      const {Cable,Claw,Prize}=j;
      assert(near(sub(Cable.o,Claw.o),[0,.175,0]),'Cáp và càng gắp phải cùng trục, cách 0,175 m');
      assert(Claw.o[1]-.34>extent(Claw,p=>-p[1]),'Càng gắp vượt mặt sân khi hạ');
      assert(Claw.o[1]-.34-extent(Claw,p=>-p[1])<Prize.o[1]+extent(Prize,p=>p[1]),'Càng gắp không với tới quà');
      break;
    }
    case 'SilkEaves': {
      // Unity rotates Z first. X tilt then leaves the horizontal reach unchanged.
      let previous=-Infinity;
      for(const lamp of [j.LanternL,j.LanternC,j.LanternR]){
        const reach=extent(lamp,([x,y])=>Math.abs(x)+Math.abs(y)*Math.sin(Math.PI/12));
        assert(lamp.o[1]>radius(lamp),'Tua đèn có thể chạm mặt sân');
        assert(lamp.o[0]-reach>previous,'Vùng lắc ±15° của hai đèn chồng nhau');
        previous=lamp.o[0]+reach;
      }
      break;
    }
    case 'WaterMill':
      assert(j.Wheel.o[1]>extent(j.Wheel,([x,y])=>Math.hypot(x,y)),'Bánh xe quay xuyên mặt sân');
      assert(j.Flow.o[1]-.122>extent(j.Flow,p=>-p[1]),'Dải nước đi xuyên mặt sân');
      break;
    case 'StarGate':
      center('Core','Gimbal');center('Core','Rotor');
      assert(1.13*radius(j.Core)+.035<j.Gimbal.inside,'Lõi khi nở có thể chạm vòng trong');
      assert(radius(j.Gimbal)<j.Rotor.inside,'Hai vòng quay có thể chạm nhau');
      break;
  }
}

function checkMesh(data,[name,pivots,[width,height,depth,budget=Infinity]]){
  const {joints,lo,hi,triangles}=decode(data);
  for(const key of ['Body',...pivots.split(' ')])assert(joints.has(key),'Thiếu khớp '+key);
  assert(near(joints.get('Body').o,zero),'Tâm Body lệch gốc');
  assert(Math.abs(lo[1])<.00011,'Chân mô hình lệch mặt sân');
  assert(triangles<=budget,'Vượt ngân sách '+budget+' tam giác');
  const size=sub(hi,lo);
  for(const [axis,max] of [width,height,depth].entries()){
    assert(size[axis]>.05&&size[axis]<=max+.0001,'Kiểm tra đơn vị mét và kích thước trục '+'XYZ'[axis]);
    if(axis!==1)assert(Math.abs(lo[axis]+hi[axis])<.3,'Mô hình lệch tâm theo trục '+'XYZ'[axis]);
  }
  if(pivots==='Lights')assert(Math.abs(size[0]-2.30)<.002,'Đoạn viền cần dài 2,30 m');
  if(width===2.16)assert(Math.max(-lo[0],hi[0])<=1.0801&&Math.max(-lo[2],hi[2])<=1.2301,'Công trình tràn khỏi góc sân');
  clearance(name,Object.fromEntries(joints));
  return triangles;
}

function checkGuids(){
  const files=new Map();
  const guid=path=>readFileSync(path,'utf8').match(/^guid: *([a-f0-9]{32})\s*$/im)?.[1].toLowerCase();
  for(const [name] of specs){
    const file=join(studio,name+'.bytes.meta');
    const id=guid(file);
    assert(id && !/^0+$/.test(id),file+' • thiếu GUID');
    assert(!files.has(id),file+' • GUID trùng với '+files.get(id));
    files.set(id,file);
  }
  for(const dirent of readdirSync(assets,{recursive:true,withFileTypes:true})){
    if(!dirent.isFile()||!dirent.name.endsWith('.meta'))continue;
    const path=join(dirent.parentPath,dirent.name);
    const match=files.get(guid(path));
    if(match && path!==match)throw Error(path+' • GUID trùng với '+match);
  }
}

function main(){
  const source=readFileSync(join(assets,'Scripts/Studio/FieldScenery.cs'),'utf8');
  const list=source.match(/\bpropMeshes\s*=\s*\{([^}]+)\}/)?.[1];
  assert(list,'Không tìm thấy propMeshes trong FieldScenery.cs');
  assert.deepEqual([...list.matchAll(/"([^"]+)"/g)].map(m=>m[1]),specs.map(([k])=>k),
    'Tên hoặc thứ tự mô hình khác FieldScenery.cs. Rà lại cả PropMotion.cs và FieldSounds.cs.');
  const candidates=new Set(staged?readdirSync(staged).filter(f=>f.endsWith('.bytes')):[]);
  if(staged)assert(candidates.size>0,'Thư mục thử không chứa .bytes');
  let total=0;
  for(const spec of specs){
    const file=spec[0]+'.bytes';
    const from=candidates.delete(file)?staged:studio;
    try{total+=checkMesh(readFileSync(join(from,file)),spec);}
    catch(error){throw Error(file+' • '+error.message);}
  }
  assert(!candidates.size,'Chưa khai báo trong danh sách trang trí • '+[...candidates].join(', '));
  checkGuids();
  console.log('Đạt • '+specs.length+' mô hình • '+total+' tam giác trước khi lặp viền • GUID và khớp chuyển động hợp lệ');
}
try{main();}catch(error){console.error(error.message);process.exitCode=1;}
