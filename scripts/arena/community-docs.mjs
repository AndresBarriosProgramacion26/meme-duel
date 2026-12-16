// Run from the repository root. --write updates only the language switchers.
import assert from 'node:assert/strict'
import { existsSync, readFileSync, writeFileSync } from 'node:fs'
import { posix as path } from 'node:path'

const languages = {
  vi: 'Tiếng Việt', en: 'English', ja: '日本語', ko: '한국어',
  'zh-Hans': '简体中文', 'zh-Hant': '繁體中文', 'es-419': 'Español (Latinoamérica)',
  'pt-BR': 'Português (Brasil)', fr: 'Français', de: 'Deutsch', it: 'Italiano',
}
const file = (code, page) => code === 'vi' ? page + '.md'
  : code === 'en' ? page + '.en.md' : `docs/i18n/${code}/${page}.md`
const write = process.argv.includes('--write')
const read = p => readFileSync(p, 'utf8').replaceAll('\r\n', '\n')
const examples = text => text.match(/```[^\n]*\n[\s\S]*?\n```/g)
const nav = /<!-- languages -->[\s\S]*?<!-- \/languages -->\n\n/g
let links = 0, documents = 0
for (const page of ['README', 'CONTRIBUTING']) {
  const partner = page === 'README' ? 'CONTRIBUTING' : 'README'
  const commands = examples(read(file('en', page)))
  assert.ok(commands?.length)
  for (const [id, name] of Object.entries(languages)) {
    const p = file(id, page)
    const directory = path.dirname(p)
    const relative = dest => path.relative(directory, dest)
    const line = Object.entries(languages).map(([code, title]) =>
      code === id ? '**' + name + '**' : `[${title}](${relative(file(code, page))})`
    ).join(' · ')
    const before = read(p)
    const body = before.replace(nav, '')
    assert.match(body, /^# .+\n\n/, p)
    const expected = body.replace(/^# .+\n\n/, h => h + '<!-- languages -->\n' + line + '\n<!-- /languages -->\n\n')
    if (before !== expected && write) writeFileSync(p, expected)
    else assert.ok(before === expected, p + ' · node scripts/arena/community-docs.mjs --write')
    assert.deepEqual(examples(body), commands, p + ' · command examples')
    assert.ok(body.includes('](' + relative(file(id, partner)) + ')'), p + ' · missing local guide')
    for (const [, url] of expected.matchAll(/\]\(([^)\n]+)\)/g)) {
      const dest = url.split('#')[0]
      if (!dest || /^https?:\/\//.test(dest)) continue
      const local = path.join(directory, decodeURIComponent(dest))
      assert.ok(!local.startsWith('../') && existsSync(local), p + ' → ' + dest)
      links++
    }
    documents++
  }
}
console.log(`${documents} community guides · ${links} local links · matching command examples`)
