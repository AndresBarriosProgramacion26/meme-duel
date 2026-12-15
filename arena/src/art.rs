//! Import the art library for Unity. All coordinates refer to the original, top-left origin.
//! Retain native source pixels inside the requested region, then resize the entire square uniformly.
use crate::Result;
use image::{
    codecs::jpeg::{JpegDecoder, JpegEncoder},
    imageops::FilterType,
    metadata::Cicp,
    DynamicImage, ImageDecoder, ImageEncoder, Rgba, RgbaImage,
};
use meme_duel_core::{catalog, Card};
use serde::{de, Deserialize};
use std::{
    collections::{BTreeMap, BTreeSet},
    fmt, fs,
    hash::{DefaultHasher, Hash, Hasher},
    io::Cursor,
    path::{Component, Path, PathBuf},
    time::{SystemTime, UNIX_EPOCH},
};

const EDGE: u32 = 600;
const QUALITY: u8 = 96;
const CARD_COUNT: usize = 933;
type Region = [u32; 4];

#[derive(Deserialize, PartialEq, Debug, Clone, Copy, Hash)]
#[serde(rename_all = "lowercase")]
enum Mode {
    Source,
    Expanded,
    Extend,
    Pending,
}

// Optional correspondence between a source edge and the generated border.
// Each [p, u, v] maps source column p to background pixel (u,v), in native square
// coordinates after selecting the generation. Portrait uses row p and (v,u).
type Anchor = [u32; 3];
#[derive(Default, Debug, Deserialize, Hash)]
#[serde(default, deny_unknown_fields)]
struct Alignment {
    top: Vec<Anchor>,
    bottom: Vec<Anchor>,
    left: Vec<Anchor>,
    right: Vec<Anchor>,
    fade: u32,
    relax: u32,
}

#[derive(Deserialize)]
#[serde(rename_all = "camelCase")]
struct Illustration {
    #[serde(default)]
    file: PathBuf,
    region: Option<Region>,
    original: Option<PathBuf>,
    source_region: Option<Region>,
    at: Option<[u32; 2]>,
    #[serde(default)]
    wide: bool,
    matte: Option<[u8; 3]>,
    align: Option<Alignment>,
    mode: Mode,
}

// Deserializing straight into a map would silently keep the last of two identical keys.
struct Manifest(BTreeMap<String, Illustration>);
impl<'de> Deserialize<'de> for Manifest {
    fn deserialize<D: de::Deserializer<'de>>(decoder: D) -> std::result::Result<Self, D::Error> {
        struct Entries;
        impl<'de> de::Visitor<'de> for Entries {
            type Value = Manifest;
            fn expecting(&self, f: &mut fmt::Formatter) -> fmt::Result {
                f.write_str("a map keyed by card code")
            }
            fn visit_map<M: de::MapAccess<'de>>(
                self,
                mut map: M,
            ) -> std::result::Result<Manifest, M::Error> {
                let mut rows = BTreeMap::new();
                while let Some((code, value)) = map.next_entry::<String, Illustration>()? {
                    if rows.insert(code.clone(), value).is_some() {
                        return Err(de::Error::custom(format!(
                            "Trùng mã {code} trong illustrations.json"
                        )));
                    }
                }
                Ok(Manifest(rows))
            }
        }
        decoder.deserialize_map(Entries)
    }
}

#[derive(Debug)]
struct Job {
    code: String,
    file: String,
    mode: Mode,
    source_region: Option<Region>,
    background: Option<PathBuf>,
    region: Option<Region>,
    at: Option<[u32; 2]>,
    wide: bool,
    matte: Option<[u8; 3]>,
    align: Option<Alignment>,
}

struct Plan {
    inputs: BTreeMap<PathBuf, Vec<Job>>,
    expected: BTreeSet<String>,
    all: BTreeSet<String>,
}

fn resolve_input(
    root: &Path,
    approved: &Path,
    code: &str,
    path: &Path,
    original: bool,
) -> Result<PathBuf> {
    if path.as_os_str().is_empty()
        || !path
            .components()
            .all(|x| matches!(x, Component::Normal(_) | Component::CurDir))
    {
        return Err(format!("{code}: cần đường dẫn tương đối, nhận {}", path.display()).into());
    }
    let p = root
        .join(path)
        .canonicalize()
        .map_err(|e| format!("{code}: {}: {e}", path.display()))?;
    if !p.is_file()
        || !p.starts_with(root)
        || (original
            && (!p.starts_with(approved)
                || !p
                    .extension()
                    .is_some_and(|x| x.eq_ignore_ascii_case("webp"))))
    {
        return Err(format!(
            "{code}: {} không hợp lệ. Ảnh gốc phải là WebP trong public/cards",
            path.display()
        )
        .into());
    }
    Ok(p)
}

