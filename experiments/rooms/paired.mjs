// Same sockets, same room, same position. Contrast a read for each seat, a
// committed action and a replay of its receipt. Only the middle path writes.
// This is a local diagnostic. Run separately from editor builds and captures.
import assert from 'node:assert/strict'
import {readFile,writeFile} from 'node:fs/promises'
import {createHash} from 'node:crypto'
import {fileURLToPath} from 'node:url'
import {join} from 'node:path'
import {Miniflare,Log,LogLevel,convertV4MiniflareOptions} from 'miniflare'
import {performance, monitorEventLoopDelay} from 'node:perf_hooks'
import {openRoom, readViews, choice, stop} from './players.mjs'
import {edition} from './build/manifest.mjs'

const concurrency=Number(process.argv[2]??1), rounds=Number(process.argv[3]??3)
const moves=Number(process.argv[4]??24)
const isolated=process.argv[5]==='--isolated'
assert(process.argv.length<=(isolated?6:5),'Only --isolated is supported after the move count')
for(const [v,limit] of [[concurrency,8],[rounds,15],[moves,100]])
    assert(Number.isInteger(v)&&v>0&&v<=limit,'Use 1..8 rooms, 1..15 rounds, 1..100 moves')
const rows=[]
const loop=monitorEventLoopDelay({resolution:5})
const fmt=v=>+v.toFixed(3)
function stats(data) {
    assert(data.length>0)
    const values=[...data].sort((a,b)=>a-b)
    const percentile=n=>fmt(values[Math.ceil(n*values.length)-1])
    return {p50:percentile(.50),p95:percentile(.95),p99:percentile(.99),max:percentile(1)}
}
// Reuse the 100-action fixture of cost/probe.mjs. Inject it only in a
// private in-memory copy of the module. Real clients never supply a seed.
const dir=fileURLToPath(new URL('.',import.meta.url))
const worker=await readFile(join(dir,'worker.mjs'),'utf8')
const pair='seed: hex(characters(8)), first: characters(1)[0] & 1'
assert.equal(worker.split(pair).length,2,'Update the paired timing fixture')
const testSource=worker.replace(pair,'seed: "0000000000000094", first: 0')
const modules=['worker.mjs','engine.mjs','build/manifest.mjs','build/rules.wasm'].map(file=>({
    type:file.endsWith('.wasm')?'CompiledWasm':'ESModule',path:join(dir,file),
    ...(file==='worker.mjs'?{contents:testSource}:{}),
}))
const spawnLab=()=>new Miniflare(convertV4MiniflareOptions({modules,modulesRoot:dir,host:'127.0.0.1',port:0,
    compatibilityDate:'2026-10-15',log:new Log(LogLevel.ERROR),
    durableObjects:{DUELS:{className:'DuelRoom',useSQLite:true}},
    cf:false,telemetry:{enabled:false},bindings:{LAB:'loopback',ROOM_TTL:'7200000',RATE_LIMIT:'5000'},
    outboundService:()=>new Response(null,{status:403}),
}))
let signature
const labs=[]
async function compare(origin) {
    const {clients,views}=await openRoom(origin,'meo','ai-hoi')
    const digest=createHash('sha256')
    try {
        let current=views
        for(let k=0;k<moves&&current[0].state.winner===-2;k++) {
            const [actor,command]=choice(current)
            const start=performance.now()
            for(const client of clients)client.send({op:'sync'})
            const sync=await readViews(clients,{afterRev:command.rev})
            const read=performance.now()-start
            for(let seat=0;seat<2;seat++){
                assert.equal(sync[seat].receipt,'snapshot')
                assert.deepEqual(sync[seat].state,current[seat].state)
            }
            const submit=performance.now()
            clients[actor].send(command)
            const next=await readViews(clients,{afterRev:command.rev})
            const commit=performance.now()-submit
            assert.equal(next[actor].receipt,'accepted')
            assert.equal(next[1-actor].receipt,'played')
            assert.equal(next[actor].state.rev,command.rev+1)
            const retry=performance.now()
            clients[actor].send(command)
            const duplicate=await clients[actor].read('view')
            const receipt=performance.now()-retry
            assert.equal(duplicate.receipt,'duplicate')
            assert.deepEqual(duplicate.state,next[actor].state)
            rows.push({read,commit,receipt})
            current=next
            for(const {state,source,via,hint} of next)
                digest.update(JSON.stringify([state,source,via,hint]))
        }
        assert.equal(current[0].state.rev,moves)
        const actual=digest.digest('hex')
        signature??=actual
        assert.equal(actual,signature,'A repeated room diverged')
    } finally {await stop(clients)}
}
try {
    for(let i=0;i<(isolated?concurrency:1);i++)labs.push(spawnLab())
    const origins=await Promise.all(labs.map(async lab=>{
        const url=await lab.ready
        assert.equal(url.hostname,'127.0.0.1')
        return url.origin
    }))
    loop.enable()
    for(let k=0;k<rounds;k++)
        await Promise.all(Array.from({length:concurrency},(_,i)=>compare(origins[i%origins.length])))
    loop.disable()
    const summary={edition,signature,concurrency,runtimes:labs.length,rounds,moves,samples:rows.length,utc:new Date().toISOString(),
        readBothMs:stats(rows.map(r=>r.read)),commitMs:stats(rows.map(r=>r.commit)),
        duplicateMs:stats(rows.map(r=>r.receipt)),
        eventLoopMs:{p95:fmt(loop.percentile(95)/1e6),max:fmt(loop.max/1e6)}}
    const json=JSON.stringify(summary,null,2)
    await writeFile(new URL('./build/paired-'+concurrency+(isolated?'-isolated':'')+'.json',import.meta.url),json+'\n')
    console.log(JSON.stringify(summary))
} finally {
    loop.disable()
    await Promise.all(labs.map(lab=>lab.dispose()))
}
