# Lõi phòng đấu bạn bè

`meme-duel-room` dùng chung luật và dữ liệu với `meme-duel-core`. Mỗi lệnh chạy đồng bộ. Worker giữ bản ghi riêng của từng phòng, xác định ghế từ phiên kết nối và xử lý tuần tự các lệnh trong cùng phòng.

## Giao diện nội bộ

| Lệnh | Trường bắt buộc |
|---|---|
| `start` | `home` và `away` là mã bộ mẫu. `seed` là chuỗi đúng 16 chữ số thập lục phân. `first` là 0 hoặc 1. |
| `sync` | `tape` là chuỗi bản ghi mới nhất do lõi trả về. |
| `play` | `tape`, `seat`, `rev` và `index`. Chỉ số nước đi bắt đầu từ 0 trong `state.actions` của ghế đang có quyền đi. |

Lệnh nào cũng cần trường `op` tương ứng. Lõi từ chối trường thừa. Khi thành công, kết quả gồm `tape`, `packets` và `over`. Mỗi phần tử của `packets` có `state`, `hint`, `source` và `via`. Hai ghế luôn giữ thứ tự 0 và 1, kể cả khi ghế 1 đi trước. Quyền đáp trả theo `state.actor`, có thể khác bên đang giữ lượt `state.active`.

**Chỉ gửi `packets[seat]` cho người chơi ở ghế đó.** Bản ghi chứa cả hai bộ bài và hạt xáo bài. Worker lưu nguyên chuỗi `tape` sau khi lệnh thành công. Đọc lại rồi ghi JSON bên trong chuỗi bằng JavaScript có thể làm tròn số 64 bit. Lõi chỉ dùng bộ nhớ đệm khi chuỗi khớp từng byte. Một bản ghi cũ hợp lệ vẫn có thể dựng lại thế trận cũ, vì vậy Worker luôn lấy bản ghi từ kho riêng của phòng.

Khi có lỗi, kết quả chỉ chứa `error`. Các mã gồm `request` (sai dạng), `deck` (sai bộ mẫu), `tape` (bản ghi không hợp lệ), `over` (đã kết thúc), `turn` (sai ghế), `rev` (thế trận đã đổi) và `index` (nước đi ngoài danh sách). Giới hạn mỗi yêu cầu là 1 MiB, mỗi bản ghi là 768 KiB và 3.000 nước đi.

## Gọi WebAssembly

1. Mã hóa JSON thành UTF-8. Truyền số byte vào `room_input`. Con trỏ 0 báo kích thước không hợp lệ.
2. Lấy `memory.buffer` mới nhất, ghi đúng số byte từ vị trí vừa nhận. Dữ liệu không cần byte kết thúc.
3. Gọi `room_run()` một lần. Kết quả là con trỏ đến JSON trả về. Lấy lại `memory.buffer` sau lệnh này vì bộ nhớ có thể đã tăng.
4. Đọc đúng `room_size()` byte và giải mã UTF-8 trước lệnh tiếp theo. Lõi quản lý cả hai vùng nhớ. Mỗi instance xử lý một yêu cầu tại một thời điểm.

## Kiểm tra tại thư mục gốc

Khi bộ công cụ Rust đã có đích `wasm32-unknown-unknown`, chạy hai lệnh sau.

```sh
cargo test --locked -p meme-duel-room
cargo build --locked --release --target wasm32-unknown-unknown -p meme-duel-room
```

Tệp tạo ra là `wasm32-unknown-unknown/release/meme_duel_room.wasm` trong thư mục đích của Cargo. Mô-đun xuất `memory`, `room_input`, `room_run`, `room_size` và chạy trực tiếp bằng WebAssembly.
