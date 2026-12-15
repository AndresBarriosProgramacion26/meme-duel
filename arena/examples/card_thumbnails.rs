//! Offline gallery thumbnails. The game reads the same small BC1 blocks directly on the GPU.
//! Run after art generation with cargo run --release -p meme-duel-arena --example card_thumbnails.
use image::{
    imageops::{resize, FilterType},
    ImageFormat, RgbImage,
};
use meme_duel_core::catalog;
use std::{
    collections::HashMap,
    env, fs,
    io::Write,
    path::{Path, PathBuf},
};

type Result<T> = std::result::Result<T, Box<dyn std::error::Error>>;
type Pixel = [i32; 3];
type Block = [Pixel; 16];

// Little-endian. Bump MAGIC whenever format, compression or mip generation changes.
// Header: magic, count, bytes per tile. Index: id, code+stem digest, JPEG digest,
// compressed tile digest. Payload: consecutive bottom-up tiles in index order.
const MAGIC: &[u8; 8] = b"MDTHMB01";
const LEVELS: [u32; 3] = [192, 96, 48];
const TILE: usize = (192 * 192 + 96 * 96 + 48 * 48) / 2;
const HEADER: usize = 16;
const RECORD: usize = 20;

fn digest(bytes: &[u8]) -> u32 {
    bytes
        .iter()
        .fold(2166136261, |h, &v| (h ^ v as u32).wrapping_mul(16777619))
}

fn distance(a: Pixel, b: Pixel) -> i32 {
    (0..3).map(|i| (a[i] - b[i]).pow(2)).sum()
}

fn rgb565([r, g, b]: Pixel) -> u16 {
    (((r * 31 + 127) / 255) << 11 | ((g * 63 + 127) / 255) << 5 | ((b * 31 + 127) / 255)) as u16
}

fn palette(a: u16, b: u16) -> [Pixel; 4] {
    fn unpack(t: u16) -> Pixel {
        let v = t as i32;
        let (r, g, b) = (v >> 11, (v >> 5) & 63, v & 31);
        [r << 3 | r >> 2, g << 2 | g >> 4, b << 3 | b >> 2]
    }
    let (a, b) = (unpack(a), unpack(b));
    [
        a,
        b,
        std::array::from_fn(|i| (2 * a[i] + b[i]) / 3),
        std::array::from_fn(|i| (a[i] + 2 * b[i]) / 3),
    ]
}

// BC1 opaque mode. Start at distant colors, then refit the two RGB565 endpoints
// to the chosen selectors by least squares. Keep the lowest-error iteration.
fn encode(block: &Block) -> [u8; 8] {
    let far = |p| *block.iter().max_by_key(|&&q| distance(p, q)).unwrap();
    let mut a = far(block[0]);
    let mut b = far(a);
    let (mut best, mut error) = ([0; 8], i32::MAX);
    for _ in 0..3 {
        let (mut x, mut y) = (rgb565(a), rgb565(b));
        if x < y {
            std::mem::swap(&mut x, &mut y);
        }
        if x == y {
            if x == 0 {
                x = 1;
            } else {
                y -= 1;
            }
        }
        let colors = palette(x, y);
        let (mut score, mut bits) = (0, 0u32);
        let (mut aa, mut ab, mut bb) = (0, 0, 0);
        let (mut ca, mut cb) = ([0; 3], [0; 3]);
        for (i, &p) in block.iter().enumerate() {
            let (d, k) = (0..4).map(|j| (distance(p, colors[j]), j)).min().unwrap();
            score += d;
            bits |= (k as u32) << (i * 2);
            let u = [3, 0, 2, 1][k];
            let v = 3 - u;
            aa += u * u;
            ab += u * v;
            bb += v * v;
            for j in 0..3 {
                ca[j] += 3 * u * p[j];
                cb[j] += 3 * v * p[j];
            }
        }
        if score >= error {
            break;
        }
        error = score;
        best[0..2].copy_from_slice(&x.to_le_bytes());
        best[2..4].copy_from_slice(&y.to_le_bytes());
        best[4..].copy_from_slice(&bits.to_le_bytes());
        let det = aa * bb - ab * ab;
        if det == 0 || error == 0 {
            break;
        }
        let rounded = |value: i32| ((value + det / 2) / det).clamp(0, 255);
        for j in 0..3 {
            a[j] = rounded(ca[j] * bb - cb[j] * ab);
            b[j] = rounded(cb[j] * aa - ca[j] * ab);
        }
        if rgb565(a) == x && rgb565(b) == y {
            break;
        }
    }
    best
}

