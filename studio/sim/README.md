# Thử một lá bằng luật Rust

Studio so sánh **một mã mẫu trước và sau khi sửa**. Chọn bộ có sẵn rồi thay từng bản của mã đó theo tỉ lệ 1:1 trong bản sao bộ thử. Ví dụ, MM-01 thay hai lá trong Mèo Meme hoặc một lá trong Triều Đình. Đối thủ vẫn dùng bài gốc kể cả khi hai bên chọn cùng bộ.

Trong [lõi Rust](../../arena/core/src/studio.rs), tính năng `studio` chỉ hoạt động khi được chọn lúc biên dịch. Bản in thử tồn tại trong một phiên riêng, mang mã và ID của lá mẫu, được gán cho các quân của bộ thử trước khi xào. Lõi đọc 933 mã. Bốn mã lưu trữ vẫn xem được trong Studio và đã rút khỏi các bộ thử. Không ghi băng đấu thử, sửa bộ người chơi, lưu lá mới vào game hay chạy mã do người dùng nhập. Ý tưởng vượt ngoài hiệu ứng sẵn có chỉ nên lưu dưới dạng đề xuất.

## Dựng và kiểm tra

Chạy ở thư mục gốc với Rust có đích `wasm32-unknown-unknown` và Node.js. Dùng thư mục công cụ trên ổ dữ liệu. Nếu đã đặt các biến môi trường cho toolchain di động, giữ nguyên chúng.

```powershell
$tools = Join-Path (Get-Location) 'target\studio-tools'
$env:CARGO_HOME = Join-Path $tools 'cargo'
$env:CARGO_TARGET_DIR = Join-Path $tools 'sim-target'
$env:TEMP = Join-Path $tools 'sim-tmp'
$env:TMP = $env:TEMP
New-Item -ItemType Directory -Path $env:TEMP -Force | Out-Null
cargo test --locked --manifest-path studio/sim/Cargo.toml
node studio/sim/build.mjs --offline
node studio/sim/tests/wasm.mjs --all
```

[build.mjs](build.mjs) xuất `buildEngine({output, offline, env})` và trả đường dẫn tuyệt đối. Đích mặc định là `arena/out/studio/engine.wasm`. Có thể bỏ `--offline` khi cần tải thư viện vào bộ đệm lần đầu. Bản dựng kiểm tra WASM không cần hàm nhập và thử đọc MM-01 trước khi thay tệp. Từ nguồn Rust hoặc dữ liệu mới, dựng lại WASM rồi nhúng lại vào HTML.

- Kiểm thử Rust đối chiếu 933 bản in, danh sách bộ, giới hạn, lỗi nhập và cách biệt hai ghế. [Hai băng mẫu](tests/recipes.rs) chạy lại chuỗi đáp trả và lượt gọi Đồng bộ.
- [Kiểm thử Node](tests/wasm.mjs) kiểm tra ABI thật, lỗi UTF-8, hai phiên độc lập, đổi phân loại, bốn mức máy và một Worker riêng. Bỏ `--all` nếu chỉ cần kiểm tra nhanh.
- Với `--all`, mỗi mã sửa được chạy một lần giữ nguyên mẫu đấu với chính bộ đó và một lần thay thử rồi đấu đối thủ luân phiên theo danh sách. Mỗi lần có hai thứ tự đi trước, cả trước và sau. Tổng cộng **7.312 ván** cho 914 mã. Ma trận chọn đủ 89 hiệu ứng, 22 nhánh, 14 tổ hợp loại và phân loại. Việc máy có thật sự kích hoạt lá còn phụ thuộc đường đi của từng ván.

## Nhúng vào Worker

[bridge.mjs](bridge.mjs) xuất hàm độc lập `runStudio(moduleOrBytes, request)`. Chỉ truyền WASM do dự án build. Giữ lại `WebAssembly.Module` đã biên dịch để gọi nhiều lần. Mỗi lần gọi tạo instance mới. Ví dụ bên trong Worker nhận lần lượt các yêu cầu từ giao diện, với `bytes` là dữ liệu đã nhúng.

```js
const engine = await WebAssembly.compile(bytes)
self.onmessage = async ({ data }) => {
  const result = await runStudio(engine, data.request)
  self.postMessage({ id: data.id, result })
}
```

Dùng `id` để bỏ phản hồi cũ khi người soạn đổi lá nhanh. Chỉ chèn tên lá, nhật ký và lỗi dưới dạng văn bản thuần. Nếu gọi trực tiếp ABI, lấy địa chỉ bằng `sim_input(n)`, ghi đúng n byte UTF-8, gọi `sim_run()`, đọc `sim_size()` byte từ con trỏ trả về. Lấy lại `memory.buffer` sau lời gọi cấp phát. Con trỏ đầu vào 0 báo kích thước sai hoặc instance đã dùng. Giới hạn là 4.096 byte vào, 65.536 byte ra và 64 MiB bộ nhớ tuyến tính mỗi instance.

### Xem trước

```json
{"op":"preview","code":"MM-01","draft":{"name":"Mèo xin thêm 5 phút","skill":"Focus","route":"Cover","atk":900,"def":1200}}
```

