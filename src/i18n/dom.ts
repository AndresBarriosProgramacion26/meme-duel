import { languages, language, label, onLanguageChange, readPreference, selectLanguage, type Language } from './locale';
import { phrase } from './phrases';
import { refitTranslations } from '../ui/card/fit';

const copies = new WeakMap<Node, { source: string; shown: string }>();
const dynamic = new WeakMap<Node, () => string>();
const attributes = ['aria-label', 'aria-description', 'placeholder', 'title'];
const ignored = [
  'script', 'style', 'svg', 'code', 'pre', 'textarea', '[contenteditable]', '[translate="no"]',
  '.mc-name', '.mc-ph b', '.mc-id', '.mc-foot', '.mc-setno', '.cat-card-name', '.sys-name', '#d-name',
  '.room-code', '.deck-opt > b', '.preview-info b', '.ch-detail b', '.net-custom li b',
  '.go-spot-cap .meme-title', '.ga-detail .meme-title', '.ga-starter option', '.ga-filters [data-k="tag"] option:not([value=""],[value="-"])', '#net-deck option', '#f-sys option:not([value=""])', '.md-language', '.drag-card',
].join(',');

// Liên kết với chính nút chữ. Khi một dòng nhật ký bị loại hoặc lượt chọn
// kết thúc, liên kết cũng được thu hồi. Không giữ tham chiếu cả ván.
export function bindText(element: Element, render: () => string): void {
  const node = document.createTextNode(render());
  dynamic.set(node, render);
  element.replaceChildren(node);
}

export function bindAttribute(el: Element, name: 'aria-label' | 'title', render: () => string): void {
  el.setAttribute(name, render());
  dynamic.set(el.getAttributeNode(name)!, render);
}

// Bản gốc được lấy trực tiếp từ đối tượng đang xem. Không tra cứu theo
// tên hay ID trong lúc vẽ để tránh vô tình mở thông tin của lá úp.
export function originalText(root: Element, text: string | undefined, pendulum?: string): void {
  root.querySelector(':scope > .md-original')?.remove();
  if (!text && !pendulum) return;
  const details = document.createElement('details');
  details.className = 'md-original';
  const label = document.createElement('summary');
  label.textContent = 'Xem lời gốc tiếng Việt';
  const original = document.createElement('div');
  original.lang = 'vi';
  original.translate = false;
  original.textContent = [pendulum, text].filter(Boolean).join('\n\n');
  details.append(label, original);
  root.append(details);
}

function update(node: Text | Attr): void {
  const live = dynamic.get(node);
  if (live) {
    const next = live();
    if (node.nodeValue !== next) node.nodeValue = next;
    return;
  }
  const prev = copies.get(node);
  const current = node.nodeValue ?? '';
  const source = prev && current === prev.shown ? prev.source : current;
  const trimmed = source.trim();
  if (!trimmed) return;
  const text = phrase(trimmed);
  const shown = text === trimmed ? source : source.replace(trimmed, () => text);
  if (node instanceof Text && node.parentElement?.matches('.mc-attr b')) {
    // “Finsternis” cũng phải lọt vào con dấu của cả lá thu nhỏ. Ước
    // lượng trước để tránh buộc trình duyệt đo lại từng lá trong kho.
    const units = [...text.toUpperCase()].reduce((sum, c) => sum +
      (/[\p{Script=Han}\p{Script=Hangul}\p{Script=Katakana}]/u.test(c) ? 1.5 : /[MW]/.test(c) ? 1.3 : 1), 0);
    const scale = language() === 'vi' ? 1 : Math.min(1, 4.6 / Math.max(1, units));
    node.parentElement.style.setProperty('--badge-scale', scale.toFixed(3));
  }
  if (shown === current) return;
  if (source !== shown) copies.set(node, { source, shown });
  else copies.delete(node);
  node.nodeValue = shown;
}

function attribute(el: Element, name: string): void {
  const attr = el.getAttributeNode(name);
  if (!attr) return;
  // Tên gốc trên mặt lá và tên đọc cho bàn phím phải khớp.
  if (name === 'title' && el.matches('.mc:not(.mc--back)')) return;
  if (name === 'aria-label' && el.matches('.mc:not(.mc--back) > .card-action-hit') && !dynamic.has(attr)) return;
  update(attr);
}

