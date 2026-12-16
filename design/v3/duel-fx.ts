import type { CardView } from '../../src/ui/card';
import type { MotionRun, Point } from '../../src/ui/fx/motion';
import { sparks, summonColors, summonSigil, type MotionColor, type SummonSigil } from '../../src/ui/fx/sigils';
import { face } from './cards';

export type Pose = { x: number; y: number; width: number; angle?: number };
type Arrival = { card: CardView; to: Pose };
type Material = { card: CardView; from: Pose };
type Transfer = 'draw' | 'summon' | 'set' | 'special' | 'grave' | 'banish';

export function pose(run: MotionRun, element: HTMLElement, angle = 0): Pose {
  const box = element.getBoundingClientRect();
  return { ...run.point(element), width: Math.abs(angle) === 90 ? box.height : box.width, angle };
}

function flyer(run: MotionRun, card: CardView, at: Pose, faceDown = false): HTMLDivElement {
  const node = run.put('motion-flyer', at);
  node.style.setProperty('--card-md', at.width + 'px');
  const picture = face(card, { faceDown });
  const image = picture.querySelector('img');
  if (image) image.loading = 'eager';
  node.append(picture);
  return node;
}

function transform(from: Pose, to: Pose): string {
  return 'translate(' + (to.x - from.x) + 'px,' + (to.y - from.y) + 'px) rotate(' + (to.angle ?? 0) +
    'deg) scale(' + to.width / from.width + ')';
}

function between(from: Pose, to: Pose, distance: number): Pose {
  return {
    x: from.x + (to.x - from.x) * distance,
    y: from.y + (to.y - from.y) * distance,
    width: from.width + (to.width - from.width) * distance,
  };
}

function tint(node: HTMLElement, color: MotionColor): void {
  node.style.setProperty('--motion-tint', 'var(--md-color-' + color + ')');
}

function beam(run: MotionRun, from: Point, to: Point, color: MotionColor, chain = false) {
  const node = run.put(chain ? 'motion-beam motion-beam--chain' : 'motion-beam', from);
  const dx = to.x - from.x;
  const dy = to.y - from.y;
  node.style.width = Math.hypot(dx, dy) + 'px';
  node.style.rotate = Math.atan2(dy, dx) + 'rad';
  tint(node, color);
  return node;
}

async function pulse(run: MotionRun, p: Point, size: number, color: MotionColor, count: number, shatter = false) {
  if (run.instant) return;
  const node = sparks(run, p, size, color, count, shatter);
  await run.play(node, [
    { transform: 'scale(.48)', opacity: .35 },
    { transform: 'scale(.88)', opacity: 1, offset: .36 },
    { transform: 'scale(1.12)', opacity: 0 },
  ], { time: shatter ? 'reveal' : 'enter', ease: 'linear' });
  node.remove();
}

function plaque(run: MotionRun, at: Point, title: string, color: MotionColor, detail?: string) {
  const node = run.put('motion-plaque', at);
  tint(node, color);
  const heading = document.createElement('strong');
  heading.textContent = title;
  node.append(heading);
  if (detail) {
    const line = document.createElement('span');
    line.textContent = detail;
    node.append(line);
  }
  return node;
}

const transferColors = {
  draw: 'info', summon: 'accent', set: 'warning', special: 'info', grave: 'info', banish: 'opponent',
} as const satisfies Record<Transfer, MotionColor>;

