import './base.css';
import { mountLanguage } from '../src/i18n/dom';
import { onLanguageChange } from '../src/i18n/locale';

const PAGES = [
  ['home.html', 'Trang chủ'],
  ['play.html', 'Chơi thử'],
  ['catalog.html', 'Kho bài'],
  ['deck.html', 'Xây bộ'],
  ['creator.html', 'Tạo bài'],
  ['gacha/index.html', 'Mở gói'],
  ['index.html', 'Community ↗'],
  ['samples.html', 'Mục lục + bảng mẫu'],
  ['duel.html', 'Trận đấu'],
  ['qa.html', 'Kiểm tra'],
  ['frames.html', 'Khung lá'],
] as const;

/** Thanh điều hướng giữa các mockup (chỉ có trong bản design). */
export function mountNav(section = ''): void {
  const here = section ? section + '/index.html' : location.pathname.split('/').pop() || 'index.html';
  const base = section ? '../' : './';
  const nav = document.createElement('nav');
  nav.className = 'topnav';
  nav.setAttribute('aria-label', 'Điều hướng chính');
  nav.innerHTML =
    `<b><a href="${base}index.html">Meme Duel</a></b><div class="md-nav-links">` +
    PAGES.map(([href, label]) => `<a href="${base}${href}"${href === here ? ' aria-current="page"' : ''}>${label}</a>`).join('') + '</div>';
  // Các trang đo phông và mặt in có bộ mốc tiếng Việt cố định.
  if (!['qa.html', 'frames.html', 'text-audit.html', 'card-qa.html', 'images-review.html'].includes(here)) mountLanguage(nav);
  const main = document.querySelector<HTMLElement>('[data-skip-target]') ?? document.querySelector('main');
  if (main) {
    main.id ||= 'main';
    main.tabIndex = -1;
    const skip = h<HTMLAnchorElement>(`<a class="md-skip-link btn btn--primary">Đến nội dung chính</a>`);
    skip.href = `#${main.id}`;
    skip.addEventListener('click', () => {
      const destination = main.hidden ? document.querySelector('main') : main;
      if (destination) {
        destination.id ||= 'main';
        destination.tabIndex = -1;
        skip.href = `#${destination.id}`;
      }
    });
    document.body.prepend(skip, nav);
  } else {
    document.body.prepend(nav);
  }
  // Chỉ đưa các liên kết vừa trọn chiều ngang lên thanh chính. Khi màn
  // hình hẹp, giữ lối vào trang đang xem bên cạnh nút mở danh sách.
  const strip = nav.querySelector<HTMLElement>('.md-nav-links')!;
  const links = [...strip.querySelectorAll('a')];
  const active = links.find(link => link.hasAttribute('aria-current'));
  const more = h<HTMLButtonElement>('<button class="btn md-nav-toggle" aria-expanded="false" aria-controls="md-nav-pages" aria-label="Điều hướng chính">☰</button>');
  const pages = h('<div id="md-nav-pages" class="md-nav-pop" hidden></div>');
  strip.after(more, pages);
  function toggle(open: boolean) {
    more.setAttribute('aria-expanded', String(open));
    pages.hidden = !open;
  }
  function layout() {
    const width = strip.clientWidth;
    if (!width) return;
    const focus = document.activeElement;
    const open = pages.contains(focus);
    const primary = links.slice(0, 6);
    if (active && !primary.includes(active)) primary.push(active);
    strip.replaceChildren(...primary);
    const gap = parseFloat(getComputedStyle(strip).columnGap);
    const sizes = new Map(primary.map(link => [link, Math.ceil(link.getBoundingClientRect().width) + gap]));
    let room = width + gap - (active ? sizes.get(active)! : 0);
    const visible = primary.filter(link => {
      if (link === active) return true;
      room -= sizes.get(link)!;
      return room >= 0;
    });
    strip.replaceChildren(...visible);
    pages.replaceChildren(...links.filter(link => !visible.includes(link)));
    if (focus instanceof HTMLAnchorElement && links.includes(focus)) {
      if (!open && pages.contains(focus)) more.focus({ preventScroll: true });
      else focus.focus({ preventScroll: true });
    }
  }
  more.onclick = () => toggle(!!pages.hidden);
  nav.addEventListener('keydown', e => {
    if (e.key !== 'Escape' || pages.hidden) return;
    e.preventDefault();
    toggle(false);
    more.focus({ preventScroll: true });
  });
  document.addEventListener('pointerdown', e => {
    if (!pages.hidden && e.target instanceof Node && !pages.contains(e.target) && !more.contains(e.target)) toggle(false);
  });
  document.addEventListener('focusin', e => {
    if (!pages.hidden && e.target instanceof Node && !pages.contains(e.target) && e.target !== more) toggle(false);
  });
  onLanguageChange(layout);
  new ResizeObserver(layout).observe(strip);
  void document.fonts.ready.then(layout);
}

/** Tạo phần tử từ chuỗi HTML (1 phần tử gốc). */
export function h<T extends HTMLElement = HTMLElement>(html: string): T {
  const t = document.createElement('template');
  t.innerHTML = html.trim();
  return t.content.firstElementChild as T;
}

/** Vùng nhấn phủ lên khung lá hoặc chồng bài. */
export function cardAction(label: string): HTMLButtonElement {
  const button = document.createElement('button');
  button.type = 'button';
  button.className = 'card-action-hit';
  button.setAttribute('aria-label', label);
  return button;
}
