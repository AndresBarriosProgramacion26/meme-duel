// Inline module. Never persist selected photos, local paths, metadata or account data.
const $ = id => document.getElementById(id);
const slots = catalog.rows.filter(r => r.category !== 'reserved');
const rowsByNo = new Map(catalog.rows.map(r => [r.no, r]));
const hints = fileHints(catalog.rows);
const rowsByCode = new Map(catalog.rows.map(r => [r.code, r.no]));
const cmp = new Intl.Collator('vi', {numeric: true, sensitivity: 'base'});
const items = [];
let film = null;
const filmHelp = $('film-label').textContent;
const downloadUrls = new Set();
const itemCap = 400;
let filter = 'all', busy = false, singleNo = '', serial = 0, generation = 0;
const slot = no => items.find(it => it.no === no);
const reserved = it => rowsByNo.get(it.no)?.category === 'reserved';
const needsReview = it => it && (it.warnings.length || reserved(it));
const waiting = () => items.filter(it => !it.no);
const used = () => (film?.blob.size ?? 0) + items.reduce((sum, it) => sum + (it.blob?.size ?? 0), 0);

// The bytes are frozen on selection. Remember just the local IDs, numbers and
// notes from the last ZIP so an edit followed by an undo needs no warning.
let lastExport = '';
function selectionKey() {
    const photos = items.filter(it => it.blob).map(it => [it.id, it.no, it.credit]);
    return photos.length || film ? JSON.stringify([photos, film?.id, film?.impactMs]) : '';
}

function warnBeforeLeaving(event) {
    event.preventDefault();
    event.returnValue = true;
}

function watchChanges(editingCredit = false) {
    const current = selectionKey();
    if (!current) lastExport = '';
    if (editingCredit || current !== lastExport) window.addEventListener('beforeunload', warnBeforeLeaving);
    else window.removeEventListener('beforeunload', warnBeforeLeaving);
}

// Round free space down so the estimate never promises room for an extra byte.
function remainingSpace(bytes) {
    if (bytes <= 0) return 'Đã đầy gói';
    const tenths = Math.floor(bytes * 10 / MIB);
    return (tenths ? 'Còn ' + (tenths / 10).toLocaleString('vi') : 'Còn dưới 0,1') + ' MiB';
}
const duplicate = it => it.blob && items.find(other => other !== it && other.no && other.identity === it.identity);

// CRC32 is an integrity check, not proof of identity. Never block a different
// image simply because it happens to have the same length and checksum.
async function identity(bytes, crc, fallback) {
    for (const it of items) {
        if (!it.blob || it.crc !== crc || it.blob.size !== bytes.length) continue;
        const prior = new Uint8Array(await it.blob.arrayBuffer());
        if (prior.every((byte, i) => byte === bytes[i])) return it.identity;
    }
    return fallback;
}
const normalize = s => s.normalize('NFD').toLowerCase().replace(/[\u0300-\u036f]/g, '').replaceAll('đ', 'd');
const summary = it => it.dimensions + ' · ' + (it.blob.size < MIB ?
    Math.ceil(it.blob.size / 1024) + ' KiB' : (it.blob.size / MIB).toFixed(1) + ' MiB');

function node(tagName, className, text) {
    const el = document.createElement(tagName);
    if (className) el.className = className;
    if (text != null) el.textContent = text;
    return el;
}

function button(text, label, fn, classes = '') {
    const b = node('button', classes, text);
    b.type = 'button';
    b.setAttribute('aria-label', label);
    b.onclick = () => { if (!busy) fn(); };
    b.disabled = busy;
    return b;
}

function image(src, alt) {
    const img = node('img');
    img.loading = 'lazy';
    img.alt = alt;
    img.src = src;
    return img;
}

function announce(text, issue = false) {
    $('notice').classList.toggle('alert', issue);
    $('notice').textContent = text;
}

function modal(title, content, action, yes, back = 'Quay lại') {
    $('modal-title').textContent = title;
    $('content').replaceChildren(content);
    $('cancel').textContent = action ? back : 'Đóng';
    $('confirm').hidden = !action;
    $('confirm').disabled = false;
    $('confirm').textContent = yes || '';
    $('confirm').onclick = () => {
        if (action && action() !== false) $('dialog').close();
    };
    $('dialog').showModal();
    $('content').parentElement.scrollTop = 0;
}

$('close').onclick = $('cancel').onclick = () => $('dialog').close();
$('dialog').onclose = () => {
    $('content').replaceChildren();
    $('confirm').onclick = null;
    watchChanges();
};
$('guide').onclick = () => modal('Cách đặt số và gửi ảnh', $('help').content.cloneNode(true));

