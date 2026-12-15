import {homedir} from 'node:os';
import {resolve, parse, sep} from 'node:path';
import {fileURLToPath} from 'node:url';

// Check for known local build roots in Rust panic locations and the C# PDB
// record. Never log a path or a byte range taken from the failing file.
const checkout=fileURLToPath(new URL('../../',import.meta.url));
const roots=[checkout,process.env.CARGO_HOME,resolve(checkout,'../tooling/cargo'),homedir()];
const prefixes=new Set();
for(const dir of roots.filter(Boolean)){
    const full=resolve(dir);
    if(full===parse(full).root||full==='/game'||full==='/cargo')continue;
    prefixes.add(full+sep);
    prefixes.add(full+'/');
    prefixes.add(full.replaceAll('\\','/')+'/');
}
const needles=Array.from(prefixes).flatMap(value=>[Buffer.from(value),Buffer.from(value,'utf16le')]);
export function checkBuildPaths(bytes,name){
    if(needles.some(prefix=>bytes.includes(prefix)))
        throw Error('Còn đường dẫn máy dựng trong '+name+'. Hãy biên dịch lại trước khi đóng gói.');
}
