import { existsSync, readFileSync } from 'node:fs';

function command(name, description, vi, option, optionVi) {
  return {
    name, description, description_localizations: { vi },
    options: [{
      type: 3, name: 'query', description: option, description_localizations: { vi: optionVi },
      required: true, autocomplete: true, max_length: 100,
    }],
  };
}

export const commands = [
  command('card', 'Look up a playable Meme Duel card', 'Tra cứu một lá bài đang được chơi',
    'Card name or code, e.g. Swole Doge or Q15', 'Tên hoặc mã lá, ví dụ Swole Doge hoặc Q15'),
  command('deck', 'See a preset deck, its opening play and backup plan', 'Xem bộ mẫu, cách mở đầu và phương án dự phòng',
    'Deck name or ID, e.g. Mèo Meme or meo', 'Tên hoặc mã bộ, ví dụ Mèo Meme hoặc meo'),
];

const arena = new URL('../../arena/', import.meta.url);
const load = name => JSON.parse(readFileSync(new URL('data/' + name + '.json', arena), 'utf8'));
const { systems, cards } = load('source');
const { decks } = load('presets');
const { locales, messages } = load('i18n/common');
const { messages: plans } = load('i18n/practice');
const phrases = new Map(Object.values(load('i18n/cards').messages).map(row => [row[0], row]));

function language(locale = 'en') {
  const [code, region] = String(locale).toLowerCase().split('-');
  const key = code === 'zh' ? (['tw', 'hk', 'hant'].includes(region) ? 'zh-Hant' : 'zh-Hans')
    : code === 'es' ? 'es-419' : code === 'pt' ? 'pt-BR' : code;
  return locales.indexOf(locales.includes(key) ? key : 'en');
}

const translated = (text, lang) => phrases.get(text)?.[lang] ?? text;
const label = (key, lang) => messages[key][lang];

// A source sheet can describe a different effect, type or ATK from the released
// game. Use the executable's export for effects, and the shipped rules for stats.
const guide = new URL('out/guide/library.json', arena);
const library = existsSync(guide) ? JSON.parse(readFileSync(guide, 'utf8')).cards : [];
const runtime = new Map(library.map(c => [c.original.code, c]));
const [header, ...rows] = readFileSync(new URL('data/rules.tsv', arena), 'utf8').trimEnd().split(/\r?\n/);
const keys = header.split('\t');
const rules = new Map(rows.map(line => {
  const values = line.split('\t');
  return [values[0], Object.fromEntries(keys.map((k, i) => [k, values[i]]))];
}));

const normalize = text => text.normalize('NFKD').toLowerCase().replaceAll('đ', 'd')
  .replace(/\p{M}/gu, '').replace(/[^\p{L}\p{N}]/gu, '');
const playable = cards.filter(c => !c.held);
const byId = new Map(playable.map(c => [c.id, c]));
const withheld = new Set(cards.filter(c => c.held).flatMap(c => [normalize(c.name), normalize(c.code)]));
const entries = {
  card: playable.map(c => ({ key: normalize(c.code), names: [normalize(c.name)], value: c.code, item: c })),
  deck: decks.filter(d => [...d.main, ...d.extra].every(id => byId.has(id))).map(d => ({
    key: normalize(d.id), names: [...new Set((phrases.get(d.name) ?? [d.name]).map(normalize))],
    value: d.id, item: d,
  })),
};

function match(command, query, autocomplete) {
  if (!Object.hasOwn(entries, command) || typeof query !== 'string' || query.length > 100) return [];
  const term = normalize(query);
  if (!term) return autocomplete && !query.trim() ? entries[command].slice(0, 25) : [];
  if (command === 'card' && withheld.has(term)) return [];
  const hits = [];
  for (const item of entries[command]) {
    const { key, names } = item;
    if (key === term && !autocomplete) return [item];
    if (key === term) hits.push({ ...item, rank: -1 });
    else if (names.includes(term)) hits.push({ ...item, rank: 0 });
    else if (key.startsWith(term) || names.some(n => n.startsWith(term))) hits.push({ ...item, rank: 1 });
    else if (names.some(n => n.includes(term))) hits.push({ ...item, rank: 2 });
  }
  hits.sort((a, b) => a.rank - b.rank);
  return !autocomplete && hits[0]?.rank === 0 ? hits.filter(h => h.rank === 0) : hits.slice(0, 25);
}

