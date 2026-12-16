// Only the room server reads this private result. It never crosses the player socket.
import module from "./build/rules.wasm";

let runtime;
const encoder = new TextEncoder();
const decoder = new TextDecoder("utf-8", {fatal: true});
export function execute(command) {
    const bytes = encoder.encode(JSON.stringify(command));
    if (bytes.length > 1024 * 1024) return {error: "request"};
    runtime ??= new WebAssembly.Instance(module).exports;
    try {
        const input = runtime.room_input(bytes.length);
        if (!input) return {error: "request"};
        new Uint8Array(runtime.memory.buffer, input, bytes.length).set(bytes);
        const ptr = runtime.room_run();
        const len = runtime.room_size();
        if (!ptr || len < 2 || len > 8 * 1024 * 1024) throw new Error("Invalid engine response");
        // memory.grow may replace the backing buffer during room_run.
        return JSON.parse(decoder.decode(new Uint8Array(runtime.memory.buffer, ptr, len)));
    } catch (error) {
        runtime = undefined;
        throw error;
    }
}
