// Keep the web game's 11-language preference independent of this bilingual page.
const toggle = document.querySelector('#language');
const items = [...document.querySelectorAll('[data-en]')].map(node => ({
  node, vi: node.textContent, href: node.getAttribute('href'),
}));
const title = document.title;
const images = [...document.querySelectorAll('.screen img')].map(node => ({ node, vi: node.alt }));
const query = new URLSearchParams(location.search);
const language = query.get('lang');
let preferred = navigator.language.startsWith('vi') ? 'vi' : 'en';
try { preferred = localStorage.getItem('meme-duel:language') || preferred; } catch {}
function setLanguage(en) {
  document.documentElement.lang = en ? 'en' : 'vi';
  document.title = en ? 'Meme Duel · Duel with memes' : title;
  for (const { node, vi, href } of items) {
    node.textContent = en ? node.dataset.en : vi;
    if (node.dataset.enUrl) node.href = en ? node.dataset.enUrl : href;
  }
  for (const { node, vi } of images) node.alt = en ? node.dataset.alt : vi;
  toggle.lang = en ? 'vi' : 'en';
  toggle.textContent = en ? 'Tiếng Việt' : 'English';
}
setLanguage(language === 'vi' || language === 'en' ? language === 'en' : preferred !== 'vi');
toggle.hidden = false;
toggle.onclick = () => {
  setLanguage(document.documentElement.lang !== 'en');
  query.set('lang', document.documentElement.lang);
  history.replaceState(null, '', '?' + query + location.hash);
};
const caption = document.querySelector('figcaption');
caption.hidden = false;
const controls = caption.querySelectorAll('button');
for (const control of controls) {
  control.onclick = () => {
    for (const item of controls) {
      item.setAttribute('aria-pressed', String(item === control));
      document.getElementById(item.getAttribute('aria-controls')).hidden = item !== control;
    }
  };
}
