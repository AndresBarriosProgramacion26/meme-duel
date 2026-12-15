// Read the two independently encoded JPEGs at 1:1. A half-pixel Y offset
// silently averages adjacent rows even if the CSS width and height are correct.
import assert from 'node:assert/strict';
import {readFileSync, existsSync} from 'node:fs';
import {resolve, join} from 'node:path';
import {parseArgs} from 'node:util';
import {fileURLToPath} from 'node:url';
import {chromium} from '@playwright/test';

const root=fileURLToPath(new URL('../../',import.meta.url));
const {values}=parseArgs({options:{assets:{type:'string'},prints:{type:'string'},codes:{type:'string'}}});
const assets=resolve(values.assets??join(root,'unity/MemeDuel/Assets/StreamingAssets'));
const prints=resolve(values.prints??join(assets,'Print'));
const specs=JSON.parse(readFileSync(join(root,'arena/data/illustrations.json'),'utf8'));
const wanted=values.codes?new Set(values.codes.split(',').map(code=>code.trim())):null;
const cards=JSON.parse(readFileSync(join(root,'arena/out/guide/library.json'),'utf8')).cards
  .map(c=>c.original)
  .filter(c=>specs[c.code]?.mode!=='pending'&&(!wanted||wanted.has(c.code)));
assert(cards.length>0,'Không có ảnh để đối chiếu');
if(wanted)assert.equal(cards.length,wanted.size,'Có mã sai hoặc lá vẫn chờ ảnh');

const executablePath=[process.env.MEME_CHROMIUM,chromium.executablePath(),'C:/Program Files/Google/Chrome/Application/chrome.exe','C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(p=>p&&existsSync(p));
const browser=await chromium.launch({executablePath,headless:true});
const results=[];
try {
  const page=await browser.newPage({offline:true});
  for (const {code,id,art} of cards) {
    const data=[join(assets,'Art',(art||id)+'.jpg'),join(prints,code+'.jpg')].map(p=>readFileSync(p,'base64'));
    const stats=await page.evaluate(async ([source,printCode,images])=>{
      async function decode(input,width,height) {
        const image=new Image();
        image.src='data:image/jpeg;base64,'+input;
        await image.decode();
        if(image.naturalWidth!==width||image.naturalHeight!==height)
          throw Error(printCode+' • sai kích thước '+image.naturalWidth+'×'+image.naturalHeight);
        const canvas=document.createElement('canvas');
        canvas.width=width;
        canvas.height=height;
        const ctx=canvas.getContext('2d',{willReadFrequently:true});
        ctx.drawImage(image,0,0);
        const pixels=ctx.getImageData(0,0,width,height).data;
        canvas.width=0;
        return (x,y)=>{
          const i=(y*width+x)*4;
          return .299*pixels[i]+.587*pixels[i+1]+.114*pixels[i+2];
        };
      }
      const [art,print]=await Promise.all([decode(images[0],600,600),decode(images[1],660,1062)]);
      const row={source,code:printCode,n:0,same:0,blend:0,high:0,highSame:0,highBlend:0};
      // Stay clear of the frame. Check 37 × 37 points on every face.
      for(let y=12;y<589;y+=16)for(let x=12;x<589;x+=16) {
        const a=art(x,y),b=art(x,y+1),p=print(x+30,y+122);
        const same=Math.abs(a-p),blend=Math.abs(.5*(a+b)-p);
        row.n++;row.same+=same;row.blend+=blend;
        if(Math.abs(a-b)>60){row.high++;row.highSame+=same;row.highBlend+=blend}
      }
      return row;
    },[specs[code]?.mode||'base',code,data]);
    results.push(stats);
  }
} finally {await browser.close()}

function summarize(rows) {
  const sum=key=>rows.reduce((n,r)=>n+r[key],0);
  const avg=(key,count)=>sum(count)?+(sum(key)/sum(count)).toFixed(4):null;
  return {cards:rows.length,samples:sum('n'),mae:avg('same','n'),blendMAE:avg('blend','n'),
    high:sum('high'),highMAE:avg('highSame','high'),highBlendMAE:avg('highBlend','high'),
    single:rows.filter(r=>r.same<r.blend).length};
}
const summary=summarize(results);
for(const [name,rows] of Object.entries(Object.groupBy(results,r=>r.source)))
  console.log(name,JSON.stringify(summarize(rows)));
console.log('Tổng',JSON.stringify(summary));
// Very smooth artwork can have zero high-contrast samples. Avoid declaring a
// winner from JPEG noise alone. Also catch an isolated stale print in the pack.
const bad=results.filter(r=>r.same/r.n>6||r.high>=3&&r.highSame>=r.highBlend);
assert(!bad.length,'Kiểm tra lại bản in '+bad.map(r=>r.code).join(', '));
if(summary.high>=10)assert(summary.highMAE<6&&summary.highMAE<summary.highBlendMAE,
  'Bản in lệch hàng so với ảnh gốc');
