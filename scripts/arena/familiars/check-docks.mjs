// node scripts/arena/familiars/check-docks.mjs [--glb arena/out/guide/companions]
// Read only. The Unity assets are enough for CI. With --glb, compare the
// actual files delivered to the gallery, not a newly converted copy.
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {join} from 'node:path';
import {fileURLToPath} from 'node:url';
import {parseArgs} from 'node:util';

const assets=fileURLToPath(new URL('../../../unity/MemeDuel/Assets/',import.meta.url));
const studio=join(assets,'Resources/Studio');
const {values:{glb}}=parseArgs({options:{glb:{type:'string'}}});
const source=file=>readFileSync(join(assets,'Scripts',file+'.cs'),'utf8');
function names(file,id){
  const block=source(file).match(new RegExp('\\b'+id+'\\s*=\\s*\\{([^}]+)\\}'))?.[1];
  assert(block,file+' • không thấy '+id);
  return Array.from(block.matchAll(/"([^"]+)"/g),m=>m[1]);
}

// Stable save and LAN order. One characteristic finish per model catches
// swapping the actual .bytes files without changing their names or GUIDs.
const models=['ArcadeDock','SilkDock','CoralDock','OrbitDock'];
const pigments=['PadMat','FestGold','Lagoon','OdGold'];
const labels=names('Studio/Podiums','dockNames');
const joints=['Body','Meter','Pulse'];
const sub=(a,b)=>a.map((v,k)=>v-b[k]);
const cross=([x,y,z],[u,v,w])=>[y*w-z*v,z*u-x*w,x*v-y*u];
const dot=(a,b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2];
const near=(a,b)=>Math.abs(a-b)<1e-6;

// Test the whole swept face, not just vertices. Clip above the pet's floor
// at maximum Pulse lift. Meter yaw about Y preserves this radial clearance.
// The nearest point on a convex polygon is on an edge or inside the face.
function clearance(points,level){
  const rim=[];
  for(const [i,a] of points.entries()){
    const b=points[(i+1)%3];
    if(a[1]>=level)rim.push(a);
    if((a[1]-level)*(b[1]-level)<0){
      const t=(level-a[1])/(b[1]-a[1]);
      rim.push(a.map((v,k)=>v+(b[k]-v)*t));
    }
  }
  let left=false,right=false,distance=Infinity;
  for(const [i,[x,,z]] of rim.entries()){
    const [u,,v]=rim[(i+1)%rim.length],dx=u-x,dz=v-z;
    left ||= x*v>z*u;
    right ||= x*v<z*u;
    const t=Math.min(1,Math.max(0,-(x*dx+z*dz)/(dx*dx+dz*dz||1)));
    distance=Math.min(distance,Math.hypot(x+t*dx,z+t*dz));
  }
  // Both signs occur outside. With neither sign the polygon is edge-on.
  return left!==right?0:distance;
}

function gallery(model,style){
  const file=readFileSync(join(glb,model+'.glb'));
  const u=i=>file.readUInt32LE(i),bin=28+u(12);
  assert(u(0)===0x46546c67&&u(4)===2&&u(8)===file.length&&u(16)===0x4e4f534a,'GLB sai đầu tệp');
  assert(u(bin-4)===0x004e4942&&bin+u(bin-8)===file.length,'GLB thiếu dữ liệu lưới');
  const doc=JSON.parse(file.toString('utf8',20,bin-8));
  assert.deepEqual(doc.nodes.map(n=>n.name),[model,...joints]);
  const root=doc.nodes[0];
  assert.deepEqual(root.children,[1,2,3]);
  assert.equal(root.extras.style,style);
  assert.equal(root.extras.label,labels[style]);
  function data(index,count,type){
    const a=doc.accessors[index],view=doc.bufferViews[a.bufferView];
    assert(a.type===type&&a.count===count&&view.buffer===0&&!view.byteStride);
    const Buf=type==='VEC3'?Float32Array:a.componentType===5123?Uint16Array:Uint32Array;
    assert.equal(a.componentType,type==='VEC3'?5126:Buf===Uint16Array?5123:5125);
    const n=count*(type==='VEC3'?3:1),offset=(view.byteOffset||0)+(a.byteOffset||0);
    assert(view.byteLength===n*Buf.BYTES_PER_ELEMENT&&offset+view.byteLength<=file.length-bin);
    return new Buf(file.buffer,file.byteOffset+bin+offset,n);
  }
  const pending=doc.nodes.slice(1).flatMap(node=>{
    assert(!node.matrix&&node.translation?.length===3&&node.translation.every(v=>v===0),'GLB lệch tâm '+node.name);
    assert.deepEqual(node.rotation,[0,0,0,1]);
    assert.deepEqual(node.scale,[1,1,1]);
    return doc.meshes[node.mesh].primitives.map(p=>({joint:node.name,p,mat:doc.materials[p.material]}));
  });
  return {
    section(joint,finish,color,nv,ni){
      const i=pending.findIndex(e=>e.joint===joint&&e.mat.name===model+' · '+finish&&e.mat.extras.sourceRGB===color);
      assert(i>=0,'GLB thiếu hoặc sai màu '+joint+'/'+finish);
      const [{p,mat}]=pending.splice(i,1);
      assert(p.mode===4&&mat.extras.seatTrim===(finish==='Beam'),'GLB sai mặt hoặc màu đội');
      return {v:data(p.attributes.POSITION,nv,'VEC3'),n:data(p.attributes.NORMAL,nv,'VEC3'),ix:data(p.indices,ni,'SCALAR')};
    },
    done(){assert(!pending.length,'GLB thừa lưới');}
  };
}