fn level(pixels: &RgbImage, output: &mut Vec<u8>) {
    for y in (0..pixels.height()).step_by(4) {
        for x in (0..pixels.width()).step_by(4) {
            let block = std::array::from_fn(|i| {
                pixels
                    .get_pixel(x + i as u32 % 4, pixels.height() - 1 - y - i as u32 / 4)
                    .0
                    .map(i32::from)
            });
            output.extend_from_slice(&encode(&block));
        }
    }
}

fn compress(jpeg: &[u8], out: &mut Vec<u8>) -> Result<()> {
    let mut pixels = image::load_from_memory_with_format(jpeg, ImageFormat::Jpeg)?.into_rgb8();
    if pixels.dimensions() != (600, 600) {
        return Err("expected 600x600 JPEG".into());
    }
    for side in LEVELS {
        pixels = resize(&pixels, side, side, FilterType::Lanczos3);
        level(&pixels, out);
    }
    Ok(())
}

fn reuse(data: &[u8]) -> HashMap<(u32, u32, u64), &[u8]> {
    let mut map = HashMap::new();
    if data.len() < HEADER || &data[..8] != MAGIC {
        return map;
    }
    let read = |i| u32::from_le_bytes(data[i..i + 4].try_into().unwrap());
    let count = read(8) as usize;
    if read(12) != TILE as u32
        || (data.len() - HEADER) / (RECORD + TILE) != count
        || data.len() - HEADER != count * (RECORD + TILE)
    {
        return map;
    }
    for i in 0..count {
        let at = HEADER + i * RECORD;
        let original = u64::from_le_bytes(data[at + 8..at + 16].try_into().unwrap());
        let start = HEADER + count * RECORD + i * TILE;
        let tile = &data[start..start + TILE];
        if digest(tile) == read(at + 16) {
            map.insert((read(at), read(at + 4), original), tile);
        }
    }
    map
}

