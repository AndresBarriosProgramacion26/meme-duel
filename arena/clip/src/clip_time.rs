//! Frame starts for simple MP4s with a single AVC video track. Unsupported edits,
//! fragmentation, CFR and malformed metadata all leave the normal player in charge.
//! This reads sample tables only. It does not validate or decode the media payload.

pub const MAX_BYTES: usize = 64 * 1024 * 1024;
const MAX_FRAMES: usize = 108_000;
const MAX_SECONDS: i64 = 86_400;
const V1: u32 = 1 << 24; // FullBox version 1, flags 0

pub(super) fn word(b: &[u8], at: usize) -> Option<u32> {
    Some(u32::from_be_bytes(b.get(at..at + 4)?.try_into().ok()?))
}

fn wide(b: &[u8], at: usize) -> Option<u64> {
    Some(u64::from_be_bytes(b.get(at..at + 8)?.try_into().ok()?))
}

// Each step consumes a full header or fails. Never recurse or scan media payloads.
pub(super) fn next<'a>(b: &mut &'a [u8]) -> Option<(&'a [u8], &'a [u8])> {
    let tag = b.get(4..8)?;
    let (head, end) = match word(b, 0)? {
        0 => (8, b.len()),
        1 => (16, usize::try_from(wide(b, 8)?).ok()?),
        n => (8, n as usize),
    };
    let payload = b.get(head..end)?;
    *b = b.get(end..)?;
    Some((tag, payload))
}

pub(super) fn fields<'a, const N: usize>(
    mut b: &'a [u8],
    keys: [&[u8; 4]; N],
) -> Option<[Option<&'a [u8]>; N]> {
    let mut out = [None; N];
    for _ in 0..256 {
        if b.is_empty() {
            return Some(out);
        }
        let (tag, data) = next(&mut b)?;
        if let Some(i) = keys.iter().position(|k| tag == *k) {
            if out[i].replace(data).is_some() {
                return None;
            }
        }
    }
    None
}

fn scale(b: &[u8]) -> Option<i64> {
    let pos = match word(b, 0)? {
        0 => 12,
        V1 => 20,
        _ => return None,
    };
    let s = word(b, pos)?;
    (s > 0).then_some(s.into())
}

// One unit-rate edit compensates encoder delay. The movie clock measures
// the segment length, the media clock its start (and all stts/ctts entries).
fn edit(edts: Option<&[u8]>, movie: i64, media: i64, total: i64) -> Option<(i64, i64)> {
    let Some(data) = edts else {
        return Some((0, total));
    };
    let [e] = fields(data, [b"elst"])?;
    let e = e?;
    if word(e, 4)? != 1 {
        return None;
    }
    let (duration, start, rate) = match (word(e, 0)?, e.len()) {
        (0, 20) => (
            word(e, 8)? as u64,
            i64::from(word(e, 12)? as i32),
            word(e, 16)?,
        ),
        (V1, 28) => (wide(e, 8)?, wide(e, 16)? as i64, word(e, 24)?),
        _ => return None,
    };
    if rate != 65536 || start < 0 || duration == 0 || duration > (MAX_SECONDS * movie) as u64 {
        return None;
    }
    let ticks =
        (i128::from(duration) * i128::from(media) + i128::from(movie) / 2) / i128::from(movie);
    Some((start, ticks as i64))
}

fn rows(b: &[u8], n: usize) -> Option<&[[u8; 8]]> {
    let (runs, rest) = b.get(8..)?.as_chunks::<8>();
    (rest.is_empty() && runs.len() == word(b, 4)? as usize && runs.len() <= n).then_some(runs)
}

fn samples(desc: &[u8], sz: &[u8], bytes: usize) -> Option<usize> {
    if word(desc, 0)? != 0 || word(desc, 4)? != 1 || word(sz, 0)? != 0 {
        return None;
    }
    let mut entry = desc.get(8..)?;
    let (codec, info) = next(&mut entry)?;
    if !matches!(codec, b"avc1" | b"avc3") || !entry.is_empty() || info.len() < 78 {
        return None;
    }
    let n = word(sz, 8)? as usize;
    if !(3..=MAX_FRAMES).contains(&n) {
        return None;
    }
    let sizes = sz.get(12..)?;
    let size = match word(sz, 4)? {
        0 if sizes.len() == 4 * n => {
            sizes.as_chunks::<4>().0.iter().try_fold(0u64, |sum, &p| {
                let len = u32::from_be_bytes(p);
                (len > 0).then_some(sum + u64::from(len))
            })?
        }
        k if k > 0 && sizes.is_empty() => u64::from(k) * n as u64,
        _ => return None,
    };
    (size <= bytes as u64).then_some(n)
}

