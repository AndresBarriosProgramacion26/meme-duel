# Meme Duel · design prototype

Prototype tĩnh (HTML/CSS/TS, dữ liệu giả, **chưa nối engine**) cho khung lá bài và 4 màn hình.

## Chạy

Từ gốc repo (không cần `npm install`, npx tự tải Vite):

```
npx vite
```

Mở `http://localhost:5173/design/`. Khi repo đã có `package.json` với Vite thì `npm run dev` rồi mở `/design/` cũng được.

| Trang | Nội dung |
|---|---|
| `design/index.html` | Trang cộng đồng Việt / Anh, bản Windows và các lối vào bản web |
| `design/samples.html` | Mục lục + bảng mẫu ~30 lá thật từ `docs/card-list-v1.md` (cỡ lg, md) + mọi trạng thái cỡ sm |
| `design/duel.html` | Trận đấu, bố cục tham khảo Master Duel: sân nghiêng phối cảnh toàn màn hình, tay bài xoè ở dưới, chi tiết lá bên trái khi rê/chọn, nút pha tròn bên phải (vòng đồng hồ, bấm để chuyển pha / kết thúc lượt), LP góc dưới trái (mình) và góc trên phải (đối thủ), chain dải ngang phía trên, menu hành động nổi trên lá, banner "Lượt của bạn", nhật ký trong nút ☰, prompt chọn mục tiêu / xâu chuỗi, xem Mộ |
| `design/home.html` | Trang chủ: tạo phòng (mã), vào phòng, bot, luật tóm tắt |
| `design/deck.html` | Xây bộ: lọc hệ / loại / kiểu triệu hồi, đếm Main 40–60 và Extra 0–15, tối đa 3 bản |
| `design/creator.html` | Tạo bài: form theo loại lá, mũi tên Link, Pendulum, hiệu ứng trigger → action, xem trước, thanh độ mạnh **giả** |

## Hướng phong cách

Khung lá vẽ lại bằng CSS theo **bố cục quen thuộc của lá Yu-Gi-Oh**, đúng tỉ lệ lá chuẩn 59 × 86 mm. **Mọi số đo lấy từ [`design/CARD-SPEC.md`](CARD-SPEC.md)** (đo trên ảnh lá thật 813 × 1185 px); `src/ui/card/card.css` dùng đơn vị gốc `--u` = 1 mm, đặt tuyệt đối theo bảng, cạnh hộp làm tròn theo px, chữ neo theo đỉnh chữ hoa / chân chữ (`text-box`). Thứ tự từ trên xuống:
- thanh tên có viền nổi, tên tự ép ngang cho vừa;
- vòng thuộc tính ở góc phải;
- hàng sao căn phải (hạng Xyz căn trái);
- ô ảnh vuông khoảng 76% bề ngang, viền vát;
- số hiệu (hệ · mã) dưới ảnh;
- ô chữ nền giấy, gồm dòng [Tộc / Loại] in đậm, chữ hiệu ứng tự co theo độ dài, vạch kẻ và ATK/DEF (hoặc LINK) căn phải;
- mã lá và chữ "Meme Duel" in nhỏ ở mép dưới.

Màu khung theo quy ước của thể loại: thường vàng, hiệu ứng cam nâu, Fusion tím, Ritual xanh dương, Synchro trắng bạc, Xyz đen sao vàng, Link xanh có mũi tên quanh ảnh, Pendulum nửa trên màu quái / nửa dưới xanh ngọc với Scale hai bên, Phép xanh ngọc, Bẫy hồng tím. Chất liệu gồm gradient, nhiễu nhẹ và viền vát sáng/tối. Phông Noto Serif có trục độ rộng (`wdth`): tên dùng 62,5–80%, chữ hiệu ứng dùng 90%.

**Ranh giới bản quyền:** chỉ lấy bố cục và quy ước màu. Không nhúng ảnh khung, texture, logo hay biểu tượng thuộc tính gốc của Konami, không ghi chữ "Yu-Gi-Oh!"/"KONAMI". Thuộc tính ghi bằng chữ Việt ("Sáng", "Lửa"…) trong vòng tự vẽ.

Giao diện ngoài lá dùng bảng màu **xanh đêm + vàng kim**: nền xanh navy/xanh rêu đậm, viền và nút chính vàng kim ánh kim loại, bên mình xanh ngọc, đối thủ đỏ cam. Tiêu đề lớn là chữ trắng viền đen kiểu caption meme, đổ bóng vàng.

