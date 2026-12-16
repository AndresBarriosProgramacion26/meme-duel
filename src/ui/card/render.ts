import './fonts.css';
import './card.css';
import './rim.css';
import { printRarity } from './rarity';
import { inspectPrint } from './surface';
import type { CardView, RenderOpts } from './types';
import { ATTRIBUTES, MONSTER_TYPES, SPELL_SUB, TAGS, TRAP_SUB, frameOf } from './labels';
import { scheduleCardFit } from './fit';
import { ARROWS } from './spec';
import { artAdjustmentFor, artLayers, artViewportAttrs } from './art-media';
import type { ArtSettings } from './art-adjustment';

const esc = (s: string) =>
  s.replace(/[&<>"]/g, (ch) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[ch]!);

function accentColor(c: CardView): string {
  const tag = c.tags[0];
  if (tag && Object.hasOwn(TAGS, tag)) return TAGS[tag]!.color;
  let hue = 0;
  for (const ch of tag ?? c.id) hue = (hue * 31 + ch.charCodeAt(0)) % 360;
  return 'hsl(' + hue + ' 45% 36%)';
}

function attribute(c: CardView): string {
  if (c.kind !== 'monster') {
    return '<span class="mc-attr mc-attr--' + c.kind + '"><b>' + (c.kind === 'spell' ? 'Phép' : 'Bẫy') + '</b></span>';
  }
  const key = c.attribute ?? '';
  const attr = Object.hasOwn(ATTRIBUTES, key) ? ATTRIBUTES[key]! : { label: '?', color: 'var(--md-color-info)' };
  return '<span class="mc-attr" style="--attr:' + attr.color + '" title="Thuộc tính ' + attr.label + '"><b>' + attr.label + '</b></span>';
}

function subtype(c: CardView): string {
  const labels = c.kind === 'spell' ? SPELL_SUB : TRAP_SUB;
  const sub = c.subtype ?? 'normal';
  return Object.hasOwn(labels, sub) ? labels[sub]! : labels.normal!;
}

function starCount(c: CardView): number {
  const n = c.monsterType === 'xyz' ? c.rank ?? c.level ?? 0 : c.level ?? 0;
  return Math.max(0, Math.min(13, Math.trunc(n))) || 0;
}

function typeUnderName(c: CardView): string {
  if (c.kind !== 'monster') {
    const [label, symbol] = /^(.*?)(?:\s+([^\p{L}\s]+))?$/u.exec(subtype(c))!.slice(1);
    const icon = symbol ? ' <b class="mc-st-ico" aria-hidden="true">' + esc(symbol) + '</b>' : '';
    return '<div class="mc-line mc-line--st"><span>['
      + (c.kind === 'spell' ? 'Phép ' : 'Bẫy ') + esc(label!) + icon + ']</span></div>';
  }
  const count = starCount(c);
  if (c.monsterType === 'link' || !count) return '';
  const rank = c.monsterType === 'xyz';
  return '<div class="mc-line' + (rank ? ' mc-line--rank' : '') + '" style="--n:' + count
    + '" title="' + (rank ? 'Hạng ' + count : count + ' sao') + '">'
    + '<i class="mc-star" aria-hidden="true"></i>'.repeat(count) + '</div>';
}

function illustration(c: CardView, art?: Readonly<ArtSettings> | null): string {
  const original = (c.meme ?? '').replace(/\(?https?:\/\/\S+\)?/gu, '').replace(/[\s:–—-]+$/u, '').trim();
  const meme = /^\s*[—–-]/u.test(original) || !/\p{L}/u.test(original) ? c.name : original.replace(/^["“]+|["”]+$/gu, '');
  const ph = '<div class="mc-ph"><b>' + esc(meme) + '</b><small>' + (c.image ? 'Đang tải ảnh' : 'Chưa có ảnh') + '</small></div>';
  const variants = c.imageSources?.filter(({ src, width, height }) =>
    src && Number.isInteger(width) && Number.isInteger(height) && width > 0 && height > 0);
  const first = variants?.[0];
  const responsive = !art && first && variants?.length
    ? ' srcset="' + esc(variants.map(({ src, width }) => src.replace(/\s/g, '%20') + ' ' + width + 'w').join(', '))
      + '" sizes="auto, 300px" style="--source-ratio:' + first.width / first.height + '"'
    : '';
  // Khi zoom, kích thước ảnh sau transform có thể lớn hơn kích thước tính bởi sizes=auto.
  const largest = art ? variants?.reduce((a, b) => a.width > b.width ? a : b, first!) : undefined;
  const img = c.image
    ? '<img src="' + esc(largest?.src ?? c.image) + '"' + responsive + ' alt="" loading="lazy" decoding="async" draggable="false">'
    : '';
  const arrows = c.monsterType === 'link' ? Object.keys(ARROWS).map((pos) =>
    '<i class="mc-arr' + (c.linkArrows?.some((arrow) => arrow === pos) ? ' is-on' : '')
      + '" data-pos="' + pos + '" aria-hidden="true"></i>').join('') : '';
  const media = art && img
    ? '<div class="mc-art-media art-adjust-viewport" ' + artViewportAttrs(art) + '>' + ph + artLayers(img)
    : '<div class="mc-art-media">' + ph + img;
  return '<div class="mc-art-frame" aria-hidden="true"></div><div class="mc-art" style="--sys:' + accentColor(c)
    + '">' + media + '</div></div>' + arrows;
}

function pendulum(c: CardView): string {
  const scale = c.pendulumScale ?? 0;
  return '<div class="mc-pend">'
    + '<span class="mc-scale mc-scale--l" title="Scale trái ' + scale + '"><i aria-hidden="true"></i><b>' + scale + '</b></span>'
    + '<div class="mc-copy mc-copy--pend"><p>' + esc(c.pendulumText ?? '') + '</p></div>'
    + '<span class="mc-scale mc-scale--r" title="Scale phải ' + scale + '"><i aria-hidden="true"></i><b>' + scale + '</b></span>'
    + '</div>';
}

function stat(base: number | undefined, current: number | undefined): string {
  if (current === undefined || current === base) return String(base ?? '?');
  return '<span class="' + (current > (base ?? 0) ? 'is-up' : 'is-down') + '">' + current + '</span>';
}

function monsterType(c: CardView): string {
  const type = c.monsterType ?? 'effect';
  const parts = [c.race ?? 'Chưa rõ tộc'];
  if (type !== 'normal' && type !== 'effect') parts.push(MONSTER_TYPES[type]);
  if (c.pendulum) parts.push('Pendulum');
  if (c.tuner) parts.push('Tuner');
  parts.push(frameOf(c) === 'token' ? 'Token' : MONSTER_TYPES[type === 'normal' ? 'normal' : 'effect']);
  return parts.join(' / ');
}

function rules(c: CardView, o: RenderOpts): string {
  const body = '<div class="mc-copy"><p class="mc-eff' + (c.text ? '' : ' is-flavor') + '">'
    + esc(c.text || c.flavor || '') + '</p></div>';
  if (c.kind !== 'monster') return '<div class="mc-text">' + body + '</div>';
  const right = c.monsterType === 'link'
    ? '<span class="mc-link-rating"><small>LINK–</small>' + (c.linkRating ?? 0) + '</span>'
    : '<span><small>DEF/</small>' + stat(c.def, o.def) + '</span>';
  return '<div class="mc-text mc-text--mon"><div class="mc-type">[' + esc(monsterType(c)) + ']</div>' + body
    + '<i class="mc-rule" aria-hidden="true"></i><div class="mc-stats"><span><small>ATK/</small>' + stat(c.atk, o.atk)
    + '</span>' + right + '</div></div>';
}

function fieldReadout(c: CardView, o: RenderOpts): string {
  if (c.kind !== 'monster') {
    return '<div class="mc-mini mc-mini--st"><span>' + (c.kind === 'spell' ? 'PHÉP' : 'BẪY')
      + '</span><small>' + esc(subtype(c)) + '</small></div>';
  }
  const isLink = c.monsterType === 'link';
  const level = isLink ? 0 : starCount(c);
  const lv = level ? '<b class="mc-lv' + (c.monsterType === 'xyz' ? ' mc-lv--rank' : '') + '">★' + level + '</b>' : '';
  const scale = c.pendulum ? '<b class="mc-field-scale" title="Pendulum Scale">P' + (c.pendulumScale ?? 0) + '</b>' : '';
  const right = isLink ? '<small>LINK-</small>' + (c.linkRating ?? 0) : stat(c.def, o.def);
  return lv + scale + '<div class="mc-mini"><span class="mc-mini-atk" aria-label="ATK ' + (o.atk ?? c.atk ?? '?') + '">'
    + stat(c.atk, o.atk) + '</span><span class="mc-mini-def">' + right + '</span></div>';
}

function cardNumber(c: CardView): string {
  const tag = c.tags[0];
  const system = tag && (Object.hasOwn(TAGS, tag) ? TAGS[tag]!.label : tag.replace(/-/g, ' '));
  const code = c.code || c.id;
  const number = [system, code].filter(Boolean).join(' · ');
  return '<div class="mc-setno"><span>' + esc(number) + '</span></div>'
    + '<div class="mc-foot"><span class="mc-id">' + esc(code.toUpperCase()) + '</span><span>Meme Duel</span></div>';
}

function badges(o: RenderOpts): string {
  const materials = o.materials ? '<span class="mc-badge" title="' + o.materials + ' nguyên liệu Xyz">◎' + o.materials + '</span>' : '';
  const counters = o.counters ? '<span class="mc-badge mc-badge--ctr" title="' + o.counters + ' counter">●' + o.counters + '</span>' : '';
  return materials + counters;
}

const MODE_SIZE = { field: 'sm', hand: 'md', detail: 'lg' } as const;

/** Dựng một lá cho tay, sân hoặc khung chi tiết. Trang gọi tự gắn thao tác. */
export function renderCard(c: CardView, o: RenderOpts = {}): HTMLElement {
  const el = document.createElement('div');
  const size = o.mode ? MODE_SIZE[o.mode] : o.size ?? 'md';
  const cls = ['mc', 'mc--' + size];
  if (o.position === 'def') cls.push('mc--def');
  if (o.selected) cls.push('is-selected');
  if (o.targetable) cls.push('is-targetable');
  if (o.negated && !o.faceDown) cls.push('is-negated');
  el.lang = 'vi';

  if (o.faceDown) {
    el.className = [...cls, 'mc--back'].join(' ');
    el.innerHTML = '<div class="mc-back" aria-hidden="true"><span>MEME<br>DUEL</span></div>' + badges(o);
    el.title = 'Lá úp';
    return el;
  }

  // No hidden identifiers or rarity attributes on the shared back.
  el.dataset.id = c.id;
  const grade = 'rarity' in c ? c.rarity : printRarity(c.id);
  if (!c.token && (grade === 'SR' || grade === 'UR')) el.dataset.rim = grade;
  cls.push('mc--' + frameOf(c));
  if (c.pendulum) cls.push('mc--pend');
  if (size === 'sm') el.title = c.name;
  el.className = cls.join(' ');
  const art = o.artAdjustment === undefined ? artAdjustmentFor(c.id) : o.artAdjustment;
  el.innerHTML = '<div class="mc-face"><div class="mc-name"><span title="' + esc(c.name) + '">' + esc(c.name) + '</span></div>'
    + attribute(c) + typeUnderName(c) + illustration(c, art) + (c.pendulum ? pendulum(c) : '')
    + rules(c, o) + fieldReadout(c, o) + cardNumber(c) + '</div>'
    + (o.negated ? '<span class="mc-negated">Vô hiệu</span>' : '') + badges(o);

  const img = c.image ? el.querySelector<HTMLImageElement>(art ? '.art-adjust-transform > img' : 'img') : null;
  const media = img?.closest<HTMLElement>('.mc-art-media');
  function showArt() {
    if (!img || !media) return;
    if (art) media.style.setProperty('--art-source-ratio', String(img.naturalWidth / img.naturalHeight));
    media.classList.add('is-loaded');
  }
  if (img?.complete && img.naturalWidth) showArt();
  img?.addEventListener('load', showArt, { once: true });
  img?.addEventListener('error', () => {
    const message = media?.querySelector('small');
    if (message) message.textContent = 'Ảnh không tải được';
    img.remove();
  }, { once: true });

  if (o.inspect && size === 'lg' && !c.token) {
    const stock = grade === 'UR' || grade === 'SR' || grade === 'R' ? grade : 'N';
    el.dataset.stock = stock;
    inspectPrint(el, stock, !art && img ? img : undefined);
  }
  if (size !== 'sm') scheduleCardFit(el);
  return el;
}
