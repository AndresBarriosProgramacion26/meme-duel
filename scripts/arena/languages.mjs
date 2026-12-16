// Compile localized strings for the existing Unity player. Runtime command IDs,
// saved tapes, rules data and network messages must be identical in all locales.
import {readFileSync, writeFileSync, existsSync, readdirSync, mkdirSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import {join} from 'node:path';
import assert from 'node:assert/strict';

const root=fileURLToPath(new URL('../../',import.meta.url));
const data=join(root,'arena/data');
const dir=join(data,'i18n');
const read=file=>JSON.parse(readFileSync(file,'utf8').replace(/^\uFEFF/,''));
const args=process.argv.slice(2);
const output=join(root,'unity/MemeDuel/Assets/Resources/GameArt');
const locales=['vi','en','ja','ko','zh-Hans','zh-Hant','es-419','pt-BR','fr','de','it'];
const tags=s=>(s.match(/\{[0-9]+\}/g)??[]).sort();
const clean=s=>typeof s==='string'&&s.trim()&&!s.includes('\ufffd');
const entries=new Map();
const templates=new Map();
function add(key,row){
  assert.equal(row.length,locales.length,key);
  for(const [i,item] of row.entries()){
    assert(clean(item),key+' / '+locales[i]);
    assert.deepEqual(tags(item),tags(row[0]),key+' / '+locales[i]);
  }
  // Repeated labels share one translation across menus. More specific tables
  // are loaded after the shared defaults.
  entries.set(row[0],row);
}
const files=readdirSync(dir).filter(file=>file.endsWith('.json')).sort();
const load=file=>{
  const obj=read(join(dir,file));
  assert.deepEqual(obj.locales,locales,file);
  for(const [key,row] of Object.entries(obj.messages)){
    // The neutral recipe is deliberately empty in every language.
    if(file==='cards.json'&&key==='recipe.0'&&row.length===locales.length&&row.every(x=>x===''))continue;
    const context=file+' / '+key;
    const params=obj.parameters?.[key]??[];
    add(context,row);
    // The neutral wire text is positional. The localized version can reorder
    // slots. Values are always data, never additional format expressions.
    const slots=[...row[0].matchAll(/\{[0-9]+\}/g)].map(m=>m[0]);
    assert.deepEqual(slots,params.map((_,n)=>'{'+n+'}'),context+' / parameters');
    if(params.length){
      const chunks=row[0].split(/\{[0-9]+\}/g);
      assert(chunks.some(Boolean)&&chunks.slice(1,-1).every(Boolean),context+' / delimiters');
      assert(params.every(p=>['raw','num','label','zone','coin'].includes(p)),context+' / kind');
      for(const value of row)assert(!/[{}]/.test(value.replace(/\{[0-9]+\}/g,'')),context+' / braces');
      assert(!templates.has(row[0]),context+' / duplicate template');
      templates.set(row[0],{chunks,kinds:params});
    }
  }
};
for(const file of files)if(file!=='common.json'&&file!=='unity-ui.json')load(file);
load('common.json');
if(files.includes('unity-ui.json'))load('unity-ui.json');

const lessons=locales.map((lang,i)=>read(i?join(dir,lang,'academy.json'):join(data,'academy.json')).lessons);
for(const list of lessons)assert.equal(list.length,15);
let steps=0;
for(let i=0;i<lessons[0].length;i++){
  const set=lessons.map(list=>list[i]),first=set[0];
  for(const l of set){
    for(const k of ['key','level','answer','start'])assert.equal(l[k],first[k],first.key+' / '+k);
    assert.equal(l.turns.length,first.turns.length);
    for(const k of ['choices','feedback'])assert.equal(l[k].length,first[k].length);
  }
  const label=(key,fn)=>add(first.key+' / '+key,set.map(fn));
  for(const key of ['title','intro','summary','question'])label(key,l=>l[key]);
  for(const key of ['choices','feedback'])for(let j=0;j<first[key].length;j++)label(key,l=>l[key][j]);
  for(let j=0;j<first.turns.length;j++){
    steps++;
    for(const key of ['verb','code'])for(const l of set)assert.equal(l.turns[j][key],first.turns[j][key],first.key+' / '+key);
    for(const key of ['goal','hint','result'])label(key,l=>l.turns[j][key]);
  }
}
assert.equal(steps,39);
const library=join(root,'arena/out/guide/library.json');
let cards=0;
if(files.includes('cards.json')&&existsSync(library)){
  for(const card of read(library).cards){
    if(!card.text)continue;
    const parts=card.text.split(/(?<=\.) +/).map(s=>entries.get(s));
    assert(parts.every(Boolean),card.original.code+' '+card.text);
    const result=locales.map((lang,i)=>parts.map(row=>row[i]).join(['ja','zh-Hans','zh-Hant'].includes(lang)?'':' '));
    result[0]=card.text;
    add(card.original.code,result);
    cards++;
  }
}
if(args.includes('--unity')){
  mkdirSync(output,{recursive:true});
  for(let i=1;i<locales.length;i++){
    const code=locales[i];
    const lines=[],formats=[];
    for(const [source,row] of entries){
      const spec=templates.get(source);
      if(spec)formats.push({...spec,value:row[i]});
      else lines.push({source,value:row[i]});
    }
    // Match more specific patterns before shorter alternatives.
    formats.sort((a,b)=>b.chunks.join('').length-a.chunks.join('').length);
    const path=join(output,'lang-'+code+'.json');
    const text=JSON.stringify({code,lines,formats})+'\n';
    if(!existsSync(path)||readFileSync(path,'utf8')!==text)writeFileSync(path,text);
  }
}
console.log(locales.length+' languages · '+entries.size+' phrases · '+steps+' practice steps · '+cards+' card effects');
