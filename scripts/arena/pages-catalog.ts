import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { normalizePath, type Plugin } from 'vite';

// Các ký hiệu nguồn, liên kết ảnh ứng viên và lời nhắn cho người chọn ảnh
// nằm cạnh tên meme trong cùng một ô. Bản soạn thảo vẫn giữ chúng.
function caption(text: string): string {
  return text
    .replace(/(\[(?:KĐ|[A-Z]?\d+)\])\.\s+(?:\*|Vẽ |Lá (?:chỉ |cười )|Giữ câu |Không dùng |Câu "[^"]+" đã là ).*$/u, '$1')
    .replace(/\s*(?:·\s*(?:cần pin|ảnh:)|\*\*Ảnh:\*\*|\.\s*(?:Chỉ lấy |Lá này nhắc tên)|Cụm "[^"]+" đã khoá cho ).*$/iu, '')
    .replace(/\s*\*(?:\([^*]*\)|(?:Chỉ |Lá |Không |Cần xác minh)[^*]+)\*/giu, '')
    .replace(/\s*\((?:chỉ lấy |chỉ bản gốc |không dùng |lá không nhắc |vẽ lại|khái niệm chung, không dùng ảnh)[^)]*\)/giu, '')
    .replace(/\s*\((?:trước là |N\d+ "[^"]+" đã có|đã có [A-Z]+\d+)[^)]*\)/gu, '')
    .replace(/(?:; chỉ dùng [^)]*|, không tìm được pin)\)/giu, ')')
    .replace(/\s*\[(?:KĐ|[A-Z]?\d+|expansion-[^\]]+|V\d+ – [^\]]+)\]/gu, '')
    .replace(/(?:\s*:\s*)?<?https?:\/\/\S+(?:\s*\(\d[^)]*\))?/gu, '')
    .replace(/\s+/gu, ' ').trim()
    .replace(/^·\s*|[\s·:]+$|^[.—]+$/gu, '');
}

// Một số chú thích sửa bài nằm giữa hai câu luật. Chỉ bỏ đúng ngoặc ghi
// số đợt đối soát. Giữ cả điều kiện ở sau ngoặc và câu “Không vô hiệu”.
function playerText(text: string): string {
  return text
    .replace(/ \*?\(Không vô hiệu, để khỏi trùng [A-Z0-9-]+, cặp dedup \d+\.\)\*?/gu, ' (Không vô hiệu.)')
    .replace(/ \*?\((?:(?:Sửa theo|Theo) dedup[- ][^()]*|Đã bỏ hiệu ứng khoá để khỏi trùng [^()]*|Vá hai bẫy đang yếu\.)\)\*?/gu, '')
    .replace('(TG-02) nhưng không dùng câu đó.', '(TG-02).');
}

// Trận đấu và worker đọc cùng bản mô tả từ JSON. Các trường luật giữ nguyên.
export function publicDefinitions<T extends { text?: string }>(cards: T[]): T[] {
  return cards.map(card => typeof card.text === 'string' ? { ...card, text: playerText(card.text) } : card);
}

const cardFields = ['#', 'Tên', 'Hệ', 'Nối', 'Loại', 'Chỉ số', 'Hiệu ứng', 'Meme gốc'];
const scoreFields = ['Mã', 'Lá', 'Đánh giá'];

// Các trang dùng chung bộ đọc Markdown. Giữ ranh giới bảng và ngữ cảnh hệ để cả
// Kho lẫn Quay thẻ tính ra cùng ID, cùng độ hiếm với tài liệu đầy đủ.
export function catalogTables(md: string): string {
  const output: string[] = [];
  let columns: { index: number; key: string }[] = [];
  const lines = md.split(/\r?\n/);
  for (const [i, line] of lines.entries()) {
    if (!line.startsWith('|')) {
      if (columns.length) output.push('');
      columns = [];
      if (line.startsWith('## ')) {
        // Tiêu đề phụ cũng kết thúc hệ trước. Chỉ tên hệ, tag và kiểu triệu hồi được dùng.
        if (/^## (?:\d+\. )?(?:Mini-)?(?:Hệ|Bộ|Trung lập) /iu.test(line))
          output.push(line.replace(/\s*\*\(bản làm lại [^*]+\)\*| — thêm lá từ pin đã thấy|: dùng tên gốc, thêm \d+ lá/gu, ''));
        else if (/liên kết/iu.test(line)) output.push('## Liên kết');
        else output.push('## ' + (line.match(/`[a-z0-9-]+`/u)?.[0] ?? ''));
      } else if (/^\*\*(?:Lối chơi|Cơ chế|Thuộc tính):\*\*/u.test(line)) {
        output.push(line);
        if (line.trimEnd().endsWith(':**')) output.push(lines[i + 1] ?? '');
      }
      continue;
    }
    const values = line.split('|').slice(1, -1).map(x => x.trim());
    const header = values[0] === '#' || values[0] === 'Mã';
    if (header) {
      const fields = values[0] === '#' ? cardFields : scoreFields;
      columns = values.map((value, index) => ({ index, key: value.replace(/\s*\(.*\)$/u, '') }))
        .filter(c => fields.includes(c.key));
      const required = values[0] === '#' ? ['Tên', 'Loại', 'Chỉ số', 'Hiệu ứng'] : scoreFields;
      if (!required.every(key => values.includes(key))) columns = [];
    }
    if (!columns.length) continue;
    const cells = columns.map(({ index, key }) => {
      const value = values[index] ?? '';
      if (!header && key === 'Meme gốc') return caption(value);
      if (!header && key === 'Hiệu ứng') return playerText(value);
      if (!header && key === 'Lá') return value.replace(/\s*\*\(trước:[^)]*\)\*/gu, '');
      return value;
    });
    output.push('|' + cells.join('|') + '|');
  }
  return output.join('\n');
}

// Lọc từ lúc nạp ?raw để ghi chú riêng không nằm trong gói JS.
export function publishedCatalog(root: string): Plugin {
  const docs = normalizePath(join(root, 'docs')) + '/';
  return {
    name: 'publish-catalog-tables',
    apply: 'build',
    enforce: 'pre',
    load(id) {
      if (!id.startsWith(docs)) return;
      const [file, query] = id.split('?');
      const name = file.slice(docs.length);
      if (/^balance\/(?:effects-v1|effects-expansion\/[^/]+)\.json$/u.test(name)) {
        this.addWatchFile(file);
        return JSON.stringify(publicDefinitions(JSON.parse(readFileSync(file, 'utf8'))));
      }
      if (!new URLSearchParams(query).has('raw')) return;
      if (!/^(?:card-list-v1|cards\/expansion-[^/]+|balance\/scores-(?:v1|expansion))\.md$/u.test(name)) return;
      this.addWatchFile(file);
      return 'export default ' + JSON.stringify(catalogTables(readFileSync(file, 'utf8'))) + ';';
    },
  };
}
