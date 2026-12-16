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
    const crop = !!plan[code]?.sourceRegion;
    assert.equal(crop,Object.hasOwn(limited,art),code+' · sai vùng ảnh');
    if (crop) {
      assert.equal(limited[art].code, code);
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

export function publishedCards(root) {
  return {
    name:'publish-reviewed-card-art',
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
