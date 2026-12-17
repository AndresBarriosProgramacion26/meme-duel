// Check the directory that is actually going into upload-pages-artifact.
import assert from 'node:assert/strict';
import { readFileSync, readdirSync, lstatSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { sha, webPictures, webCoatings } from './pages-art.mjs';

const root=resolve(import.meta.dirname,'../..');
const site=resolve(process.argv[2] || join(root,'dist-pages'));
const pictures=webPictures(root);
const expectedCoatings=webCoatings(root);
const actualCoatings=new Set();
const board=join(root,'design/v3/art');
const scene=new Set(readdirSync(board).filter(f=>f.endsWith('.webp')).map(f=>sha(readFileSync(join(board,f)))));
// Only the reviewed gameplay captures and game icon belong on the landing page.
for (const asset of ['docs/community/duel.jpg','docs/community/field-sets.jpg','arena/assets/app-icon.png'])
  scene.add(sha(readFileSync(join(root,asset))));
const found=new Map();
let count=0, size=0, pages=0;
function walk(folder, prefix='') {
  for (const item of readdirSync(folder,{withFileTypes:true})) {
    const name=prefix+item.name;
    const full=join(folder,item.name);
    assert(!item.isSymbolicLink() && !name.includes('_candidates') && !name.includes('images-review'),name);
    if (item.isDirectory()) {
      walk(full,name+'/');
      continue;
    }
    assert(item.isFile(),name);
    count++;
    size+=lstatSync(full).size;
    if (name.startsWith('foil/')) {
      const verified=expectedCoatings.get(name);
      assert(verified && readFileSync(full).equals(verified),name+' · dữ liệu nhũ chưa khớp');
      actualCoatings.add(name);
      continue;
    }
    if (name.startsWith('cards/')) {
      assert(pictures.has(name),'Ảnh ngoài danh sách xuất bản · '+name);
      found.set(name,sha(readFileSync(full)));
      continue;
    }
    if (/\.(?:webp|jpe?g|png|gif)$/i.test(name)) {
      assert(scene.has(sha(readFileSync(full))),'Ảnh ngoài danh sách sân · '+name);
      continue;
    }
    assert(/\.(?:css|js|svg|txt|html|woff2)$/i.test(name),'Tệp lạ · '+name);
    if (name.endsWith('.js')) {
      // Also check workers. The card joke “để nháp quá lâu” is intentional.
      const notes=/_candidates\/|·\s*cần pin|khớp lỏng|đã cân nhắc nhưng loại|bản nháp đầu|dedup(?:-report)? #?\d+|vá hai bẫy đang yếu/iu;
      assert(!notes.test(readFileSync(full,'utf8')),'Ghi chú biên tập còn trong '+name);
    }
    if (!name.endsWith('.html')) continue;
    pages++;
    const html=readFileSync(full,'utf8');
    for (const [,path] of html.matchAll(/(?:src|href)=["'][^"']*?\/(cards\/[^"'?#]+)/gi))
      assert(pictures.has(path),name+' · liên kết chưa duyệt · '+path);
  }
}
walk(site);
assert(pages>0);
assert.deepEqual(found,pictures);
assert.deepEqual(actualCoatings,new Set(expectedCoatings.keys()));
console.log('Pages ·',pages,'trang ·',found.size,'ảnh bài đúng SHA-256 ·',actualCoatings.size,'vùng nhũ ·',count,'tệp ·',size,'byte');
