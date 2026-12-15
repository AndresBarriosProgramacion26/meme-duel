// Node-only build step. The HTML bundle needs only bridge.mjs and the resulting bytes.
import { spawnSync } from "node:child_process";
import { mkdir, readFile, rename, writeFile } from "node:fs/promises";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { runStudio } from "./bridge.mjs";

const here = dirname(fileURLToPath(import.meta.url));
const root = resolve(here, "../..");
const target = "wasm32-unknown-unknown";
export const enginePath = join(root, "arena/out/studio/engine.wasm");

export async function buildEngine({ output = enginePath, offline = false, env = process.env } = {}) {
  const home = resolve(root, "../tooling");
  const build = { ...process.env, ...env };
  const storage = (configured, fallback) =>
    configured && !(process.platform === "win32" && /^c:/i.test(configured))
      ? resolve(configured) : join(home, fallback);
  build.CARGO_HOME = storage(build.CARGO_HOME, "cargo");
  build.CARGO_TARGET_DIR = storage(build.CARGO_TARGET_DIR, "sim-target");
  build.TEMP = build.TMP = storage(build.TEMP, "sim-tmp");
  for (const dir of [build.TEMP, build.CARGO_TARGET_DIR, build.CARGO_HOME]) {
    await mkdir(dir, { recursive: true });
  }
  // Rust panic locations can include absolute paths. Keep the caller's target
  // flags (notably a custom WASM sysroot) and pass paths with spaces intact.
  const separator = "\x1f";
  const extra = build.RUSTFLAGS ?? build.CARGO_TARGET_WASM32_UNKNOWN_UNKNOWN_RUSTFLAGS
    ?? build.CARGO_BUILD_RUSTFLAGS ?? "";
  const prior = build.CARGO_ENCODED_RUSTFLAGS ?? extra.split(/\s+/).filter(Boolean).join(separator);
  build.CARGO_ENCODED_RUSTFLAGS = [
    prior, "--remap-path-prefix=" + root + "=/game",
    "--remap-path-prefix=" + build.CARGO_HOME + "=/cargo",
  ].filter(Boolean).join(separator);
  const args = ["build", "--release", "--locked", "--target", target, "--lib"];
  if (offline) args.push("--offline");
  const job = spawnSync(build.CARGO || "cargo", args, {
    env: build, cwd: here, windowsHide: true, stdio: "inherit",
  });
  if (job.error) throw job.error;
  if (job.status !== 0) throw new Error("Không dựng được WASM của Studio.");
  const bytes = await readFile(join(build.CARGO_TARGET_DIR, target, "release/meme_duel_studio.wasm"));
  const module = await WebAssembly.compile(bytes);
  if (WebAssembly.Module.imports(module).length) throw new Error("Studio WASM phải độc lập.");
  const check = await runStudio(module, { op: "preview", code: "MM-01" });
  if (!check.ok || check.card.code !== "MM-01") throw new Error("Không đọc được mẫu thử từ WASM.");
  const path = resolve(output);
  await mkdir(dirname(path), { recursive: true });
  const pending = path + "." + process.pid + ".tmp";
  await writeFile(pending, bytes);
  await rename(pending, path);
  return path;
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  console.log(await buildEngine({ offline: process.argv.includes("--offline") }));
}