**Môi trường sân** (tham khảo cách Master Duel dựng sân, nhưng đơn giản và theo chủ đề meme): mặt sân lát đá xanh đêm, viền dát vàng ba lớp, vạch giữa sân vàng, huy hiệu ":)" ở giữa, bệ tròn ở 4 góc (xanh ngọc phía mình, đỏ cam phía đối thủ). Thay cho tượng và đồ trang trí quanh sân là các bong bóng chat meme ("Ai hỏi?", "Thì?", "Toang rồi"…) trôi mờ hai bên (`mountAmbience()` trong `design/shared.ts`, tắt chuyển động khi người dùng chọn giảm chuyển động).

## Component lá: `src/ui/card/`

```ts
import { renderCard } from '../src/ui/card';
const el = renderCard(card, { size: 'sm', position: 'def', atk: 2300, materials: 2 });
```

- `renderCard(card: CardView, opts?: RenderOpts): HTMLElement` — hàm thuần, không giữ state. Dữ liệu đổi thì gọi lại và thay phần tử. Phần tử có `data-id` = id lá; trang gọi tự gắn click/hover (mockup Trận đấu thêm `data-loc` như `me:mmz:0`).
- Tự import `card.css`.
- **`CardView`** (`types.ts`) dùng đúng tên trường của `CardDef` trong spec mục 7 / kế hoạch engine Task 2 (`kind`, `subtype`, `monsterType`, `tuner`, `pendulum`, `attribute`, `race`, `level`, `atk`, `def`, `tags`, `image`, `flavor`) cộng thêm các trường engine chưa có:
  - `rank`, `linkRating`, `linkArrows` (`'tl'|'t'|'tr'|'l'|'r'|'bl'|'b'|'br'`), `pendulumScale`, `pendulumText` — sẽ có ở kế hoạch 3–4.
  - `text`: chữ hiệu ứng để hiển thị. Engine chỉ có `effects` dạng dữ liệu, nên cần một hàm sinh chữ từ `effects` hoặc thêm trường `text` vào dữ liệu lá. Trống thì hiện `flavor` in nghiêng.
  - `attribute` nhận `light|dark|fire|water|earth|wind|divine`.
  - **Nối dữ liệu engine:** dùng `fromCardDef(def, { text, pendulumText, flavor })`. Hàm này đổi mũi tên Link dạng dài (`bottomLeft`) sang dạng ngắn (`bl`), và báo lỗi nếu gặp mũi tên lạ. Thuộc tính dạng slug tiếng Việt (`anh-sang`, `bong-toi`, `lua`, `nuoc`, `dat`, `gio`, `than`) được `labels.ts` nhận trực tiếp. Chữ hiệu ứng: `fromCardDef(def, describeCard(def, nameOf))`.
- **Chế độ hiển thị** (theo Master Duel): `renderCard(view, { mode: 'field' | 'hand' | 'detail' })`. field = ô trên sân (ảnh vuông + dải ATK/DEF chữ to, thuộc tính và sao ở góc ảnh), hand = bản thu nhỏ đúng tỉ lệ của lá lớn (vẽ ở 300 px rồi scale), detail = lá lớn; chữ hiệu ứng đọc ở ô văn bản ngoài lá của trang. Chi tiết: `CARD-SPEC.md`.
- **`RenderOpts`** = trạng thái trên sân từ góc nhìn đã lọc của engine: `size` (`sm` trên sân, `md` tay bài / kho, `lg` xem chi tiết), `faceDown`, `position` (`'def'` = xoay ngang), `atk`/`def` hiện tại (khác gốc thì tô xanh/đỏ), `materials` (nguyên liệu Xyz), `counters`, `selected`, `targetable` (nhấp nháy xanh, dùng cho prompt chọn mục tiêu), `negated` (dấu "VÔ HIỆU").
- `labels.ts`: nhãn tiếng Việt cho thuộc tính, kiểu quái, loại phép/bẫy, hệ (`TAGS`), cùng `frameOf`, `kindLabel`, `isExtraDeck`.
- Tự co chữ: xem `fitCards()` bên dưới. Hàng sao giữ đúng ⌀ 3,77 mm kể cả 12 sao. Mép dưới lá in mã (id) và "Meme Duel" (ẩn ở cỡ sm/md).
- Lá đối thủ trên sân được xoay 180° bằng CSS của trang (`.half--opp .mc`), không phải việc của component.

