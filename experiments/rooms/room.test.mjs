import test from "node:test";
import assert from "node:assert/strict";
import {mkdtemp, rm} from "node:fs/promises";
import {join} from "node:path";
import {tmpdir} from "node:os";
import {startLab} from "./local.mjs";
import {route, issue, Client, openRoom, stop, readViews, choice} from "./players.mjs";

const lab = async (t, options) => {
    const instance = await startLab(options);
    t.after(() => instance.close());
    return instance.origin;
};
test("two private seats only, deck and protocol pinned, no browser requests", async t => {
    const origin=await lab(t);
    const request = (doc, opts) => fetch(route(origin), {method:"POST", body:JSON.stringify(doc), ...opts});
    assert.equal((await request({v:0, deck:"meo"})).status, 409);
    assert.equal((await request({v:1, deck:"meo", seed:123})).status, 409);
    assert.equal((await request({v:1, deck:"meo"}, {headers:{Origin:"https://example.invalid"}})).status, 403);
    assert.equal((await request({v:1, deck:"d".repeat(256)})).status, 413);
    await issue(origin,"not-a-deck",null,400);
    const a=await issue(origin,"ai-hoi");
    const [first, second] = await Promise.all(["meo","toang"].map(deck => fetch(route(origin,a), {
        method:"POST", body: JSON.stringify({v:1,deck})
    })));
    assert.deepEqual([first.status,second.status].sort(),[201,409]);
    const b=await (first.ok ? first : second).json();
    assert.notEqual(a.ticket,b.ticket);
    await issue(origin,"lat-keo",a,409);
    const wrong=new Client(origin,{...b,ticket:"0".repeat(64)});
    await assert.rejects(wrong.read(),/401/);
    const c=await issue(origin,"meo");
    const crossed=new Client(origin,{...a,code:c.code});
    await assert.rejects(crossed.read(),/401/);
});

test("replies are private, retry cannot double-charge, stale inputs do not advance", async t => {
    const origin=await lab(t);
    const {clients,views}=await openRoom(origin);
    try {
        const [actor,play]=choice(views), player=clients[actor], foe=clients[1-actor];
        const rejected=async (who, data, err) => {
            who.send(data);
            assert.equal((await who.read("error")).error,err);
        };
        await rejected(foe,play,"turn");
        await rejected(player,{...play,rev:55},"rev");
        await rejected(player,{...play,index:99_999_999},"index");
        await rejected(player,{...play,seat:1},"request");
        await rejected(player,{...play,seed:123},"request");
        await rejected(player,{op:"sync",tape:"x"},"request");
        await rejected(player,"{","request");
        await rejected(player,"a".repeat(257),"request");
        player.send(play);player.send(play);
        const next=await readViews(clients);
        assert.equal(next[actor].receipt,"accepted");
        const replay=await player.read("view");
        assert.equal(replay.receipt,"duplicate");
        assert.deepEqual(replay.state,next[actor].state);
        assert.equal(replay.state.rev,1);
        player.send({...play,index:play.index+1});
        const rejection=await player.read("error");
        assert.ok(["turn","rev"].includes(rejection.error));
        clients.forEach(c=>c.send({op:"sync"}));
        const synced=await readViews(clients);
        assert.deepEqual(synced.map(v=>v.state),next.map(v=>v.state));
    } finally {await stop(clients);}
});

test("disconnect freezes legal moves, resume restores the same view, new connection replaces old", async t => {
    const origin=await lab(t);
    const {clients,views,keys}=await openRoom(origin);
    try {
        const [actor,play]=choice(views), away=1-actor;
        assert.equal(await clients[away].close(),1000);
        await clients[actor].read("paused");
        clients[actor].send(play);
        assert.equal((await clients[actor].read("error")).error,"paused");
        clients[away]=new Client(origin,keys[away]);
        const reconnect=await readViews(clients);
        assert.deepEqual(reconnect.map(v=>v.state),views.map(v=>v.state));
        const old=clients[actor];
        clients[actor]=new Client(origin,keys[actor]);
        await readViews(clients);
        assert.equal(await old.closed,4001);
        clients[actor].send(play);
        const next=await readViews(clients);
        assert.equal(next[0].state.rev,1);
    } finally {await stop(clients);}
});