const title = (item, lang) => item.code ? item.code + ' · ' + item.name : translated(item.name, lang);
const clip = (value, max) => value.length > max ? value.slice(0, max - 1).replace(/[\uD800-\uDBFF]$/, '') + '…' : value;

export function suggest(command, query, locale) {
  const lang = language(locale);
  return match(command, query, true).map(({ item, value }) => ({ name: clip(title(item, lang), 100), value }));
}

function cardEmbed(card, lang) {
  const rule = rules.get(card.code);
  if (!rule || rule.id !== card.id || rule.name !== card.name) throw Error('Card data mismatch ' + card.code);
  const exported = runtime.get(card.code);
  const current = exported && !exported.original.held && exported.original.id === card.id &&
    ['atk', 'def', 'style', 'level', 'skill', 'route', 'theme'].every(k => rule[k] === String(exported[k]));
  const t = key => label('card.' + key, lang);
  const family = translated(systems[card.family], lang);
  const style = t(rule.style === 'quickplay' ? 'quick' : rule.style);
  const kind = current ? exported.kind : Number(rule.level) > 0 ? 'monster' : 'card';
  const lines = [[t(kind), style, family, card.rarity].join(' · ')];
  if (kind === 'monster') {
    const rank = rule.style === 'link' ? 'Link' : rule.style === 'xyz' ? t('rank') : t('level');
    lines.push([rank + ' ' + rule.level, 'ATK ' + rule.atk, rule.style !== 'link' && 'DEF ' + rule.def,
      card.tuner && t('tuner'), card.scale && t('scale') + ' ' + card.scale].filter(Boolean).join(' · '));
  }
  if (current) {
    // Match the game's per-sentence translations, preserving thousands separators.
    const joiner = ['ja', 'zh-Hans', 'zh-Hant'].includes(locales[lang]) ? '' : ' ';
    lines.push('', exported.text.split(/(?<=\.) +/).map(s => translated(s, lang)).join(joiner));
    if (exported.recipe) lines.push('', translated(exported.recipe, lang));
  }
  const included = entries.deck.filter(({ item }) => item.main.includes(card.id) || item.extra.includes(card.id));
  if (included.length) lines.push('', '/deck ' + included.map(d => d.value).join(' · '));
  return {
    title: clip(title(card, lang), 256), description: clip(lines.join('\n'), 4096), color: 0x53ffcf,
    footer: { text: 'Meme Duel · Windows · ' + t('limit') + ' ' + card.limit },
  };
}

function list(ids) {
  const copies = new Map();
  for (const id of ids) copies.set(id, 1 + (copies.get(id) ?? 0));
  return [...copies].map(([id, count]) => byId.get(id).code + (count > 1 ? ' ×' + count : '')).join(' · ');
}

function deckEmbed(deck, lang) {
  const description = ['plan', 'backup'].map(k => plans['plan.' + deck.id + '.' + k]?.[lang]).filter(Boolean);
  const fields = ['main', 'extra'].filter(k => deck[k].length).map(k => ({
    name: label('zone.' + k, lang) + ' · ' + deck[k].length, value: clip(list(deck[k]), 1024),
  }));
  return {
    title: clip(title(deck, lang) + ' · ' + deck.id, 256), color: 0xffdf42,
    description: clip(description.join('\n\n'), 2700), fields,
    footer: { text: 'Meme Duel · /card ' + byId.get(deck.main[0]).code },
  };
}

export function answer(command, query, locale) {
  const lang = language(locale);
  const found = match(command, query, false);
  const allowedMentions = { parse: [] };
  if (found.length === 1) {
    const embed = command === 'card' ? cardEmbed : deckEmbed;
    return { embeds: [embed(found[0].item, lang)], allowedMentions };
  }
  const vi = locales[lang] === 'vi';
  if (!found.length) {
    const sample = command === 'deck' ? '/deck meo' : '/card Q15';
    return { content: (vi ? 'Không có kết quả. Thử ' : 'No matches. Try ') + sample, allowedMentions };
  }
  const prompt = vi ? 'Có nhiều kết quả. Chọn gợi ý hoặc nhập đúng mã.' : 'Several matches. Pick a suggestion or enter an exact code.';
  const choices = found.slice(0, 6).map(({ item, value }) => title(item, lang) + (command === 'deck' ? ' · ' + value : ''));
  return { content: clip([prompt, ...choices].join('\n'), 1900), allowedMentions };
}