function check(model,style){
  const data=readFileSync(join(studio,model+'.bytes')),copy=glb?gallery(model,style):null;
  let at=0,vertices=0,triangles=0,contact=false,gap=Infinity,bottom=Infinity;
  const int=()=>data.readInt32LE((at+=4)-4);
  const num=()=>data.readFloatLE((at+=4)-4);
  const xyz=()=>[num(),num(),num()];
  // All four Blender writers use one-byte lengths for short ASCII tags.
  function tag(){
    const n=data[at++];
    assert(n>0&&n<128&&at+n<=data.length,'Sai tên khớp hoặc màu');
    const name=data.toString('utf8',at,at+n);
    at+=n;
    return name;
  }
  assert.equal(int(),0x3141444d,'Thiếu MDA1');
  const count=int(),parts=new Set(),palette=new Set();
  for(let i=0;i<count;i++){
    const joint=tag(),finish=tag(),color=data.subarray(at,at+3).join(',');
    at+=3;
    const lift=joint==='Pulse' ? .04 : 0,label=joint+'/'+finish;
    assert(joints.includes(joint)&&xyz().every(v=>v===0),'Tâm khớp sai • '+label);
    parts.add(joint);palette.add(finish);
    const nv=int(),ni=int();
    assert(nv>=3&&ni>0&&ni%3===0&&at+24*nv+4*ni<=data.length,'Thiếu lưới • '+label);
    const mesh=copy?.section(joint,finish,color,nv,ni);
    const points=[],normals=[];
    for(let j=0;j<nv;j++){
      const p=xyz(),n=xyz(),len=Math.hypot(...n);
      assert(Math.abs(len-1)<.001&&Math.hypot(p[0],p[2])<=1.150001&&p[1]+lift<=.400001,'Sai pháp tuyến hoặc kích thước • '+label);
      bottom=Math.min(bottom,p[1]);
      points.push(p);normals.push(n);
      // Conversion reflects Z and normalizes the packed normals.
      if(mesh)for(let k=0;k<3;k++){
        const sign=k===2?-1:1;
        assert(mesh.v[3*j+k]===sign*p[k]&&near(mesh.n[3*j+k],sign*n[k]/len),'GLB lệch đỉnh hoặc pháp tuyến • '+label);
      }
    }
    for(let j=0;j<ni;j+=3){
      const a=int(),b=int(),c=int();
      assert(Math.min(a,b,c)>=0&&Math.max(a,b,c)<nv,'Chỉ số vượt lưới • '+label);
      const tri=[points[a],points[b],points[c]],normal=cross(sub(tri[1],tri[0]),sub(tri[2],tri[0]));
      assert([a,b,c].every(v=>dot(normal,normals[v])>0),'Mặt suy biến hoặc ngược • '+label);
      if(mesh)assert(mesh.ix[j]===a&&mesh.ix[j+1]===c&&mesh.ix[j+2]===b,'GLB lệch tam giác • '+label);
      if(joint==='Body'&&normal[1]>0&&tri.every(p=>near(p[1],.28)))
        contact ||= tri.every(([x,,z],k)=>x*tri[(k+1)%3][2]-z*tri[(k+1)%3][0]<=1e-9);
      if(tri.some(p=>p[1]+lift>.281))gap=Math.min(gap,clearance(tri,.281-lift));
    }
    vertices+=nv;triangles+=ni/3;
  }
  copy?.done();
  assert.equal(at,data.length,'Dữ liệu thừa');
  assert.equal(parts.size,3,'Thiếu khớp chuyển động');
  assert(palette.has('Beam')&&palette.has(pigments[style]),'Sai bảng màu hoặc nhầm mẫu bệ');
  assert(contact&&near(bottom,0),'Thiếu điểm tựa ở 0,28 m hoặc chân bệ lệch mặt sân');
  assert(gap>=.77&&Number.isFinite(gap),'Vướng linh thú khi nhấn bệ • '+gap+' m');
  assert(triangles<=5000,'Quá 5.000 tam giác');
  console.log(model+' • '+vertices+' đỉnh • '+triangles+' tam giác • khoảng trống '+gap.toFixed(4)+' m');
}

try{
  assert.deepEqual(names('Studio/Podiums','dockMeshes'),models);
  assert.deepEqual(names('Familiars/DuelFamiliar.Export','ids').slice(4),['Turbo','Lion','Octopus','Luna']);
  assert.deepEqual(names('Studio/FieldSurrounds','names'),['Toàn cầu','Phố đèn lồng','Vịnh san hô','Trạm quỹ đạo']);
  assert.equal(labels.length,models.length);
  const ids=new Set();
  for(const [i,model] of models.entries()){
    const meta=readFileSync(join(studio,model+'.bytes.meta'),'utf8');
    const id=meta.match(/^guid: *([a-f0-9]{32})\s*$/m)?.[1];
    assert(id&&!/^0+$/.test(id)&&!ids.has(id),model+' • thiếu hoặc trùng GUID');
    ids.add(id);
    try{check(model,i);}catch(e){throw Error(model+' • '+e.message);}
  }
  console.log('Đạt • 4 bệ Unity'+(glb?' và 4 GLB khớp từng đỉnh, mặt, màu và khớp xoay':''));
}catch(error){console.error(error.message);process.exitCode=1;}