fn plan(root: &Path, cards: &[Card], data: &[u8]) -> Result<Plan> {
    let Manifest(mut manifest) = serde_json::from_slice(data)?;
    let root = root.canonicalize()?;
    let originals = root.join("public/cards").canonicalize()?;
    let mut inputs = BTreeMap::<PathBuf, Vec<Job>>::new();
    let (mut expected, mut all) = (BTreeSet::new(), BTreeSet::new());
    let (mut codes, mut ids) = (BTreeSet::new(), BTreeSet::new());
    for c in cards {
        let code = &c.original.code;
        let stem = c.art.as_deref().unwrap_or(&c.id);
        let file = format!("{stem}.jpg");
        if !ids.insert(&c.id)
            || !codes.insert(code)
            || !all.insert(file.clone())
            || stem.is_empty()
            || !stem
                .bytes()
                .all(|x| x.is_ascii_lowercase() || x.is_ascii_digit() || x == b'-')
        {
            return Err(format!("{code}: mã lá, id hoặc tên ảnh sai hay bị trùng ({stem})").into());
        }
        let spec = match manifest.remove(code) {
            Some(item) => item,
            None => {
                let art = c
                    .art
                    .as_ref()
                    .ok_or_else(|| format!("{code}: chưa có ảnh gốc, cần khai báo pending"))?;
                Illustration {
                    file: Path::new("public/cards").join(format!("{art}.webp")),
                    mode: Mode::Source,
                    original: None,
                    source_region: None,
                    region: None,
                    at: None,
                    wide: false,
                    matte: None,
                    align: None,
                }
            }
        };
        if spec.align.is_some() && spec.mode != Mode::Expanded {
            return Err(format!("{code}: chỉ expanded mới dùng được align").into());
        }
        if spec.mode == Mode::Pending {
            continue;
        }
        let (source, source_region, background) = match spec.mode {
            Mode::Source => {
                if spec.at.is_some() || spec.source_region.is_some() || spec.original.is_some() {
                    return Err(
                        format!("{code}: source chỉ nhận file, region vuông và matte").into(),
                    );
                }
                (spec.file.clone(), spec.region, None)
            }
            Mode::Expanded | Mode::Extend => {
                let path = spec
                    .original
                    .ok_or_else(|| format!("{code}: thiếu original"))?;
                let bg = if spec.mode == Mode::Expanded {
                    Some(resolve_input(&root, &originals, code, &spec.file, false)?)
                } else {
                    if spec.region.is_some() || !spec.file.as_os_str().is_empty() {
                        return Err(format!(
                            "{code}: extend chỉ dùng original, sourceRegion, at, wide và matte"
                        )
                        .into());
                    }
                    None
                };
                (path, spec.source_region, bg)
            }
            Mode::Pending => unreachable!(),
        };
        let path = resolve_input(&root, &originals, code, &source, true)?;
        let jobs = inputs.entry(path).or_default();
        if let Some(prev) = jobs.iter().find(|j| j.source_region == source_region) {
            return Err(format!(
                "{code}: dùng trùng vùng ảnh với {} ở {}",
                prev.code,
                source.display()
            )
            .into());
        }
        expected.insert(file.clone());
        jobs.push(Job {
            code: code.clone(),
            file,
            mode: spec.mode,
            source_region,
            background,
            region: spec.region,
            at: spec.at,
            wide: spec.wide,
            matte: spec.matte,
            align: spec.align,
        });
    }
    if !manifest.is_empty() {
        return Err(format!("Mã lạ trong illustrations.json: {:?}", manifest.keys()).into());
    }
    Ok(Plan {
        inputs,
        expected,
        all,
    })
}
// EXIF IFD0 stores a deterministic source/region fingerprint as ImageDescription.
// The Exif sub-IFD contains ColorSpace=1 (sRGB). No absolute path or build date is exported.
fn stamp(source: u64, job: &Job, background: Option<&[u8]>) -> Vec<u8> {
    let mut hash = DefaultHasher::new();
    (
        "MemeDuelArt-v2",
        EDGE,
        QUALITY,
        source,
        job.mode,
        job.source_region,
        job.region,
        job.at,
        job.wide,
        background,
    )
        .hash(&mut hash);
    if let Some(align) = &job.align {
        ("border-v1", align).hash(&mut hash);
    }
    let mut data = vec![
        b'I', b'I', 42, 0, 8, 0, 0, 0, 2, 0, 0x0e, 0x01, 2, 0, 17, 0, 0, 0, 56, 0, 0, 0, 0x69,
        0x87, 4, 0, 1, 0, 0, 0, 38, 0, 0, 0, 0, 0, 0, 0, 1, 0, 1, 0xa0, 3, 0, 1, 0, 0, 0, 1, 0, 0,
        0, 0, 0, 0, 0,
    ];
    data.extend(format!("{:016x}\0", hash.finish()).as_bytes());
    data
}

fn cached(dest: &Path, source_time: SystemTime, metadata: &[u8]) -> bool {
    let Ok(time) = dest.metadata().and_then(|m| m.modified()) else {
        return false;
    };
    if time < source_time {
        return false;
    }
    let Ok(bytes) = fs::read(dest) else {
        return false;
    };
    if !bytes.ends_with(&[0xff, 0xd9]) {
        return false;
    }
    let Ok(mut jpg) = JpegDecoder::new(Cursor::new(bytes)) else {
        return false;
    };
    jpg.dimensions() == (EDGE, EDGE)
        && jpg.exif_metadata().ok().flatten().as_deref() == Some(metadata)
        && DynamicImage::from_decoder(jpg).is_ok()
}

fn select(image: &DynamicImage, region: Option<Region>, square: bool) -> Result<DynamicImage> {
    let [x, y, w, h] = region.unwrap_or([0, 0, image.width(), image.height()]);
    if w == 0
        || h == 0
        || (square && w != h)
        || x.saturating_add(w) > image.width()
        || y.saturating_add(h) > image.height()
    {
        return Err(format!(
            "Vùng [{x},{y},{w},{h}] sai kích thước hoặc ngoài ảnh {}×{} (yêu cầu vuông: {square})",
            image.width(),
            image.height()
        )
        .into());
    }
    Ok(image.crop_imm(x, y, w, h))
}