export async function transfer(run: MotionRun, kind: Transfer, card: CardView, from: Pose, to: Pose) {
  if (run.instant) return;
  run.mark('travel');
  const color = transferColors[kind];
  const node = flyer(run, card, from, kind === 'draw' || kind === 'set');
  const midpoint = between(from, to, .57);
  midpoint.y -= run.length(kind === 'special' ? 'space-48' : 'space-24');
  midpoint.angle = kind === 'banish' ? 25 : -7;
  const descending = kind === 'grave' || kind === 'banish';
  const trace = beam(run, from, to, color);
  const pillar = kind === 'special' ? beam(run, to, { x: to.x, y: to.y - to.width * 2.8 }, color) : undefined;
  pillar?.classList.add('motion-beam--pillar');
  const light = run.play(trace, [
    { transform: 'scaleX(0)', opacity: 0 },
    { transform: 'scaleX(.72)', opacity: kind === 'set' ? .28 : .9, offset: .48 },
    { transform: 'scaleX(1)', opacity: 0 },
  ], 'reveal');
  const rise = pillar && run.play(pillar, [
    { transform: 'scaleX(.14) scaleY(.55)', opacity: 0 },
    { transform: 'scaleX(1) scaleY(1)', opacity: 1, offset: .6 },
    { transform: 'scaleX(.8) scaleY(.2)', opacity: .25 },
  ], { time: 'reveal', ease: 'linear' });
  if (kind === 'draw') {
    await run.play(node, [
      { transform: transform(from, from), opacity: .65 },
      { transform: transform(from, to) + ' rotateY(90deg)', opacity: 1 },
    ], 'enter');
    if (!run.instant) {
      node.replaceChildren(face(card));
      await run.play(node, [
        { transform: transform(from, to) + ' rotateY(-90deg)', opacity: 1 },
        { transform: transform(from, to), opacity: 1 },
      ], 'feedback');
    }
  } else {
    await run.play(node, [
      { transform: transform(from, from), opacity: 1 },
      { transform: transform(from, midpoint), opacity: 1, offset: .57 },
      { transform: transform(from, to), opacity: descending ? .06 : 1 },
    ], { time: 'reveal', ease: descending ? 'exit' : 'enter' });
  }
  await Promise.all([light, rise]);
  node.remove();
  trace.remove();
  pillar?.remove();
}

export async function landed(run: MotionRun, to: Pose, kind: Transfer | SummonSigil, size = to.width * 2.4) {
  run.mark('land');
  const color = kind in transferColors ? transferColors[kind as Transfer] : summonColors[kind as SummonSigil];
  const particles = kind === 'set' ? 4 : kind === 'draw' ? 6 : kind === 'banish' ? 8 : 12;
  if (kind !== 'banish' || run.instant) {
    await pulse(run, to, size, color, particles);
    return;
  }
  const mark = run.put('motion-diamond', to);
  tint(mark, color);
  await Promise.all([
    pulse(run, to, size, color, particles, true),
    run.play(mark, [
      { transform: 'rotate(45deg) scale(1.44)', opacity: 0 },
      { transform: 'rotate(45deg) scale(1)', opacity: 1, offset: .42 },
      { transform: 'rotate(45deg) scale(.32)', opacity: 0 },
    ], { time: 'reveal', ease: 'linear' }),
  ]);
  mark.remove();
}

export async function flip(run: MotionRun, card: CardView, from: Pose, to: Pose, tintColor: MotionColor = 'warning') {
  if (run.instant) return;
  run.mark('flip');
  const lift = { ...between(from, to, .5), y: to.y - run.length('space-12'), width: to.width * 1.28 };
  const node = flyer(run, card, from, true);
  await run.play(node, [
    { transform: transform(from, from) + ' rotateY(0deg)' },
    { transform: transform(from, lift) + ' rotateY(90deg)' },
  ], { time: 'exit', ease: 'exit' });
  if (!run.instant) {
    node.replaceChildren(face(card));
    await Promise.all([
      run.play(node, [
        { transform: transform(from, lift) + ' rotateY(-90deg)' },
        { transform: transform(from, to) + ' rotateY(0deg)' },
      ], 'exit'),
      pulse(run, to, to.width * 2, tintColor, 8),
    ]);
  }
  node.remove();
}

export async function activate(run: MotionRun, card: CardView, at: Pose) {
  if (run.instant) return;
  run.mark('activate');
  const color = card.kind === 'spell' ? 'accent' : 'opponent';
  const node = flyer(run, card, at);
  await Promise.all([
    run.play(node, [
      { transform: 'scale(1)' },
      { transform: 'scale(1.38) translateY(-12%)', offset: .42 },
      { transform: 'scale(1)' },
    ], { time: 'reveal', ease: 'linear' }),
    pulse(run, at, at.width * 2.4, color, 8),
  ]);
  node.remove();
}

