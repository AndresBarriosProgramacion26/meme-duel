import { DurableObject } from "cloudflare:workers";
import { execute } from "./engine.mjs";
import { decks, edition } from "./build/manifest.mjs";

// Deliberately limited to the local Miniflare lab. No public endpoint, no billing,
// no account or network access required to start the native single-player game.
const version = 1;
const codePattern = "[23456789ABCDEFGHJKLMNPQRSTUVWXYZ]{12}";
const routePattern = new RegExp("^/v1/rooms/(" + codePattern + ")/(join|ws)$");
const alphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
const characters = n => crypto.getRandomValues(new Uint8Array(n));
const code = () => Array.from(characters(12), b => alphabet[b & 31]).join("");
const hex = data => Array.from(data, b => b.toString(16).padStart(2, "0")).join("");
const digest = async ticket => hex(new Uint8Array(await crypto.subtle.digest("SHA-256", new TextEncoder().encode(ticket))));
const reply = (data, status = 200) => Response.json(data, { status, headers: {"Cache-Control": "no-store"} });
const error = (why = "invalid", status = 400) => reply({error: why}, status);
const other = seat => 1 - seat;
const tag = seat => "side-" + seat;
const allowed = (data, keys) => data && typeof data === "object" && !Array.isArray(data)
    && Object.keys(data).length === keys.length && keys.every(key => Object.hasOwn(data, key));
function message(socket, data) {
    try {
        if (socket.readyState === WebSocket.OPEN) socket.send(JSON.stringify(data));
    } catch {
        // A concurrent disconnect cannot undo the committed move. A reconnect gets a fresh view.
    }
}
function reject(socket, why) {
    message(socket, {op: "error", error: why});
}
function parse(raw) {
    if (typeof raw !== "string" || raw.length > 256 || /[^\x20-\x7e]/.test(raw)) return null;
    try { return JSON.parse(raw); } catch { return null; }
}

export default {
    async fetch(request, env) {
        const url = new URL(request.url);
        if (env.LAB !== "loopback" || url.hostname !== "127.0.0.1" || url.search || request.headers.has("Origin")) {
            return error("local-only", 403);
        }
        const create = url.pathname === "/v1/rooms";
        const route = routePattern.exec(url.pathname);
        if (!create && !route) return error("not-found", 404);
        const kind = create ? "create" : route[2];
        const id = create ? code() : route[1];
        if (kind === "ws") {
            if (request.method !== "GET" || request.headers.get("Upgrade")?.toLowerCase() !== "websocket")
                return error("websocket", 426);
            if (!/^Bearer [0-9a-f]{64}$/.test(request.headers.get("Authorization") ?? "")) return error("ticket", 401);
        } else {
            if (request.method !== "POST") return error("post", 405);
            const len = Number(request.headers.get("Content-Length"));
            if (!Number.isInteger(len) || len < 1 || len > 256) return error("size", 413);
            const payload = parse(await request.text());
            if (!allowed(payload, ["v", "deck"]) || payload.v !== version) return error("version", 409);
            if (!decks.includes(payload.deck)) return error("deck");
            request = new Request(url, {method: "POST", body: JSON.stringify({id, deck: payload.deck})});
        }
        const namespace = env.DUELS;
        const room = namespace.get(namespace.idFromName("meme-duel-v1-" + id), {locationHint: "apac-se"});
        return room.fetch(request);
    }
};

