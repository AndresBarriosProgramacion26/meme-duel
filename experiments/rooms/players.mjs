import {WebSocket} from "ws";
import assert from "node:assert/strict";

export function route(origin, invitation) {
    return origin + "/v1/rooms" + (invitation ? "/" + invitation.code + "/join" : "");
}
export async function issue(origin, deck, invitation = null, expected = 201) {
    const response = await fetch(route(origin, invitation), {
        method: "POST", body: JSON.stringify({v: 1, deck}), headers: {"Content-Type": "application/json"}
    });
    const body = await response.text();
    assert.equal(response.status, expected, response.status === 201 ? "unexpected allocation" : body.slice(0, 180));
    const info = JSON.parse(body);
    if (expected === 201) {
        assert.equal(info.seat, invitation ? 1 : 0);
        assert.match(info.code, /^[A-Z2-9]{12}$/);
        assert.match(info.ticket, /^[a-f0-9]{64}$/);
        if (invitation) assert.equal(info.code, invitation.code);
    }
    return info;
}
export class Client {
    #waiting = [];
    #buffer = [];
    #socket;
    #fail;
    messages = 0;
    sent = 0;
    received = 0;
    constructor(origin, credentials) {
        this.seat = credentials.seat;
        const target = origin.replace(/^http/, "ws") + "/v1/rooms/" + credentials.code + "/ws";
        this.#socket = new WebSocket(target, {headers: {Authorization: "Bearer " + credentials.ticket},
            handshakeTimeout: 5000, perMessageDeflate: false});
        this.#socket.on("message", raw => {
            this.received += raw.length;
            this.messages++;
            const doc = JSON.parse(raw.toString());
            const wait = this.#waiting.shift();
            if (wait) wait.resolve(doc); else this.#buffer.push(doc);
        });
        this.#socket.on("error", e => this.broken(e));
        this.closed = new Promise(resolve => this.#socket.on("close", code => {
            this.broken(new Error("Socket closed " + code));
            resolve(code);
        }));
    }
    broken(error) {
        this.#fail ??= error;
        for (const task of this.#waiting.splice(0)) task.reject(error);
    }
    send(payload) {
        const raw = typeof payload === "string" ? payload : JSON.stringify(payload);
        this.sent += Buffer.byteLength(raw);
        this.#socket.send(raw);
    }
    async read(expected) {
        let msg;
        if (this.#buffer.length) msg = this.#buffer.shift();
        else if (this.#fail) throw this.#fail;
        else msg = await new Promise((resolve, reject) => {
            const deadline = setTimeout(() => this.broken(new Error("No message " + expected + " for seat " + this.seat)), 5000);
            this.#waiting.push({
                reject: e => {clearTimeout(deadline);reject(e);},
                resolve: value => {clearTimeout(deadline);resolve(value);}
            });
        });
        if (expected) assert.equal(msg.op, expected, "Seat " + this.seat + " received " + msg.op + " " + (msg.error || ""));
        if (msg.op === "view") {
            assert.equal(this.seat, msg.seat);
            assert.equal(msg.v, 1);
            assert.ok(!/"(?:ticket|tape|seed|seats|moves|decks|signature|salt|packets)"\s*:/.test(JSON.stringify(msg)));
            const foe = msg.state.sides[1 - this.seat];
            assert.ok(foe.hand.every(x => x === -1));
            assert.ok(foe.extra.every(x => x === -1));
            assert.ok(foe.units.every(x => !x.hidden || (x.id === -1 && !x.atk && !x.def && !x.overlay.length)));
            assert.ok(foe.supports.every(x => !x.hidden || x.exposed || x.id === -1));
            if (msg.state.actor !== this.seat) {
                assert.deepEqual(msg.state.actions, []);
                assert.equal(msg.hint, -1);
            }
            assert.equal(msg.state.actions.length, msg.source.length);
            assert.equal(msg.state.actions.length, msg.via.length);
        }
        return msg;
    }
    close() {
        if (this.#socket.readyState < WebSocket.CLOSING) this.#socket.close(1000);
        return this.closed;
    }
}

export async function openRoom(origin, home = "meo", away = "ai-hoi") {
    const a = await issue(origin, home);
    const p0 = new Client(origin, a);
    let p1;
    try {
        await p0.read("waiting");
        const b = await issue(origin, away, a);
        p1 = new Client(origin, b);
        const clients = [p0,p1];
        const views = await readViews(clients, {bothPresent: true});
        assert.equal(views[0].state.rev, 0);
        return {clients, views, keys: [a,b]};
    } catch (error) {
        await Promise.all([p0.close(),p1?.close()]);
        throw error;
    }
}
export async function readViews(clients, {bothPresent = false, afterRev} = {}) {
    const views = await Promise.all(clients.map(async c => {
        for (;;) {
            const view = await c.read("view");
            // A returning pair may first see one solo snapshot. While waiting
            // for a move, ignore only presence updates at its starting revision.
            if (bothPresent && !view.peer) continue;
            if (view.receipt === "present" && view.state.rev === afterRev) continue;
            return view;
        }
    }));
    const [a, b] = views.map(x => x.state);
    for (const key of ["rev","turn","phase","active","actor","pendulum","winner","reason","chain","cues"]) {
        assert.deepEqual(a[key], b[key], "Public mismatch in " + key);
    }
    for (const side of [0,1]) {
        for (const key of ["lp","deck","normal","grave","out","high","ground","locked"]) {
            assert.deepEqual(a.sides[side][key], b.sides[side][key], "Mismatch in " + key);
        }
        assert.equal(a.sides[side].hand.length, b.sides[side].hand.length);
        assert.equal(a.sides[side].extra.length, b.sides[side].extra.length);
        for (const key of ["units","supports"]) {
            const own = views[side].state.sides[side][key];
            const foe = views[1-side].state.sides[side][key];
            for (let i=0;i<own.length;i++) if (!own[i].hidden) assert.deepEqual(own[i],foe[i]);
        }
    }
    return views;
}
export function choice(views) {
    const actor = views[0].state.actor;
    const {state, hint} = views[actor];
    assert.ok(hint >= 0 && hint < state.actions.length, "Legal suggestion missing at " + state.rev);
    return [actor, {op: "play", rev: state.rev, index: hint}];
}
export const stop = clients => Promise.all(clients.map(c => c.close()));