### Tự co chữ: `fitCards()`

`renderCard()` hẹn một lần đo ở khung hình kế tiếp. Lúc đó lá đã được gắn vào trang, và việc đo gom cho mọi lá: đọc hết rồi mới ghi.
- **Tên / dòng [Tộc / Loại] quá dài:** luôn một dòng; ép ngang (`scaleX`) tới `MIN_SCALE_X` = 0,55, chưa vừa mới giảm cỡ chữ. Không cắt ở md/lg; cỡ sm hết mức ép thì cắt "…" (tên đủ ở `title` và ở lá phóng to).
- **Chữ hiệu ứng / Pendulum tràn ô** (cỡ md, lg): nhảy theo bậc cố định `EFF_STEPS` = 1,83 → 1,66 → 1,50 → 1,38 → 1,28 mm (cách dòng = cỡ × 1,07) tới khi dòng cuối nằm trong ô. Bậc khởi đầu đoán theo số ký tự.
- Hết bậc mà vẫn tràn: bậc chặt (dòng sát 1,0 → 0,95, chữ hẹp 75 → 62,5 %), rồi giảm tiếp cỡ chữ. Không bao giờ để chữ bị che; `data-fit` ghi lại bậc đã dùng.
- Đo tràn bằng đáy dòng chữ cuối (`textOverflows()`), không dùng `scrollHeight` vì `text-box` cắt phần trên dòng đầu.
- **Kiểm toàn kho:** `design/text-audit.html` vẽ mọi lá trong docs/ ở cỡ lg và sinh `design/text-overflow-report.md` (lần chạy 2026-12-01: 1340 lá, 0 chữ bị che, 0 hiệu ứng dưới cỡ tối thiểu, 32 tên phải giảm cỡ).
- Phông tải xong sẽ đo lại tự động.
- Nếu lá hiện ra sau (mở dialog, đổi cỡ) thì gọi `fitCards(root)`.

Đo trên toàn kho 1286 lá: không lá nào tràn tên hay mất chữ. Có 25 lá tên dài 60–75 ký tự (có tên kèm nguyên câu tiếng Trung) vẫn phải ép dưới 60%; nên rút gọn những tên đó trong dữ liệu.

### Ảnh hiển thị trên web

Kho, trang mở gói và bản chơi dùng [bộ tra theo ID](../src/cards/published-art.ts). Lá chờ ảnh giữ ô trống. Những ảnh cần che bình luận hoặc cắt viền chỉ dùng khung đã duyệt từ Windows trong `public/cards/frames`. Đối chiếu bằng `node scripts/arena/web-frames.mjs`. Thư mục `_candidates` dành cho người duyệt nguồn. [Cách cập nhật ảnh](../docs/rust/NGUON-MEME.md).

Trang `design/frames.html` (**Khung lá**): mỗi loại khung một lá thật có ảnh, ở 3 cỡ, kèm lá tên dài nhất / chữ dài nhất / chưa có ảnh. Dùng để soát mỗi khi sửa khung.

Trang `design/card-qa.html` (**Đo khung lá**): kiểm tra máy theo `CARD-SPEC.md`, 10 loại khung × 3 cỡ × zoom 100/125/150 %, lệch > 0,5 px là hỏng (`window.__cardQa`). Thêm `?ref=<mã lá thật>&kind=effect|spell|xyz|pendulum` để chồng lá lên ảnh lá thật (mờ 50 %) và đặt cạnh nhau. Bật "Hiện lưới số đo" để vẽ các hộp trong bảng lên lá.

## Token

### Kích thước lá (đặt trên phần tử cha bất kỳ)

| Biến | Mặc định | Dùng cho |
|---|---|---|
| `--card-sm` | 64px | lá trên sân (Trận đấu đặt `clamp(42px, min(3.9vw, 6vh), 70px)`) |
| `--card-md` | 120px | tay bài, kho bài, Mộ |
| `--card-lg` | 300px | xem chi tiết, xem trước khi tạo bài |

Tỉ lệ lá 59:86. Bên trong lá mọi số đo tính theo `em` với `font-size = --w / 21`, nên chỉ cần đổi bề rộng. Ô sân trong Trận đấu là hình vuông `--slot = --card-sm × 86/59 + 8px` để lá xoay ngang vẫn vừa.

### Màu khung (`card.css`, `--frame` → `--frame2` gradient)