// Two moving averages approximate a smooth triangular kernel along an edge.
// The radius increases outwards. Row zero reproduces the edge exactly.
fn diffuse(line: &mut [[u32; 4]], radius: usize) {
    if radius == 0 {
        return;
    }
    let mut sums = Vec::with_capacity(line.len() + 1);
    let mut acc = [0u32; 4];
    sums.push(acc);
    for pixel in line.iter() {
        for k in 0..4 {
            acc[k] += pixel[k]
        }
        sums.push(acc);
    }
    let n = line.len();
    for (i, px) in line.iter_mut().enumerate() {
        let a = i.saturating_sub(radius);
        let b = (i + 1 + radius).min(n);
        let width = (b - a) as u32;
        for k in 0..4 {
            px[k] = (sums[b][k] - sums[a][k] + width / 2) / width
        }
    }
}

// Read only the nearest 1–4 rows (or columns) of the authentic image.
// No copies, reflections, or blur of the central image are drawn into its own bounds.
// The JPEG has no alpha channel. This is the existing .card .art matte in arena/print.
// A light or dark backdrop for transparent lettering can be specified per illustration.
const DEFAULT_MATTE: [u8; 3] = [9, 13, 38];

fn over_matte(p: &mut Rgba<u8>, matte: [u8; 3]) {
    let a = u32::from(p[3]);
    if a != 255 {
        for (v, bg) in p.0[..3].iter_mut().zip(matte) {
            *v = ((a * u32::from(*v) + (255 - a) * u32::from(bg) + 127) / 255) as u8;
        }
        p[3] = 255;
    }
}

// Do not spread a cutout silhouette into its unused margins. Sample only the two
// edges facing the missing area so a few isolated transparent pixels are harmless.
fn clear_margins(src: &RgbaImage) -> bool {
    let (w, h) = src.dimensions();
    let horizontal = w >= h;
    let edge = w.max(h);
    let mut clear = 0;
    for u in 0..edge {
        let pair = if horizontal {
            [(u, 0), (u, h - 1)]
        } else {
            [(0, u), (w - 1, u)]
        };
        for (x, y) in pair {
            clear += u32::from(src.get_pixel(x, y)[3] == 0);
        }
    }
    clear >= edge
}

fn fill_strips(dst: &mut RgbaImage, src: &RgbaImage, at: [u32; 2], matte: [u8; 3]) {
    let edge = dst.width();
    let horizontal = src.width() == edge;
    let short = src.height().min(src.width());
    let offset = if horizontal { at[1] } else { at[0] };
    let coords = |u, v| if horizontal { (u, v) } else { (v, u) };
    for (first, missing) in [(true, offset), (false, edge - short - offset)] {
        if missing == 0 {
            continue;
        }
        let mut line = vec![[0u32; 4]; edge as usize];
        for d in 0..missing {
            let count = (1 + d).min(4).min(short);
            for u in 0..edge {
                let mut sum = [0u32; 4];
                for k in 0..count {
                    let (x, y) = coords(u, if first { k } else { short - k - 1 });
                    let mut pixel = *src.get_pixel(x, y);
                    // Keep the seam pixel exact. Do not diffuse hidden RGB from later rows.
                    if d != 0 {
                        over_matte(&mut pixel, matte);
                    }
                    for i in 0..4 {
                        sum[i] += u32::from(pixel[i])
                    }
                }
                line[u as usize] = sum.map(|c| (c + count / 2) / count)
            }
            let radius = d as usize;
            diffuse(&mut line, radius);
            diffuse(&mut line, radius);
            let v = if first {
                offset - d - 1
            } else {
                offset + short + d
            };
            for (u, px) in line.iter().enumerate() {
                let (x, y) = coords(u as u32, v);
                dst.put_pixel(x, y, Rgba(px.map(|c| c as u8)));
            }
        }
    }
}

fn validate_anchors(anchors: &[Anchor], last: u32, missing: u32, start: bool) -> Result<()> {
    if !anchors.is_empty()
        && (missing == 0
            || anchors.len() < 2
            || anchors[0][0] != 0
            || anchors.last().unwrap()[0] != last
            || anchors
                .windows(2)
                .any(|p| p[0][0] >= p[1][0] || p[0][1] >= p[1][1])
            || anchors
                .iter()
                .any(|&[_, u, v]| u > last || v > last || if start { v == 0 } else { v == last }))
    {
        return Err(format!(
            "align cần mốc [p,u,v] tăng dần theo p và u, phủ từ 0 đến {last}, còn đủ nền ở mép"
        )
        .into());
    }
    Ok(())
}

fn match_colour(
    out: &mut RgbaImage,
    seam_diffs: &[[u32; 4]],
    horizontal: bool,
    start: bool,
    seam: u32,
    missing: u32,
    fade: u32,
) {
    if fade == 0 {
        return;
    }
    let edge = out.width();
    // Diffuse the low-frequency colour mismatch only into the new pixels.
    // Preserve detail by fading out the fine correction within a few pixels.
    let mut near = seam_diffs.to_vec();
    diffuse(&mut near, 4);
    diffuse(&mut near, 4);
    let mut tone = seam_diffs.to_vec();
    let radius = (fade as usize / 4).clamp(2, 18);
    diffuse(&mut tone, radius);
    diffuse(&mut tone, radius);
    for d in 1..=missing.min(fade) {
        let t = 1.0 - (d - 1) as f32 / fade as f32;
        let fine = (1.0 - d as f32 / 4.0).max(0.0);
        let mid = (1.0 - d as f32 / 19.0).max(0.0);
        for p in 0..edge {
            let q = if start { seam - d } else { seam + d };
            let (x, y) = if horizontal { (p, q) } else { (q, p) };
            let pixel = out.get_pixel_mut(x, y);
            for k in 0..3 {
                let detail = seam_diffs[p as usize][k] as f32 - 255.;
                let broad = (tone[p as usize][k] as f32 - 255.).clamp(-38., 38.);
                let local = (near[p as usize][k] as f32 - 255.).clamp(-76., 76.);
                let level = broad + (local - broad) * mid;
                let adjust = t * t * (level + (detail - level) * fine);
                pixel[k] = (pixel[k] as f32 + adjust).round().clamp(0., 255.) as u8;
            }
        }
    }
}