function translatedText(node: Text) {
  const parent = node.parentElement;
  if (!parent || parent.closest(ignored)) return;
  // Option thiếu thuộc tính value lấy giá trị từ phần chữ hiển thị.
  if (parent instanceof HTMLOptionElement && !parent.hasAttribute('value')) parent.value = parent.value;
  update(node);
}

// Màn hình tạo lời gốc. Chỉ thay chữ và nhãn trợ năng, giữ trạng thái điều khiển,
// dữ liệu người chơi nhập và mọi liên kết của sự kiện.
function localize(root: Node) {
  if (root instanceof Text) { translatedText(root); return; }
  if (!(root instanceof Element) || root.closest(ignored)) return;
  const visit = (el: Element) => {
    if (el.classList.contains('mc')) el.setAttribute('lang', language());
    for (const name of attributes) if (el.hasAttribute(name)) attribute(el, name);
  };
  visit(root);
  const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT | NodeFilter.SHOW_ELEMENT, {
    acceptNode(node) {
      return node instanceof Element && node.matches(ignored) ? NodeFilter.FILTER_REJECT : NodeFilter.FILTER_ACCEPT;
    },
  });
  for (let el = walker.nextNode(); el; el = walker.nextNode()) {
    if (el instanceof Element) visit(el);
    else if (el instanceof Text) {
      const option = el.parentElement;
      if (option instanceof HTMLOptionElement && !option.hasAttribute('value')) option.value = option.value;
      update(el);
    }
  }
}

function watch() {
  const title = document.title;
  const observer = new MutationObserver(records => {
    const added = new Set<Node>();
    for (const change of records) {
      if (!change.target.isConnected) continue;
      if (change.type === 'childList') for (const node of change.addedNodes) {
        if (node.isConnected) added.add(node);
      }
      if (change.type === 'attributes' && change.target instanceof Element && !change.target.closest(ignored))
        attribute(change.target, change.attributeName!);
      if (change.type === 'characterData' && change.target instanceof Text) translatedText(change.target);
    }
    for (const node of added) {
      let ancestor = node.parentNode;
      while (ancestor && !added.has(ancestor)) ancestor = ancestor.parentNode;
      if (!ancestor) localize(node);
    }
  });
  onLanguageChange(() => {
    observer.disconnect();
    document.documentElement.lang = language();
    document.title = phrase(title);
    localize(document.body);
    // Tiếng Việt không cần duy trì quan sát DOM trong khi đấu.
    if (language() !== 'vi') observer.observe(document.body, {
      childList: true, subtree: true, characterData: true, attributes: true, attributeFilter: attributes,
    });
    refitTranslations();
  });
}

let started = false;
let changing = 0;
const controls: HTMLSelectElement[] = [];
async function change(to: string, save = true) {
  const request = ++changing;
  function status(message: string) {
    for (const select of controls) {
      select.parentElement!.querySelector('[role=status]')!.textContent = message;
    }
  }
  status(label('nav.loading'));
  const ok = await selectLanguage(to, save);
  if (request !== changing) return;
  for (const select of controls) {
    select.value = language();
    select.setAttribute('aria-label', label('nav.language'));
    select.title = label('nav.language');
  }
  status(ok ? '' : label('nav.missing'));
}

export function mountLanguage(root: HTMLElement) {
  const field = document.createElement('label');
  field.className = 'md-language';
  field.translate = false;
  const select = document.createElement('select');
  select.className = 'md-locale-select';
  select.setAttribute('aria-label', label('nav.language'));
  select.title = label('nav.language');
  for (const code of Object.keys(languages) as Language[]) {
    const option = new Option(languages[code], code);
    option.lang = code;
    select.append(option);
  }
  select.value = language();
  const status = document.createElement('span');
  status.setAttribute('role', 'status');
  select.addEventListener('change', () => void change(select.value));
  field.append(select, status);
  root.append(field);
  controls.push(select);
  if (!started) {
    started = true;
    watch();
    const pref = readPreference();
    if (pref !== 'vi') {
      select.value = pref;
      queueMicrotask(() => void change(pref, false));
    }
  }
}