`validate` dùng cùng giao diện với `preview`. Bỏ `draft` để lấy bản gốc. Trường bỏ trống kế thừa lá mẫu. `null` hoặc giá trị sai kiểu là lỗi. Tên mới dài 1–80 ký tự, một dòng và tránh trùng tên lá khác.

| Trường kết quả | Cách dùng |
| --- | --- |
| `ok, issues` | Khi `ok=false`, hiển thị lỗi `{field,message}` cạnh trường tương ứng. Yêu cầu sai cấu trúc hoặc mã lạ có thể chỉ trả hai trường này. |
| `base, card` | Bản gốc và bản in dự kiến gồm thuộc tính, tốc độ, đích, mô tả `text`, công thức `recipe` do Rust tính. |
| `suggested` | 11 trường hợp lệ cho `draft` gồm `name, kind, style, level, atk, def, tuner, scale, skill, route, theme`. Khi có lỗi, chờ người soạn chọn áp dụng gợi ý. |
| `options` | Dùng `kinds, styles, themes` dạng chuỗi và `skills, routes` dạng `{id,label,text}`. Các khoảng số là `[min,max]`, gồm cả hai đầu. `tuner` cho biết có được bật tùy chọn này. |
| `locked, warnings, decks` | Chuỗi `locked` khác rỗng chỉ cho xem. Mảng `warnings` giải thích rủi ro của bản thử. Mỗi phần tử trong `decks` có `id, copies`. |

Đổi `kind` hoặc `style` có thể làm số liệu và hiệu ứng cũ không còn đúng. Ví dụ, chuyển một quái thành bẫy phải đặt cấp, công, thủ, thang về 0 và bỏ Tuner. Chỉ chọn các hiệu ứng và nhánh đã có cùng phân loại trong kho. Quái chính được thử cấp 1–8, thang 0–8 với 0 là không có thang. Công và thủ cho quái từ 0 đến 4.000. Bộ phụ giữ phương thức gọi, cấp hoặc hạng, nguyên liệu và mũi tên. Link giữ thủ 0. Đổi chủ đề vẫn giữ hệ và nhãn gốc.

**19 mã chỉ đọc** gồm X1–X6, nhóm Tiến Hoá PK4/PK5/PK13/PK14/PK16/PK18/PK22, nhóm Nghi lễ TG-11/TG-12/TG-13, cặp Q6/PN25 và TL-03. [Danh sách khóa](src/options.rs) bảo vệ điều kiện thắng, nguyên liệu chỉ định và quy tắc theo mã. Studio không cấp thêm `Archive` hoặc `Rite`.

### So sánh

```json
{"op":"simulate","code":"MM-01","home":"meo","away":"ai-hoi","seed":"0123456789abcdef","pairs":4,"bot":1,"draft":{"name":"Mèo chấm công","skill":"Double","atk":3600,"route":"Chase"}}
```

Bản nháp trên cố ý tăng mạnh công để kiểm đường mô phỏng. Bốn cặp ở dữ liệu hiện tại cho 2/8 ván thắng trước và 3/8 sau. Mẫu nhỏ này không đủ kết luận cân bằng.

- `home` thuộc `decks` của mã mẫu, luôn ở ghế 0. `away` là một trong 35 bộ mẫu. Seed là chuỗi đúng 16 chữ số hệ 16 để giữ đủ 64 bit. Cặp tiếp theo tăng seed thêm 1, quay về 0 sau giá trị lớn nhất.
- `pairs` từ 1–16, mặc định 4. Mỗi seed chạy hai thứ tự đi trước trên bản gốc và bản thử, tổng 4 ván. Cùng seed vẫn có thể khác tay đầu nếu thay loại hoặc cấp làm thay đổi điều kiện đảm bảo quái nhỏ. Cả hai bên dùng `bot` 0 cốt truyện, 1 mặc định, 2 chuyên gia hoặc 3 tập sự.
- `before` và `after` có `games, wins, losses, draws, errors, turns, meanTurns`. `firstWins` và `secondWins` đếm thắng khi bộ thử đi trước và đi sau. `turn1Wins` đếm thắng ngay trong lượt mở màn. `changed` đếm cặp kết quả khác nhau khi so cùng seed và cùng bên đi trước, kể cả hòa.
- `plays` đếm lệnh gọi, đặt thang, lật, kích hoạt hoặc đáp trả của người dùng lá, kể cả khi bị chặn. Tính cả phép hỗ trợ Dung hợp. Việc úp được tính riêng ở `sets`. Đánh, đổi thế, dùng làm nguyên liệu hoặc được lá khác tự gọi không tăng `plays`. `playedGames` là số ván có ít nhất một lệnh như vậy.
- `examples` giữ hai mẫu đối ứng, mỗi thứ tự đi trước một ván. Ưu tiên ván có dùng lá. Mỗi mẫu có `seed, first, winner, turns, moves, plays, sets, log`. Ghế thắng là 0 hoặc 1, hòa là −1. Ván lỗi có giá trị −2. Khi lỗi, bỏ kết quả so sánh. Giới hạn là 3.000 nước mỗi ván và 32.000 nước mỗi yêu cầu.