// Map only the two missing strips. Normal distance is measured outwards from the
// marked seam. Crop surplus border or stretch a short border to fill the margin.
fn fit_border(
    base: &RgbaImage,
    src: &RgbaImage,
    at: [u32; 2],
    align: &Alignment,
) -> Result<RgbaImage> {
    let edge = base.width();
    let last = edge - 1;
    let horizontal = src.width() == edge;
    let short = src.height().min(src.width());
    let offset = if horizontal { at[1] } else { at[0] };
    let (first, second, other_a, other_b) = if horizontal {
        (&align.top, &align.bottom, &align.left, &align.right)
    } else {
        (&align.left, &align.right, &align.top, &align.bottom)
    };
    if !other_a.is_empty()
        || !other_b.is_empty()
        || short == edge
        || align.fade.max(align.relax) > edge
    {
        return Err(
            "align chỉ áp dụng cho cạnh còn thiếu. fade và relax không được vượt chiều dài cạnh"
                .into(),
        );
    }
    let coords = |u, v| if horizontal { (u, v) } else { (v, u) };
    let mut out = RgbaImage::new(edge, edge);
    for (start, missing, anchors) in [
        (true, offset, first),
        (false, edge - short - offset, second),
    ] {
        let seam = if start { offset } else { offset + short - 1 };
        validate_anchors(anchors, last, missing, start)?;
        if missing == 0 {
            continue;
        }
        let mut segment = 0;
        let mut seam_diffs = Vec::with_capacity(edge as usize);
        for p in 0..edge {
            let (u, v) = if anchors.is_empty() {
                (p as f32, seam as f32)
            } else {
                while p > anchors[segment + 1][0] {
                    segment += 1;
                }
                let [x, a, b] = anchors[segment];
                let [y, c, d] = anchors[segment + 1];
                let t = (p - x) as f32 / (y - x) as f32;
                let mix = |m: u32, n: u32| m as f32 + (n as f32 - m as f32) * t;
                (mix(a, c), mix(b, d))
            };
            let available = if start { v } else { last as f32 - v };
            // Optionally let displacement diminish to zero outside the join.
            // Limit the slope so that the sampling order cannot reverse.
            let excess = available - missing as f32;
            let relax = (align.relax as f32)
                .max(2.0 * excess.abs())
                .min(missing as f32);
            let rate = (available / missing as f32).min(1.0);
            for d in 0..=missing {
                let z = if align.relax > 0 {
                    d as f32 + excess * (d as f32 / relax).min(1.0)
                } else {
                    d as f32 * rate
                };
                let q = if start { v - z } else { v + z };
                let (a, b) = if horizontal { (u, q) } else { (q, u) };
                let clamp = |x: f32| x.clamp(0., last as f32);
                let pixel = image::imageops::interpolate_bilinear(base, clamp(a), clamp(b))
                    .ok_or("Mốc ngoài ảnh")?;
                if d == 0 {
                    let (x, y) = coords(p, if start { 0 } else { short - 1 });
                    let original = src.get_pixel(x, y);
                    seam_diffs.push(std::array::from_fn(|k| {
                        255 + u32::from(original[k]) - u32::from(pixel[k])
                    }));
                } else {
                    let (x, y) = coords(p, if start { seam - d } else { seam + d });
                    out.put_pixel(x, y, pixel);
                }
            }
        }
        match_colour(
            &mut out,
            &seam_diffs,
            horizontal,
            start,
            seam,
            missing,
            align.fade,
        );
    }
    Ok(out)
}

// Restore the approved WebP last, in its own pixel coordinates. Verify all four channels
// before the single final resample. JPEG output itself is lossy.
fn compose(src: &DynamicImage, job: &Job, background: Option<&[u8]>) -> Result<DynamicImage> {
    let original = select(src, job.source_region, job.mode == Mode::Source)?;
    if job.mode == Mode::Source {
        return Ok(original);
    }
    let src = original.into_rgba8();
    let (w, h) = src.dimensions();
    let edge = w.max(h);
    let shift = job.at.unwrap_or([(edge - w) / 2, (edge - h) / 2]);
    let [x, y] = shift;
    if x > edge - w || y > edge - h {
        return Err(
            format!("at [{x},{y}] không chứa trọn vùng {w}×{h} trong {edge}×{edge}").into(),
        );
    }
    let mut dst = if let Some(bytes) = background {
        let mut base = image::load_from_memory(bytes)?;
        base.apply_color_space(Cicp::SRGB, Default::default())?;
        let square = select(&base, job.region, true)?
            .resize_exact(edge, edge, FilterType::Lanczos3)
            .into_rgba8();
        match &job.align {
            Some(align) => fit_border(&square, &src, shift, align)?,
            None => square,
        }
    } else {
        if !job.wide && u64::from(edge - w.min(h)) * 5 > u64::from(edge) {
            return Err(
                format!("Phần bù vượt 20% cạnh ở ảnh {w}×{h}. Cần xác nhận wide: true").into(),
            );
        }
        let mut blank = RgbaImage::new(edge, edge);
        if !clear_margins(&src) {
            fill_strips(&mut blank, &src, shift, job.matte.unwrap_or(DEFAULT_MATTE));
        }
        blank
    };
    image::imageops::replace(&mut dst, &src, i64::from(x), i64::from(y));
    let stride = edge as usize * 4;
    for (i, row) in src.as_raw().chunks_exact(w as usize * 4).enumerate() {
        let start = (y as usize + i) * stride + x as usize * 4;
        if &dst.as_raw()[start..start + row.len()] != row {
            return Err(format!("Sai pixel nguồn ở dòng {i}").into());
        }
    }
    Ok(DynamicImage::ImageRgba8(dst))
}