fn timeline(
    stbl: &[u8],
    edts: Option<&[u8]>,
    movie: i64,
    media: i64,
    bytes: usize,
    capacity: usize,
) -> Option<Vec<i64>> {
    let [desc, sz, ts, ct] = fields(stbl, [b"stsd", b"stsz", b"stts", b"ctts"])?;
    let n = samples(desc?, sz?, bytes)?;
    let ts = ts?;
    if n > capacity || word(ts, 0)? != 0 {
        return None;
    }
    let runs = rows(ts, n)?;
    if ct.is_none() && runs.len() <= 1 {
        return None;
    }

    // Decode time (DTS) starts at zero. MAX_FRAMES * u32::MAX fits in i64.
    let mut pts = Vec::new();
    pts.try_reserve_exact(n + 1).ok()?;
    let mut total = 0i64;
    for run in runs {
        let count = word(run, 0)? as usize;
        let step = i64::from(word(run, 4)?);
        if count == 0 || step == 0 || count > n - pts.len() {
            return None;
        }
        for _ in 0..count {
            pts.push(total);
            total += step;
        }
    }
    if pts.len() != n || total > MAX_SECONDS * media {
        return None;
    }
    if let Some(ct) = ct {
        // B-frames arrive out of presentation order. Version 1 offsets are signed.
        let signed = match word(ct, 0)? {
            0 => false,
            V1 => true,
            _ => return None,
        };
        let mut tail = pts.as_mut_slice();
        for run in rows(ct, n)? {
            let count = word(run, 0)? as usize;
            if count == 0 {
                return None;
            }
            let offset = word(run, 4)?;
            let delta = if signed {
                i64::from(offset as i32)
            } else {
                i64::from(offset)
            };
            let (part, rest) = tail.split_at_mut_checked(count)?;
            for p in part {
                *p += delta;
            }
            tail = rest;
        }
        if !tail.is_empty() {
            return None;
        }
        pts.sort_unstable();
    }

    let (base, end) = edit(edts, movie, media, total)?;
    if pts[0] != base || pts[n - 1] - base >= end || n as i64 * media > 120 * end {
        return None;
    }
    // Ignore one-tick variation from fractional frame rates. The final hold
    // only describes when playback stops, not the start of another frame.
    let gaps = pts.windows(2).map(|pair| pair[1] - pair[0]);
    let (min, max) = gaps.fold((i64::MAX, 0), |(lo, hi), d| (lo.min(d), hi.max(d)));
    if min < (media / 120).max(1) || max - min <= 1 {
        return None;
    }
    for p in &mut pts {
        let micros = i128::from(*p - base) * 1_000_000;
        *p = ((micros + i128::from(media) / 2) / i128::from(media)) as i64;
    }
    let duration = (i128::from(end) * 1_000_000 + i128::from(media) / 2) / i128::from(media);
    if duration <= i128::from(pts[n - 1]) {
        return None;
    }
    pts.push(duration as i64);
    Some(pts)
}