function intake(kind: SummonSigil, from: Pose, to: Pose, diameter: number, index: number): Pose[] {
  const side = index % 2 ? -1 : 1;
  const first = between(from, to, .36);
  const last = between(from, to, .76);
  switch (kind) {
    case 'fusion':
      return [{ ...first, x: first.x + side * diameter * .16, angle: side * 24 },
        { ...last, y: last.y - side * diameter * .13, angle: side * 36 }];
    case 'ritual':
      return [first, { ...last, y: to.y + diameter * .13 }];
    case 'synchro':
      return [{ ...first, y: to.y - diameter * .28 }, { ...last, x: to.x, y: to.y - diameter * .19 }];
    case 'xyz':
      return [{ ...first, x: to.x + side * diameter * .29, y: to.y - diameter * .13, angle: side * 22 },
        { ...last, x: to.x - side * diameter * .18, y: to.y + diameter * .08, angle: -side * 24 }];
    case 'link':
      return [{ ...first, y: from.y }, { ...last, x: to.x }];
    case 'pendulum':
      return [first, last];
  }
}

export async function sigilSummon(
  run: MotionRun, kind: SummonSigil, name: string, middle: Point, materials: Material[], arrivals: Arrival[],
  scales: readonly { from: Point; value: number }[] = [],
) {
  if (run.instant) return;
  const color = summonColors[kind];
  const diameter = Math.min(run.layer.clientWidth, run.layer.clientHeight) * .71;
  const cardWidth = Math.min(diameter * .35, run.length('card-detail'));
  const sigil = summonSigil(run, middle, diameter, kind, {
    arrows: arrivals[0]?.card.linkArrows,
    level: materials.find(item => item.card.tuner)?.card.level,
  });
  const scrim = run.put('motion-scrim');
  run.layer.prepend(scrim);
  const inputs = materials.map(item => ({ ...item, node: flyer(run, item.card, item.from) }));
  const pendulum = kind === 'pendulum' ? run.put('motion-arm', { x: middle.x, y: middle.y - diameter * .26 }) : undefined;
  if (pendulum) pendulum.style.height = diameter * .44 + 'px';
  const scaleSeals = scales.map(({ from, value }, index) => {
    const tone = index === 0 ? 'info' : 'danger';
    return { line: beam(run, from, middle, tone), seal: plaque(run, from, String(value), tone) };
  });
  run.mark('gather');
  await Promise.all([
    run.play(scrim, [{ opacity: 0 }, { opacity: 1 }], 'enter'),
    run.play(sigil, [
      { transform: 'scale(1.14) rotate(' + (kind === 'fusion' || kind === 'xyz' ? -38 : -9) + 'deg)', opacity: 0 },
      { transform: 'scale(1) rotate(0deg)', opacity: 1 },
    ], 'event'),
    ...inputs.map(({ from, node }, index) => {
      const small = { ...middle, width: from.width * .18, angle: index % 2 ? 48 : -48 };
      const [first, last] = intake(kind, from, small, diameter, index);
      return run.play(node, [
        { transform: transform(from, from), opacity: 1 },
        { transform: transform(from, first), opacity: 1, offset: .36 },
        { transform: transform(from, last), opacity: .9, offset: .72 },
        { transform: transform(from, small), opacity: 0 },
      ], { time: 'event', ease: 'linear' });
    }),
    pendulum && run.play(pendulum, [
      { transform: 'rotate(37deg)', opacity: 0 },
      { transform: 'rotate(-32deg)', opacity: 1, offset: .38 },
      { transform: 'rotate(17deg)', opacity: 1, offset: .73 },
      { transform: 'rotate(0deg)', opacity: 1 },
    ], { time: 'event', ease: 'linear' }),
    ...scaleSeals.flatMap(({ line, seal }) => [
      run.play(line, [{ transform: 'scaleX(0)', opacity: 0 }, { transform: 'scaleX(1)', opacity: .9 }], 'event'),
      run.play(seal, [{ opacity: 0 }, { opacity: 1 }], 'enter'),
    ]),
  ]);
  if (run.instant) return;
  for (const { node } of inputs) node.remove();
  const reveals = arrivals.map(({ card, to }, index) => {
    const spread = arrivals.length > 1 ? (index - (arrivals.length - 1) / 2) * cardWidth * 1.04 : 0;
    const from = { x: middle.x + spread, y: middle.y - cardWidth * .1, width: cardWidth };
    return { from, to, node: flyer(run, card, from) };
  });
  const readout = plaque(run, { x: middle.x, y: middle.y + cardWidth * .83 }, name, color,
    arrivals.map(({ card }) => card.name).join(' · '));
  run.mark('reveal');
  await Promise.all([
    ...reveals.map(({ node }) => run.play(node, [
      { transform: 'translateY(12%) scale(.78)', opacity: 0 },
      { transform: 'translateY(0) scale(1)', opacity: 1 },
    ], 'reveal')),
    run.play(readout, [{ opacity: 0 }, { opacity: 1 }], 'reveal'),
  ]);
  if (run.instant) return;
  run.mark('arrival');
  const layers = [sigil, readout, scrim, ...scaleSeals.flatMap(({ line, seal }) => [line, seal])];
  if (pendulum) layers.push(pendulum);
  await Promise.all([
    ...reveals.map(({ from, to, node }, index) => run.play(node, [
      { transform: transform(from, from), opacity: 1 },
      { transform: transform(from, to), opacity: 1 },
    ], { time: 'reveal', delay: index ? 'press' : undefined })),
    ...layers.map(node => run.play(node, [{ opacity: 1 }, { opacity: 0 }], { time: 'reveal', ease: 'exit' })),
  ]);
  for (const node of [...layers, ...reveals.map(item => item.node)]) node.remove();
}