fn encode(mut src: DynamicImage, metadata: Vec<u8>, matte: [u8; 3]) -> Result<Vec<u8>> {
    // Verify RGBA in compose first. Flatten before Lanczos so transparent RGB can
    // neither turn into stripes in the JPEG nor contaminate adjacent visible pixels.
    if let Some(rgba) = src.as_mut_rgba8() {
        rgba.pixels_mut().for_each(|p| over_matte(p, matte));
    }
    let square = src.resize_exact(EDGE, EDGE, FilterType::Lanczos3).to_rgb8();
    let mut out = Vec::new();
    let mut jpg = JpegEncoder::new_with_quality(&mut out, QUALITY);
    jpg.set_exif_metadata(metadata)?;
    jpg.encode_image(&square)?;
    Ok(out)
}

fn stage_source(path: &Path, jobs: &[Job], dir: &Path, staging: &Path) -> Result<usize> {
    let mtime = path.metadata()?.modified()?;
    let bytes = fs::read(path)?;
    let mut hash = DefaultHasher::new();
    hash.write(&bytes);
    let mut decoded = None;
    let mut written = 0;
    for job in jobs {
        let (time, bg) = if let Some(p) = &job.background {
            (mtime.max(p.metadata()?.modified()?), Some(fs::read(p)?))
        } else {
            (mtime, None)
        };
        let matte = job.matte.unwrap_or(DEFAULT_MATTE);
        let mut key = hash.clone();
        // Plain VP8 is opaque. Keep its exact cache key, including animated art.
        if bytes.get(12..16) != Some(b"VP8 ") {
            ("alpha-v1", matte).hash(&mut key);
        }
        let metadata = stamp(key.finish(), job, bg.as_deref());
        if cached(&dir.join(&job.file), time, &metadata) {
            continue;
        }
        let src = match &decoded {
            Some(src) => src,
            None => {
                let image = image::load_from_memory(&bytes)?;
                if image.color_space() != Cicp::SRGB {
                    return Err("Ảnh nguồn không phải sRGB".into());
                }
                decoded.insert(image)
            }
        };
        let square = compose(src, job, bg.as_deref()).map_err(|e| format!("{}: {e}", job.code))?;
        fs::write(staging.join(&job.file), encode(square, metadata, matte)?)?;
        written += 1;
    }
    Ok(written)
}
// A failed decode must not replace any existing drawing or retire its previous remix.
struct Staging(PathBuf);
impl Drop for Staging {
    fn drop(&mut self) {
        let _ = fs::remove_dir_all(&self.0);
    }
}

// Remove only catalog-owned files. In particular, never sweep arbitrary photos from
// a caller's output folder. A still-active Unity asset keeps its original .meta (GUID).
fn retire(dir: &Path, names: impl Iterator<Item = String>) -> Result<()> {
    if !dir.is_dir() {
        return Ok(());
    }
    for name in names {
        for file in [name.clone(), format!("{name}.meta")] {
            let path = dir.join(file);
            if path.is_file() {
                fs::remove_file(path)?
            }
        }
    }
    Ok(())
}

fn build(plan: Plan, dir: &Path) -> Result<usize> {
    let dir = std::path::absolute(dir)?;
    let parent = dir.parent().ok_or("Thiếu thư mục đích")?;
    let old_remix = parent.join("ArtRemix");
    if dir.as_os_str().eq_ignore_ascii_case(old_remix.as_os_str()) {
        return Err("ArtRemix đã ngừng dùng".into());
    }
    fs::create_dir_all(parent)?;
    let path = parent.join(format!(
        ".art-{}-{}",
        std::process::id(),
        SystemTime::now().duration_since(UNIX_EPOCH)?.as_nanos()
    ));
    fs::create_dir(&path)?;
    let stage = Staging(path);
    let sources: Vec<_> = plan.inputs.into_iter().collect();
    let threads = std::thread::available_parallelism()
        .map_or(1, usize::from)
        .min(3);
    let written = std::thread::scope(|scope| {
        let tasks: Vec<_> = sources
            .chunks(sources.len().div_ceil(threads).max(1))
            .map(|chunk| {
                let (dir, stage) = (&dir, &stage.0);
                scope.spawn(move || -> std::result::Result<usize, String> {
                    let mut count = 0;
                    for (src, jobs) in chunk {
                        count += stage_source(src, jobs, dir, stage)
                            .map_err(|e| format!("{} · {}: {e}", jobs[0].code, src.display()))?;
                    }
                    Ok(count)
                })
            })
            .collect();
        tasks
            .into_iter()
            .map(|task| task.join().map_err(|_| "Lỗi xử lý tranh".to_owned())?)
            .sum::<std::result::Result<usize, String>>()
    })?;
    fs::create_dir_all(&dir)?;
    for name in &plan.expected {
        let src = stage.0.join(name);
        if src.is_file() {
            fs::rename(src, dir.join(name))?
        }
    }
    retire(&dir, plan.all.difference(&plan.expected).cloned())?;
    retire(&old_remix, plan.all.into_iter())?;
    if old_remix.is_dir() && fs::read_dir(&old_remix)?.next().is_none() {
        fs::remove_dir(&old_remix)?;
        let meta = old_remix.with_extension("meta");
        if meta.is_file() {
            fs::remove_file(meta)?
        }
    }
    Ok(written)
}

