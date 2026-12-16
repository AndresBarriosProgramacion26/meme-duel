// Mockup Tạo bài. Công thức "độ mạnh" ở đây là GIẢ; bản thật lấy từ src/cards/budget.ts (spec mục 9).
import { bindText } from '../src/i18n/dom';
import { format, word } from '../src/i18n/locale';
import { mountNav, h } from './shared';
import './screens.css';
import { renderCard, TAGS, SPELL_SUB, TRAP_SUB, type CardView, type LinkArrow, type MonsterType } from '../src/ui/card';

mountNav();

const TRIGGERS: Record<string, string> = {
  summoned: 'Khi được triệu hồi',
  destroyed: 'Khi bị phá',
  toGrave: 'Khi vào mộ',
  quick: 'Nhanh (1 lần/lượt)',
  ignition: '1 lần/lượt',
  oppActivate: 'Khi đối thủ kích hoạt một lá',
  attackDeclared: 'Khi quái đối thủ tuyên bố tấn công',
};
// [chữ, giá mỗi đơn vị, có nhập số không]
const ACTIONS: Record<string, [string, (n: number) => number, string?]> = {
  damage: ['gây {n} sát thương', (n) => n * 0.6, 'n'],
  draw: ['bốc {n} lá', (n) => n * 300, 'n'],
  destroy: ['phá 1 lá', () => 500],
  negate: ['vô hiệu nó', () => 600],
  search: ['thêm 1 lá từ bộ lên tay', () => 400],
  specialSummon: ['triệu hồi đặc biệt 1 quái từ mộ', () => 500],
  heal: ['hồi {n} LP', (n) => n * 0.3, 'n'],
  changeStat: ['1 quái +{n} ATK cho tới hết lượt', (n) => n * 0.4, 'n'],
};
type Eff = { when: string; what: string; n: number };
const effects: Eff[] = [{ when: 'summoned', what: 'damage', n: 500 }];
const tags = new Set(['ca-khia']);

const form = document.getElementById('form') as HTMLFormElement;
const val = (name: string) => (form.elements.namedItem(name) as HTMLInputElement | null)?.value ?? '';
const checked = (name: string) => (form.elements.namedItem(name) as HTMLInputElement | null)?.checked ?? false;

function effText(): string {
  return effects
    .map((e) => `${TRIGGERS[e.when]}: ${ACTIONS[e.what]![0].replace('{n}', String(e.n))}.`)
    .join(' ');
}

function readCard(): CardView {
  const kind = val('kind') as CardView['kind'];
  const mt = val('monsterType') as MonsterType;
  const arrows = [...form.querySelectorAll<HTMLInputElement>('input[name=arrow]:checked')].map((x) => x.value as LinkArrow);
  const text = [val('materials'), effText()].filter(Boolean).join(' ');
  const base: CardView = { id: 'custom', name: val('name') || 'Lá chưa đặt tên', kind, tags: [...tags], image: val('image') || undefined, flavor: val('flavor'), text: text || undefined };
  if (kind !== 'monster') return { ...base, subtype: val('subtype') };
  const level = Number(val('level')) || 1;
  return {
    ...base,
    monsterType: mt,
    attribute: val('attribute'),
    race: val('race'),
    tuner: checked('tuner'),
    pendulum: checked('pendulum'),
    pendulumScale: Number(val('pendulumScale')),
    pendulumText: val('pendulumText'),
    level: mt === 'xyz' ? undefined : level,
    rank: mt === 'xyz' ? level : undefined,
    linkRating: arrows.length,
    linkArrows: arrows,
    atk: Number(val('atk')),
    def: mt === 'link' ? undefined : Number(val('def')),
    text: mt === 'normal' ? undefined : base.text,
  };
}

