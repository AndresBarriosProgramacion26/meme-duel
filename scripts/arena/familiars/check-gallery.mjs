// Check the actual offline room with no web server or network. Run after gallery.mjs.
import assert from 'node:assert/strict';
import {existsSync} from 'node:fs';
import {resolve} from 'node:path';
import {pathToFileURL} from 'node:url';
import {chromium} from '@playwright/test';

const file=resolve(process.argv[2]??resolve(import.meta.dirname,'../../../arena/out/guide/Linh-thu-3D.html'));
const executablePath=[process.env.MEME_CHROMIUM,chromium.executablePath(),
  'C:/Program Files/Google/Chrome/Application/chrome.exe',
  'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(f=>f&&existsSync(f));
const sizes=[[320,568],[360,640],[390,844],[430,850],[520,760],[667,375],[740,730],[741,850],
  [812,375],[980,1150],[981,672],[1024,768],[1152,680],[1366,768],[1536,864],[1920,1080]];
const angles=[-9,0,7,14,22,30,38,45,52,60,65,70,78];

// These functions run in the generated document using its own decoded models,
// joint transforms, tilt interpolation and live DOM dimensions.
function envelopes(angles){
  const clouds=models.map(obj=>{
    const size=new DataView(obj.bin.buffer).getUint32(12,true);
    const doc=JSON.parse(new TextDecoder().decode(new Uint8Array(obj.bin.buffer,20,size)));
    return obj.parts.flatMap(({index,primitives})=>primitives.map((pr,j)=>{
      const mesh=doc.meshes[doc.nodes[index].mesh];
      const n=doc.accessors[mesh.primitives[j].attributes.POSITION].count;
      const floats=(offset,count)=>new Float32Array(obj.bin.buffer,obj.bin.byteOffset+offset,count);
      const xyz=floats(pr.pos,n*3).slice();
      if(obj.id<8){
        const normals=floats(pr.normal,n*3),finish=floats(pr.finish,n*2);
        for(let k=0;k<n*3;k++)xyz[k]+=normals[k]*finish[Math.floor(k/3)*2];
      }
      return {index,xyz};
    }));
  });
  return angles.map(tilt=>{
    const h=Math.sin(tilt*rad),a=Math.cos(tilt*rad),aim=roomFocus(tilt);
    let top=0,bottom=0,side=0;
    for(const obj of models){
      // A combined bound for all characters and all stands covers every pairing.
      // Dock reactions use the same motion with an optional delay on contact.
      for(let cue=0;cue<(obj.id<8?3:1);cue++)for(let frame=0;frame<98;frame++){
        const pose=poseAt(obj,cue,frame,tilt);
        for(const {index,xyz} of clouds[obj.id]){
          const m=pose[index];
          if(!m)continue;
          for(let i=0;i<xyz.length;i+=3){
            const u=xyz[i],v=xyz[i+1],w=xyz[i+2];
            const x=m[0]*u+m[4]*v+m[8]*w+m[12];
            const y=m[1]*u+m[5]*v+m[9]*w+m[13]-aim;
            const z=m[2]*u+m[6]*v+m[10]*w+m[14];
            // As yaw changes the point sweeps a horizontal circle. Project the
            // two ends in depth for Y and the tangent for X (ink.js shader).
            const r=Math.sqrt(x*x+z*z),q=1-.107*y*h,t=.107*r*a;
            const front=(y*a-r*h)/(q-t),back=(y*a+r*h)/(q+t);
            top=Math.max(top,front,back);
            bottom=Math.max(bottom,-front,-back);
            side=Math.max(side,r/Math.sqrt(q*q-t*t));
          }
        }
      }
    }
    return {tilt,top,bottom,side};
  });
}

function margins(samples){
  const stage=canvas.getBoundingClientRect(),w=canvas.clientWidth,h=canvas.clientHeight;
  const title=document.querySelector('#scene .title'),controls=$('camera');
  const buttons=controls.getBoundingClientRect(),hint=$('hint').getBoundingClientRect();
  const saved=[$('name').textContent,$('set').textContent];
  let min=Infinity;
  for(const pet of db.slice(0,8))for(const dock of db.slice(8)){
    $('name').textContent=pet.label;
    $('set').textContent=dock.note;
    const label=title.getBoundingClientRect();
    min=Math.min(min,buttons.left-label.right);
    for(const {tilt,top,bottom,side} of samples){
      const {scale,shift}=roomProjection(w,h,tilt,title,controls);
      const high=stage.top+h*(1-shift-top*scale)/2;
      const low=stage.top+h*(1-shift+bottom*scale)/2;
      const gutter=(w-h*scale*side)/2;
      min=Math.min(min,gutter,high-stage.top,hint.top-low,
        Math.max(high-buttons.bottom,buttons.left-(stage.right-gutter)),
        Math.max(high-label.bottom,stage.left+gutter-label.right));
    }
  }
  [$('name').textContent,$('set').textContent]=saved;
  return min;
}

const browser=await chromium.launch({executablePath,headless:true,args:['--mute-audio','--use-angle=swiftshader']});
try{
  const page=await browser.newPage({reducedMotion:'reduce'});
  const errors=[];
  page.on('pageerror',e=>errors.push(e.message));
  page.on('console',msg=>{if(msg.type()==='error')errors.push(msg.text())});
  await page.route(/^https?:/,route=>{errors.push(route.request().url());return route.abort()});
  await page.goto(pathToFileURL(file).href);
  await page.waitForFunction(()=>$('petfile').hasAttribute('href')||$('status').textContent.includes('Chưa mở'));
  assert.deepEqual(errors,[]);
  await page.evaluate(()=>document.fonts.ready);
  const assets=await page.evaluate(()=>[models.length,models.reduce((n,m)=>n+m.tracks.length,0)]);
  assert.deepEqual(assets,[12,20]);
  const samples=await page.evaluate(envelopes,angles);
  let gap=Infinity;
  for(const [width,height] of sizes){
    await page.setViewportSize({width,height});
    const px=await page.evaluate(margins,samples);
    assert(px>=5,width+' × '+height+' clearance only '+px+' px');
    gap=Math.min(gap,px);
  }
  // Check actual depth picking in the shaded viewer as well as the math.
  await page.setViewportSize({width:1366,height:850});
  const hits=await page.evaluate(()=>{
    choose(5,9);
    const pick=(x,y)=>renderer.draw(mate,stand,0,0,cam,false,{x,y});
    return [14,60].map(tilt=>{
      view(-9,tilt,1);
      return [pick(.5,.46),pick(.5,.825),pick(.1,.225)];
    });
  });
  assert.deepEqual(hits,[[0,3,-1],[0,3,-1]]);
  assert.deepEqual(errors,[]);
  console.log('Offline gallery OK · 32 pairs · '+sizes.length+' viewports · '+angles.length+
    ' elevations · '+gap.toFixed(1)+' px minimum · actor, stand and empty picks');
}finally{
  await browser.close();
}