pub fn export(dir: &Path) -> Result<()> {
    let cards = &catalog().cards;
    if cards.len() != CARD_COUNT {
        return Err(format!("Cần {CARD_COUNT} lá, kho hiện có {}", cards.len()).into());
    }
    let manifest = fs::read("arena/data/illustrations.json")?;
    let plan = plan(Path::new("."), cards, &manifest)?;
    let active = plan.expected.len();
    let written = build(plan, dir)?;
    println!("{active}/{CARD_COUNT} tranh, {} lá chờ · JPEG sRGB {EDGE}×{EDGE} Q{QUALITY} · ghi {written}, dùng lại {}",CARD_COUNT-active,active-written);
    Ok(())
}

#[cfg(test)]
mod tests {
    use super::*;
    use image::{Rgb, RgbImage};
    use std::{
        fs::{File, FileTimes},
        sync::atomic::{AtomicUsize, Ordering},
    };

    struct Fixture {
        root: Staging,
        dir: PathBuf,
        cards: Vec<Card>,
    }
    impl Fixture {
        fn new() -> Self {
            static COUNT: AtomicUsize = AtomicUsize::new(0);
            let root = std::env::temp_dir().join(format!(
                "meme-art-{}-{}",
                std::process::id(),
                COUNT.fetch_add(1, Ordering::Relaxed)
            ));
            fs::create_dir(&root).unwrap();
            let dir = root.join("Art");
            fs::create_dir_all(root.join("public/cards/_candidates")).unwrap();
            let mut cards = catalog().cards[..2].to_vec();
            for (i, c) in cards.iter_mut().enumerate() {
                c.original.id = format!("card-{i}");
                c.original.code = format!("C{i}");
                c.original.art = (i == 0).then(|| "old-0".into());
            }
            RgbImage::from_pixel(8, 8, Rgb([112, 112, 112]))
                .save(root.join("public/cards/old-0.webp"))
                .unwrap();
            RgbImage::from_fn(10, 6, |x, y| Rgb([(x * 19) as u8, (y * 14) as u8, 12]))
                .save(root.join("public/cards/_candidates/wide.webp"))
                .unwrap();
            RgbImage::from_pixel(24, 24, Rgb([10, 70, 250]))
                .save(root.join("base.png"))
                .unwrap();
            Self {
                root: Staging(root),
                dir,
                cards,
            }
        }
        fn run(&self, input: &str, n: usize) -> Result<usize> {
            build(
                plan(&self.root.0, &self.cards[..n], input.as_bytes())?,
                &self.dir,
            )
        }
    }
    const EXPANDED: &str = r#"{"C0":{"mode":"expanded","file":"base.png","original":"public/cards/_candidates/wide.webp"}}"#;
    fn pattern(w: u32, h: u32) -> DynamicImage {
        DynamicImage::ImageRgba8(RgbaImage::from_fn(w, h, |x, y| {
            Rgba([
                (x % 2 * 251) as u8,
                (y * 9) as u8,
                (x + y) as u8,
                (255 - x) as u8,
            ])
        }))
    }
    fn job(mode: Mode) -> Job {
        Job {
            code: "C0".into(),
            file: "old-0.jpg".into(),
            mode,
            source_region: None,
            background: None,
            region: None,
            at: None,
            wide: false,
            matte: None,
            align: None,
        }
    }
    fn assert_intact(actual: &RgbaImage, src: &DynamicImage, x: u32, y: u32) {
        let restored =
            image::imageops::crop_imm(actual, x, y, src.width(), src.height()).to_image();
        assert_eq!(restored.as_raw(), src.to_rgba8().as_raw())
    }

    #[test]
    fn expanded_keeps_the_original_at_native_size_then_exports_srgb() {
        let f = Fixture::new();
        let src = pattern(10, 6);
        let bg = fs::read(f.root.0.join("base.png")).unwrap();
        let mut j = job(Mode::Expanded);
        let full = compose(&src, &j, Some(&bg)).unwrap().into_rgba8();
        assert_eq!(full.dimensions(), (10, 10));
        assert_eq!(full.get_pixel(0, 0).0, [10, 70, 250, 255]);
        assert_eq!(full.get_pixel(9, 9).0, [10, 70, 250, 255]);
        assert_intact(&full, &src, 0, 2);
        j.source_region = Some([1, 1, 8, 4]);
        j.at = Some([0, 3]);
        j.region = Some([8, 8, 12, 12]);
        let shifted = compose(&src, &j, Some(&bg)).unwrap().into_rgba8();
        assert_eq!(shifted.dimensions(), (8, 8));
        assert_intact(&shifted, &src.crop_imm(1, 1, 8, 4), 0, 3);
        assert_eq!(f.run(EXPANDED, 1).unwrap(), 1);
        let jpg = fs::read(f.dir.join("old-0.jpg")).unwrap();
        let mut d = JpegDecoder::new(Cursor::new(jpg)).unwrap();
        assert_eq!(d.dimensions(), (600, 600));
        let exif = d.exif_metadata().unwrap().unwrap();
        assert_eq!(&exif[40..42], &[1, 0xa0]);
        assert_eq!(&exif[48..50], &[1, 0]);
    }

