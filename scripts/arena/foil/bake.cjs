// Bake coverage data for approved public prints. Training, inference and file IO
// never happen in the player. Keep source art, crops and metadata read-only.
const path = require('node:path');
const fs = require('node:fs');
const {createHash} = require('node:crypto');
const assert = require('node:assert/strict');
const {createRequire} = require('node:module');
const work = process.env.MD_COATING;
assert(work && path.isAbsolute(work), 'MD_COATING must be a separate tools directory');
const load = createRequire(path.join(work,'package.json'));
const ort = load('onnxruntime-node');
const jpeg = load('jpeg-js');
const {PNG} = load('pngjs');
const read = f => JSON.parse(fs.readFileSync(f, 'utf8'));
const sum = b => createHash('sha256').update(b).digest('hex');
const source=read('arena/data/source.json').cards;
const review=read('arena/data/studio-art.json');
const plan=read('arena/data/illustrations.json');
const masks=fs.readFileSync('unity/MemeDuel/Assets/Scripts/Illustrations/SpotlightMask.cs','utf8');
const contours = new Map();
for(const [,code,shape] of masks.matchAll(/new SpotlightMask\("([A-Z0-9-]+)", (\w+)/g)) {
  if (shape==='null') continue;
  const body=masks.split('int[][] '+shape+' = {')[1].split('};')[0].replace(/\/\/[^\n]*/g,'');
  const polys=Array.from(body.matchAll(/new\[\]\s*\{([^}]+)\}/g), m=>m[1].match(/\d+/g).map(Number));
  assert(polys.length && polys.every(p=>p.length>=6&&p.length%2===0), code);
  contours.set(code,polys);
}
// Original hand traces in SpotlightMask.cs use half-pixels in a 600 by 600 print.
const S=768, N=256;
function trace(polys) {
  const target=new Float32Array(S*S);
  for (let y=0;y<S;y++) {
    const line=(y+.5)*1200/S;
    const hits=[];
    for (const poly of polys) {
      for(let j=0,k=poly.length-2;j<poly.length;k=j,j+=2) {
        const a=poly[j+1], b=poly[k+1];
        if ((a>line)!==(b>line)) hits.push((poly[j]+(poly[k]-poly[j])*(line-a)/(b-a))*S/1200);
      }
    }
    hits.sort((a,b)=>a-b);
    for(let j=1;j<hits.length;j+=2) target.fill(1,y*S+Math.max(0, Math.round(hits[j-1])),y*S+Math.min(S,Math.round(hits[j])));
  }
  return target;
}
function tensor({data,width,height}) {
  const mean=[.485,.456,.406], std=[.229,.224,.225], input=new Float32Array(3*S*S);
  for(let y=0;y<S;y++) {
    const dy=Math.max(0,(y+.5)*height/S-.5), top=Math.floor(dy), t=dy-top;
    for(let x=0;x<S;x++) {
      const dx=Math.max(0,(x+.5)*width/S-.5), left=Math.floor(dx), l=dx-left;
      const a=4*(top*width+left), b=a+(left<width-1?4:0);
      const row=top<height-1?width*4:0;
      for(let c=0;c<3;c++){
        const value=(data[a+c]*(1-l)+data[b+c]*l)*(1-t)+(data[a+row+c]*(1-l)+data[b+row+c]*l)*t;
        input[c*S*S+y*S+x]=(value/255-mean[c])/std[c];
      }
    }
  }
  return new ort.Tensor('float32',input,[1,3,S,S]);
}
function coverage(prob) {
  const bytes=Buffer.alloc(4*N*N,255);
  let fraction=0;
  for(let i=0;i<N*N;i++){
    const src=3*((i%N)+S*Math.floor(i/N));
    let a=0;
    for(let u=0;u<3;u++)for(let v=0;v<3;v++)a+=prob[src+u+v*S];
    // 6-bit alpha steps preserve the antialiased silhouette and save space.
    bytes[4*i+3]=Math.round(Math.round(a*7)*255/63);
    fraction+=bytes[4*i+3];
  }
  return {fraction:Number((fraction/255/N/N).toFixed(4)),payload:PNG.sync.write({width:N,height:N,data:bytes},{colorType:4,inputColorType:6,deflateLevel:9}).toString('base64')};
}
const scenes=read('scripts/arena/foil/scenes.json');
// Screenshots and panels have no single unambiguous silhouette. The hand
// selected subject is their text, bright highlights or central panel.
function sceneMask(scene, data) {
  const alpha=trace(scene.areas.map(p=>p.map(n=>n*1.2)));
  if(scene.select==='ink'){
    const values=data.data;
    for(let i=0;i<S*S;i++){
      const value=Math.max(values[i],values[i+S*S],values[i+2*S*S]);
      alpha[i]*=Math.min(1,Math.max(0,(value-.23)*1.15));
    }
  }
  return alpha;
}
async function bake(){
  const model=path.join(work,'birefnet_lite_768_fp16w.onnx');
  assert.equal(sum(fs.readFileSync(model)),'120ac2a3a0830a7156b5a3074d07000e0220def3b9ca68d55626b6c90a5e9b61');
  const provider=process.env.MD_MASK_BACKEND||'cpu';
  const session=await ort.InferenceSession.create(model,{executionProviders:[provider],intraOpNumThreads:4,interOpNumThreads:1,executionMode:'sequential',enableMemPattern:false,logSeverityLevel:3});
  console.log('Mask generator',provider,session.inputNames,session.outputNames);
  const out=path.join(work, 'subjects');
  fs.mkdirSync(out,{recursive:true});
  const grades=['UR','SR'];
  const chosen=source.filter(c=>grades.includes(c.rarity)&&!c.held&&plan[c.code]?.mode!=='pending').sort((a,b)=>grades.indexOf(a.rarity)-grades.indexOf(b.rarity));
  let count=0;
  const start=performance.now();
  for (const c of chosen){
    const {art,code}=c;
    assert.match(art,/^[a-z0-9-]+$/); assert.match(code,/^[A-Z0-9-]+$/);
    const b=fs.readFileSync('unity/MemeDuel/Assets/StreamingAssets/Art/'+art+'.jpg');
    assert.equal(sum(b),review[code].jpeg,code+' print mismatch');
    const filename=path.join(out, code+'.json');
    const line=contours.get(code);
    if(!line&&!scenes[code]&&fs.existsSync(filename)){
      const old=read(filename);
      if(old.source==='birefnet'&&old.art===art&&old.sha===sum(b))continue;
    }
    let probability;
    if(line) probability=trace(line);
    else {
      const data=tensor(jpeg.decode(b,{useTArray:true,maxResolutionInMP:1}));
      if(scenes[code]){
        probability=sceneMask(scenes[code],data);
        data.dispose();
      } else {
        const result=await session.run({[session.inputNames[0]]:data});
        const raw=result[session.outputNames[0]];
        assert.equal(raw.data.length,S*S);
        probability=raw.data.map(t=>1/(1+Math.exp(-t)));
        raw.dispose(); data.dispose();
      }
    }
    const info=coverage(probability);
    const entry={code,art,sha:sum(b),source:line?'trace':scenes[code]?'scene':'birefnet',...info};
    fs.writeFileSync(filename,JSON.stringify(entry));
    count++;
    if(count<=4||count%10===0)console.log(count,code,info.fraction,entry.source,info.payload.length,'bytes',Math.round(performance.now()-start),'ms');
    if(count===Number(process.env.MD_LIMIT))break;
  }
  console.log(count,'new of',chosen.length,'cards');
  await session.release();
}
bake().catch(e=>{console.error(e);process.exitCode=1});
