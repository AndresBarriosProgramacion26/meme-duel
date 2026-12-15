// End-to-end local timings from just before write through validated views on both seats.
// No external endpoint, room key, replay tape, player identity or machine name is exported.
import assert from "node:assert/strict";
import {performance} from "node:perf_hooks";
import {writeFile} from "node:fs/promises";
import {startLab} from "./local.mjs";
import {Client, openRoom, stop, readViews, choice} from "./players.mjs";
import {decks, edition} from "./build/manifest.mjs";

const passes = Number(process.argv[2] ?? "1");
const workers = Number(process.argv[3] ?? "1");
assert.ok(Number.isInteger(passes) && passes > 0 && passes <= 6, "1..6 passes");
assert.ok(Number.isInteger(workers) && workers > 0 && workers <= 10, "1..10 parallel rooms");
const samples = [], bytes = [], opens = [], restores = [], games = [];
const fmt = x => +x.toFixed(3);
function stats(series) {
    assert.ok(series.length, "empty sample");
    const sorted = [...series].sort((a,b) => a-b);
    const p = n => fmt(sorted[Math.ceil(n * sorted.length) - 1]);
    const mean = fmt(series.reduce((a,b) => a+b, 0)/series.length);
    return {count: series.length, mean, p50: p(.5), p95: p(.95), p99: p(.99), max: p(1)};
}
const payload = clients => clients.reduce((sum,c) => sum + c.sent + c.received, 0);
async function play(origin, n) {
    const round = Math.floor(n/decks.length);
    const home=decks[n%decks.length], away=decks[(n*11+3+round)%decks.length];
    const start = performance.now();
    let {clients, views, keys} = await openRoom(origin, home, away);
    opens.push(performance.now()-start);
    let disconnectedBytes = 0, sawChain = false;
    const latency = [];
    try {
        for (let j=0; views[0].state.winner===-2; ++j) {
            assert.ok(j<3000);
            if (j===2) {
                const seat = n%2;
                await clients[seat].close();
                disconnectedBytes += payload([clients[seat]]);
                await clients[1-seat].read("paused");
                const resume = performance.now();
                clients[seat] = new Client(origin,keys[seat]);
                const snapshots = await readViews(clients, {bothPresent: true});
                assert.deepEqual(snapshots.map(v=>v.state),views.map(v=>v.state));
                restores.push(performance.now()-resume);
                views = snapshots;
            }
            const [actor, request] = choice(views);
            const previous = payload(clients), t = performance.now();
            clients[actor].send(request);
            views = await readViews(clients, {afterRev: request.rev});
            const elapsed = performance.now() - t;
            assert.equal(views[0].state.rev,j+1);
            assert.equal(views[actor].receipt,"accepted");
            if (views[0].state.chain.length) sawChain = true;
            latency.push(elapsed);
            bytes.push(payload(clients)-previous);
        }
        samples.push(...latency);
        const {winner,rev,turn} = views[0].state;
        games[n] = {home, away, rev, turn, winner, sawChain, bytes:payload(clients)+disconnectedBytes, ms:stats(latency)};
    } finally {await stop(clients);}
}
// Local bots run without human think time. Normal admission remains 24 messages/seat/second.
const lab = await startLab({limit:5000});
try {
    const started = performance.now();
    let n = 0;
    await Promise.all(Array.from({length:workers}, async () => {
        while (n<passes*decks.length) await play(lab.origin,n++);
    }));
    const seconds = (performance.now()-started)/1000;
    assert.equal(restores.length,games.length,"one reconnect per game");
    const summary = {
        environment:"127.0.0.1 • Miniflare • WebSocket • SQLite • two Node clients",
        edition, timestamp:new Date().toISOString(), node:process.versions.node, passes, workers,
        games:games.length, withChains:games.filter(g=>g.sawChain).length, seconds:fmt(seconds),
        movesPerSecond:fmt(samples.length/seconds), openingMs:stats(opens), moveMs:stats(samples),
        reconnectMs:stats(restores), bytesPerMove:stats(bytes), bytesPerGame:stats(games.map(g=>g.bytes)),
        actionsPerGame:stats(games.map(g=>g.rev))
    };
    const result = JSON.stringify({summary,games},null,2);
    await writeFile(new URL("./build/summary-"+workers+".json",import.meta.url),result+"\n");
    console.log(JSON.stringify(summary,null,2));
} finally {await lab.close();}