/** Độ mạnh giả: (ATK+DEF + giá hiệu ứng) / ngân sách theo sao. Phép/Bẫy so với ngân sách cố định 1000. */
function power(c: CardView): number {
  const effCost = effects.reduce((s, e) => s + ACTIONS[e.what]![1](e.n), 0);
  if (c.kind !== 'monster') return (effCost / 1000) * 100;
  const stars = c.monsterType === 'link' ? (c.linkRating || 1) * 2 : c.level ?? c.rank ?? 1;
  const budget = 500 * stars + 600; // shortcut: số bịa cho mockup, thay bằng budget.ts khi có
  const stats = (c.atk ?? 0) + (c.monsterType === 'link' ? (c.atk ?? 0) * 0.5 : c.def ?? 0);
  return ((stats + (c.monsterType === 'normal' ? 0 : effCost)) / budget) * 100;
}

function renderEffects(): void {
  const box = document.getElementById('effects')!;
  box.replaceChildren(
    ...effects.map((e, i) => {
      const row = h(`<div class="effrow">
        <select aria-label="Khi nào">${Object.entries(TRIGGERS).map(([k, v]) => `<option value="${k}" ${k === e.when ? 'selected' : ''}>${v}</option>`).join('')}</select>
        <select aria-label="Làm gì">${Object.entries(ACTIONS).map(([k, [v]]) => `<option value="${k}" ${k === e.what ? 'selected' : ''}>${v.replace('{n}', 'X')}</option>`).join('')}</select>
        <input type="number" aria-label="Số" value="${e.n}" step="100" min="0" ${ACTIONS[e.what]![2] ? '' : 'disabled'}>
        <button type="button" class="btn btn--sm btn--ghost" aria-label="Xoá hiệu ứng">✕</button>
      </div>`);
      const [when, what] = row.querySelectorAll('select');
      when!.onchange = () => ((e.when = when!.value), update());
      what!.onchange = () => ((e.what = what!.value), renderEffects(), update());
      row.querySelector('input')!.oninput = (ev) => ((e.n = Number((ev.target as HTMLInputElement).value)), update());
      row.querySelector('button')!.onclick = () => (effects.splice(i, 1), renderEffects(), update());
      return row;
    }),
  );
}

function update(): void {
  const kind = val('kind');
  const mt = val('monsterType');
  // ẩn/hiện nhóm trường theo loại lá
  form.querySelector<HTMLElement>('[data-for=monster]')!.hidden = kind !== 'monster';
  form.querySelector<HTMLElement>('[data-for=st]')!.hidden = kind === 'monster';
  form.querySelector<HTMLElement>('[data-if=pendulum]')!.hidden = !checked('pendulum');
  form.querySelector<HTMLElement>('[data-if=link]')!.hidden = mt !== 'link';
  form.querySelector<HTMLElement>('[data-if=extra]')!.hidden = !['fusion', 'synchro', 'xyz', 'link'].includes(mt);
  form.querySelectorAll<HTMLElement>('[data-not=link]').forEach((x) => (x.hidden = mt === 'link'));
  const sub = form.elements.namedItem('subtype') as HTMLSelectElement;
  const opts = kind === 'trap' ? TRAP_SUB : SPELL_SUB;
  if (sub.dataset.kind !== kind) {
    sub.innerHTML = Object.entries(opts).map(([k, v]) => `<option value="${k}">${v}</option>`).join('');
    sub.dataset.kind = kind;
  }

  const c = readCard();
  const preview = renderCard(c, { size: 'lg' });
  const copy = preview.querySelector('.mc-eff');
  if (copy && c.text) {
    const materials = val('materials');
    const effectsNow = effects.map(e => ({ ...e }));
    bindText(copy, () => [materials, ...effectsNow.map(e => {
      const trigger = word(TRIGGERS[e.when]!);
      const effect = format(ACTIONS[e.what]![0].replace('{n}', '{0}'), e.n);
      return `${trigger}: ${effect}.`;
    })].filter(Boolean).join(' '));
  } else if (copy) copy.setAttribute('translate', 'no');
  preview.querySelector('.mc-copy--pend')?.setAttribute('translate', 'no');
  document.getElementById('preview')!.replaceChildren(preview);

  const p = Math.round(power(c));
  const pin = document.getElementById('power-pin')!;
  // thang 0–200%, vùng cân bằng 85–115% nằm giữa
  pin.style.left = `${Math.max(0, Math.min(100, p / 2))}%`;
  document.getElementById('power-val')!.textContent = `${p}%`;
  const pn = document.getElementById('power-note')!;
  pn.textContent =
    p > 115 ? 'Quá mạnh: đối thủ sẽ thấy nhãn "quá mạnh" trước trận và có thể từ chối.' : p < 85 ? 'Hơi yếu: có thể tăng chỉ số hoặc thêm hiệu ứng.' : 'Nằm trong ngân sách.';
  pn.className = p > 115 ? 'is-bad' : p < 85 ? '' : 'is-ok';
}

