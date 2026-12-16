// A Pages build must be safe even in a checkout containing unpublished
// alternates. Keep authoring paths on disk, out of both Vite and its output.
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { lstatSync, readFileSync, realpathSync } from 'node:fs';
import { join, resolve } from 'node:path';

export const sha = bytes => createHash('sha256').update(bytes).digest('hex');

export function webPictures(root) {
  const read = path => JSON.parse(readFileSync(resolve(root,path+'.json'),'utf8'));
  const { cards } = read('arena/data/source');
  const plan = read('arena/data/illustrations');
  const review = read('arena/data/meme-review');
  const prints = read('arena/data/studio-art');
  const pending = read('src/cards/pending-art');
  const limited = read('src/cards/web-frames');
  const files = new Map();
  const pictures = new Set();
  const crops = new Set();
  for (const {id,code,art,held} of cards) {
    const omit = !!held || plan[code]?.mode === 'pending';
    const evidence = review[code];
    assert.equal(omit, Object.hasOwn(pending,id), code+' · danh sách chờ ảnh');
    assert.equal(omit, evidence.sha256 === null, code+' · trạng thái nguồn ảnh');
    if (omit) continue;
    assert.match(art,/^[a-z0-9-]+$/);
    const crop = !!plan[code];
    assert.equal(crop,Object.hasOwn(limited,art),code+' · sai vùng ảnh');
    if (crop) {
      assert.equal(limited[art].code, code);
      assert.equal(limited[art].image, prints[code].jpeg, code+' · lệch khung đã duyệt');
      crops.add(art);
    }
    const path = crop ? 'cards/frames/'+art+'.jpg' : 'cards/'+art+'.webp';
    const digest = crop ? limited[art].image : evidence.sha256;
    if (files.has(path)) assert.equal(files.get(path),digest);
    files.set(path,digest);
    pictures.add(art);
  }
  assert.deepEqual([...pictures].sort(),read('src/cards/web-pictures'));
  assert.deepEqual([...crops].sort(),Object.keys(limited).sort());
  return files;
}

// Keep masks as separate, lazy assets. An entry is tied to a specific
// approved print, never to a user import or an arbitrary path from the URL.
export function webCoatings(root) {
  const read = file => JSON.parse(readFileSync(resolve(root,file+'.json'),'utf8'));
  const cards=read('arena/data/source').cards;
  const plan=read('arena/data/illustrations');
  const prints=read('arena/data/studio-art');
  const approved=read('src/cards/web-frames');
  const originals=read('arena/data/meme-review');
  const bytes=new Map();
  for(const rarity of ['SR','UR']){
    const batch=read('arena/assets/foil/'+rarity.toLowerCase());
    const valid=cards.filter(c=>c.rarity===rarity && !c.held && plan[c.code]?.mode!=='pending');
    assert.equal(Object.keys(batch).length,valid.length,'Stale '+rarity+' mask set');
    for(const {id,code,art} of valid){
      const row=batch[id];
      assert.match(id,/^[a-z0-9-]+$/);
      assert(row && row.code===code && row.art===art,code+' · mask ID');
      assert.equal(row.sha,prints[code].jpeg,code+' · mask print');
      if(plan[code])assert.equal(approved[art].image,row.sha,code+' · frame changed');
      else assert.equal(sha(readFileSync(join(root,'public/cards',art+'.webp'))),originals[code].sha256,code+' · source changed');
      const data=Buffer.from(row.payload,'base64');
      assert(data.length<100000 && data.subarray(0,8).toString('hex')==='89504e470d0a1a0a' &&
        data.readUInt32BE(16)===256 && data.readUInt32BE(20)===256 && data[25]===4,code+' · invalid mask');
      bytes.set('foil/'+id+'.png',data);
    }
  }
  return bytes;
}

export function publishedCoatings(root) {
  return {
    name:'publish-foil-masks',
    configureServer(server) {
      let masks;
      const prefix=server.config.base+'foil/';
      server.middlewares.use((request,response,next)=>{
        const path=(request.url||'').split('?')[0];
        if(!path.startsWith(prefix))return next();
        const item=path.slice(prefix.length);
        if(!/^[a-z0-9-]+\.png$/.test(item))return next();
        masks??=webCoatings(root);
        const body=masks.get('foil/'+item);
        if(!body)return next();
        response.setHeader('Content-Type','image/png');
        response.setHeader('Cache-Control','no-cache');
        response.end(body);
      });
    },
    generateBundle() {
      for(const [fileName,source] of webCoatings(root))this.emitFile({type:'asset',fileName,source});
    }
  };
}

export function publishedCards(root) {
  const frames=JSON.parse(readFileSync(join(root,'src/cards/web-frames.json'),'utf8'));
  return {
    name:'publish-reviewed-card-art',
    // Old static mockups do not use publishedImage(). Resolve their local URLs
    // before Vite prefixes the deployment base, leaving external URLs untouched.
    transformIndexHtml: {
      order:'pre',
      handler(html) {
        return html.replace(/(\b(?:src|href)=["']\/cards\/)([a-z0-9-]+)\.webp(?=["'])/g,
          (url,prefix,key)=>Object.hasOwn(frames,key)?prefix+'frames/'+key+'.jpg':url);
      }
    },
    apply:'build',
    generateBundle() {
      const base=realpathSync(join(root,'public'));
      for (const [fileName,hash] of webPictures(root)) {
        const file=resolve(base,fileName);
        assert.equal(realpathSync(file),file,'Đường dẫn không trực tiếp '+fileName);
        assert(lstatSync(file).isFile(),fileName);
        const source=readFileSync(file);
        assert.equal(sha(source),hash,'Ảnh đã đổi, cần đối chiếu lại '+fileName);
        this.emitFile({type:'asset',fileName,source});
      }
    },
  };
}
