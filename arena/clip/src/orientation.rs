//! Read ISO BMFF display matrices on the same bounded mapping as the PTS table.
//! A phone can store a portrait film as landscape pixels plus a track transform.

use crate::clip_time::{fields, next, word};

// tkhd and mvhd both use three rows of (16.16, 16.16, 2.30) fixed point.
// The last row translates the frame into a positive quadrant on some phones.
// X1 centers the complete frame, so that origin has no bearing on its rotation.
fn matrix(header: &[u8], movie: bool) -> Option<i32> {
    // Version 1 widens creation time, modification time and duration by 4 each.
    // Other bits of the FullBox word are flags, never rotation values.
    let extra = match header.first()? {
        0 => 0,
        1 => 12,
        _ => return None,
    };
    let (start, min) = if movie { (36, 100) } else { (40, 84) };
    let data = header.get(start + extra..min + extra)?;
    const ONE: u32 = 1 << 16;
    const NEG: u32 = (-65536_i32) as u32;
    if word(data, 8)? != 0 || word(data, 20)? != 0 || word(data, 32)? != 1 << 30 {
        return None;
    }
    // The same counter-clockwise convention as FFmpeg display rotation.
    // Reject mirrors, shear, non-unit scale and incomplete or singular matrices.
    match (
        word(data, 0)?,
        word(data, 4)?,
        word(data, 12)?,
        word(data, 16)?,
    ) {
        (ONE, 0, 0, ONE) => Some(0),
        (0, NEG, ONE, 0) => Some(90),
        (NEG, 0, 0, NEG) => Some(180),
        (0, ONE, NEG, 0) => Some(270),
        _ => None,
    }
}

fn movie_box(mut data: &[u8]) -> Option<&[u8]> {
    let (kind, ftyp) = next(&mut data)?;
    if kind != b"ftyp" || ftyp.len() < 8 {
        return None;
    }
    // A fragmented file may have many top-level moof/mdat pairs. Its
    // orientation is still readable even when we have no per-frame timeline.
    let mut moov = None;
    for _ in 0..16_384 {
        if data.is_empty() {
            return moov;
        }
        let (tag, payload) = next(&mut data)?;
        match tag {
            b"moov" if moov.is_none() => moov = Some(payload),
            b"moov" | b"ftyp" => return None,
            _ => (),
        }
    }
    None
}

pub(super) fn rotation(data: &[u8]) -> Option<i32> {
    let mut boxes = movie_box(data)?;
    let mut movie = None;
    let mut video = None;
    for _ in 0..256 {
        if boxes.is_empty() {
            // A second transform at movie level is outside the supported
            // per-track rotation. Players differ on whether they apply it.
            return if movie? == 0 { video } else { None };
        }
        let (tag, payload) = next(&mut boxes)?;
        match tag {
            b"mvhd" if movie.is_none() => movie = Some(matrix(payload, true)?),
            b"mvhd" => return None,
            b"trak" => {
                let [tkhd, mdia] = fields(payload, [b"tkhd", b"mdia"])?;
                let [handler] = fields(mdia?, [b"hdlr"])?;
                if handler?.get(8..12)? == b"vide" {
                    let degrees = matrix(tkhd?, false)?;
                    // The native player chooses the actual video track.
                    if video.is_some_and(|prior| prior != degrees) {
                        return None;
                    }
                    video = Some(degrees);
                }
            }
            _ => (),
        }
    }
    None
}

// MF may omit its optional rotation attribute. When present, the raw
// picture's axes must agree with the track. Direction comes only from tkhd.
#[cfg(any(windows, test))]
pub(super) fn compatible(display: Option<i32>, coded: u32) -> bool {
    matches!(
        (display, coded),
        (Some(0 | 90 | 180 | 270), 0) | (Some(180), 180) | (Some(90 | 270), 90 | 270)
    )
}

#[cfg(test)]
mod tests {
    use crate::md_clip_rotation;

    const UNIT: i32 = 65536;
    const FLAT: [i32; 4] = [UNIT, 0, 0, UNIT];
    const LEFT: [i32; 4] = [0, -UNIT, UNIT, 0];
    const DOWN: [i32; 4] = [-UNIT, 0, 0, -UNIT];
    const RIGHT: [i32; 4] = [0, UNIT, -UNIT, 0];

    fn detect(data: &[u8]) -> i32 {
        unsafe { md_clip_rotation(data.as_ptr(), data.len()) }
    }

    #[test]
    fn decoder_metadata_must_fit_the_validated_orientation() {
        for angle in [0, 90, 180, 270] {
            assert!(super::compatible(Some(angle), 0));
            assert!(super::compatible(Some(angle), angle as u32));
            assert!(super::compatible(Some(angle), (360 - angle as u32) % 360));
            assert!(!super::compatible(Some(angle), 45));
            assert!(!super::compatible(None, angle as u32));
        }
        assert!(!super::compatible(Some(0), 90));
        assert!(!super::compatible(Some(90), 180));
        assert!(!super::compatible(Some(180), 270));
    }