test("both players reconnect together, presence is not a second game move", async t => {
    const origin = await lab(t);
    for (const replace of [false, true]) {
        const room = await openRoom(origin, "lat-keo", "brainrot");
        if (!replace) await stop(room.clients);
        const clients = room.keys.map(key => new Client(origin, key));
        try {
            const current = await readViews(clients, {bothPresent:true});
            assert.deepEqual(current.map(v=>v.state), room.views.map(v=>v.state));
            const [actor,move] = choice(current);
            clients[actor].send(move);
            const next = await readViews(clients, {afterRev:move.rev});
            assert.equal(next[actor].receipt, "accepted");
            assert.ok(next.every(v=>v.peer && v.state.rev === move.rev+1));
            for (const c of clients) c.send({op:"sync"});
            const again = await readViews(clients);
            assert.deepEqual(again.map(v=>v.state),next.map(v=>v.state));
        } finally {
            await stop(clients);
            await stop(room.clients);
        }
    }
});

test("cold runtime restores private views, last receipt and revision from SQLite alone", async () => {
    const dir=await mkdtemp(join(tmpdir(),"meme-duel-test-"));
    let host;
    try {
        host=await startLab({persist:dir,limit:500});
        let {clients,views,keys}=await openRoom(host.origin,"lat-keo","brainrot");
        let actor,play;
        for(let i=0; i<18 && views[0].state.winner===-2; i++){
            [actor,play]=choice(views);
            clients[actor].send(play);
            views=await readViews(clients);
            if(views[0].state.chain.length>0)break;
        }
        await stop(clients);
        await host.close();
        host=await startLab({persist:dir});
        const first=new Client(host.origin,keys[0]);
        const head=await first.read("view");
        assert.equal(head.peer,false);
        assert.deepEqual(head.state,views[0].state);
        clients=[first,new Client(host.origin,keys[1])];
        try {
            const next=await readViews(clients);
            assert.deepEqual(next.map(v=>v.state),views.map(v=>v.state));
            clients[actor].send(play);
            assert.equal((await clients[actor].read("view")).receipt,"duplicate");
            if(next[0].state.winner===-2){
                const [who,move]=choice(next);
                clients[who].send(move);
                assert.equal((await readViews(clients))[1].state.rev,move.rev+1);
            }
        } finally {await stop(clients);}
    } finally {
        await host?.close();
        // Only the private mkdtemp directory created by this test.
        await rm(dir,{recursive:true,force:true,maxRetries:5});
    }
});

test("simultaneous rooms progress independently and finish without a hidden card leak", async t=>{
    const origin=await lab(t,{limit:1000});
    const play=async (a,b)=>{
        const {clients,views:start}=await openRoom(origin,a,b);
        let views=start;
        try{
            while(views[0].state.winner===-2){
                const [seat,move]=choice(views);
                clients[seat].send(move);
                views=await readViews(clients);
                assert.equal(views[0].state.rev,move.rev+1);
                assert.ok(move.rev<3000);
            }
            clients[0].send({op:"play",rev:views[0].state.rev,index:0});
            assert.equal((await clients[0].read("error")).error,"over");
            return views[0].state.rev;
        }finally{await stop(clients);}
    };
    const games=await Promise.all([play("meo","ai-hoi"),play("brainrot","sinh-vien"),play("lat-keo","toang")]);
    assert.ok(games.every(x=>x>0));
});

test("a room times out and stale seats cannot reopen it", async t=>{
    const origin=await lab(t,{ttl:1400});
    const a=await issue(origin,"meo");
    const p=new Client(origin,a);
    await p.read("waiting");
    try{
        await p.read("expired");
        await issue(origin,"lat-keo",a,404);
        const other=new Client(origin,a);
        await assert.rejects(other.read(),/404/);
    }finally{p.close();}
});