function thumb(src, title, text) {
    const open = button('', 'Xem lớn ' + title, () => {
        const box = node('div');
        box.append(image(src, title), node('p', '', text));
        modal(title, box);
    }, 'thumb');
    open.append(image(src, ''));
    return open;
}

function clearFilter() {
    filter = 'all';
    $('search').value = '';
}

function go(id, selector) {
    if ($('dialog').open) {
        $('dialog').addEventListener('close', () => go(id, selector), {once: true});
        return;
    }
    const el = $(id);
    if (!el) return;
    const focus = selector && el.querySelector(selector);
    (focus || el).focus({preventScroll: true});
    el.scrollIntoView({block: 'start'});
}

// Rebuilding a queue removes its focused button. Continue near that file,
// without moving focus onto a destructive action or resetting to the top.
function neighbour(it) {
    if (it.no) return;
    const pending = waiting();
    const index = pending.indexOf(it);
    return pending[index + 1] || pending[index - 1];
}

function refresh(no, next) {
    clearFilter();
    render();
    if (next && !next.no) go('pending-' + next.id, '.assign');
    else if (waiting().length) go('pending-title');
    else if (no) go('row-' + no);
}

function dispose(it) {
    if (it.url) URL.revokeObjectURL(it.url);
    it.blob = it.url = null;
    delete it.credit;
}

function remove(it) {
    const no = it.no;
    const index = items.indexOf(it);
    if (index < 0) return;
    const next = neighbour(it);
    items.splice(index, 1);
    dispose(it);
    announce('Đã bỏ ảnh khỏi danh sách. Tệp trên máy vẫn nguyên vẹn.');
    refresh(no || catalog.rows[0].no, next);
}

function clearAll() {
    generation++;
    items.forEach(dispose);
    items.length = 0;
    film = null;
    $('video').value = '';
    for (const url of downloadUrls) URL.revokeObjectURL(url);
    downloadUrls.clear();
    for (const id of ['files', 'folders', 'single']) $(id).value = '';
    busy = false;
    clearFilter();
    announce('');
    render();
}

$('clear').onclick = () => modal('Bỏ tất cả tệp đã chọn?',
    node('p', '', 'Danh sách sẽ về trạng thái ban đầu. Các tệp trên máy vẫn nguyên vẹn.'),
    () => { clearAll(); go('pick'); }, 'Bỏ tất cả');

function choices(it) {
    const menu = node('select');
    menu.setAttribute('aria-label', 'Chọn số cho ' + it.name);
    menu.append(new Option('Chọn số lá…', ''));
    for (const row of catalog.rows) {
        if (it.no === row.no || row.category === 'reserved') continue;
        const status = slot(row.no) ? ' (đã có ảnh)' : '';
        const option = new Option(row.no + ' · ' + row.code + ' · ' + row.title + status, row.no);
        if (row.no === it.hint) menu.add(option, 1);
        else menu.add(option);
    }
    menu.disabled = busy;
    return menu;
}

function assign(it, no) {
    const old = slot(no);
    const next = old || neighbour(it);
    if (old && old !== it) {
        // A replaced photo always stays visible and blocks the ZIP until
        // explicitly reassigned or removed by the person preparing it.
        old.no = '';
        old.reason = 'Bạn vừa thay ảnh ở số ' + no + '. Chọn số khác hoặc bỏ ảnh này.';
        old.unnamed = false;
    }
    it.no = no;
    it.unnamed = false;
    delete it.hint;
    announce('Đã chọn ảnh cho số ' + no + ' · ' + rowsByNo.get(no).title + '.');
    refresh(no, next);
}

// Build one native select only inside the dialog. Hundreds of copies of
// the catalog can otherwise block the browser on every queue redraw.
function moveButton(it, pending = false) {
    const open = button(pending ? 'Chọn số' : 'Đổi số',
        pending ? 'Chọn số cho ' + it.name : 'Đổi số ảnh ' + it.no,
        () => move(it, open), pending ? 'assign' : 'link');
    open.setAttribute('aria-haspopup', 'dialog');
    if (pending) open.setAttribute('aria-describedby', 'reason-' + it.id);
    return open;
}

