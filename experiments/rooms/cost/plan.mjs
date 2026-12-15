// No network, room runtime or npm dependencies in the offline cost sheet.
import {readFileSync} from 'node:fs'

const read = path => readFileSync(new URL(path, import.meta.url))
const icon = name => 'data:image/svg+xml;base64,' + read('../../../arena/brand/' + name + '.svg').toString('base64')
export function plan() {
    return read('Phong-ban.html').toString('utf8')
        .replace('{{BRAND}}', icon('meme-duel'))
        .replaceAll('{{MARK}}', icon('mark'))
}
