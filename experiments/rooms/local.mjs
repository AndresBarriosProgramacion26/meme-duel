import {Miniflare, Log, LogLevel, convertV4MiniflareOptions} from "miniflare";
import {fileURLToPath, pathToFileURL} from "node:url";
import {resolve, join} from "node:path";

const dir = fileURLToPath(new URL(".", import.meta.url));
export async function startLab({port = 0, persist = false, ttl = 7_200_000, limit = 24} = {}) {
    const modules = ["worker.mjs", "engine.mjs", "build/manifest.mjs", "build/rules.wasm"]
        .map(file => ({type: file.endsWith(".wasm") ? "CompiledWasm" : "ESModule", path: join(dir, file)}));
    const mf = new Miniflare(convertV4MiniflareOptions({
        modules, modulesRoot: dir, host: "127.0.0.1", port,
        compatibilityDate: "2026-10-15",
        log: new Log(LogLevel.ERROR),
        durableObjects: {DUELS: {className: "DuelRoom", useSQLite: true}},
        cf: false, telemetry: {enabled: false}, resourcePersistencePath: persist || undefined, bindings: {LAB: "loopback", ROOM_TTL: String(ttl), RATE_LIMIT: String(limit)},
        outboundService: () => new Response("Offline lab", {status: 403}),
    }));
    try {
        const url = await mf.ready;
        if (url.hostname !== "127.0.0.1") throw new Error("Refusing a non-loopback listener");
        return {origin: url.origin, close: () => mf.dispose()};
    } catch (error) {
        await mf.dispose();
        throw error;
    }
}

if (process.argv[1] && import.meta.url === pathToFileURL(resolve(process.argv[1])).href) {
    const port = Number(process.env.DUEL_LAB_PORT ?? "8787");
    const server = await startLab({port, persist: process.env.DUEL_LAB_EPHEMERAL === "1" ? false : join(dir, ".wrangler/lab")});
    console.log("Meme Duel • local only •", server.origin);
    const stop = async () => {await server.close(); process.exit(0);};
    process.once("SIGINT", stop);
    process.once("SIGTERM", stop);
    if (process.argv.includes("--stdin")) {
        process.stdin.resume();
        process.stdin.once("data", stop);
        process.stdin.once("end", stop);
    }
}
