import { execFileSync } from 'node:child_process';
import { MIN_EDGE, TARGET, sourceKey } from './match.mjs';

const MAX_BYTES = 250 * 1024, MAX_SOURCE = 25 * 1024 * 1024;
const png = Buffer.from('89504e470d0a1a0a', 'hex');

/** Chữ ký tệp là kiểm tra đầu tiên. Vẫn phải giải mã khung hình trước khi chấp nhận. */
export function sniff(b) {
  if (!Buffer.isBuffer(b) || b.length < 12) return null;
  if (b[0] === 0xff && b[1] === 0xd8 && b[2] === 0xff) return 'jpg';
  if (b.subarray(0, 8).equals(png)) return 'png';
  if (/^GIF8[79]a$/.test(b.toString('latin1', 0, 6))) return 'gif';
  if (b.toString('latin1', 0, 4) === 'RIFF' && b.toString('latin1', 8, 12) === 'WEBP') return 'webp';
  return null;
}

function validateBytes(bytes) {
  if (bytes?.length > MAX_SOURCE) throw new Error('source-too-large');
  if (!sniff(bytes)) throw new Error('invalid-image');
  return bytes;
}

async function load(url, request) {
  const signal = AbortSignal.timeout(25000);
  for (let i = 0; i <= 4; i++) {
    if (!sourceKey(url)) throw new Error('invalid-url');
    const r = await request(url, {
      signal, redirect: 'manual',
      headers: { Accept: 'image/webp,image/jpeg,image/png,image/gif', 'User-Agent': 'MemeDuelImageFetcher/2.0' },
    });
    if ([301, 302, 303, 307, 308].includes(r.status) && r.headers.get('location')) {
      await r.body?.cancel();
      url = new URL(r.headers.get('location'), url).href;
      continue;
    }
    if (!r.ok || !r.body) {
      await r.body?.cancel();
      throw new Error('HTTP ' + r.status);
    }
    if (Number(r.headers.get('content-length')) > MAX_SOURCE ||
        /^(text\/|image\/svg|application\/(json|xml))/i.test(r.headers.get('content-type') ?? '')) {
      await r.body.cancel();
      throw new Error('invalid-response');
    }
    const chunks = [];
    let size = 0;
    for await (const chunk of r.body) {
      size += chunk.byteLength;
      if (size > MAX_SOURCE) throw new Error('source-too-large');
      chunks.push(chunk);
    }
    return { bytes: validateBytes(Buffer.concat(chunks)), finalUrl: url };
  }
  throw new Error('too-many-redirects');
}

export async function download(url, request = fetch) {
  for (const delay of [0, 8000, 20000, 45000]) {
    if (delay) await new Promise((resolve) => setTimeout(resolve, delay));
    try { return await load(url, request); } catch (e) {
      if (delay === 45000 || !/^HTTP (429|503)$/.test(e.message)) throw e;
    }
  }
}

function tool(name, args, input) {
  return execFileSync(name, ['-v', 'error', '-protocol_whitelist', 'pipe', ...args], {
    input, windowsHide: true, timeout: 30000, maxBuffer: MAX_SOURCE, stdio: ['pipe', 'pipe', 'pipe'],
  });
}

export function dimensions(input) {
  validateBytes(input);
  const result = tool('ffprobe', ['-select_streams', 'v:0', '-show_entries', 'stream=width,height',
    '-of', 'csv=p=0:s=x', 'pipe:0'], input).toString().trim();
  const [w, h] = result.split('x').map(Number);
  if (!Number.isInteger(w) || !Number.isInteger(h) || w <= 0 || h <= 0 || w * h > 50000000) {
    throw new Error('invalid-dimensions');
  }
  if (Math.min(w, h) < MIN_EDGE) throw new Error('too-small');
  return { width: w, height: h };
}

/** Giữ tỉ lệ, không phóng to. Kiểm cả ô vuông có thể cắt sau khi thu nhỏ. */
export function encode(bytes) {
  const original = dimensions(bytes);
  for (const quality of [90, 88, 85, 80, 75, 70]) {
    const webp = tool('ffmpeg', ['-xerror', '-i', 'pipe:0', '-frames:v', '1', '-vf',
      "scale='min(" + TARGET + ",iw)':'min(1260,ih)':force_original_aspect_ratio=decrease:flags=lanczos",
      '-c:v', 'libwebp', '-quality', String(quality), '-compression_level', '6', '-f', 'webp', 'pipe:1'], bytes);
    if (sniff(webp) !== 'webp') throw new Error('invalid-webp');
    if (webp.length <= MAX_BYTES) {
      const { width, height } = dimensions(webp);
      return { ...original, previewWidth: width, previewHeight: height, quality, webp };
    }
  }
  throw new Error('webp-too-large');
}