function move(it, opener) {
    const select = choices(it);
    const box = node('div', 'number-picker');
    const info = node('div');
    info.setAttribute('role', 'status');
    info.setAttribute('aria-atomic', 'true');
    const update = () => {
        const row = rowsByNo.get(select.value);
        const old = slot(select.value);
        $('confirm').disabled = !row;
        const details = [];
        if (row) {
            details.push(node('strong', '', row.no + ' · ' + row.code + ' · ' + row.title), node('p', '', row.need));
            if (old) {
                details.push(node('p', 'warning', 'Số này đã có ảnh. Ảnh cũ sẽ chuyển sang danh sách cần bạn chọn lại.'));
            }
        }
        info.replaceChildren(...details);
    };
    select.onchange = update;
    box.append(image(it.url, it.name), node('b', '', it.name), select, info);
    // Some browsers do not give a clicked button focus. Remember it for
    // the native dialog's Escape / cancel focus restoration.
    opener.focus({preventScroll: true});
    modal('Chọn số cho ảnh', box, () => {
        if (!select.value) return false;
        assign(it, select.value);
    }, 'Dùng ảnh này');
    update();
    select.focus();
}

function creditDialog(it) {
    const row = rowsByNo.get(it.no);
    const box = node('div', 'credit-form');
    const head = node('div', 'credit-photo');
    head.append(image(it.url, ''), node('strong', '', row.code + ' · ' + row.title));
    const source = node('input'), stamp = node('input');
    function field(el, id, name, example, value) {
        el.type = 'text';
        el.autocomplete = 'off';
        el.spellcheck = false;
        el.id = id;
        el.placeholder = example;
        el.value = value;
        const label = node('label', '', name);
        label.htmlFor = id;
        box.append(label, el);
    }
    box.append(head);
    field(source, 'credit-source', 'Nguồn ảnh hoặc tên tác giả', 'Tên kênh, bài đăng hoặc liên kết công khai', it.credit?.source || '');
    field(stamp, 'credit-stamp', 'Mốc trong video gốc', '05:01 hoặc 01:05:01,250', printMark(it.credit?.atMs));
    const message = node('p', 'credit-help',
        'Có thể bỏ trống. Nguồn và mốc đi theo chính tệp ảnh khi đổi số. Xóa cả hai ô rồi bấm Lưu để bỏ ghi chú. Chỉ ghi thông tin bạn muốn gửi.');
    message.id = 'credit-help';
    const error = node('p', 'warning');
    error.setAttribute('role', 'alert');
    error.id = 'credit-error';
    for (const el of [source, stamp]) {
        el.setAttribute('aria-describedby', 'credit-help credit-error');
        el.oninput = () => {
            error.textContent = '';
            const changed = source.value.trim() !== (it.credit?.source || '') ||
                stamp.value.trim() !== printMark(it.credit?.atMs);
            watchChanges(changed);
        };
    }
    box.append(message, error);
    const no = it.no;
    modal('Nguồn ảnh ' + no, box, () => {
        try { it.credit = readCredit(source.value, stamp.value); }
        catch (cause) {
            error.textContent = cause.message;
            (cause.message.startsWith('Dùng phút') || cause.message.startsWith('Mốc cuối') ? stamp : source).focus();
            return false;
        }
        render();
        announce((it.credit ? 'Đã lưu nguồn hoặc mốc của ảnh ' : 'Đã bỏ ghi chú ở ảnh ') + no + '.');
        go('row-' + no, '.credit');
    }, 'Lưu');
    source.focus({preventScroll: true});
}

function filebox(it, pending) {
    const box = node('div', 'filebox');
    const detail = node('div', 'fileinfo');
    if (it.url) box.append(thumb(it.url, it.name, summary(it)));
    detail.append(node('b', 'name', it.name));
    if (it.blob) detail.append(node('p', '', summary(it)));
    const warnings = [...(it.warnings || [])];
    if (reserved(it)) warnings.push('Số giữ chỗ từ đợt trước, chỉ lưu riêng.');
    if (warnings.length) detail.append(node('p', 'warning', warnings.join(' · ')));
    if (it.credit) {
        const name = Array.from(it.credit.source || '');
        const hint = [name.slice(0, 54).join('') + (name.length > 54 ? '…' : ''), printMark(it.credit.atMs)].filter(Boolean);
        detail.append(node('p', 'credit-hint', hint.join(' · ')));
    }
    if (pending) {
        const match = duplicate(it);
        const reason = match ? 'Trùng nội dung với ảnh số ' + match.no + '. Chỉ giữ một bản.' : it.reason;
        const notice = node('p', 'reason', reason || 'Chọn số để tiếp tục.');
        notice.id = 'reason-' + it.id;
        detail.append(notice);
    } else {
        detail.append(
            button(it.credit ? 'Sửa nguồn' : 'Ghi nguồn', (it.credit ? 'Sửa' : 'Ghi') + ' nguồn ảnh số ' + it.no, () => creditDialog(it), 'link credit'),
            moveButton(it),
            button('Bỏ ảnh', 'Bỏ ảnh số ' + it.no, () => remove(it), 'link muted')
        );
    }
    box.append(detail);
    return box;
}

