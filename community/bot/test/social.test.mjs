import test from 'node:test';
import assert from 'node:assert/strict';
import { MessageFlags, MessagePayload, PermissionsBitField, PermissionFlagsBits as P } from 'discord.js';
import { commands, handle } from '../social.mjs';

const general = '1583006138658594856';
const playtest = '1583006167532306483';
const viChat = '1583007321511038976';
const frChat = '1583007614478843965';
const poll = { question: 'Deck nào?', a: 'Mèo Meme', b: 'Hội Anh Em' };
const allowed = new PermissionsBitField([P.SendMessages, P.SendPolls]);
let uid = 0;

function interaction(commandName, args = {}, patch = {}) {
  const messages = [];
  return {
    commandName, channelId: general, guildId: '1583004490683129859', locale: 'vi',
    memberPermissions: allowed, appPermissions: allowed, user: { id: String(++uid) },
    options: { getString: k => args[k] ?? null, getInteger: k => args[k] ?? null },
    messages, async reply(payload) { messages.push(payload); }, ...patch,
  };
}

async function respond(call, ephemeral = false) {
  assert.equal(await handle(call), true);
  assert.equal(call.messages.length, 1);
  const [reply] = call.messages;
  assert.deepEqual(reply.allowedMentions, { parse: [] });
  assert.equal(reply.flags, ephemeral ? MessageFlags.Ephemeral : undefined);
  return reply;
}

test('social commands are isolated from other handlers', async () => {
  assert.deepEqual(commands.map(c => c.name), ['poll', 'duel', 'server']);
  assert.equal(commands[0].default_member_permissions, P.SendPolls.toString());
  const other = interaction('card');
  assert.equal(await handle(other), false);
  assert.deepEqual(other.messages, []);
});

test('/server is private and contains only the public directory', async () => {
  const { content } = await respond(interaction('server', {}, { locale: 'en-US' }), true);
  assert.match(content, /Language chats/);
  assert.ok(content.includes('<#' + general + '>') && content.includes('<#' + viChat + '>'));
  assert.ok(content.length < 2000);
  assert.doesNotMatch(content, /moderation|mod-alerts|@everyone|@here/i);
  assert.doesNotMatch((await respond(interaction('server', {}, { guildId: null }), true)).content, /<#/);
});

test('deny unapproved guilds, channels, bots and missing member or bot permissions', async () => {
  for (const patch of [
    { guildId: null }, { guildId: 'other' }, { user: { id: '1', bot: true } },
    { channelId: '1583004492238946426' }, { channelId: 'general' },
    { memberPermissions: null }, { appPermissions: new PermissionsBitField() },
  ]) {
    for (const cmd of ['poll', 'duel']) await respond(interaction(cmd, poll, patch), true);
  }
  for (const key of ['memberPermissions', 'appPermissions']) {
    const res = await respond(interaction('poll', poll, { [key]: new PermissionsBitField(P.SendMessages) }), true);
    assert.match(res.content, /thiếu quyền/);
  }
});

test('bad poll fields and arbitrary matchmaking options stay private', async () => {
  for (const text of ['@everyone', '<@123>', '＠here', 'https://spam.invalid', 'a.invalid', 'a。invalid',
    '127.0.0.1', '127．0．0．1', '2130706433', '2001:db8::1', 'bad\ntext', 'a\u200bb', '   ', '!!!']) {
    for (const key of ['question', 'a', 'd']) {
      const res = await respond(interaction('poll', { ...poll, [key]: text }), true);
      assert.ok(!res.content.includes(text));
    }
  }
  for (const patch of [{ a: null }, { b: ' MÈO  MEME ' }, { question: 'x'.repeat(181) }, { c: 'y'.repeat(56) }, { hours: 2 }])
    await respond(interaction('poll', { ...poll, ...patch }), true);
  for (const args of [{ mode: '__proto__' }, { when: '@everyone' }, { mode: 'https://spam.invalid' }])
    await respond(interaction('duel', args), true);
});

test('native poll serializes to the Discord API shape without network access', async () => {
  const reply = await respond(interaction('poll', { ...poll, c: 'Cà Khịa', d: 'Lật Kèo', hours: 6 }));
  const { body } = MessagePayload.create({ client: { options: {} } }, reply).resolveBody();
  assert.equal(body.poll.question.text, poll.question);
  assert.deepEqual(body.poll.answers.map(a => a.poll_media.text), [poll.a, poll.b, 'Cà Khịa', 'Lật Kèo']);
  assert.equal(body.poll.duration, 6);
  assert.equal(body.poll.allow_multiselect, false);
  const defaultPoll = await respond(interaction('poll', poll, { channelId: viChat }));
  assert.equal(defaultPoll.poll.duration, 24);
  assert.equal(defaultPoll.poll.answers.length, 2);
});

test('public duels are preset only, rate-limited by user and channel even concurrently', async () => {
  const user = { id: 'tester' };
  const first = interaction('duel', { mode: 'test', when: 15 }, { user, locale: 'en-US' });
  const sameUser = interaction('duel', {}, { user, channelId: viChat });
  const sameRoom = interaction('duel');
  const [result, one, two] = await Promise.all([respond(first), respond(sameUser, true), respond(sameRoom, true)]);
  assert.match(result.content, /LAN playtest.*<t:\d+:t>/);
  assert.match(result.content, /privately/);
  assert.match(one.content, /Thử lại/);
  assert.match(two.content, /Thử lại/);
  const learn = await respond(interaction('duel', { mode: 'learn' }, { channelId: playtest }));
  assert.match(learn.content, /Tập chơi cùng nhau/);
  assert.match(learn.content, /Đừng đăng IP/);
});

test('a failed reply releases its cooldown so the member can retry', async () => {
  const patch = { channelId: frChat, user: { id: 'retry' } };
  const attempt = interaction('duel', {}, { ...patch, async reply() { throw new Error('temporary'); } });
  await assert.rejects(handle(attempt), /temporary/);
  await respond(interaction('duel', {}, patch));
});
