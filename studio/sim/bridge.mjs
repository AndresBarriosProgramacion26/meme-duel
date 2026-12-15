// Safe to embed as a standalone function in a Web Worker. Reuse compiled
// bytes or a WebAssembly.Module, never a live instance or another draft.
export async function runStudio(wasmModuleOrBytes, request) {
  const error = (field, message) => ({ ok: false, issues: [{ field, message }] });
  let body;
  try {
    const json = JSON.stringify(request);
    if (!json || json.length > 4096) return error("request", "Yêu cầu quá dài hoặc trống.");
    body = new TextEncoder().encode(json);
    if (body.length > 4096) return error("request", "Yêu cầu vượt 4.096 byte UTF-8.");
  } catch {
    return error("request", "Không thể chuyển yêu cầu sang JSON.");
  }
  try {
    const module = wasmModuleOrBytes instanceof WebAssembly.Module
      ? wasmModuleOrBytes : await WebAssembly.compile(wasmModuleOrBytes);
    const instance = await WebAssembly.instantiate(module, {});
    const { memory, sim_input, sim_run, sim_size } = instance.exports;
    const input = sim_input(body.length);
    if (!input) return error("request", "Studio từ chối kích thước yêu cầu.");
    new Uint8Array(memory.buffer, input, body.length).set(body);
    const output = sim_run();
    const size = sim_size();
    if (!output || !size || size > 65536) return error("engine", "Kích thước kết quả không hợp lệ.");
    // sim_run may have grown WebAssembly.Memory. Recreate the view.
    const view = new Uint8Array(memory.buffer, output, size);
    return JSON.parse(new TextDecoder("utf-8", { fatal: true }).decode(view));
  } catch {
    return error("engine", "Không chạy được bộ thử Rust. Hãy mở lại Studio và thử ít cặp hơn.");
  }
}
