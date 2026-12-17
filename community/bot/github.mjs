// Trusted default-branch entry point for .github/workflows/community-updates.yml.
// No checkout of PR code, dependency installation, or incoming Discord bot token.
import { readFileSync } from 'node:fs';
import { setTimeout as delay } from 'node:timers/promises';

const repository = 'JameSteven404/meme-duel';
const home = 'https://github.com/' + repository;
const sha = /^[0-9a-f]{40}$/;
const isNumber = value => Number.isSafeInteger(value) && value > 0;
const actions = { opened: 'Mới / Opened', reopened: 'Mở lại / Reopened' };

// Leave unusual titles on GitHub. Avoid auto-links, markup, credentials, IPs,
// mentions, bidi and control characters. Never copy PR/issue bodies or commits.
function safeTitle(title) {
  if (typeof title !== 'string' || title.length > 150) return '';
  const clean = title.trim().normalize('NFC');
  if (!/^[\p{L}\p{M}\p{N} ,!?+()\[\]'’“”"—–-]+$/u.test(clean) ||
      /\S{32}|\]\(|\d{12}|(?:token|secret|password|api key)\b/iu.test(clean)) return '';
  return clean;
}

function message(title, path, color, author, summary) {
  const embed = { title, url: home + path, color };
  const description = safeTitle(summary);
  if (description) embed.description = description;
  if (typeof author === 'string' && /^[a-zA-Z0-9-]{1,39}$/.test(author)) {
    embed.footer = { text: 'GitHub · ' + author };
  }
  return { username: 'Meme Duel · GitHub', allowed_mentions: { parse: [] }, embeds: [embed] };
}

async function github(path) {
  const response = await fetch('https://api.github.com/repos/' + repository + path, {
    headers: { Accept: 'application/vnd.github+json', Authorization: 'Bearer ' + process.env.GH_TOKEN },
    signal: AbortSignal.timeout(10_000), redirect: 'error',
  });
  if (!response.ok) throw new Error('GitHub metadata HTTP ' + response.status);
  return response.json();
}

async function pullRequestSignal(event, lookup) {
  const run = event.workflow_run;
  if (event.action !== 'requested' || run?.event !== 'pull_request' ||
      (run.path ?? event.workflow?.path) !== '.github/workflows/community-pr-events.yml' ||
      !sha.test(run.head_sha) || !isNumber(run.head_repository?.id)) return;
  // Fork runs may omit pull_requests. Only accept this numeric hint, then
  // verify it against the canonical PR, its exact commit and its source repo.
  const hint = /^PR #([1-9]\d{0,9}) (opened|reopened)$/;
  const match = hint.exec(run.display_title) ?? hint.exec(run.name);
  if (!match) return;
  const number = Number(match[1]);
  const pr = await lookup('/pulls/' + number);
  if (pr.number !== number || pr.state !== 'open' || pr.base?.repo?.full_name !== repository ||
      pr.head?.sha !== run.head_sha || pr.head?.repo?.id !== run.head_repository.id) return;
  return message('PR #' + number + ' · ' + actions[match[2]], '/pull/' + number,
    0x2ecc71, pr.user?.login, pr.title);
}

export async function notification(type, event, lookup = github) {
  if (event.repository?.full_name !== repository || event.repository.private !== false) return;
  const actor = event.sender?.login;
  switch (type) {
    case 'issues': {
      const issue = event.issue;
      if (!Object.hasOwn(actions, event.action) || !isNumber(issue?.number) || issue.pull_request) return;
      return message('Issue #' + issue.number + ' · ' + actions[event.action], '/issues/' + issue.number,
        0x3498db, actor, issue.title);
    }
    case 'workflow_run':
      return pullRequestSignal(event, lookup);
    case 'push': {
      const branch = event.repository.default_branch;
      if (event.ref !== 'refs/heads/' + branch || branch !== 'main' || event.deleted ||
          !sha.test(event.after) || /^0+$/.test(event.after)) return;
      // A merged PR is also a push. Use only this trigger for merges, including
      // squash and rebase merges, so the same update cannot be announced twice.
      const prs = await lookup('/commits/' + event.after + '/pulls');
      const merged = prs.find(pr => isNumber(pr.number) && pr.merged_at && pr.merge_commit_sha === event.after &&
        pr.base?.repo?.full_name === repository && pr.base.ref === branch);
      if (merged) {
        return message('PR #' + merged.number + ' · Đã gộp / Merged', '/pull/' + merged.number,
          0xa782ff, merged.user?.login, merged.title);
      }
      return message('Cập nhật / Update · main · ' + event.after.slice(0, 7),
        '/commit/' + event.after, 0x2bbca4, actor);
    }
    case 'release': {
      const release = event.release;
      if (event.action !== 'published' || !release || release.draft) return;
      const version = /^v?\d{1,5}\.\d{1,5}\.\d{1,5}(?:-[a-z0-9-]{1,12}(?:\.\d{1,5})?)?$/i.test(release.tag_name)
        ? release.tag_name : '';
      return message('Bản phát hành / Release' + (version ? ' · ' + version : ''),
        version ? '/releases/tag/' + version : '/releases', 0xffcc33, actor, release.name);
    }
    case 'workflow_dispatch':
      return message('Kết nối thành công / Connected', '/actions/workflows/community-updates.yml',
        0x2bbca4, actor, 'GitHub → Discord');
  }
}

export async function deliver(webhook, body, request = fetch, sleep = delay) {
  if (typeof webhook !== 'string' ||
      !/^https:\/\/discord\.com\/api\/(?:v10\/)?webhooks\/\d{17,20}\/[\w.-]{40,200}$/.test(webhook)) {
    throw new Error('Check MEME_DUEL_DISCORD_WEBHOOK in GitHub Actions secrets.');
  }
  // Wait for Discord acknowledgement. Only a rate limit explicitly confirms
  // non-delivery. Do not retry ambiguous timeouts or echo URLs/error bodies.
  for (let attempt = 0; attempt < 3; attempt++) {
    const response = await request(webhook + '?wait=true', {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body), signal: AbortSignal.timeout(12_000), redirect: 'error',
    }).catch(() => { throw new Error('Discord delivery could not be confirmed.'); });
    if (response.ok) return;
    if (response.status === 429 && attempt < 2) {
      const seconds = Number(response.headers.get('retry-after') || 2);
      if (seconds > 0 && seconds <= 20) {
        await sleep(Math.ceil(seconds * 1000));
        continue;
      }
    }
    throw new Error('Discord delivery HTTP ' + response.status);
  }
}

if (import.meta.main) {
  try {
    const event = JSON.parse(readFileSync(process.env.GITHUB_EVENT_PATH, 'utf8'));
    const payload = await notification(process.env.GITHUB_EVENT_NAME, event);
    if (payload) {
      await deliver(process.env.MEME_DUEL_DISCORD_WEBHOOK, payload);
      console.log('Discord confirmed delivery.');
    } else {
      console.log('No matching public event.');
    }
  } catch (error) {
    // Do not include exception details from fetch or untrusted event data.
    const safe = /^(?:GitHub metadata HTTP \d{3}|Discord delivery HTTP \d{3}|Check MEME_DUEL_DISCORD_WEBHOOK in GitHub Actions secrets\.)$/;
    console.error(safe.test(error.message) ? error.message : 'Could not confirm community notification.');
    process.exitCode = 1;
  }
}
