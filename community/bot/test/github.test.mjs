import test from 'node:test';
import assert from 'node:assert/strict';
import { deliver, notification } from '../github.mjs';

const repo = { full_name: 'JameSteven404/meme-duel', private: false, default_branch: 'main' };
const home = 'https://github.com/' + repo.full_name;
const base = { repository: repo, sender: { login: 'Tester' } };
const commit = 'b'.repeat(40);
const noLookup = async () => assert.fail('Unexpected data lookup');
const issue = { number: 9, title: '[Playtest] Ván đầu ổn chứ?', body: 'private text' };
const run = {
  event: 'pull_request', path: '.github/workflows/community-pr-events.yml',
  head_sha: commit, head_repository: { id: 42 }, display_title: 'PR #18 opened',
  pull_requests: [], // GitHub may not populate this list for forks.
};
const pr = {
  number: 18, title: 'Update the first lesson', user: { login: 'Contributor' }, state: 'open',
  base: { ref: 'main', repo }, head: { sha: commit, repo: { id: 42 } },
};
const signal = { ...base, action: 'requested', workflow_run: run };
const push = { ...base, ref: 'refs/heads/main', after: commit };
const webhook = 'https://discord.com/api/webhooks/' + '1'.repeat(18) + '/' + 'x'.repeat(64);

test('opens and reopens issues without forwarding user bodies or URLs', async () => {
  for (const action of ['opened', 'reopened']) {
    const payload = await notification('issues', { ...base, action, issue }, noLookup);
    const [embed] = payload.embeds;
    assert.match(embed.title, action === 'opened' ? /Opened/ : /Reopened/);
    assert.equal(embed.url, home + '/issues/9');
    assert.equal(embed.description, issue.title);
    assert.equal(embed.footer.text, 'GitHub · Tester');
    assert.deepEqual(payload.allowed_mentions, { parse: [] });
    assert.doesNotMatch(JSON.stringify(payload), /private text/);
  }
});

test('suppresses untrusted formatting, secrets, addresses, user links and mentions', async () => {
  for (const title of ['@everyone', '<@123>', '||hidden||', 'x\u202Espoof', '<https://example.org>',
    '127.0.0.1', 'fe80::abc', 'token qwerty', 'x'.repeat(50), 'multi\nline', '[link](link)']) {
    const payload = await notification('issues', {
      ...base, action: 'opened', issue: { ...issue, title, html_url: 'https://example.org' },
      sender: { login: '@here' },
    });
    assert.equal(payload.embeds[0].description, undefined);
    assert.equal(payload.embeds[0].footer, undefined);
    assert.equal(payload.embeds[0].url, home + '/issues/9');
  }
});

test('other repositories, private events, direct PR events and unsupported actions stay silent', async () => {
  for (const repository of [{ ...repo, full_name: 'fork/meme-duel' }, { ...repo, private: true }, {}]) {
    assert.equal(await notification('workflow_run', { ...signal, repository }, noLookup), undefined);
  }
  for (const action of ['closed', 'edited', 'labeled', '__proto__']) {
    assert.equal(await notification('issues', { ...base, action, issue }, noLookup), undefined);
  }
  assert.equal(await notification('issues', { ...base, action: 'opened', issue: { number: '../evil' } }), undefined);
  assert.equal(await notification('pull_request', { ...base, action: 'opened', pull_request: pr }), undefined);
});

test('a fork signal is checked against the canonical PR, not an artifact or PR code', async () => {
  for (const action of ['opened', 'reopened']) {
    const payload = await notification('workflow_run', {
      ...signal, workflow_run: { ...run, display_title: 'PR #18 ' + action },
    }, async path => {
      assert.equal(path, '/pulls/18');
      return pr;
    });
    assert.equal(payload.embeds[0].url, home + '/pull/18');
    assert.equal(payload.embeds[0].description, pr.title);
    assert.match(payload.embeds[0].title, action === 'opened' ? /Opened/ : /Reopened/);
  }
});