    #[test]
    fn corresponding_points_affect_only_new_border_pixels_in_both_orientations() {
        let mut bg = Cursor::new(Vec::<u8>::new());
        RgbImage::from_fn(10, 10, |x, y| Rgb([(x * 19) as u8, (y * 21) as u8, 12]))
            .write_to(&mut bg, image::ImageFormat::Png)
            .unwrap();
        let mut j = job(Mode::Expanded);
        for portrait in [false, true] {
            let (src, at) = if portrait {
                (pattern(6, 10), [2, 0])
            } else {
                (pattern(10, 6), [0, 2])
            };
            let first = vec![[0, 0, 3], [4, 5, 4], [9, 9, 2]];
            let second = vec![[0, 1, 6], [4, 3, 5], [9, 9, 7]];
            j.align = Some(if portrait {
                Alignment {
                    left: first,
                    right: second,
                    ..Default::default()
                }
            } else {
                Alignment {
                    top: first,
                    bottom: second,
                    ..Default::default()
                }
            });
            let render = |job: &Job| compose(&src, job, Some(bg.get_ref())).unwrap().into_rgba8();
            let square = render(&j);
            assert_intact(&square, &src, at[0], at[1]);
            if portrait {
                assert_eq!(square.get_pixel(1, 4).0, [3 * 19, 5 * 21, 12, 255]);
                assert_eq!(square.get_pixel(8, 4).0, [6 * 19, 3 * 21, 12, 255]);
            } else {
                assert_eq!(square.get_pixel(4, 1).0, [5 * 19, 3 * 21, 12, 255]);
                assert_eq!(square.get_pixel(4, 8).0, [3 * 19, 6 * 21, 12, 255]);
            }
            let align = j.align.as_mut().unwrap();
            align.fade = 6;
            align.relax = 3;
            let blended = render(&j);
            assert_ne!(square, blended);
            assert_intact(&blended, &src, at[0], at[1]);
        }
    }

