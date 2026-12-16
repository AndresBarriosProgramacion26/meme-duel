// Windows, Node 22+, Unity 6000.3 with bundled Mono. No Editor or network is started.
// Run after staging arena/out/guide/library.json and experiments/rooms/build/rules.wasm.
// node experiments/rooms/adapter/verify.mjs [path/to/Editor/Data]
import { spawn, spawnSync } from "node:child_process";
import { readFile, writeFile, mkdtemp, rm, rmdir } from "node:fs/promises";
import { createHash } from "node:crypto";
import { once } from "node:events";
import { tmpdir } from "node:os";
import { dirname, resolve } from "node:path";
import { createInterface } from "node:readline";
import { isDeepStrictEqual as same } from "node:util";
import { fileURLToPath, pathToFileURL } from "node:url";

const here=dirname(fileURLToPath(import.meta.url)), repo=resolve(here,"../../..");
const editor=resolve(process.argv[2] || process.env.UNITY_EDITOR_DATA ||
    (process.env.UNITY_EDITOR ? resolve(dirname(process.env.UNITY_EDITOR),"Data") :
    resolve(repo,"../tooling/Unity-6000.3.30f1/Editor/Data")));
const monoHome=resolve(editor,"MonoBleedingEdge");
const host=resolve(monoHome,"bin/mono-bdwgc.exe");
const profile=resolve(monoHome,"lib/mono/unityjit-win32");
const managed=resolve(editor,"Managed");
const namespace=resolve(repo,"unity/MemeDuel/Assets/Scripts");
const env={...process.env, MONO_PATH:[profile,resolve(profile,"Facades"),managed].join(";"),
    LOOP_LIBRARY:resolve(repo,"arena/out/guide/library.json")};