test('wrong or stale signals cannot announce unrelated PRs', async () => {
  for (const patch of [{ path: 'other.yml' }, { event: 'push' }, { display_title: 'PR #../x opened' },
    { display_title: 'PR #18 synchronize' }, { head_sha: 'x' }, { head_repository: null }]) {
    assert.equal(await notification('workflow_run', { ...signal, workflow_run: { ...run, ...patch } }, noLookup), undefined);
  }
  for (const patch of [{ number: 19 }, { head: { sha: commit, repo: { id: 99 } } }, { state: 'closed' },
    { head: { ...pr.head, sha: 'd'.repeat(40) } }, { base: { repo: { full_name: 'other/project' } } }]) {
    assert.equal(await notification('workflow_run', signal, async () => ({ ...pr, ...patch })), undefined);
  }
});

test('one notification for a merge or direct main push, no tags, deletes or branch pushes', async () => {
  const merged = { ...pr, merge_commit_sha: commit, state: 'closed', merged_at: '2026-12-17T06:33:03Z' };
  const payload = await notification('push', push, async path => {
    assert.equal(path, '/commits/' + commit + '/pulls');
    return [merged];
  });
  assert.equal(payload.embeds.length, 1);
  assert.match(payload.embeds[0].title, /Merged/);
  assert.equal(payload.embeds[0].url, home + '/pull/18');
  for (const found of [[], [pr], [{ ...merged, merge_commit_sha: 'a'.repeat(40) }]]) {
    const direct = await notification('push', { ...push, head_commit: { message: 'secret' } }, async () => found);
    assert.equal(direct.embeds[0].url, home + '/commit/' + commit);
    assert.doesNotMatch(JSON.stringify(direct), /secret/);
  }
  for (const patch of [{ ref: 'refs/heads/dev' }, { ref: 'refs/tags/v1.0.0' }, { deleted: true },
    { after: '0'.repeat(40) }, { after: '../bad' }]) {
    assert.equal(await notification('push', { ...push, ...patch }, noLookup), undefined);
  }
});

test('published releases use safe URLs and manual dispatch sends a test', async () => {
  const published = { ...base, action: 'published', release: { tag_name: 'v0.2.0', draft: false } };
  assert.equal((await notification('release', published)).embeds[0].url, home + '/releases/tag/v0.2.0');
  const unsafe = await notification('release', { ...published, release: { tag_name: '../../bad' } });
  assert.equal(unsafe.embeds[0].url, home + '/releases');
  assert.equal(await notification('release', { ...published, release: { draft: true } }), undefined);
  assert.equal(await notification('release', { ...published, action: 'edited' }), undefined);
  assert.match((await notification('workflow_dispatch', base)).embeds[0].title, /Connected/);
});

test('webhook delivery requires a trusted destination and confirmation, retries on 429 only', async () => {
  for (const bad of ['', 'http://discord.com/foo', webhook + '?redirect=bad',
    webhook.replace('discord.com', 'discord.com.example.org'), webhook + '/github']) {
    await assert.rejects(deliver(bad, {}, noLookup), /MEME_DUEL_DISCORD_WEBHOOK/);
  }
  const body = await notification('workflow_dispatch', base);
  let attempts = 0;
  const waits = [];
  await deliver(webhook, body, async (url, options) => {
    attempts++;
    assert.equal(url, webhook + '?wait=true');
    assert.equal(options.redirect, 'error');
    assert.equal(options.method, 'POST');
    assert.deepEqual(JSON.parse(options.body), body);
    return attempts === 1
      ? new Response('', { status: 429, headers: { 'Retry-After': '1.5' } })
      : new Response('{}');
  }, async ms => waits.push(ms));
  assert.deepEqual(waits, [1500]);
  assert.equal(attempts, 2);
});

test('Discord errors never repeat an ambiguous delivery or disclose the webhook', async () => {
  let attempts = 0;
  await assert.rejects(deliver(webhook, {}, async () => {
    attempts++;
    throw new Error('leaked ' + webhook);
  }), { message: 'Discord delivery could not be confirmed.' });
  await assert.rejects(deliver(webhook, {}, async () => {
    attempts++;
    return new Response(webhook, { status: 503 });
  }), { message: 'Discord delivery HTTP 503' });
  assert.equal(attempts, 2);
});
