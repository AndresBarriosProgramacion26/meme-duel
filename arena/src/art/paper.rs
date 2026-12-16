//! Make room around a rectangular print. The source is not sampled at draw time.
//! Choose one paper colour for both sides of a photo, unless an edge is already
//! mostly a uniform surface (e.g. a white caption on top of a black screenshot).
use image::{Rgba, RgbaImage};

#[derive(Clone, Copy, Default)]
struct Bin {
    count: u32,
    sum: [u32; 3],
}

impl Bin {
    fn add(&mut self, rgb: [u8; 3]) {
        self.count += 1;
        for (acc, c) in self.sum.iter_mut().zip(rgb) {
            *acc += u32::from(c);
        }
    }

    fn colour(self) -> [u8; 3] {
        let n = self.count.max(1);
        self.sum.map(|v| ((v + n / 2) / n) as u8)
    }
}

struct Palette {
    bins: [Bin; 512],
    peak: usize,
    all: Bin,
}

impl Palette {
    fn new() -> Self {
        Self {
            bins: [Bin::default(); 512],
            peak: 0,
            all: Bin::default(),
        }
    }

    fn observe(&mut self, p: Rgba<u8>) {
        let [r, g, b, a] = p.0;
        if a < 240 {
            return;
        }
        // Eight quantization levels per channel. Average within the winning
        // bin to keep paper white, not the midpoint of the brightest bin.
        let k = usize::from(r >> 5) * 64 + usize::from(g >> 5) * 8 + usize::from(b >> 5);
        self.bins[k].add([r, g, b]);
        self.all.add([r, g, b]);
        if self.bins[k].count > self.bins[self.peak].count {
            self.peak = k;
        }
    }

    fn surface(&self) -> Option<[u8; 3]> {
        let key = self.bins[self.peak];
        (key.count > 0 && key.count * 5 >= self.all.count * 3).then(|| key.colour())
    }

    fn photo(&self) -> [u8; 3] {
        let key = self.bins[self.peak].colour();
        let all = self.all.colour();
        std::array::from_fn(|i| {
            ((48 * u16::from(key[i]) + 52 * u16::from(all[i]) + 50) / 100) as u8
        })
    }
}

pub(super) fn square(src: &RgbaImage, [x0, y0]: [u32; 2], matte: Option<[u8; 3]>) -> RgbaImage {
    let (w, h) = src.dimensions();
    let edge = w.max(h);
    if w == h {
        return RgbaImage::new(edge, edge);
    }
    let flat = |[r, g, b]: [u8; 3]| RgbaImage::from_pixel(edge, edge, Rgba([r, g, b, 255]));
    if let Some(rgb) = matte {
        return flat(rgb);
    }

    let mut sides = [Palette::new(), Palette::new()];
    let mut both = Palette::new();
    let steps = edge.min(256);
    for i in 0..steps {
        let u = i * edge / steps;
        let ends = if w > h {
            [(u, 0), (u, h - 1)]
        } else {
            [(0, u), (w - 1, u)]
        };
        for (side, (x, y)) in sides.iter_mut().zip(ends) {
            let p = *src.get_pixel(x, y);
            side.observe(p);
            both.observe(p);
        }
    }
    // Let the final alpha compositor apply the chosen matte to a cutout.
    if both.all.count <= steps {
        return RgbaImage::new(edge, edge);
    }
    let common = both.surface().unwrap_or_else(|| both.photo());
    let [first, last] = sides.map(|s| s.surface().unwrap_or(common));
    if first == last {
        return flat(first);
    }
    let [r, g, b] = last;
    let mut out = flat(first);
    // Only the two exposed rectangles are relevant, even for an off-centre
    // print. The caller overwrites the interior with the exact source bytes.
    if w > h {
        for y in y0 + h..edge {
            for x in 0..edge {
                out.put_pixel(x, y, Rgba([r, g, b, 255]));
            }
        }
    } else {
        for y in 0..edge {
            for x in x0 + w..edge {
                out.put_pixel(x, y, Rgba([r, g, b, 255]));
            }
        }
    }
    out
}