    #[test]
    fn invalid_alignment_fails_before_publication_and_mapping_changes_invalidate_cache() {
        let f = Fixture::new();
        let with = |options: &str| {
            EXPANDED.replace(
                r#""mode":"expanded""#,
                &format!(r#""mode":"expanded","align":{{{options}}}"#),
            )
        };
        let good = with(r#""top":[[0,0,3],[9,8,4]],"fade":2"#);
        assert_eq!(f.run(EXPANDED, 1).unwrap(), 1);
        assert_eq!(f.run(&good, 1).unwrap(), 1);
        assert_eq!(f.run(&good, 1).unwrap(), 0);
        assert_eq!(f.run(&good.replace("[9,8,4]", "[9,8,2]"), 1).unwrap(), 1);
        let read = || fs::read(f.dir.join("old-0.jpg")).unwrap();
        let previous = read();
        for options in [
            r#""top":[[0,0,3]]"#,
            r#""top":[[1,0,3],[9,9,4]]"#,
            r#""top":[[0,0,3],[8,8,3]]"#,
            r#""top":[[0,0,0],[9,9,3]]"#,
            r#""top":[[0,0,4],[4,5,3],[4,6,3],[9,9,3]]"#,
            r#""top":[[0,2,4],[4,1,3],[9,9,3]]"#,
            r#""bottom":[[0,0,6],[9,9,9]]"#,
            r#""bottom":[[0,0,6],[9,10,7]]"#,
            r#""left":[[0,0,3],[9,9,4]]"#,
            r#""fade":11"#,
            r#""relax":11"#,
            r#""typo":2"#,
        ] {
            assert!(f.run(&with(options), 1).is_err(), "{options}");
            assert_eq!(read(), previous);
        }
        assert!(f.run(r#"{"C0":{"mode":"extend","original":"public/cards/_candidates/wide.webp","wide":true,"align":{}}}"#,1).is_err());
    }

    #[test]
    fn extend_is_bounded_and_diffuses_only_the_missing_strips() {
        let mut j = job(Mode::Extend);
        for (w, h) in [(10, 8), (8, 10), (8, 8)] {
            let src = pattern(w, h);
            let out = compose(&src, &j, None).unwrap().into_rgba8();
            let edge = w.max(h);
            assert_eq!(out.dimensions(), (edge, edge));
            assert_intact(&out, &src, (edge - w) / 2, (edge - h) / 2);
        }
        let horizontal = pattern(20, 8);
        assert!(compose(&horizontal, &j, None).is_err());
        j.wide = true;
        let p = compose(&horizontal, &j, None).unwrap().into_rgba8();
        assert_intact(&p, &horizontal, 0, 6);
        assert_eq!(p.get_pixel(0, 5), p.get_pixel(0, 6));
        assert_eq!(p.get_pixel(0, 14), p.get_pixel(0, 13));
        assert!(p.get_pixel(8, 0)[0].abs_diff(p.get_pixel(9, 0)[0]) < 30);
        let vertical = pattern(8, 20);
        j.at = Some([1, 0]);
        let v = compose(&vertical, &j, None).unwrap().into_rgba8();
        assert_intact(&v, &vertical, 1, 0);
        assert_eq!(v.get_pixel(0, 2), v.get_pixel(1, 2));
        j.at = Some([13, 0]);
        assert!(compose(&vertical, &j, None).is_err());
    }

    #[test]
    fn flatten_keeps_opaque_and_rounds_partial_alpha() {
        for (a, expected) in [
            (0, [10, 20, 30, 255]),
            (128, [110, 70, 20, 255]),
            (255, [210, 120, 10, 255]),
        ] {
            let mut p = Rgba([210, 120, 10, a]);
            over_matte(&mut p, [10, 20, 30]);
            assert_eq!(p.0, expected);
        }
    }

    #[test]
    fn transparent_rgb_never_bleeds_into_a_cutout_or_diffused_strip() {
        let mut j = job(Mode::Extend);
        j.wide = true;
        for clear in [true, false] {
            let render = |hidden| {
                let src = DynamicImage::ImageRgba8(RgbaImage::from_fn(20, 10, |x, _| {
                    if x < (if clear { 13 } else { 4 }) {
                        Rgba([hidden, 210, hidden, 0])
                    } else {
                        Rgba([200, 20, 40, 255])
                    }
                }));
                let square = compose(&src, &j, None).unwrap();
                let rgba = square.as_rgba8().unwrap();
                assert_intact(rgba, &src, 0, 5);
                assert_eq!(rgba.get_pixel(16, 4)[3] == 0, clear);
                encode(square, stamp(0, &j, None), DEFAULT_MATTE).unwrap()
            };
            assert_eq!(render(0), render(255));
        }
    }

    #[test]
    fn matte_change_refreshes_the_cache_and_dark_labels_stay_readable() {
        let f = Fixture::new();
        RgbaImage::from_pixel(8, 8, Rgba([3, 220, 141, 0]))
            .save(f.root.0.join("public/cards/old-0.webp"))
            .unwrap();
        let light =
            r#"{"C0":{"mode":"source","file":"public/cards/old-0.webp","matte":[247,248,252]}}"#;
        let at = || {
            image::open(f.dir.join("old-0.jpg"))
                .unwrap()
                .to_rgb8()
                .get_pixel(25, 25)
                .0
        };
        assert_eq!(f.run("{}", 1).unwrap(), 1);
        assert_eq!(f.run("{}", 1).unwrap(), 0);
        assert!(at().iter().all(|v| *v < 45));
        assert_eq!(f.run(light, 1).unwrap(), 1);
        assert_eq!(f.run(light, 1).unwrap(), 0);
        assert!(at().iter().all(|v| *v > 235));
        assert!(f.run(&light.replace("247", "300"), 1).is_err());
    }

    #[test]
    fn pending_clears_only_owned_files_and_retires_the_old_remix() {
        let f = Fixture::new();
        assert_eq!(f.run("{}", 1).unwrap(), 1);
        let remix = f.root.0.join("ArtRemix");
        fs::create_dir(&remix).unwrap();
        for folder in [&remix, &f.dir] {
            for file in [
                "old-0.jpg",
                "old-0.jpg.meta",
                "card-1.jpg",
                "card-1.jpg.meta",
            ] {
                fs::write(folder.join(file), "stale").unwrap()
            }
        }
        fs::write(f.dir.join("personal.jpg"), "keep").unwrap();
        let data = r#"{"C0":{"mode":"pending","file":""},"C1":{"mode":"pending"}}"#;
        assert_eq!(f.run(data, 2).unwrap(), 0);
        assert!(!remix.exists());
        assert_eq!(fs::read_dir(&f.dir).unwrap().count(), 1);
        assert_eq!(fs::read(f.dir.join("personal.jpg")).unwrap(), b"keep");
    }

    #[test]
    fn cache_checks_placement_time_and_corruption_and_failed_batches_keep_old_art() {
        let f = Fixture::new();
        assert_eq!(f.run(EXPANDED, 1).unwrap(), 1);
        assert_eq!(f.run(EXPANDED, 1).unwrap(), 0);
        let shifted = EXPANDED.replace(r#""mode":"expanded""#, r#""mode":"expanded","at":[0,1]"#);
        assert_eq!(f.run(&shifted, 1).unwrap(), 1);
        let dest = f.dir.join("old-0.jpg");
        File::options()
            .write(true)
            .open(&dest)
            .unwrap()
            .set_times(FileTimes::new().set_modified(UNIX_EPOCH))
            .unwrap();
        assert_eq!(f.run(&shifted, 1).unwrap(), 1);
        let first = fs::read(&dest).unwrap();
        for point in ["[0,5]", "[1,0]", "[4294967295,0]"] {
            assert!(f.run(&shifted.replace("[0,1]", point), 1).is_err());
            assert_eq!(fs::read(&dest).unwrap(), first);
        }
        fs::write(&dest, &first[..first.len() / 2]).unwrap();
        assert_eq!(f.run(&shifted, 1).unwrap(), 1);
    }

    #[test]
    fn rejects_invalid_input_and_requires_exact_source_for_expansion() {
        let mut f = Fixture::new();
        for data in [
            r#"{"XX":{"mode":"pending"}}"#,
            r#"{"C0":{"mode":"unknown"}}"#,
            r#"{"C0":{"mode":"pending"},"C0":{"mode":"pending"}}"#,
            r#"{"C0":{"file":"missing.png","mode":"expanded"}}"#,
            r#"{"C0":{"original":"base.png","mode":"extend"}}"#,
            r#"{"C0":{"file":"../base.png","mode":"source"}}"#,
            r#"{"C0":{"file":"public/cards/_candidates/wide.webp","mode":"source"}}"#,
            r#"{"C0":{"file":"public/cards/old-0.webp","mode":"source","region":[1,1,8,8]}}"#,
        ] {
            assert!(f.run(data, 1).is_err(), "{data}")
        }
        assert!(f.run("{}", 2).is_err());
        f.cards[1].original.art = f.cards[0].art.clone();
        assert!(f.run("{}", 2).is_err());
        assert!(!f.dir.exists());
        assert_eq!(f.run(r#"{"C0":{"file":"public/cards/_candidates/wide.webp","mode":"source","region":[1,0,6,6]}}"#,1).unwrap(),1);
    }
}