export async function chainMark(run: MotionRun, at: Point, number: number, resolve: boolean, previous?: Point) {
  if (run.instant) return;
  run.mark((resolve ? 'resolve-' : 'link-') + number);
  const color = number === 2 ? 'opponent' : 'warning';
  const node = run.put('motion-chain', at);
  tint(node, color);
  node.textContent = String(number);
  const connector = previous && beam(run, previous, at, color, true);
  await Promise.all([
    run.play(node, [
      { transform: 'scale(.65)', opacity: .2 },
      { transform: 'scale(1)', opacity: 1, offset: .42 },
      { transform: resolve ? 'scale(1.3)' : 'scale(1)', opacity: resolve ? 0 : 1 },
    ], { time: 'reveal', ease: 'linear' }),
    connector && run.play(connector, [
      { transform: 'scaleX(0)', opacity: 0 },
      { transform: 'scaleX(1)', opacity: .9 },
    ], 'reveal'),
    pulse(run, at, run.length('space-64') * 1.65, color, resolve ? 12 : 6, resolve),
  ]);
  node.remove();
  connector?.remove();
}

export async function lunge(run: MotionRun, card: CardView, from: Pose, to: Point) {
  if (run.instant) return;
  run.mark('attack');
  const aim = between(from, { ...to, width: from.width }, .74);
  aim.width *= 1.12;
  const recoil = between(from, { ...to, width: from.width }, -.14);
  const node = flyer(run, card, from);
  const trail = beam(run, from, to, 'warning');
  await Promise.all([
    run.play(trail, [
      { transform: 'scaleX(0) scaleY(.25)', opacity: 0 },
      { transform: 'scaleX(.08) scaleY(.5)', opacity: .1, offset: .26 },
      { transform: 'scaleX(1) scaleY(1)', opacity: 1, offset: .6 },
      { transform: 'scaleX(1) scaleY(.18)', opacity: 0 },
    ], { time: 'reveal', ease: 'linear' }),
    run.play(node, [
      { transform: transform(from, from) },
      { transform: transform(from, recoil), offset: .24 },
      { transform: transform(from, aim), offset: .57 },
      { transform: transform(from, aim), offset: .76 },
      { transform: transform(from, from) },
    ], { time: 'reveal', ease: 'linear' }),
  ]);
  trail.remove();
  node.remove();
}

export async function impact(run: MotionRun, card: CardView, at: Pose, amount: number) {
  if (run.instant) return;
  const node = flyer(run, card, at);
  const damage = plaque(run, { x: at.x, y: at.y - at.width * .8 }, '−' + amount, 'danger');
  const step = run.length('space-4');
  await Promise.all([
    pulse(run, at, at.width * 3.1, 'danger', 14, true),
    run.play(node, [
      { transform: 'translateX(0)' },
      { transform: 'translateX(' + step + 'px) rotate(7deg)', offset: .22 },
      { transform: 'translateX(' + -step + 'px) rotate(-4deg)', offset: .49 },
      { transform: 'translateX(0)' },
    ], 'reveal'),
    run.play(damage, [
      { transform: 'translateY(18%)', opacity: 0 },
      { transform: 'translateY(0)', opacity: 1, offset: .27 },
      { transform: 'translateY(-24%)', opacity: 0 },
    ], 'reveal'),
  ]);
  damage.remove();
  node.remove();
}