export class DuelRoom extends DurableObject {
    constructor(ctx, env) {
        super(ctx, env);
        this.sql = ctx.storage.sql;
        this.hasSchema = this.sql.exec("SELECT 1 FROM sqlite_master WHERE type = 'table' AND name = 'match'").toArray().length > 0;
    }
    read() {
        if (!this.hasSchema) return null;
        const rows = this.sql.exec("SELECT body FROM match WHERE key = 1").toArray();
        return rows.length === 1 ? JSON.parse(rows[0].body) : null;
    }
    change(state, rev, expected) {
        const row = this.sql.exec("UPDATE match SET body = ?, rev = ? WHERE key = 1 AND rev = ?",
            JSON.stringify(state), rev, expected);
        if (row.rowsWritten !== 1) throw new Error("Revision changed before commit");
    }
    live(seat) {
        return this.ctx.getWebSockets(tag(seat)).filter(s => s.readyState === WebSocket.OPEN);
    }
    // A private packet is constructed from an allow-list. The tape, seed, seat credentials,
    // private deck IDs and the other seat's packet are never serialized to the transport.
    sendView(socket, seat, result, receipt = "snapshot") {
        const view = result.packets[seat];
        message(socket, {op: "view", v: version, seat, receipt, peer: this.live(other(seat)).length > 0,
            state: view.state, source: view.source, via: view.via, hint: view.hint});
    }
    async fetch(request) {
        const path = new URL(request.url).pathname;
        if (request.method === "POST") {
            const {id, deck} = await request.json();
            const ticket = hex(characters(32));
            const signature = await digest(ticket);
            // No await between reading the seat table and committing a seat.
            const room = this.read();
            const now = Date.now();
            if (path === "/v1/rooms") {
                if (room) return error("retry", 409);
                const ttl = Math.min(7_200_000, Math.max(1_000, Number(this.env.ROOM_TTL ?? 7_200_000)));
                const state = {edition, waiting: deck, created: now, deadline: now + ttl,
                    seats: [signature], last: [null, null], tape: null};
                this.sql.exec("CREATE TABLE IF NOT EXISTS match (key INTEGER PRIMARY KEY, rev INTEGER NOT NULL, body TEXT NOT NULL)");
                this.hasSchema = true;
                this.sql.exec("INSERT INTO match VALUES (1, -1, ?)", JSON.stringify(state));
                await this.ctx.storage.setAlarm(state.deadline);
                return reply({v: version, seat: 0, code: id, ticket, expires: state.deadline}, 201);
            }
            if (!room || room.deadline <= now || now - room.created > 600_000) return error("unavailable", 404);
            if (room.edition !== edition || room.seats.length !== 1) return error("unavailable", 409);
            const result = execute({op: "start", home: room.waiting, away: deck,
                seed: hex(characters(8)), first: characters(1)[0] & 1});
            if (result.error) return error("deck");
            room.tape = result.tape;
            room.waiting = null;
            room.seats.push(signature);
            this.change(room, 0, -1);
            return reply({v: version, seat: 1, code: id, ticket, expires: room.deadline}, 201);
        }
        const auth = request.headers.get("Authorization") ?? "";
        const proof = await digest(auth.slice(7));
        const room = this.read();
        if (!room || room.deadline <= Date.now()) return error("unavailable", 404);
        const seat = room.seats.indexOf(proof);
        if (seat < 0) return error("ticket", 401);
        if (room.edition !== edition) return error("version", 409);
        const result = room.tape ? execute({op: "sync", tape: room.tape}) : null;
        if (result?.error) return error("cannot-resume", 409);
        for (const old of this.live(seat)) {
            old.serializeAttachment({seat: -1});
            old.close(4001, "replaced");
        }
        const [client, server] = Object.values(new WebSocketPair());
        this.ctx.acceptWebSocket(server, [tag(seat)]);
        server.serializeAttachment({seat, since: Date.now(), count: 0});
        if (result) {
            this.sendView(server, seat, result);
            for (const s of this.live(other(seat))) this.sendView(s, other(seat), result, "present");
        } else {
            message(server, {op: "waiting", seat, v: version});
        }
        return new Response(null, {status: 101, webSocket: client});
    }

    webSocketMessage(socket, raw) {
        const meta = socket.deserializeAttachment();
        const seat = meta?.seat;
        if (seat !== 0 && seat !== 1) {socket.close(4001, "replaced");return;}
        const now = Date.now();
        if (now - meta.since >= 1000) {meta.since = now;meta.count = 0;}
        if (++meta.count > Number(this.env.RATE_LIMIT || 24)) {socket.close(4008, "slow down");return;}
        socket.serializeAttachment(meta);
        const data = parse(raw);
        if (!data) {reject(socket, "request");return;}
        const room = this.read();
        if (!room || now >= room.deadline) {socket.close(4002, "expired");return;}
        if (room.edition !== edition) {socket.close(4003, "version");return;}
        if (!room.tape) {message(socket, {op: "waiting", seat, v: version});return;}
        if (allowed(data, ["op"]) && data.op === "sync") {
            const view = execute({op: "sync", tape: room.tape});
            if (view.error) {reject(socket, "cannot-resume");return;}
            this.sendView(socket, seat, view);
            return;
        }
        if (!allowed(data, ["op", "rev", "index"]) || data.op !== "play"
            || !Number.isSafeInteger(data.rev) || data.rev < 0 || data.rev > 3000
            || !Number.isSafeInteger(data.index) || data.index < 0 || data.index > 0xffff_ffff) {
            reject(socket, "request");return;
        }
        const {rev, index} = data;
        const last = room.last[seat];
        if (last && last.rev === rev && last.index === index) {
            this.sendView(socket, seat, execute({op: "sync", tape: room.tape}), "duplicate");
            return;
        }
        if (!this.live(other(seat)).length) {reject(socket, "paused");return;}
        const result = execute({op: "play", tape: room.tape, seat, rev, index});
        if (result.error) {reject(socket, result.error);return;}
        room.last[seat] = {rev, index};
        room.tape = result.tape;
        this.change(room, rev + 1, rev);
        this.sendView(socket, seat, result, "accepted");
        for (const peer of this.live(other(seat))) this.sendView(peer, other(seat), result, "played");
    }
    webSocketClose(socket, code) {
        const seat = socket.deserializeAttachment()?.seat;
        if (seat !== 0 && seat !== 1) return;
        if (!this.live(seat).some(s => s !== socket)) {
            for (const peer of this.live(other(seat))) message(peer, {op: "paused"});
        }
        if (socket.readyState !== WebSocket.CLOSED) socket.close(code === 1000 ? 1000 : 4000, "closed");
    }
    webSocketError(socket) {this.webSocketClose(socket, 4000);}
    async alarm() {
        const room = this.read();
        if (room && room.deadline > Date.now()) {
            await this.ctx.storage.setAlarm(room.deadline);
            return;
        }
        for (const socket of this.ctx.getWebSockets()) {
            message(socket, {op: "expired"});
            socket.close(4002, "expired");
        }
        this.hasSchema = false;
        await this.ctx.storage.deleteAll();
    }
}