const rounds=3;
async function compile(work) {
    // Read the actual DTO declarations. Update these boundaries when the protocol changes.
    const source=await readFile(resolve(namespace,"Client/DuelData.cs"),"utf8");
    function section(first,last) {
        const a=source.indexOf("[Serializable] internal "+first);
        const b=source.indexOf("[Serializable] internal "+last);
        if(a<0 || b<=a)throw Error("Review the updated DuelData.cs definitions");
        return source.slice(a,b);
    }
    const types=section("sealed class PrintInfo","sealed class Deck")+
        section("struct Move","sealed class Tape")+section("struct Offering","class Failure");
    await writeFile(resolve(work,"Wire.cs"),"using System;\nnamespace MemeDuel {\n#pragma warning disable CS0649\n"+types+"\n}\n");
    const compiler=spawnSync(host,[resolve(monoHome,"lib/mono/4.5/csc.exe"),"-nologo","-langversion:latest",
        "-target:exe","-define:DUEL_ROOM_LAB","-out:Probe.exe","-r:"+resolve(managed,"Newtonsoft.Json.dll"),
        "-r:"+resolve(profile,"Facades/netstandard.dll"),"Wire.cs",resolve(here,"Probe.cs"),
        resolve(namespace,"Network/RoomPerspective.cs")],{env,cwd:work,windowsHide:true,encoding:"utf8"});
    if(compiler.error)throw compiler.error;
    if(compiler.status!==0)throw Error("Adapter compiler failed: "+compiler.stdout+compiler.stderr);
}
const read=async name=>JSON.parse(await readFile(resolve(repo,name),"utf8"));
const {cards,version}=await read("arena/out/guide/library.json");
const wasm=await readFile(resolve(repo,"experiments/rooms/build/rules.wasm"));
const {edition,decks}=await import(pathToFileURL(resolve(repo,"experiments/rooms/build/manifest.mjs")).href);
const data={
    ruleset:version, wasm:edition, clips:0, games:0, revisions:0, actions:0, rotatedActions:0,
    verbs:{}, aims:{}, chain:{}, cues:{}, bound:0, fromBack:0, reservedSpells:0, highPendulum:0,
    fieldSpell:0, sharedTarget:0, maxDepth:0, handCost:0, fieldCost:0, mixedMask:0,
    extraStyles:{}, linkCards:0, linkGeometries:0, sentinels:0
};
const add=(container,key)=>container[key]=(container[key]??0)+1;
let at="init";
function check(condition,label) { if (!condition) throw Error(label+" at "+at); }
check(version===2 && cards.length===933 && createHash("sha256").update(wasm).digest("hex")===edition,"edition");
const {instance:{exports:bridge}}=await WebAssembly.instantiate(wasm);
function execute(req) {
    const src=Buffer.from(JSON.stringify(req));
    const pointer=bridge.room_input(src.length);
    new Uint8Array(bridge.memory.buffer,pointer,src.length).set(src);
    const p=bridge.room_run();
    const out=JSON.parse(Buffer.from(bridge.memory.buffer,p,bridge.room_size()).toString("utf8"));
    check(!out.error,"wasm rejected command " + (out.error||""));
    return out;
}
const work=await mkdtemp(resolve(tmpdir(),"MemeDuelRoom-"));
try {
await compile(work);
const mono=spawn(host,["Probe.exe"],{env,cwd:work,windowsHide:true,stdio:["pipe","pipe","pipe"]});
const exitCode=once(mono,"close");
mono.stderr.resume();
const lines=createInterface({input:mono.stdout,crlfDelay:Infinity})[Symbol.asyncIterator]();
async function project(pair) {
    if (!mono.stdin.write(JSON.stringify(pair)+"\n")) await once(mono.stdin,"drain");
    const {value}=await lines.next();
    const line=value?.trim();
    check(typeof line==="string" && line.startsWith("["),"C# projection failed");
    const result=JSON.parse(line);
    for (const p of result) {
        delete p.state.Over;
        for(const e of p.state.cues) {
            if(e.paid===null)delete e.paid;
            if(e.entry===null)delete e.entry;
        }
    }
    return result;
}

// The seat-1 table is the same world seen from the other long edge of the playmat.
// Express comparisons as physical coordinates. A field spell has its own station.
const world=[[-2,0],[-1,0],[0,0],[1,0],[2,0],[-1,1],[1,1]];
const mirror=world.map(([x,z])=>world.findIndex(([u,v])=>u===-x&&v===z));
const field=n=>n<0?n:mirror[n];
const back=n=>n<0||n===5?n:mirror[n];
const role=n=>n<0?n:1-n;
const keep=n=>n;
const mapVerb={
    attack:[field,field],detach:[field,keep],turn:[field,keep],flip:[field,keep],
    trigger:[back,keep],set:[keep,back],scale:[keep,back],
    summon:[keep,field],special:[keep,field],ritual:[keep,field],merge:[keep,field],
    fuse:[keep,field],pendulum:[keep,field]
};
function spell(id,n) {
    if(n<0)return n;
    let aim=cards[id].aim;
    if(["Discard","Small","Support","Fallen"].includes(aim))return n;
    if(aim==="Trap"){ if(n===5)data.fieldSpell++; return back(n); }
    check(["Friend","AllyCost","Change","Foe","WeakFoe"].includes(aim),"unexpected spell target");
    if(n===5||n===6)data.sharedTarget++;
    return field(n);
}
function coord(which,a,id,chain=false) {
    if(a.verb==="cast"||a.verb==="open")
        return which===0?(a.verb==="open"?back(a.from):a.from):spell(id,a.to);
    if(chain && which===0 && ["merge","ritual"].includes(a.verb))return back(a.from);
    return (mapVerb[a.verb]?.[which] ?? keep)(which===0?a.from:a.to);
}
function compareMask(a,b) {
    let from=BigInt(a.material),to=BigInt(b.material);
    check((from>>7n)===(to>>7n),"changed hand material");
    for(let n=0;n<7;n++)
        check((from>>BigInt(n)&1n)===(to>>BigInt(mirror[n])&1n),"changed field material");
    if((from>>7n)!==0n && (from&127n)!==0n)data.mixedMask++;
}
function sameTable(raw,rotated) {
    const b=raw.state,t=rotated.state;
    const x=structuredClone(b);
    for(const field of ["winner","active","actor"]) x[field]=role(b[field]);
    x.sides.reverse();
    for (let s=0;s<2;s++) {
        const side=x.sides[s],old=b.sides[1-s];
        side.units=mirror.map(i=>old.units[i]);
        side.supports.reverse();
        for(const item of side.supports) {
            if(item.bound>=0)data.bound++;
            item.bound=field(item.bound);
        }
        check(same(side,t.sides[s]),"zone mapping");
    }
    data.actions+=b.actions.length;
    for(let i=0;i<t.actions.length;i++) {
        const src=raw.source[i],a=b.actions[i],result=t.actions[i],dest=x.actions[i];
        add(data.verbs,a.verb);data.rotatedActions++;
        if(a.verb==="open"||a.verb==="cast")add(data.aims,cards[src].aim);
        if(a.verb==="fuse"||a.verb==="merge")add(data.extraStyles,cards[src].style);
        if(a.verb==="open"||a.verb==="trigger")data.fromBack++;
        if(a.verb==="pendulum"&&a.reserve)data.highPendulum++;
        dest.side=role(a.side);
        dest.from=coord(0,a,src);
        dest.to=coord(1,a,src);
        if(a.reserve&&a.via>=0){dest.via=back(a.via);data.reservedSpells++;}
        compareMask(a,result);
        dest.material=result.material;
        check(same(dest,result),"move "+a.verb);
    }
    data.maxDepth=Math.max(data.maxDepth,b.chain.length);
    for(let i=0;i<b.chain.length;i++) {
        const a=b.chain[i],out=x.chain[i];
        add(data.chain,a.verb);
        out.side=role(a.side);
        out.target=role(a.target);
        out.from=coord(0,a,a.id,true);
        out.to=coord(1,a,a.id,true);
        check(same(out,t.chain[i]),"link "+a.verb);
    }
    for(let i=0;i<b.cues.length;i++){
        const e=b.cues[i],out=x.cues[i];
        add(data.cues,e.kind);
        out.side=role(e.side);
        out.dest=role(e.dest);
        if(e.kind==="spell"){
            out.slot=spell(e.id,e.slot);
            out.target=spell(e.id,e.target);
        }else{
            out.slot=(["clean","set","scale","trap"].includes(e.kind)?back:field)(e.slot);
            out.target=field(e.target);
        }
        for (let cost of out.paid??[]) {
            if (cost.slot<0)data.handCost++;else data.fieldCost++;
            cost.slot=field(cost.slot);
        }
        check(same(out,t.cues[i]),"cue "+e.kind);
    }
    check(same({...raw,state:x},rotated),"full packet");
}

function arrow(card,s,from,to) {
    const relative=i=>[world[i][0]*(s===0?1:-1),world[i][1]];
    const [a,b]=relative(from),[x,y]=relative(to);
    const name={"-1,1":"topLeft","0,1":"top","1,1":"topRight","-1,0":"left","1,0":"right",
        "-1,-1":"bottomLeft","0,-1":"bottom","1,-1":"bottomRight"}[[x-a,y-b]];
    return !!name && card.original.arrows.includes(name);
}
for(const card of cards.filter(c=>c.style==="link")) {
    data.linkCards++;
    for(let s=0;s<2;s++)for(let i=0;i<7;i++)for(let j=0;j<7;j++){
        check(arrow(card,s,i,j)===arrow(card,1-s,mirror[i],mirror[j]),"arrow");
        data.linkGeometries++;
    }
}

async function visit(pair){
    const [home,away]=await project(pair);
    data.revisions++;
    data.actions+=pair[0].state.actions.length;
    check(same(pair[0],home),"seat 0 changed");
    sameTable(pair[1],away);
}
function start(home,away,seed,first){
    const game=execute({op:"start",home,away,seed:BigInt(seed).toString(16).padStart(16,"0"),first});
    check(JSON.parse(game.tape).version===version,"version");
    return game;
}
function play(g,index){
    const {actor:seat,rev}=g.packets[0].state;
    return execute({op:"play",tape:g.tape,seat,rev,index});
}
try {
    for(const type of ["showcase","tutorials"])for(const {key,tape} of (await read("arena/data/"+type+".json")).clips){
        at=key;
        const [home,away]=tape.decks.map(d=>d.id);
        let g=start(home,away,tape.seed,tape.first);
        for(let n=0;n<=tape.moves.length;n++){
            at=key+"-"+n;
            await visit(g.packets);
            if(n===tape.moves.length)break;
            const p=g.packets[g.packets[0].state.actor];
            const index=p.state.actions.findIndex(m=>same(m,tape.moves[n]));
            check(index>=0,"recorded move");
            g=play(g,index);
        }
        data.clips++;
    }
    for(let pass=0;pass<rounds;pass++) for (let i=0;i<decks.length;i++){
        const away=decks[i], home=decks[(i*17+5+pass*11)%decks.length];
        let g=start(home,away,3877+381*i+pass*99991,1-pass%2);
        for(let n=0;n<=3000;n++){
            at=away+"-"+pass+"-"+n;
            await visit(g.packets);
            if(g.over)break;
            const p=g.packets[g.packets[0].state.actor];
            g=play(g,p.hint);
        }
        check(g.over,"unfinished match");
        data.games++;
    }

    // Deterministically exercise otherwise rare branches through legal server moves.
    const special = data.directed = {};
    for(const [away,verb] of [["toang","ritual"],["brainrot","merge"],["pokemon","ritual"],["ca-khia","merge"]]){
        const home="lat-keo";
        for(let seed=0;seed<800;seed++){
            at="reserve-"+away+"-"+seed;
            let g=start(home,away,seed,0);
            let i;
            const history=[];
            while((i=g.packets[0].state.actions.findIndex((m,n)=>m.verb==="set" && cards[g.packets[0].source[n]].kind==="trap"))>=0) {
                history.push(g.packets);
                g=play(g,i);
            }
            i=g.packets[0].state.actions.findIndex(m=>m.verb==="end");
            if(i<0)continue;
            g=play(g,i);
            const choices=g.packets[1].state.actions;
            const fromHand=choices.find(m=>m.verb===verb && !m.reserve && m.via>=0);
            if(!fromHand)continue;
            i=choices.findIndex(m=>m.verb==="set"&&m.from===fromHand.via&&m.to===0);
            if(i<0)continue;
            history.push(g.packets);
            g=play(g,i);
            let j=g.packets[1].state.actions.findIndex(m=>m.verb===verb && m.reserve && m.to===4);
            if(j<0)continue;
            history.push(g.packets);
            g=play(g,j);
            const link=g.packets[1].state.chain[0];
            if(!link || link.verb!==verb || link.from!==0)continue;
            history.push(g.packets);
            const k=g.packets[0].state.actions.findIndex(m=>m.verb==="pass");
            check(k>=0,"no pass to finish reserved entry");
            g=play(g,k);
            check(g.packets[0].state.cues.some(e=>e.entry===verb),"failed reserved entry");
            history.push(g.packets);
            for(const pair of history)await visit(pair);
            special[away]={seed,verb,payment:"set",slot:0,target:4};
            break;
        }
    }
    check(special.toang && special.brainrot,"reserved spell coverage");

    // Find real chain roots for a previously set spell and a hand response answered by a trap.
    for (let seed=0;seed<350&&(!special.hand||!special.open);seed++) {
        at="open-or-hand-"+seed;
        let g=start("lat-keo", "lat-keo", seed, 1);
        function choose(g,find) {
            const p=g.packets[g.packets[0].state.actor];
            return p.state.actions.findIndex((m,n)=>find(m,cards[p.source[n]]));
        }
        let i=choose(g,(m,c)=>m.verb==="set" && c.skill==="Counter");
        if(i<0)continue;
        g=play(g,i);
        for(let step=0;step<2;step++)g=play(g,choose(g,m=>m.verb==="end"));
        for (let n=0; n<g.packets[1].state.actions.length && (!special.hand||!special.open);n++) {
            if(g.packets[1].state.actions[n].verb!=="set")continue;
            const after=play(g,n);
            for(let k=0;k<after.packets[1].state.actions.length;k++){
                if(after.packets[1].state.actions[k].verb!=="open")continue;
                const offered=play(after,k);
                const chain=offered.packets[0].state.chain;
                if(chain[0]?.verb!=="open")continue;
                const reply=choose(offered,m=>m.verb==="hand");
                if(reply<0)continue;
                await visit(after.packets);
                await visit(offered.packets);
                special.open={seed,slot:chain[0].from};
                const result=play(offered,reply);
                if(result.packets[0].state.chain[1]?.verb==="hand") {
                    await visit(result.packets);
                    special.hand={seed,depth:result.packets[0].state.chain.length};
                    break;
                }
            }
        }
    }
    check(special.hand && special.open,"open/hand coverage");

    at="hidden";
    let hidden=start("meo","ai-hoi",16,1);
    let j=hidden.packets[1].state.actions.findIndex(a=>a.verb==="summon"&&a.guard&&a.to===0);
    check(j>=0,"set down");
    hidden=play(hidden,j);
    await visit(hidden.packets);
    check(hidden.packets[0].state.sides[1].units[0].id===-1,"opponent sees facedown");
    at="draw";
    let draw=start("meo","meo",55,1);
    for(let i=0;!draw.over&&i<160;i++){
        const p=draw.packets[draw.packets[0].state.actor];
        const j=p.state.actions.findIndex(a=>a.verb==="end"||a.verb==="discard");
        check(j>=0,"cannot pass turn");
        draw=play(draw,j);
        if(draw.packets[0].state.winner<0)data.sentinels++;
        await visit(draw.packets);
    }
    check(draw.over && draw.packets[1].state.winner===-1,"draw sentinel");
    special.draw={rev:draw.packets[1].state.rev,turn:draw.packets[1].state.turn,winner:-1};

    if(rounds>=3) {
        const src=await readFile(resolve(repo,"arena/core/src/lib.rs"),"utf8");
        const verbs=src.match(/pub enum Verb\s*\{([^}]+)\}/)[1].toLowerCase().split(",").map(s=>s.trim()).filter(Boolean);
        check(same(Object.keys(data.verbs).sort(),verbs.sort()),"all verbs");
        check(Object.keys(data.aims).length===11,"spell target types");
        check(Object.keys(data.chain).length===11,"chain kinds");
        check(data.linkCards===29 && data.linkGeometries===2842, "link coverage");
        check(data.fieldSpell && data.sharedTarget && data.reservedSpells && data.highPendulum
            && data.bound && data.mixedMask && data.maxDepth>=3,"zone coverage");
    }

    console.log(JSON.stringify(data));
} finally {
    mono.stdin.end();
    const [code]=await exitCode;
    check(code===0,"Mono could not parse both seats");
}

} finally {
    await rm(resolve(work,"Probe.exe"),{force:true});
    await rm(resolve(work,"Wire.cs"),{force:true});
    await rmdir(work);
}
