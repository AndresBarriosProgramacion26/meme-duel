// Deterministic, closed-loop comparison of the Rust rules cost with interleaved rooms.
// This measures JavaScript/Wasm serialization, play, hint and two seats, not network time.
import {readFile,writeFile} from "node:fs/promises";
import {createHash} from "node:crypto";
import {performance} from "node:perf_hooks";
import assert from "node:assert/strict";
import {decks, edition} from "./build/manifest.mjs";

const bytes=await readFile(new URL("./build/rules.wasm",import.meta.url));
const core=await WebAssembly.compile(bytes);
assert.equal(createHash("sha256").update(bytes).digest("hex"),edition);
const enc=new TextEncoder(), dec=new TextDecoder("utf-8",{fatal:true});
function run(m,q) {
    const data=enc.encode(JSON.stringify(q)), ptr=m.room_input(data.length);
    if(!ptr)throw new Error("size");
    new Uint8Array(m.memory.buffer,ptr,data.length).set(data);
    const out=m.room_run();
    const doc=JSON.parse(dec.decode(new Uint8Array(m.memory.buffer,out,m.room_size())));
    if(doc.error)throw new Error(doc.error);
    return doc;
}
function play(count) {
    const runtime=new WebAssembly.Instance(core).exports;
    const all=[], rooms=[], times=[], pool=new Set();
    for(let k=0;k<decks.length;k++){
        const hash=createHash("sha256"), params={op:"start",home:decks[k],away:decks[(k*11+3)%decks.length],
            seed:(179333+k*17).toString(16).padStart(16,"0"),first:k%2};
        rooms.push({hash,params});
    }
    while(rooms.length||pool.size){
        while(rooms.length&&pool.size<count)pool.add(rooms.shift());
        for(const r of pool) {
            if(!r.last)r.last=run(runtime,r.params);
            const actor=r.last.packets[0].state.actor;
            const {state,hint}=r.last.packets[actor];
            assert.ok(state.rev<3000&&hint>=0);
            const request={op:"play",tape:r.last.tape,seat:actor,rev:state.rev,index:hint};
            const start=performance.now();
            r.last=run(runtime,request);
            times.push(performance.now()-start);
            // Compare all observations, including each seat's private data, without logging them.
            r.hash.update(JSON.stringify(r.last.packets));
            if(r.last.over){
                all.push(r.params.home+" "+r.hash.digest("hex"));
                pool.delete(r);
            }
        }
    }
    times.sort((a,b)=>a-b);
    const at=n=>+times[Math.ceil(times.length*n)-1].toFixed(4);
    const signature=createHash("sha256").update(all.sort().join("\n")).digest("hex");
    return {interleaved:count,actions:times.length,ms:{p50:at(.5),p95:at(.95),p99:at(.99),max:at(1)},signature,
        highWaterMiB:+(runtime.memory.buffer.byteLength/1048576).toFixed(2)};
}
const report={edition, node:process.versions.node, games:decks.length, rows:[]};
for(const n of [1,5,10]){
    const stats=play(n);
    if(report.rows.length)assert.equal(stats.signature,report.rows[0].signature,"State diverged under interleaving");
    report.rows.push(stats);
    console.log(JSON.stringify(stats));
}
await writeFile(new URL("./build/compute.json",import.meta.url),JSON.stringify(report,null,2)+"\n");