function problem(it) {
    const li = node('li', 'item');
    li.dataset.item = it.id;
    li.id = 'pending-' + it.id;
    li.tabIndex = -1;
    li.append(filebox(it, true));
    li.append(it.blob && !duplicate(it) ? moveButton(it, true) : node('span'));
    li.append(button('Bỏ', 'Bỏ ' + it.name, () => remove(it), 'muted'));
    return li;
}

function originDialog(row) {
    const {meme, note, status, sources} = row.origin;
    const info = node('div', 'origin');
    info.append(node('strong', '', status), node('h3', '', meme || row.title), node('p', '', note));
    const hint = node('div', 'origin-hint');
    hint.append(node('strong', '', 'Ảnh cần cho số ' + row.no), node('p', '', row.need));
    info.append(hint);
    if (sources.length) {
        info.append(node('p', '', 'Bấm để mở trang tham khảo trong thẻ mới. Kiểm tra quyền dùng ảnh trước khi gửi.'));
        const links = node('div', 'origin-links');
        for (const [i, href] of sources.entries()) {
            const url = new URL(href);
            if (url.protocol !== 'https:') continue;
            const anchor = node('a', '', String(i + 1).padStart(2, '0') + '   ' + url.hostname.replace(/^www\./, ''));
            anchor.target = '_blank';
            anchor.rel = 'noreferrer noopener';
            anchor.href = url.href;
            links.append(anchor);
        }
        info.append(links);
    }
    modal(row.no + ' · ' + row.code + ' · ' + row.title, info);
}

function line(row, it) {
    const li = node('li', 'item');
    li.dataset.no = row.no;
    li.id = 'row-' + row.no;
    li.tabIndex = -1;
    const desc = node('div', 'desc');
    if (row.sample) desc.append(thumb(row.sample, 'Ảnh hiện tại · ' + row.title, row.need));
    const copy = node('div');
    copy.append(node('span', 'code', row.code));
    if (row.category === 'reserved') copy.append(node('span', 'category', 'Giữ chỗ · Bỏ qua'));
    if (row.category === 'missing') copy.append(node('span', 'category priority', 'Chờ ảnh · Ưu tiên'));
    if (row.category === 'replacement') copy.append(node('span', 'category', 'Thay ảnh · Tùy chọn'));
    copy.append(node('h3', '', row.title), node('p', '', row.need));
    if (row.origin) copy.append(button('Gốc meme', 'Gốc meme số ' + row.no + ' · ' + row.title, () => originDialog(row), 'link origin-open'));
    desc.append(copy);
    li.append(node('span', 'no', row.no), desc);
    if (it) {
        li.classList.add('filled');
        if (needsReview(it)) li.classList.add('issue');
        li.append(filebox(it, false));
    } else if (row.category === 'reserved') {
        li.append(node('span', 'category', 'Không cần nộp'));
    } else {
        const choose = button('+ Chọn ảnh', 'Chọn ảnh số ' + row.no + ' · ' + row.title, () => {
            singleNo = row.no;
            $('single').click();
        }, 'chooser');
        li.append(choose);
    }
    return li;
}

function renderList() {
    const query = normalize($('search').value.trim());
    const exact = rowsByCode.get(query.toUpperCase());
    const children = [];
    for (const row of catalog.rows) {
        const it = slot(row.no);
        if ((filter === 'warn' && !needsReview(it)) || (filter === 'empty' && it) || (filter === 'ready' && !it)) continue;
        if (filter === 'empty' && row.category === 'reserved') continue;
        if (/^#?\d+$/.test(query)) {
            if (Number(query.replace('#', '')) !== Number(row.no)) continue;
        } else if (exact) {
            if (row.no !== exact) continue;
        } else if (query && !normalize([row.no, row.code, row.title, row.origin?.meme].join(' ')).includes(query)) continue;
        children.push(line(row, it));
    }
    $('rows').replaceChildren(...children);
    $('empty').hidden = children.length > 0;
    $('results').textContent = children.length + ' lá trong danh sách.';
    for (const b of $('filters').children) b.setAttribute('aria-pressed', String(filter === b.dataset.mode));
}