| Loại | Màu | Loại | Màu |
|---|---|---|---|
| Quái thường | `#d9b65e` | Synchro | `#f1f1f1` |
| Hiệu ứng | `#cf6f2e` | Xyz | `#3a3a40` (tên chữ trắng) |
| Dung hợp | `#9563b4` | Link | `#2d63ad` |
| Nghi lễ | `#5d86cc` | Phép | `#1f9a86` (ô chữ `#c6e8df`) |
| Pendulum | nửa trên màu quái, nửa dưới `#1f9a86` | Bẫy | `#b4508c` (ô chữ `#efcfe1`) |

Ô chữ quái `--box: #f3e4c3`. Sao: đĩa cam `#e0501c` + ★ vàng; hạng Xyz: đĩa đen, xếp trái. Scale Pendulum: trái xanh, phải đỏ.

### Giao diện (`design/base.css`)

| Token | Giá trị | Dùng cho |
|---|---|---|
| `--bg` / `--bg-2` | `#0b1a24` / `#102631` | nền |
| `--panel` | `rgba(16,38,49,.92)` | panel, hộp thoại |
| `--gold` / `--gold-hi` / `--gold-lo` | `#d9b25f` / `#f6dc94` / `#8a6a2a` | viền, nút chính (`--frame-gold` là gradient 3 màu này), chữ nhấn |
| `--me` | `#4fd6d0` | phe mình (ô sân, LP, chain) |
| `--opp` | `#ff6a4d` | phe đối thủ |
| `--text` / `--muted` | `#eef3f1` / `#8fa9ad` | chữ |
| `--line` | `rgba(217,178,95,.28)` | viền mảnh |

Mặt sau lá cũng theo bảng này (xanh đêm, chữ "MEME DUEL" vàng kim).

### Phông

Google Fonts, đều có bộ chữ tiếng Việt: **Noto Serif** (chữ trên lá, `--font-card`), **Be Vietnam Pro** (giao diện, `--font-body`), **Anton** (tiêu đề, mặt sau lá, chữ trong ô ảnh tạm, `--font-meme`). Trang dùng component phải tự nạp ba phông này (xem thẻ `<link>` trong các file HTML ở `design/`).

## UX đã có (giữ khi làm bản thật)

- **Trận đấu:**
  - Lá dùng được ngay sáng viền xanh ngọc (`.is-playable`).
  - Menu nổi chỉ hiện thao tác hợp lệ: quái Nghi lễ không có "Triệu hồi"; 5–6 sao ghi "(tế 1)", từ 7 sao ghi "(tế 2)". Lượt đối thủ chỉ còn kích hoạt được lá úp.
  - Bảng chi tiết có khối chữ to dễ đọc dưới lá, trễ 160 ms khi rời để không nhấp nháy.
  - Toast báo kết quả mỗi thao tác; lá vừa đặt có hiệu ứng xuất hiện.
  - Bấm vào lá không phải mục tiêu khi đang chọn mục tiêu thì được nhắc.
- **Bàn phím** (Trận đấu):
  - Mọi lá và chồng bài đều Tab tới được; Enter/Space mở menu và focus sẵn nút đầu.
  - Esc đóng lớp trên cùng (menu → menu pha → nhật ký → chọn mục tiêu).
  - Lá trên tay đang focus thì nhô lên; màn dùng `overflow: clip` để focus không làm cuộn.
- **Giảm chuyển động:** `prefers-reduced-motion` tắt banner, hiệu ứng đặt lá, bong bóng nền.
- **Trang chủ:** mã phòng tự viết hoa và lọc ký tự lạ, báo lỗi ngay dưới ô (không dùng `alert`), Enter để vào; "Chép mã" báo "Đã chép ✓".
- **Xây bộ:**
  - Rê chuột hoặc Tab tới lá thì hiện xem trước to kèm chữ.
  - Nút −/+ trên từng lá và từng dòng; bàn phím: Enter/+ thêm, Delete/− bớt.
  - Dòng trạng thái báo thiếu/thừa bao nhiêu lá, và lý do khi không thêm được (đủ 3 bản, Extra đủ 15…).
  - "Xoá hết" hỏi lại; khi bộ lọc không ra lá nào có nút "Bỏ lọc".
