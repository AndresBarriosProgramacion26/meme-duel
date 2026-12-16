// Only retire generated pictures whose IDs are part of the catalog. Leave
// unrelated files alone. No archive directory belongs to a distributable.
import {existsSync,lstatSync,realpathSync,readdirSync,renameSync,mkdirSync,mkdtempSync} from 'node:fs';
import {join,relative} from 'node:path';
import {fileURLToPath} from 'node:url';

const root=realpathSync(fileURLToPath(new URL('../../',import.meta.url)));
const targets={guide:'guide/cards',studio:'studio/local/art'};
const output=join(root,'arena/out');

function ordinary(path,directory) {
    const stat=lstatSync(path);
    if (relative(path,realpathSync(path)) || !(directory?stat.isDirectory():stat.isFile()))
        throw Error('Chỉ cho phép tệp và thư mục thường trong vùng xuất ảnh. '+path);
}

export function retirePictures(target,catalog,active) {
    if(!Object.hasOwn(targets,target)) throw Error('Đích xuất ảnh không hợp lệ.');
    const folder=join(output,targets[target]);
    if(!existsSync(folder))return;
    ordinary(folder,true);
    const files=new Set([...catalog].filter(c=>!active.has(c)).map(c=>c+'.jpg'));
    let storage;
    for(const name of readdirSync(folder)) {
        if(!/^[A-Z0-9-]{1,24}\.jpg$/.test(name))continue;
        const path=join(folder,name);
        ordinary(path,false);
        if(!files.has(name))continue;
        if(!storage){
            const qa=join(output,'qa');
            if(!existsSync(qa))mkdirSync(qa);
            ordinary(qa,true);
            storage=mkdtempSync(join(qa,'retired-'+target+'-'));
            ordinary(storage,true);
        }
        renameSync(path,join(storage,name));
    }
    if(storage)console.log('Ảnh phiên bản cũ được giữ tại',storage);
}