function render() {
    watchChanges();
    const pending = waiting();
    const ready = items.length - pending.length;
    const cautions = items.filter(it => it.no && needsReview(it)).length;
    const full = used();
    for (const id of ['pick', 'folder', 'clear', 'suggest']) $(id).disabled = busy;
    $('save').disabled = busy || !(ready || film) || pending.length > 0 || full > TOTAL_LIMIT;
    $('add-film').disabled = $('remove-film').disabled = busy;
    $('add-film').hidden = !!film;
    $('remove-film').hidden = $('show-timing').hidden = !film;
    if (!film) timing.close();
    $('show-timing').disabled = busy;
    $('film-label').textContent = film ? film.name + ' · ' + (film.blob.size / MIB).toFixed(1) +
        ' MiB · Sẽ gửi nguyên tệp dưới tên X1.mp4. Kiểm tra thông tin cá nhân trước khi gửi.' +
        (film.impactMs ? ' Cú đánh tại ' + timing.time(film.impactMs) + '.' : '') : filmHelp;
    const active = items.filter(it => it.no && !reserved(it)).length;
    $('total').textContent = 'Đã chọn ' + active + ' / ' + slots.length;
    $('meter').value = active;
    const capacity = $('capacity');
    capacity.hidden = !full && !pending.length;
    capacity.textContent = remainingSpace(TOTAL_LIMIT - full);
    capacity.dataset.freeBytes = String(TOTAL_LIMIT - full);
    capacity.title = 'Đang dùng ' + full.toLocaleString('vi') + ' byte trong tổng số 256 MiB, gồm cả các tệp đang chờ.';
    $('size').textContent = !ready && !film ? 'Có một ảnh là gửi được.' :
        cautions ? cautions + ' ảnh cần xem lại' : film ? 'Có clip X1' : 'Giữ nguyên ảnh gốc';
    $('size').hidden = !!pending.length;
    $('fix').hidden = !pending.length;
    $('fix').textContent = pending.length + ' tệp cần xử lý ↑';
    $('clear').hidden = !items.length && !film;
    $('pending').hidden = !pending.length;
    $('pending-title').textContent = 'Cần bạn chọn lại · ' + pending.length;
    $('suggest').hidden = !pending.some(it => it.unnamed && !duplicate(it)) || !catalog.rows.some(r => r.category !== 'reserved' && !slot(r.no));
    $('queue').replaceChildren(...pending.map(problem));
    renderList();
}

$('search').oninput = renderList;
for (const b of $('filters').children) b.onclick = () => { filter = b.dataset.mode; renderList(); };
$('reset').onclick = () => { clearFilter(); renderList(); };
$('fix').onclick = () => go('pending-title');
$('back').onclick = () => { $('pick').focus({preventScroll: true}); window.scrollTo(0, 0); };

$('suggest').onclick = () => {
    const open = slots.filter(r => !slot(r.no));
    const picked = waiting().filter(it => it.unnamed && !duplicate(it)).sort((a, b) => cmp.compare(a.name, b.name) || a.id - b.id);
    const seen = new Set();
    const unique = picked.filter(it => {
        if (seen.has(it.identity)) return false;
        seen.add(it.identity);
        return true;
    });
    if (!open.length || !unique.length) return;
    const info = node('div');
    const title = node('label', 'scope-label', 'Xếp theo danh sách nào?');
    const scope = node('select');
    title.htmlFor = scope.id = 'suggest-scope';
    for (const [key, label] of [['missing', 'Chỉ số ưu tiên'], ['all', 'Tất cả số, gồm cả thay ảnh'], ['replacement', 'Chỉ số thay ảnh']]) {
        const n = open.filter(r => key === 'all' || r.category === key).length;
        if (n) scope.add(new Option(label + ' · ' + n + ' chỗ trống', key));
    }
    const explain = node('p', 'scope-hint');
    explain.setAttribute('role', 'status');
    const list = node('ul', 'proposals');
    info.append(title, scope, explain, node('p', '', 'Xếp theo tên tệp từ nhỏ đến lớn, bỏ qua số giữ chỗ và số đã có ảnh. Nếu thiếu số ở giữa, quay lại rồi tự chọn số.'), list);
    let pairs;
    function preview() {
        const available = open.filter(r => scope.value === 'all' || scope.value === r.category);
        pairs = unique.slice(0, available.length).map((it, index) => [it, available[index]]);
        const extra = picked.length - pairs.length;
        explain.textContent = 'Hãy kiểm tra ' + pairs.length + ' cặp trước khi xếp.' + (extra ? ' Còn ' + extra + ' tệp cần xử lý riêng.' : '');
        $('confirm').textContent = 'Xếp ' + pairs.length + ' ảnh';
        $('confirm').disabled = !pairs.length;
        list.replaceChildren();
        for (const [it, row] of pairs) {
            const line = node('li'), label = node('div');
            line.dataset.no = row.no;
            const category = row.category === 'missing' ? 'Ưu tiên' : 'Thay ảnh';
            label.append(node('b', '', it.name), node('strong', '', row.no + ' · ' + row.code + ' · ' + row.title), node('span', '', category + ' · ' + row.need));
            line.append(image(it.url, it.name), label);
            list.append(line);
        }
    }
    modal('Kiểm tra thứ tự theo tên', info, () => {
        if (!pairs.length) return false;
        for (const [it, row] of pairs) { it.no = row.no; it.unnamed = false; }
        announce('Đã xếp ' + pairs.length + ' ảnh theo thứ tự bạn vừa kiểm tra.');
        refresh(pairs[0][1].no);
    }, 'Xếp ảnh');
    scope.onchange = preview;
    preview();
    scope.focus({preventScroll:true});
};

