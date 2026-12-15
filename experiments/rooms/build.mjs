// Run after 'cargo build --release --locked -p meme-duel-room --target wasm32-unknown-unknown'.
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { createHash } from "node:crypto";
import { gzipSync } from "node:zlib";

const home = fileURLToPath(new URL(".", import.meta.url));
const root = path.resolve(home, "../..");
const target = process.env.CARGO_TARGET_DIR || path.join(root, "target");
const bytes = fs.readFileSync(path.join(target, "wasm32-unknown-unknown/release/meme_duel_room.wasm"));
const module = new WebAssembly.Module(bytes);
const exports = WebAssembly.Module.exports(module).map(x => x.name);
if (!["memory", "room_run", "room_size", "room_input"].every(x => exports.includes(x))) {
    throw new Error("Room ABI incompatible");
}
if (WebAssembly.Module.imports(module).length) throw new Error("Unexpected host function");
const hash = createHash("sha256").update(bytes).digest("hex");
const manifest = JSON.parse(fs.readFileSync(path.join(root, "arena/data/presets.json"), "utf8"));
const ids = manifest.decks.map(d => d.id);
if (new Set(ids).size !== ids.length) throw new Error("Duplicate deck ID");
const out = path.join(home, "build");
fs.mkdirSync(out, { recursive: true });
fs.writeFileSync(path.join(out, "rules.wasm"), bytes);
fs.writeFileSync(path.join(out, "manifest.mjs"),
    "export const edition = " + JSON.stringify(hash) + ";\nexport const decks = " + JSON.stringify(ids) + ";\n");
console.log("WASM •", bytes.length, "bytes • gzip", gzipSync(bytes).length, "• decks", ids.length, "•", hash);