const tagBox = document.getElementById('tags')!;
for (const [t, { label, color }] of Object.entries(TAGS)) {
  const chip = h<HTMLButtonElement>(`<button type="button" class="chip ${tags.has(t) ? 'is-on' : ''}" style="--chip:${color}">${label}</button>`);
  chip.onclick = () => {
    tags.has(t) ? tags.delete(t) : tags.add(t);
    chip.classList.toggle('is-on');
    update();
  };
  tagBox.append(chip);
}
document.getElementById('add-eff')!.onclick = () => {
  effects.push({ when: 'summoned', what: 'draw', n: 1 });
  renderEffects();
  update();
};
form.addEventListener('input', () => {
  update();
  setMsg('');
});

// nhãn đọc cho nút mũi tên Link (ký tự ↖ ↑ … không tự nói được hướng)
const ARROW_NAMES: Record<string, string> = { tl: 'trên trái', t: 'trên', tr: 'trên phải', l: 'trái', r: 'phải', bl: 'dưới trái', b: 'dưới', br: 'dưới phải' };
form.querySelectorAll<HTMLInputElement>('input[name=arrow]').forEach((x) => x.setAttribute('aria-label', `Mũi tên ${ARROW_NAMES[x.value]}`));

function setMsg(text: string, ok = false): void {
  const m = document.getElementById('form-msg')!;
  m.textContent = text;
  m.className = `form-msg ${ok ? 'is-ok' : 'is-bad'}`;
}

/** Kiểm tra trước khi lưu; trả về lỗi đầu tiên và trường cần sửa. */
function validate(): [string, string] | null {
  const c = readCard();
  if (!c.name.trim() || c.name === 'Lá chưa đặt tên') return ['Lá cần có tên.', 'name'];
  if (c.kind === 'monster') {
    if (c.monsterType === 'link' && !c.linkArrows?.length) return ['Quái Link cần ít nhất 1 mũi tên.', 'arrow'];
    if (['fusion', 'synchro', 'xyz', 'link'].includes(c.monsterType ?? '') && !val('materials').trim()) return ['Quái Extra Deck cần ghi nguyên liệu.', 'materials'];
    if ((c.atk ?? 0) % 50 !== 0) return ['ATK nên là bội số của 50.', 'atk'];
  }
  if (!effects.length && !val('flavor').trim()) return ['Thêm hiệu ứng hoặc câu đùa cho lá.', 'flavor'];
  return null;
}

document.getElementById('save')!.onclick = () => {
  const err = validate();
  if (err) {
    setMsg(err[0]);
    form.querySelector<HTMLElement>(`[name=${err[1]}]`)?.focus();
    return;
  }
  setMsg(`Đã lưu "${val('name')}" (mockup).`, true);
};
document.getElementById('reset')!.onclick = () => {
  form.reset();
  effects.splice(0, effects.length, { when: 'summoned', what: 'damage', n: 500 });
  renderEffects();
  update();
  setMsg('');
};
renderEffects();
update();
