import test from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { commands, suggest, answer } from '../cards.mjs';

const arena = new URL('../../../arena/', import.meta.url);
const load = path => JSON.parse(readFileSync(new URL(path, arena), 'utf8'));
const { cards } = load('data/source.json');
const { decks } = load('data/presets.json');
const { locales } = load('data/i18n/common.json');
const hasLibrary = existsSync(new URL('out/guide/library.json', arena));

test('commands use required autocomplete string options', () => {
  assert.deepEqual(commands.map(c => c.name), ['card', 'deck']);
  for (const { options, description_localizations } of commands) {
    assert.ok(description_localizations.vi);
    assert.equal(options.length, 1);
    const [{ name, type, required, autocomplete, max_length }] = options;
    assert.deepEqual([name, type, required, autocomplete, max_length], ['query', 3, true, true, 100]);
  }
});

test('case, accents and code separators are optional, duplicate names need a code', () => {
  assert.match(answer('card', '#ah01', 'vi').embeds[0].title, /^AH-01 · /);
  assert.match(answer('card', 'Meo vn', 'vi').embeds[0].title, /^PT27 · Mèo VN$/);
  assert.match(answer('card', 'Cheems', 'en-US').embeds[0].title, /^Q16 · Cheems$/);
  const options = suggest('card', 'q1', 'en-US');
  assert.equal(options[0].value, 'Q1');
  assert.ok(options.some(o => o.value === 'Q15'));
  const multiple = answer('card', 'Tung Tung Tung Sahur', 'vi').content;
  assert.match(multiple, /BR-03/);
  assert.match(multiple, /RL3/);
  for (const command of ['card', 'deck']) {
    const options = suggest(command, '', 'vi');
    assert.ok(options.length > 0 && options.length <= 25);
    assert.ok(options.every(o => o.name.length <= 100 && o.value.length <= 100));
  }
});

test('never include held cards, reflect arbitrary input or ping members', () => {
  const unavailable = cards.filter(c => c.held).flatMap(c => [c.name, c.code, c.id]);
  for (const query of [...unavailable, ' ', '!!!', '@everyone <@1234>', 'q'.repeat(101), null]) {
    const reply = answer('card', query, 'en-US');
    assert.equal(reply.content, 'No matches. Try /card Q15');
    assert.deepEqual(reply.allowedMentions, { parse: [] });
    if (query !== ' ') assert.deepEqual(suggest('card', query, 'vi'), []);
  }
  assert.deepEqual(suggest('__proto__', '', 'vi'), []);
  assert.match(answer('deck', '', 'vi').content, /^Không có kết quả/);
});

test('use current rules, including when the optional Rust catalog is absent', () => {
  const x1 = answer('card', 'X1', 'en-US').embeds[0].description;
  assert.match(x1, /ATK 1300 · DEF 1800/);
  assert.match(x1, /\/deck phong-an/);
  assert.doesNotMatch(x1, /Standby Phase/);
  assert.match(answer('card', 'AH-E3', 'vi').embeds[0].description, /Link \d · ATK/);
  assert.doesNotMatch(answer('card', 'AH-E3', 'en').embeds[0].description, /DEF \d/);
  assert.match(answer('card', 'AE-E4', 'en').embeds[0].description, /Rank \d/);
  if (hasLibrary) {
    assert.match(x1, /6 distinct Seal codes/);
    assert.match(answer('card', 'F1-12', 'en-GB').embeds[0].description, /^Trap · /);
    assert.match(answer('card', 'Q15', 'vi').embeds[0].description, /Đầu mỗi lượt/);
  }
});

test('a localized deck name finds the same preset, with a playable opening and exact copy counts', () => {
  assert.equal(suggest('deck', 'the crew', 'en-US')[0].value, 'hoi-ae');
  const deck = answer('deck', 'Meo Meme', 'en-US').embeds[0];
  assert.match(deck.description, /Normal Summon/);
  assert.match(deck.fields[0].name, /Main Deck · 40/);
  assert.match(answer('deck', 'meo', 'vi').embeds[0].description, /Gọi thường/);
  const languages = { 'zh-CN': 'zh-Hans', 'zh-TW': 'zh-Hant', 'es-ES': 'es-419', 'pt-BR': 'pt-BR' };
  for (const [discord, game] of Object.entries(languages)) {
    const localized = answer('deck', 'meo', discord).embeds[0];
    assert.deepEqual(localized, answer('deck', 'meo', game).embeds[0]);
    assert.notEqual(localized.description, deck.description);
  }
  const codes = new Map(cards.filter(c => !c.held).map(c => [c.id, c.code]));
  for (const preset of decks) {
    const fields = answer('deck', preset.id, 'en').embeds[0].fields;
    for (const [i, ids] of [preset.main, preset.extra].entries()) {
      if (!ids.length) continue;
      const actual = fields[i].value.split(' · ').flatMap(group => {
        const [code, count = '1'] = group.split(' ×');
        return Array(Number(count)).fill(code);
      });
      assert.deepEqual(actual.sort(), ids.map(id => codes.get(id)).sort(), preset.id);
    }
  }
});

test('all active cards and decks fit a text-only Discord reply in every game language', () => {
  for (const lang of locales) {
    for (const [command, items] of [['card', cards.filter(c => !c.held)], ['deck', decks]]) {
      for (const item of items) {
        const reply = answer(command, item.code ?? item.id, lang);
        assert.deepEqual(reply.allowedMentions, { parse: [] });
        const [{ title, description, footer, fields = [], ...rest }] = reply.embeds;
        assert.deepEqual(Object.keys(rest), ['color']);
        if (item.code) assert.ok(title.startsWith(item.code + ' · '));
        assert.ok(title.length <= 256 && description.length > 0 && description.length <= 4096);
        let size = title.length + description.length + footer.text.length;
        for (const field of fields) {
          assert.ok(field.name.length <= 256 && field.value.length <= 1024);
          size += field.name.length + field.value.length;
        }
        assert.ok(size <= 6000);
      }
    }
  }
});