fn build(art: &Path, output: &Path) -> Result<()> {
    let manifest = Path::new(env!("CARGO_MANIFEST_DIR")).join("data/illustrations.json");
    let index: serde_json::Value = serde_json::from_slice(&fs::read(manifest)?)?;
    let cards = &catalog().cards;
    let old = fs::read(output).unwrap_or_default();
    let cache = reuse(&old);
    let mut directory = Vec::with_capacity(HEADER + cards.len() * RECORD);
    let mut payload = Vec::with_capacity(cards.len() * TILE);
    let mut reused = 0;
    directory.extend_from_slice(MAGIC);
    directory.extend_from_slice(&0u32.to_le_bytes());
    directory.extend_from_slice(&(TILE as u32).to_le_bytes());

    for (i, c) in cards.iter().enumerate() {
        let code = &c.original.code;
        if index[code]["mode"] == "pending" {
            continue;
        }
        let stem = c.art.as_deref().unwrap_or(&c.id);
        if stem.is_empty()
            || !stem
                .bytes()
                .all(|x| x.is_ascii_lowercase() || x.is_ascii_digit() || x == b'-')
        {
            return Err(format!("{code}: invalid art name").into());
        }
        let path = art.join(format!("{stem}.jpg"));
        let bytes = fs::read(&path).map_err(|e| format!("{}: {e}", path.display()))?;
        let id = i as u32;
        let key = digest(format!("{code}\0{stem}").as_bytes());
        let source = bytes.iter().fold(14695981039346656037u64, |h, &b| {
            (h ^ b as u64).wrapping_mul(1099511628211)
        });
        let start = payload.len();
        if let Some(&tile) = cache.get(&(id, key, source)) {
            payload.extend_from_slice(tile);
            reused += 1;
        } else {
            compress(&bytes, &mut payload).map_err(|e| format!("{code}: {e}"))?;
        }
        assert_eq!(payload.len() - start, TILE);
        directory.extend_from_slice(&id.to_le_bytes());
        directory.extend_from_slice(&key.to_le_bytes());
        directory.extend_from_slice(&source.to_le_bytes());
        directory.extend_from_slice(&digest(&payload[start..]).to_le_bytes());
    }
    let count = payload.len() / TILE;
    directory[8..12].copy_from_slice(&(count as u32).to_le_bytes());
    if old.len() != directory.len() + payload.len()
        || !old.starts_with(&directory)
        || !old.ends_with(&payload)
    {
        // Same-volume atomic replace. A failed input never replaces a working pack.
        let tmp = output.with_extension(format!("{}.tmp~", std::process::id()));
        let mut file = fs::File::create_new(&tmp)?;
        let write = (|| -> std::io::Result<()> {
            file.write_all(&directory)?;
            file.write_all(&payload)?;
            file.sync_all()?;
            drop(file);
            fs::rename(&tmp, output)
        })();
        if write.is_err() {
            let _ = fs::remove_file(&tmp);
        }
        write?;
    }
    println!(
        "{}: {count} tiles, {reused} unchanged, {} bytes",
        output.display(),
        directory.len() + payload.len()
    );
    Ok(())
}

fn main() -> Result<()> {
    let args: Vec<_> = env::args_os().skip(1).map(PathBuf::from).collect();
    match args.as_slice() {
        [] => {
            let stream = Path::new(env!("CARGO_MANIFEST_DIR"))
                .parent()
                .unwrap()
                .join("unity/MemeDuel/Assets/StreamingAssets");
            build(&stream.join("Art"), &stream.join("CardThumbs.bin"))
        }
        [art, output] => build(art, output),
        _ => Err("Usage: card_thumbnails [ART_DIRECTORY OUTPUT_FILE]".into()),
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn opaque_neutrals_and_unity_scan_order() {
        for value in [0, 1, 127, 128, 254, 255] {
            let block = [[value; 3]; 16];
            let bytes = encode(&block);
            let a = u16::from_le_bytes([bytes[0], bytes[1]]);
            let b = u16::from_le_bytes([bytes[2], bytes[3]]);
            assert!(a > b);
            assert!(distance([value; 3], palette(a, b)[(bytes[4] & 3) as usize]) <= 48);
        }
        let image = RgbImage::from_fn(4, 4, |_, y| {
            if y < 2 {
                image::Rgb([255, 0, 0])
            } else {
                image::Rgb([0, 0, 255])
            }
        });
        let mut tile = Vec::new();
        level(&image, &mut tile);
        assert_eq!(tile, [0x00, 0xf8, 0x1f, 0, 0x55, 0x55, 0, 0]);
    }

    #[test]
    fn corrupt_or_truncated_tile_is_never_reused() {
        let mut data = Vec::new();
        data.extend_from_slice(MAGIC);
        data.extend_from_slice(&1u32.to_le_bytes());
        data.extend_from_slice(&(TILE as u32).to_le_bytes());
        data.resize(HEADER + RECORD + TILE, 0);
        let sum = digest(&data[HEADER + RECORD..]);
        data[HEADER + 16..HEADER + 20].copy_from_slice(&sum.to_le_bytes());
        assert_eq!(reuse(&data).len(), 1);
        data[HEADER + RECORD] ^= 1;
        assert!(reuse(&data).is_empty());
        assert!(reuse(&data[..data.len() - 1]).is_empty());
        data[8..12].copy_from_slice(&u32::MAX.to_le_bytes());
        assert!(reuse(&data).is_empty());
    }
}