/// Presentation times in microseconds followed by the precise end boundary.
pub fn frame_pts_us(data: &[u8], capacity: usize) -> Option<Vec<i64>> {
    if data.len() > MAX_BYTES || data.get(4..8)? != b"ftyp" {
        return None;
    }
    let [ftyp, moov, mdat, moof] = fields(data, [b"ftyp", b"moov", b"mdat", b"moof"])?;
    if ftyp?.len() < 8 || moof.is_some() {
        return None;
    }
    let (mut moov, bytes) = (moov?, mdat?.len());
    let (mut movie, mut video) = (None, None);
    for _ in 0..256 {
        if moov.is_empty() {
            let (stbl, edts, media) = video?;
            return timeline(stbl, edts, movie?, media, bytes, capacity);
        }
        let (tag, b) = next(&mut moov)?;
        match tag {
            b"mvex" => return None,
            b"mvhd" if movie.is_none() => movie = Some(scale(b)?),
            b"mvhd" => return None,
            b"trak" => {
                let [mdia, edts] = fields(b, [b"mdia", b"edts"])?;
                let [hdlr, mdhd, minf] = fields(mdia?, [b"hdlr", b"mdhd", b"minf"])?;
                if hdlr?.get(8..12)? == b"vide" {
                    if video.is_some() {
                        return None;
                    }
                    let [stbl] = fields(minf?, [b"stbl"])?;
                    video = Some((stbl?, edts, scale(mdhd?)?));
                }
            }
            _ => (),
        }
    }
    None
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::md_frame_pts;
    use std::ptr;

    fn atom(tag: &[u8; 4], body: &[u8]) -> Vec<u8> {
        [(8 + body.len() as u32).to_be_bytes().as_slice(), tag, body].concat()
    }

    fn words(xs: &[u32]) -> Vec<u8> {
        xs.iter().flat_map(|x| x.to_be_bytes()).collect()
    }

    // Timing boxes only. Both clocks use 1,000 ticks/s, no encoded media needed.
    fn clip(n: u32, stts: &[u32], ctts: &[u32], elst: &[u32]) -> Vec<u8> {
        let scale = words(&[0, 0, 0, 1000]);
        let desc = [words(&[0, 1]), atom(b"avc1", &[0; 78])].concat();
        let mut tables = [
            atom(b"stsd", &desc),
            atom(b"stsz", &words(&[0, 1, n])),
            atom(b"stts", &words(stts)),
        ]
        .concat();
        if !ctts.is_empty() {
            tables.extend(atom(b"ctts", &words(ctts)));
        }
        let mdia = [
            atom(b"hdlr", b"\0\0\0\0\0\0\0\0vide"),
            atom(b"mdhd", &scale),
            atom(b"minf", &atom(b"stbl", &tables)),
        ]
        .concat();
        let mut track = atom(b"mdia", &mdia);
        if !elst.is_empty() {
            track.extend(atom(b"edts", &atom(b"elst", &words(elst))));
        }
        let moov = [atom(b"mvhd", &scale), atom(b"trak", &track)].concat();
        [
            atom(b"ftyp", b"mp42\0\0\0\0"),
            atom(b"mdat", &[0; 8]),
            atom(b"moov", &moov),
        ]
        .concat()
    }

    #[test]
    fn copies_only_the_requested_variable_timeline() {
        let b = clip(5, &[0, 3, 2, 30, 2, 80, 1, 20], &[], &[]);
        let mut times = [-1; 6];
        unsafe {
            assert_eq!(md_frame_pts(b.as_ptr(), b.len(), times.as_mut_ptr(), 4), 0);
            assert_eq!(md_frame_pts(b.as_ptr(), b.len(), ptr::null_mut(), 5), 0);
            assert_eq!(md_frame_pts(ptr::null(), b.len(), times.as_mut_ptr(), 5), 0);
            assert_eq!(
                md_frame_pts(b.as_ptr(), MAX_BYTES + 1, times.as_mut_ptr(), 5),
                0
            );
            assert_eq!(times, [-1; 6]);
            assert_eq!(md_frame_pts(b.as_ptr(), b.len(), times.as_mut_ptr(), 6), 5);
        }
        assert_eq!(times, [0, 30_000, 60_000, 140_000, 220_000, 240_000]);
    }

    #[test]
    fn b_frames_with_delay_and_signed_offsets_present_identically() {
        let dts = [0, 1, 4, 40];
        let offsets = [0, 3, 1, 40, 1, 100, 2, 0];
        let unsigned = clip(4, &dts, &offsets, &[0, 1, 140, 40, 65536]);
        let wide = clip(4, &dts, &offsets, &[V1, 1, 0, 140, 0, 40, 65536]);
        let signed = clip(4, &dts, &[V1, 3, 1, 0, 1, 60, 2, (-40i32) as u32], &[]);
        for clip in [unsigned, wide, signed] {
            assert_eq!(
                frame_pts_us(&clip, 4).unwrap()[..4],
                [0, 40_000, 80_000, 100_000]
            );
        }
    }

    #[test]
    fn cfr_rounding_or_a_different_final_hold_does_not_enable_vfr() {
        for ts in [
            &[0, 1, 5, 40][..],
            &[0, 3, 2, 33, 1, 34, 2, 33],
            &[0, 2, 4, 40, 1, 120],
        ] {
            assert!(frame_pts_us(&clip(5, ts, &[], &[]), 5).is_none());
        }
    }

    #[test]
    fn rejects_bad_sizes_counts_times_edits_and_fragments() {
        let ok = [0, 2, 2, 30, 2, 60];
        let b = clip(4, &ok, &[], &[]);
        assert!(frame_pts_us(&b, 4).is_some());
        for cut in 0..b.len() {
            assert!(frame_pts_us(&b[..cut], 4).is_none());
        }
        for bad in [
            clip(4, &[0, 1, u32::MAX, 40], &[], &[]),
            clip(4, &[0, 2, 2, 0, 2, 60], &[], &[]),
            clip(4, &[0, 2, 2, 2, 2, 60], &[], &[]),
            clip(4, &[0, 2, 2, u32::MAX, 2, 60], &[], &[]),
            clip(4, &ok, &[0, 1, 3, 0], &[]),
            clip(4, &ok, &[0, 1, u32::MAX, 0], &[]),
            clip(4, &ok, &[0, 3, 1, 0, 1, 30, 2, 0], &[]),
            clip(4, &ok, &[], &[0, 1, 120, 0, 65536]),
            clip(4, &ok, &[], &[0, 2, 90, 0, 65536, 90, 0, 65536]),
            clip(u32::MAX, &ok, &[], &[]),
            [b.clone(), atom(b"moof", &[])].concat(),
            [b, words(&[1, 0, u32::MAX, u32::MAX])].concat(),
        ] {
            assert!(frame_pts_us(&bad, usize::MAX).is_none());
        }
    }
}