function broken(name, reason) {
    return {id: ++serial, name, no: '', reason};
}

// A local file picker reserves the slot explicitly. Dropping a whole
// directory only accepts the reserved name, never an unrelated video.
async function readFilm({file, path}, explicit) {
    if (film) return broken(file.name, 'Đã có một clip X1. Bỏ clip cũ nếu muốn đổi.');
    const leading = file.name.match(/^(\d+)(?:[._\s-]|$)/u);
    if (explicit && leading && rowsByNo.has(String(Number(leading[1])).padStart(2, '0')))
        return broken(file.name, 'Mỗi số chỉ nhận một ảnh tĩnh. Chỉ đính kèm MP4 của vũ công đeo khăn đỏ. Nếu đúng clip đó, đặt tên X1.mp4.');
    if (!explicit && (!/^x1\.mp4$/i.test(file.name) || path.split('/').slice(0, -1).some(v => /^\d+$/.test(v))))
        return broken(file.name, 'Số ảnh chỉ nhận ảnh tĩnh. MP4 dành riêng cho vũ công đeo khăn đỏ. Đặt X1.mp4 ngoài các thư mục có số.');
    if (!/\.mp4$/i.test(file.name) || file.size < 24 || file.size > 64 * MIB)
        return broken(file.name, 'Cần một MP4 gốc tối đa 64 MiB.');
    if (used() + file.size > TOTAL_LIMIT) return broken(file.name, 'Tổng ảnh và clip vượt 256 MiB.');
    const bytes = new Uint8Array(await file.arrayBuffer());
    if (bytes.length !== file.size || !movieContainer(bytes))
        return broken(file.name, 'MP4 không đúng định dạng hoặc chưa tải đủ. Hãy kiểm tra tệp gốc.');
    return {id: ++serial, name: file.name, blob: new Blob([bytes], {type: 'video/mp4'}), crc: crc32(bytes)};
}

async function readImage({file, path}, target) {
    const item = broken(file.name, '');
    if (!file.size) return broken(file.name, 'Tệp trống. Hãy chọn lại ảnh gốc.');
    if (file.size > FILE_LIMIT) return broken(file.name, 'Quá 20 MiB. Chọn lại một tệp nhỏ hơn cho số này.');
    if (used() + file.size > TOTAL_LIMIT)
        return broken(file.name, 'Gói vượt 256 MiB. Bỏ bớt ảnh tùy chọn rồi chọn lại tệp này.');
    const suffix = file.name.split('.').pop().toLowerCase();
    if (!file.name.includes('.') || !['jpeg', 'jpg', 'png', 'webp'].includes(suffix))
        return broken(file.name, 'Chỉ nhận ảnh tĩnh JPG, PNG hoặc WebP.');
    const ext = suffix === 'jpeg' ? 'jpg' : suffix;
    try {
        // Freeze the bytes here. Replacing the file on disk while the page is
        // open must not change what gets exported after review.
        const bytes = new Uint8Array(await file.arrayBuffer());
        if (bytes.length !== file.size) throw Error();
        const details = inspect(bytes, ext, crc32);
        const blob = new Blob([bytes], {type: 'image/' + (ext === 'jpg' ? 'jpeg' : ext)});
        item.url = URL.createObjectURL(blob);
        const img = new Image();
        img.src = item.url;
        await img.decode();
        const w = img.naturalWidth, h = img.naturalHeight;
        if (!w || !h) throw Error();
        const crc = crc32(bytes);
        item.identity = await identity(bytes, crc, item.id);
        Object.assign(item, details, {blob, crc, ext, dimensions: w + ' × ' + h + ' px'});
    } catch (err) {
        dispose(item);
        const message = err.constructor === Error && err.message && err.message.length < 120 ?
            err.message : 'Không đọc được ảnh. Hãy kiểm tra tệp và phần mở rộng.';
        return broken(file.name, message);
    }
    const match = position(path, rowsByNo, hints);
    const no = target || match.no;
    if (target && !match.unnamed && target !== match.no && (match.conflict || target !== match.hint)) {
        item.reason = match.reason || 'Tên ảnh chưa khớp với số ' + target + '. Chọn lại số sau khi đối chiếu.';
        item.hint = match.hint;
    } else if (!no) {
        Object.assign(item, match);
    } else if (slot(no)) {
        item.reason = 'Số ' + no + ' đã có ảnh. Chọn lại số này để thay ảnh hoặc chọn số khác.';
    } else if (duplicate(item)) {
        item.reason = 'Chọn lại số cho bản ảnh bạn muốn giữ.';
    } else {
        item.no = no;
    }
    return item;
}

