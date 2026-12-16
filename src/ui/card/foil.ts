/** A square artwork coating. Coordinates stay fixed to the print at every view angle.
 * The renderer only paints transparent pixels and does not sample the source photo. */
export type Stock = 'N' | 'R' | 'SR' | 'UR';
type Highlight = { x: number; y: number; normal: number; phase: number; size: number; edge: number };
type Facet = Highlight & { path: Path2D };
const tau = 2 * Math.PI;
const sat = (v: number) => Math.max(0, Math.min(1, v));

/** Soft portrait reserve near the upper centre. Text and stats lie outside this canvas. */
function reserve(x: number, y: number): number {
  const edge = sat((Math.hypot((x - .5) * 1.15, (y - .36) * .84) - .07) / .34);
  return .025 + .975 * edge * edge * (3 - 2 * edge);
}

function grain() {
  let seed = 7381;
  const random = () => (seed = (1664525 * seed + 1013904223) >>> 0) / 4294967296;
  const point = (x = random(), y = random()): Highlight => ({
    x, y, edge: reserve(x, y), normal: random() * tau, phase: random() * tau, size: .5 + random(),
  });
  const specks = Array.from({ length: 1320 }, () => point());
  const stars = Array.from({ length: 30 }, (_, i) =>
    point((.13 + random() * .74 + i % 6) / 6, (.13 + random() * .74 + Math.floor(i / 6)) / 5));
  const facets: Facet[] = [];
  const n = 13;
  const grid = Array.from({ length: n + 1 }, (_, y) =>
    Array.from({ length: n + 1 }, (_, x) => ({
      x: (x === 0 || x === n ? x : x + random() * .72 - .36) / n,
      y: (y === 0 || y === n ? y : y + random() * .72 - .36) / n,
    })));
  type Vertex = { x: number; y: number };
  function crystal(a: Vertex, b: Vertex, c: Vertex) {
    const path = new Path2D();
    path.moveTo(a.x, a.y); path.lineTo(b.x, b.y); path.lineTo(c.x, c.y); path.closePath();
    facets.push({ path, ...point((a.x + b.x + c.x) / 3, (a.y + b.y + c.y) / 3) });
  }
  for (let y = 0; y < n; y++) for (let x = 0; x < n; x++) {
    const a = grid[y][x], b = grid[y][x + 1], c = grid[y + 1][x], d = grid[y + 1][x + 1];
    if (random() < .5) { crystal(a, b, c); crystal(b, c, d); }
    else { crystal(a, b, d); crystal(a, c, d); }
  }
  const star = new Path2D('M 0 -1 Q .05 -.08 .75 0 Q .05 .08 0 1 Q -.05 .08 -.75 0 Q -.05 -.08 0 -1');
  return { specks, stars, facets, star };
}

let paper: ReturnType<typeof grain> | undefined;
let paletteCache: { ice: string[]; sun: string } | undefined;
function inks() {
  if (paletteCache) return paletteCache;
  const theme = getComputedStyle(document.documentElement);
  const ice = [theme.getPropertyValue('--md-color-foil-ice'), theme.getPropertyValue('--md-color-foil-spark')];
  paletteCache = { ice, sun: theme.getPropertyValue('--md-color-foil-sun') };
  return paletteCache;
}
const prism = Array.from({ length: 48 }, (_, i) => 'hsl(' + i * 7.5 + ' 93% 68%)');