    fn atom(tag: &[u8; 4], content: &[u8]) -> Vec<u8> {
        let size = (content.len() as u32 + 8).to_be_bytes();
        [size.as_slice(), tag, content].concat()
    }

    fn header(version: u8, movie: bool, [a, b, c, d]: [i32; 4]) -> Vec<u8> {
        let mut data = vec![0; if movie { 36 } else { 40 }];
        if version == 1 {
            data.extend([0; 12]);
        }
        data[0] = version;
        data[3] = if movie { 0 } else { 3 };
        for word in [a, b, 0, c, d, 0, 0, 0, 1 << 30] {
            data.extend(word.to_be_bytes());
        }
        if movie {
            data.extend([0; 28]);
        } else {
            data.extend((1920 * UNIT).to_be_bytes());
            data.extend((1080 * UNIT).to_be_bytes());
        }
        data
    }

    fn track(kind: &[u8; 4], tkhd: &[u8]) -> Vec<u8> {
        let handler = atom(b"hdlr", &[[0u8; 8].as_slice(), kind].concat());
        atom(
            b"trak",
            &[atom(b"mdia", &handler), atom(b"tkhd", tkhd)].concat(),
        )
    }

    fn file(mvhd: &[u8], tracks: &[u8]) -> Vec<u8> {
        let body = [atom(b"mvhd", mvhd), tracks.to_vec()].concat();
        let mut bytes = atom(b"ftyp", b"isom\0\0\0\0");
        // A 64-bit box size and a valid-looking rotation inside media data.
        let noise = track(b"vide", &header(0, false, RIGHT));
        bytes.extend(b"\0\0\0\x01mdat");
        bytes.extend((16 + noise.len() as u64).to_be_bytes());
        bytes.extend(noise);
        bytes.extend(atom(b"moov", &body));
        bytes
    }

    #[test]
    fn reads_movie_and_track_versions_flags_and_translated_quarter_turns() {
        for version in [0, 1] {
            let movie = header(1 - version, true, FLAT);
            for (angle, linear) in [(0, FLAT), (90, LEFT), (180, DOWN), (270, RIGHT)] {
                let mut h = header(version, false, linear);
                // A superficially similar flag, a rotated audio track and
                // metadata embedded in mdat must never override the picture.
                h[3] = 90;
                let audio = track(b"soun", &header(version, false, DOWN));
                let sample = file(&movie, &[audio, track(b"vide", &h)].concat());
                assert_eq!(detect(&sample), angle);
                let tx = h.len() - 20;
                h[tx..tx + 4].copy_from_slice(&(1080 * UNIT).to_be_bytes());
                assert_eq!(detect(&file(&movie, &track(b"vide", &h))), angle);
            }
        }
    }

    #[test]
    fn ignores_free_space_and_allows_fragmented_media_with_consistent_tracks() {
        let video = track(b"vide", &header(0, false, DOWN));
        let mut b = file(&header(0, true, FLAT), &[video.clone(), video].concat());
        b.extend(atom(b"free", b"tkhd rotate=90"));
        for _ in 0..200 {
            b.extend(atom(b"moof", &[]));
            b.extend(atom(b"mdat", &[]));
        }
        assert_eq!(detect(&b), 180);
    }

    #[test]
    fn rejects_reflections_perspective_unknown_versions_and_conflicting_tracks() {
        let movie = header(0, true, FLAT);
        let video = track(b"vide", &header(1, false, LEFT));
        let other = track(b"vide", &header(0, false, FLAT));
        assert_eq!(detect(&file(&movie, &[video, other.clone()].concat())), -1);
        assert_eq!(detect(&file(&header(1, true, RIGHT), &other)), -1);
        for linear in [[-UNIT, 0, 0, UNIT], [0, 0, 0, 0], [UNIT, 1, 0, UNIT]] {
            assert_eq!(
                detect(&file(&movie, &track(b"vide", &header(0, false, linear)))),
                -1
            );
        }
        for i in [0, 48, 60, 72] {
            let mut h = header(0, false, LEFT);
            h[i] = 2;
            assert_eq!(detect(&file(&movie, &track(b"vide", &h))), -1);
        }
    }

    #[test]
    fn rejects_short_oversized_and_ambiguous_metadata() {
        let movie = header(0, true, FLAT);
        let h = header(0, false, RIGHT);
        let b = file(&movie, &track(b"vide", &h));
        for cut in 0..b.len() {
            assert_eq!(detect(&b[..cut]), -1);
        }
        assert_eq!(detect(&file(&movie, &track(b"vide", &h[..76]))), -1);
        assert_eq!(detect(&file(&movie, &track(b"soun", &h))), -1);
        assert_eq!(detect(&[b.clone(), atom(b"moov", &[])].concat()), -1);
        unsafe {
            assert_eq!(md_clip_rotation(std::ptr::null(), b.len()), -1);
            assert_eq!(md_clip_rotation(b.as_ptr(), 64 * 1024 * 1024 + 1), -1);
        }
    }
}