const cuts = [
  ['polygon(0 0, 100% 0, 56% 47%)', -.31, -.65, -15],
  ['polygon(100% 0, 100% 100%, 56% 47%)', .71, -.2, 13],
  ['polygon(100% 100%, 0 100%, 56% 47%)', .18, .6, 17],
  ['polygon(0 100%, 0 0, 56% 47%)', -.6, .47, -18],
] as const;

export async function shatter(run: MotionRun, card: CardView, from: Pose) {
  if (run.instant) return;
  run.mark('fracture');
  await Promise.all([
    pulse(run, from, from.width * 3.4, 'warning', 16, true),
    ...cuts.map(async ([clipPath, dx, dy, angle]) => {
      const shard = flyer(run, card, from);
      shard.style.clipPath = clipPath;
      const end = { x: from.x + dx * from.width, y: from.y + dy * from.width, width: from.width * .85, angle };
      await run.play(shard, [
        { transform: transform(from, from), opacity: 1 },
        { transform: transform(from, end), opacity: 0 },
      ], 'reveal');
      shard.remove();
    }),
  ]);
}

export async function pivot(run: MotionRun, card: CardView, from: Pose, to: Pose) {
  if (run.instant) return;
  run.mark('position');
  const node = flyer(run, card, from);
  await run.play(node, [
    { transform: transform(from, from) },
    { transform: transform(from, to) },
  ], 'reveal');
  node.remove();
}

export async function lifeChange(run: MotionRun, at: Point, amount: number, value: HTMLElement, from: number, to: number) {
  if (run.instant) return;
  run.mark('life');
  const color = amount > 0 ? 'success' : 'danger';
  const label = plaque(run, at, (amount > 0 ? '+' : '−') + Math.abs(amount) + ' LP', color);
  const started = performance.now();
  const duration = run.time('event');
  let last = from;
  let frame = requestAnimationFrame(function count(now) {
    if (run.instant) return;
    const progress = Math.max(0, Math.min(1, (now - started) / duration));
    const step = Math.floor(progress * 12) / 12;
    const next = Math.round(from + (to - from) * step);
    if (next !== last) value.textContent = String(next);
    last = next;
    if (progress < 1) frame = requestAnimationFrame(count);
  });
  try {
    await run.play(label, [
      { opacity: 0, transform: 'translateY(45%)' },
      { opacity: 1, transform: 'translateY(0)', offset: .26 },
      { opacity: 1, transform: 'translateY(0)', offset: .68 },
      { opacity: 0, transform: 'translateY(-25%)' },
    ], { time: 'event', ease: 'linear' });
  } finally {
    cancelAnimationFrame(frame);
    label.remove();
  }
}

export async function banner(run: MotionRun, at: Point, title: string, kind: 'phase' | 'turn', yours: boolean) {
  if (run.instant) return;
  run.mark(kind);
  const node = plaque(run, at, title, yours ? 'accent' : 'opponent');
  node.classList.toggle('motion-plaque--turn', kind === 'turn');
  await run.play(node, [
    { transform: 'translateX(-12%)', opacity: 0 },
    { transform: 'translateX(0)', opacity: 1, offset: .23 },
    { transform: 'translateX(0)', opacity: 1, offset: .72 },
    { transform: 'translateX(9%)', opacity: 0 },
  ], { time: kind === 'turn' ? 'event' : 'reveal', ease: 'linear' });
  node.remove();
}

export async function finish(run: MotionRun, result: HTMLElement, won: boolean) {
  result.hidden = false;
  if (run.instant) return;
  run.mark(won ? 'won' : 'lost');
  const color = won ? 'warning' : 'opponent';
  await Promise.all([
    run.play(result, [
      { transform: 'scale(.91)', opacity: 0 },
      { transform: 'scale(1)', opacity: 1 },
    ], 'event'),
    pulse(run, run.point(result), Math.min(run.layer.clientHeight, run.layer.clientWidth) * .84, color, won ? 24 : 8),
  ]);
}