export function paintFoil(ctx: CanvasRenderingContext2D, subject: CanvasRenderingContext2D,
  mask: HTMLImageElement, grade: 'UR' | 'SR', seconds: number, x: number, y: number) {
  const { width, height } = ctx.canvas;
  ctx.clearRect(0, 0, width, height);
  const { ice, sun } = inks();
  const { specks, stars, facets, star } = paper ??= grain();
  const rank = grade === 'UR' ? 3 : 2;
  const lx = Math.cos(seconds * .83) * .38 + Math.sin(seconds * .43) * .12 + x * 1.45;
  const ly = Math.sin(seconds * .74) * .30 + y * 1.45;
  const boost = 1 + .44 * Math.hypot(x, y);
  const palette = rank === 3 ? prism : ice;
  const light = (s: Highlight) => lx * Math.cos(s.normal) + ly * Math.sin(s.normal);
  ctx.save();
  ctx.scale(width, height);
  // Wide reflected colour at the edges. No horizontal or diagonal strip.
  const glow = ctx.createRadialGradient(.5, .36, .09, .5, .36, .66);
  glow.addColorStop(0, 'transparent');
  glow.addColorStop(1, palette[0]);
  ctx.globalAlpha = .067 * boost;
  ctx.fillStyle = glow;
  ctx.fillRect(0, 0, 1, 1);
  if (rank === 2) {
    ctx.strokeStyle = ice[1]; ctx.lineWidth = .0013;
    for (let i = 1; i <= 56; i++) {
      const radius = i * .025;
      ctx.globalAlpha = boost * (.014 + .076 * (.5 + .5 * Math.cos(i * .51 + lx * 6 - ly)));
      ctx.beginPath(); ctx.arc(-.08, -.12, radius, 0, Math.PI / 2); ctx.stroke();
    }
  }
  for (const f of facets) {
    const incidence = light(f);
    const catchLight = .5 + .5 * Math.cos(f.phase + incidence * 3.1);
    const intensity = catchLight * catchLight;
    const hue = .55 * f.x - .66 * f.y + .36 * lx - .22 * ly + f.phase * .043;
    ctx.fillStyle = palette[Math.floor((hue - Math.floor(hue)) * palette.length)];
    ctx.globalAlpha = f.edge * boost * (rank === 3 ? .055 + .235 * intensity :
      .019 + .093 * intensity);
    ctx.fill(f.path);
  }
  ctx.fillStyle = rank === 3 ? sun : ice[1];
  for (let i = 0; i < 360 + 320 * rank; i++) {
    const s = specks[i];
    const focus = sat((Math.cos(s.phase + light(s) * 3.72) - .34) * 1.52);
    if (focus < .1 || s.edge < .11) continue;
    const r = (.00086 + .00048 * rank) * s.size;
    ctx.globalAlpha = (.2 + .098 * rank) * s.edge * focus * boost;
    ctx.fillRect(s.x, s.y, r, r);
  }
  for (let i = 0; i < 6 + 8 * rank; i++) {
    const s = stars[i];
    const pulse = sat((Math.cos(s.phase + light(s) * 2.6 + seconds * (.6 + .68 * s.size)) - .24) * 1.32);
    if (pulse < .07 || s.edge < .15) continue;
    const size = (.011 + rank * .0044) * s.size * (.4 + pulse * .6);
    ctx.save();
    ctx.globalAlpha = sat((.37 + .2 * rank) * s.edge * pulse * pulse * boost);
    ctx.translate(s.x, s.y); ctx.scale(size, size);
    ctx.fill(star);
    ctx.beginPath(); ctx.arc(0, 0, .18, 0, tau); ctx.fill();
    ctx.restore();
  }
  ctx.restore();

  // Knock the portrait out of the printed background before adding the
  // second varnish layer. A broad lobe highlights the body; no travelling band
  // crosses the subject's eyes. The second pass catches only a fine lit edge.
  ctx.save();
  ctx.globalCompositeOperation = 'destination-out';
  ctx.drawImage(mask, 0, 0, width, height);
  ctx.restore();
  const top = subject;
  top.clearRect(0, 0, width, height);
  top.save();
  top.scale(width, height);
  const cx = .53 + .18 * lx, cy = .56 - .145 * ly;
  const shine = top.createRadialGradient(cx, cy, 0, cx, cy, .44);
  shine.addColorStop(0, rank === 3 ? sun : ice[1]);
  shine.addColorStop(1, 'transparent');
  top.fillStyle = shine;
  top.globalAlpha = (rank === 3 ? .22 : .112) * boost;
  top.fillRect(0, 0, 1, 1);
  top.fillStyle = ice[1];
  for (let i = 0; i < specks.length; i += 3) {
    const s = specks[i];
    const focus = sat((Math.cos(s.phase + light(s) * 3.7) - .78) * 4.5);
    if (focus < .12 || s.edge < .25) continue;
    const r = .00225 * s.size;
    top.globalAlpha = (rank === 3 ? .54 : .26) * focus * s.edge * boost;
    top.fillRect(s.x, s.y, r, r);
  }
  top.restore();
  // Reuse compact silhouette stencils and keep both layers inside the frame.
  top.save();
  top.globalCompositeOperation = 'destination-in';
  top.drawImage(mask, 0, 0, width, height);
  top.restore();
  const edge = edgeFor(mask, width, height);
  const u = .76 - .41 * lx, v = 1.1 + .3 * ly;
  edge.clearRect(0, 0, width, height);
  edge.save();
  edge.drawImage(mask, 0, 0, width, height);
  edge.globalCompositeOperation = 'destination-out';
  edge.drawImage(mask, u * 2.1, v * 1.9, width, height);
  edge.globalCompositeOperation = 'source-in';
  edge.fillStyle = rank === 3 ? sun : ice[1];
  edge.fillRect(0, 0, width, height);
  edge.restore();
  top.save();
  top.globalAlpha = rank === 3 ? .78 : .48;
  top.drawImage(edge.canvas, 0, 0);
  top.restore();
}

const stencils = new WeakMap<HTMLImageElement, CanvasRenderingContext2D>();
function edgeFor(mask: HTMLImageElement, width: number, height: number) {
  let stencil = stencils.get(mask);
  if (!stencil) {
    const buffer = document.createElement('canvas');
    buffer.width = width; buffer.height = height;
    stencil = buffer.getContext('2d')!;
    stencils.set(mask, stencil);
  }
  return stencil;
}