function pickedFiles(list) {
    return Array.from(list, file => ({file, path: file.webkitRelativePath || file.name}));
}

async function droppedFiles(transfer) {
    // The drag data store is only readable synchronously in the drop event.
    // Take all handles before awaiting any subdirectory or image.
    const handles = Array.from(transfer.items || []).filter(i => i.kind === 'file')
        .map(i => {
            let handle;
            // File-system handles work on file:// pages where the older
            // WebKit directory reader can throw EncodingError.
            try { handle = i.getAsFileSystemHandle?.().catch(() => null); } catch { /* older browser */ }
            return {handle, entry: i.webkitGetAsEntry?.(), file: i.getAsFile()};
        });
    if (!handles.length) return pickedFiles(transfer.files);
    const collected = [];
    let visited = 0;
    async function walk(entry, parent, depth) {
        if (++visited > itemCap * 3 || depth > 32 || collected.length >= itemCap) throw Error();
        const path = parent + entry.name;
        if (entry.kind === 'directory') {
            for await (const child of entry.values()) await walk(child, path + '/', depth + 1);
        } else if (entry.kind === 'file') {
            collected.push({file: await entry.getFile(), path});
        } else if (entry.isDirectory) {
            const reader = entry.createReader();
            while (true) {
                const batch = await new Promise((resolve, reject) => reader.readEntries(resolve, reject));
                if (!batch.length) break;
                for (const child of batch) await walk(child, path + '/', depth + 1);
            }
        } else if (entry.isFile) {
            const file = await new Promise((resolve, reject) => entry.file(resolve, reject));
            collected.push({file, path});
        } else throw Error();
    }
    for (const {handle, entry, file} of handles) {
        const item = await handle;
        if (item?.kind === 'directory') await walk(item, '', 0);
        else if (entry?.isDirectory) await walk(entry, '', 0);
        else if (file) collected.push({file, path: file.name});
        else if (item || entry) await walk(item || entry, '', 0);
        else throw Error();
    }
    return collected;
}

async function add(gather, target = '') {
    if (busy || $('dialog').open) {
        announce('Chưa thêm đợt mới. Hãy thử lại sau khi kiểm tra xong các ảnh hiện tại.', true);
        return;
    }
    const epoch = generation;
    busy = true;
    render();
    announce('Đang đọc các ảnh trên máy…');
    const previousFilm = film;
    const before = items.length;
    let ignored = 0;
    try {
        const files = await gather();
        if (generation !== epoch) return;
        if (items.length + files.length > itemCap) {
            items.push(broken('Chưa nhận loạt ảnh mới', 'Quá nhiều tệp. Hãy chọn ít hơn 400 tệp mỗi lần.'));
        } else {
            for (const [index, entry] of files.entries()) {
                const appleMeta = entry.file.name.startsWith('._') && entry.path.split('/').includes('__MACOSX');
                if (appleMeta || /^(?:HUONG-DAN\.txt|\.DS_Store|Thumbs\.db|desktop\.ini)$/i.test(entry.file.name)) {
                    ignored++;
                    continue;
                }
                if (hiddenPath(entry.path)) {
                    items.push(broken(entry.file.name, 'Tệp hoặc thư mục ẩn. Hãy bỏ mục này và chọn riêng tệp gốc muốn gửi.'));
                    continue;
                }
                if (index % 4 === 0) announce('Đang kiểm tra ảnh ' + (index + 1) + ' / ' + files.length + '…');
                if (target === 'X1' || (!target && /\.mp4$/i.test(entry.file.name))) {
                    const result = await readFilm(entry, target === 'X1');
                    if (generation !== epoch) return;
                    if (result.blob) film = result;
                    else items.push(result);
                    continue;
                }
                const item = await readImage(entry, target);
                if (generation !== epoch) { dispose(item); return; }
                items.push(item);
            }
        }
    } catch {
        if (generation === epoch) items.push(broken('Không đọc đủ tệp',
            'Hãy chọn lại ảnh trực tiếp. Kiểm tra quyền đọc và số thư mục con.'));
    } finally {
        if (generation === epoch) {
            busy = false;
            const added = items.slice(before).filter(it => it.no).length;
            const pending = waiting().length;
            let message = added ? 'Đã khớp ' + added + ' ảnh mới.' : 'Chưa có ảnh mới nào khớp số.';
            if (!previousFilm && film) message = (added ? message + ' ' : '') + 'Đã thêm clip X1.';
            if (ignored) message += ' Bỏ qua ' + ignored + ' tệp hướng dẫn hoặc tệp hệ thống.';
            if (pending) message += ' Còn ' + pending + ' tệp cần bạn xử lý trước khi tải ZIP.';
            announce(message, !!pending);
            refresh(target === 'X1' ? '' : target);
        }
    }
}

