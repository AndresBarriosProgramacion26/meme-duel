//! Media Foundation decodes one picture into NV12. The two planes can
//! include padded rows. Unity's raw RGBA texture starts at the bottom left.
#[derive(Copy, Clone)]
pub struct Picture {
    pub width: usize,
    pub height: usize,
    pub pitch: usize,
    pub hd: bool,
    pub full: bool,
}

fn channel(c: i32) -> u8 {
    ((c + 128) >> 8).clamp(0, 255) as u8
}

impl Picture {
    pub fn copy(self, bytes: &[u8], rgba: &mut [u8]) -> bool {
        let Self {
            width: w,
            height: h,
            pitch,
            hd,
            full,
        } = self;
        if !(2..=1920).contains(&w)
            || !(2..=1920).contains(&h)
            || w * h > 1920 * 1080
            || w % 2 != 0
            || h % 2 != 0
            || pitch < w
            || pitch > 4096
            || pitch % 2 != 0
            || rgba.len() != w * h * 4
            || !bytes.len().is_multiple_of(3 * pitch)
        {
            return false;
        }
        let rows = bytes.len() / (3 * pitch) * 2;
        if rows < h || rows > h.next_multiple_of(32) {
            return false;
        }
        let (y, uv) = bytes.split_at(rows * pitch);
        // 8-bit BT.601/709 conversion, coefficients scaled by 256.
        let [black, scale, rv, gu, gv, bu] = match (hd, full) {
            (false, false) => [16, 298, 409, 100, 208, 516],
            (true, false) => [16, 298, 459, 55, 136, 541],
            (false, true) => [0, 256, 359, 88, 183, 454],
            (true, true) => [0, 256, 403, 48, 120, 475],
        };
        for (row, pixels) in rgba.chunks_exact_mut(4 * w).rev().enumerate() {
            let luma = &y[row * pitch..][..w];
            let chroma = &uv[(row / 2) * pitch..][..w];
            for ((pair, levels), colour) in pixels
                .as_chunks_mut::<8>()
                .0
                .iter_mut()
                .zip(luma.as_chunks::<2>().0)
                .zip(chroma.as_chunks::<2>().0)
            {
                let u = i32::from(colour[0]) - 128;
                let v = i32::from(colour[1]) - 128;
                for (pixel, &value) in pair.as_chunks_mut::<4>().0.iter_mut().zip(levels) {
                    let l = (i32::from(value) - black) * scale;
                    pixel.copy_from_slice(&[
                        channel(l + rv * v),
                        channel(l - gu * u - gv * v),
                        channel(l + bu * u),
                        255,
                    ]);
                }
            }
        }
        true
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn clip_pitch_crop_and_row_order() {
        let image = Picture {
            width: 2,
            height: 2,
            pitch: 4,
            hd: false,
            full: false,
        };
        let mut rgb = [0; 16];
        let mut data = [0; 24];
        data[..2].copy_from_slice(&[235, 16]);
        data[4..6].copy_from_slice(&[16, 235]);
        data[16..18].fill(128);
        assert!(image.copy(&data, &mut rgb));
        assert_eq!(
            rgb,
            [0, 0, 0, 255, 255, 255, 255, 255, 255, 255, 255, 255, 0, 0, 0, 255]
        );
        assert!(!image.copy(&data[..23], &mut rgb));
        assert!(!image.copy(&data, &mut rgb[..15]));
        assert!(!Picture { pitch: 0, ..image }.copy(&data, &mut rgb));
        assert!(!Picture { height: 3, ..image }.copy(&data, &mut rgb));
        assert!(!Picture {
            pitch: usize::MAX,
            ..image
        }
        .copy(&data, &mut rgb));
    }

    #[test]
    fn native_matrix_and_range() {
        for (hd, full, y, u) in [
            (false, false, 81, 90),
            (true, false, 63, 102),
            (false, true, 76, 85),
            (true, true, 54, 99),
        ] {
            let mut result = [0; 16];
            let image = Picture {
                width: 2,
                height: 2,
                pitch: 2,
                hd,
                full,
            };
            assert!(image.copy(&[y, y, y, y, u, if full { 255 } else { 240 }], &mut result));
            for c in result.as_chunks::<4>().0 {
                assert!(
                    c[0] >= 253 && c[1] <= 2 && c[2] <= 2 && c[3] == 255,
                    "{c:?}"
                );
            }
        }
    }
}