- **Tạo bài:**
  - Bấm Lưu thì kiểm tra tên, mũi tên Link, nguyên liệu Extra Deck, ATK bội số 50, và focus vào trường lỗi.
  - Ghi chú độ mạnh tô màu theo mức.
  - Nút mũi tên Link có nhãn đọc ("Mũi tên trên trái"…).
- **Màn 390px:** cả bốn trang không cuộn ngang.

## Kiểm thử

- **`design/qa.html`:** vẽ toàn bộ 165 lá trong `docs/balance/effects-v1.json` ở cả 3 cỡ. Chữ hiệu ứng sinh bằng `describeCard()` (`src/cards/describe.ts`), nên luôn khớp `effects`. Câu đùa của quái thường vẫn lấy từ `docs/card-list-v1.md` (`design/data/card-text.ts`), vì `CardDef` chưa có trường `flavor`. Trang tự đo các lỗi sau:
  - thuộc tính không nhận ra;
  - số sao/hạng sai, số mũi tên Link sáng sai;
  - hàng sao tràn;
  - tên bị cắt;
  - dòng loại Phép/Bẫy trống;
  - khung sai tỉ lệ;
  - chữ hiệu ứng tràn ô (cảnh báo);
  - thiếu chữ (cảnh báo).

  Kết quả máy đọc được ở `window.__qa = { total, fail, warn, cases }`. Lần chạy 2026-12-01 (sau khi dựng lại khung theo CARD-SPEC): 166/166 sạch.
- **`design/card-qa.html`:** đo khung theo bảng số (xem trên). Lần chạy 2026-12-01: 2 934 phép đo, 0 lệch > 0,5 px.
- **Typecheck phần design** (`tsconfig` gốc chỉ bao `src/` và `tests/`):

  ```
  npx tsc --ignoreConfig --noEmit --strict --target es2022 --module esnext --moduleResolution bundler --resolveJsonModule --lib es2022,dom,dom.iterable --skipLibCheck design/*.ts design/data/*.ts src/ui/card/*.ts
  ```
- **Soát trang** (thủ công, bằng script trong trình duyệt): ở 1440 / 768 / 390 px, cả 6 trang không cuộn ngang, không có nút/ô nhập thiếu tên đọc được, không trùng id. Vẽ lại màn Trận đấu khi bấm lá mất trung vị ~2 ms (~870 nút DOM).

## Nối vào engine (cho kế hoạch UI)

- **Trận đấu** (`design/duel.ts`): object `state` giả có hình dạng gần với góc nhìn đã lọc mà engine trả về (mỗi bên: `lp`, `mmz[5]`, `st[5]`, `field`, `gy`, `banished`, `deck` (số lá), `extra`, `hand`; chung: `emz[2]` có `owner`, `chain`). Khi nối:
  - thay `state` bằng view của engine, gọi lại `render()` mỗi khi nhận state mới;
  - `actionsFor(loc)` nên lấy từ `legalActions(state, player)` lọc theo lá đang chọn, thay vì tự liệt kê;
  - `askTarget()` / `askYesNo()` mở theo `state.prompt`, kết quả gửi bằng action `respond`;
  - hoạt ảnh: `duel.ts` đã gọi `src/ui/fx` (phiên fx làm) qua một hàng đợi: thao tác đổi state → `render()` → `flushFx()` diễn lần lượt. Trong lúc diễn, sân bị `inert` và `render()` được hoãn tới khi xong. Đang dùng: `playDuelStartFx`, `playTurnFx`, `playPhaseFx`, `playSummonFx` (thường / tế), `playActivateFx` + `playChainFx`, `playChainResolveFx` (giải chain sau khi đóng prompt xâu chuỗi), `playAttackFx`. Khi nối engine: mỗi event của engine → một job fx;
  - đồng hồ: 120 giây mỗi lượt, 15 giây mỗi lần phản hồi chain (spec mục 10).
- **Xây bộ**: giới hạn đang hard-code (`MAX_COPIES`, Main 40–60, Extra 15); bản thật đọc `limit` của từng lá và lưu localStorage.
- **Tạo bài**: công thức "độ mạnh" là số bịa; bản thật dùng `src/cards/budget.ts` (spec mục 9). Danh sách trigger/action trong form là tập con, cần đồng bộ với `GameEventType` / `ActionType` của schema.

## Màn hẹp

Mới chỉ đảm bảo không vỡ (thử ở 390px: không cuộn ngang cả trang, sân tự cuộn bên trong). Bố cục dọc cho điện thoại làm ở kế hoạch 9.