const timing = filmTiming($, render);
$('show-timing').onclick = () => film && timing.toggle(film);
$('add-film').onclick = () => $('video').click();
$('remove-film').onclick = () => {
    film = null;
    render();
    $('add-film').focus();
    announce('Đã bỏ clip khỏi gói gửi.');
};
$('video').onchange = event => {
    const files = pickedFiles(event.target.files);
    event.target.value = '';
    if (files.length) add(() => files, 'X1');
};
$('pick').onclick = () => $('files').click();
$('folder').onclick = () => $('folders').click();
$('folder').hidden = !('webkitdirectory' in $('folders'));
for (const id of ['files', 'folders', 'single']) {
    $(id).onchange = event => {
        const files = pickedFiles(event.target.files);
        event.target.value = '';
        if (files.length) add(() => files, id === 'single' ? singleNo : '');
    };
}

let dragDepth = 0;
document.addEventListener('dragenter', e => {
    e.preventDefault();
    if (e.dataTransfer.types.includes('Files') && !busy && !$('dialog').open) {
        dragDepth++;
        document.body.classList.add('drag');
    }
});
document.addEventListener('dragover', e => {
    e.preventDefault();
    e.dataTransfer.dropEffect = busy || $('dialog').open ? 'none' : 'copy';
});
function endDrag() {
    dragDepth = 0;
    document.body.classList.remove('drag');
}
document.addEventListener('dragleave', () => { if (--dragDepth <= 0) endDrag(); });
document.addEventListener('dragend', endDrag);
document.addEventListener('drop', e => {
    e.preventDefault();
    endDrag();
    add(() => droppedFiles(e.dataTransfer));
});

$('save').onclick = () => {
    if (busy || (!items.length && !film) || waiting().length || used() > TOTAL_LIMIT) return;
    const entries = [], rows = [];
    for (const {no, code} of catalog.rows) {
        const it = slot(no);
        if (!it) continue;
        const file = no + '.' + it.ext;
        entries.push({name: file, data: it.blob, crc: it.crc});
        rows.push({
            no, code, file, bytes: it.blob.size, width: it.width, height: it.height,
            crc32: it.crc.toString(16).padStart(8, '0'), ...(it.credit ? {credit: it.credit} : {})
        });
    }
    if (entries.length !== items.length) {
        announce('Có ảnh chưa được ghép số. Hãy kiểm tra lại trước khi tải.', true);
        return;
    }
    try {
        const {version, batch} = catalog;
        const manifest = {version: rows.some(r => r.credit) ? 2 : version, batch, rows};
        if (film) {
            entries.push({name: 'X1.mp4', data: film.blob, crc: film.crc});
            manifest.film = {file: 'X1.mp4', bytes: film.blob.size, crc32: film.crc.toString(16).padStart(8, '0')};
            if (film.impactMs) manifest.film.impactMs = film.impactMs;
        }
        entries.push({name: 'manifest.json', data: JSON.stringify(manifest, null, 2) + '\n'});
        const url = URL.createObjectURL(zip(entries));
        downloadUrls.add(url);
        const link = node('a');
        link.href = url;
        link.download = 'Meme-Duel-' + batch + '.zip';
        const release = () => {
            downloadUrls.delete(url);
            URL.revokeObjectURL(url);
        };
        // A browser can report a cancelled click, but not whether the person
        // saved the file in the subsequent OS dialog.
        let request;
        link.onclick = event => { request = event; };
        document.body.append(link);
        try {
            link.click();
            if (!request || request.defaultPrevented) throw Error();
        } catch (error) {
            release();
            throw error;
        } finally { link.remove(); }
        setTimeout(release, 60_000);
        lastExport = selectionKey();
        watchChanges();
        announce('Đã tạo ' + link.download + ' với ' + rows.length + ' ảnh gốc' + (film ? ' và clip X1' : '') + '. Mở mục tải xuống và gửi tệp ZIP cho đội Meme Duel.');
        $('size').textContent = 'Đã tạo ZIP';
    } catch {
        announce('Trình duyệt không tạo được ZIP. Hãy thử lại với ít ảnh hơn hoặc nén trực tiếp các ảnh theo số.', true);
    }
};

window.addEventListener('pagehide', () => {
    if ($('dialog').open) $('dialog').close();
    clearAll();
});
render();
