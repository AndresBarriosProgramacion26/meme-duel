# Phòng hai người chơi thử trên máy phát triển

Bản Windows dùng [Rust LAN v2](../../arena/lan/README.md). Mục này dành cho thử nghiệm **phòng Internet v1 ở địa chỉ nội bộ 127.0.0.1**. Cả hai cùng gọi [lõi phòng](../../arena/room/src/lib.rs). Hai giao thức có bộ tính năng khác nhau. Xem [so sánh phương án và chi phí](../../docs/rust/CHOI-VOI-BAN.md).

## Dựng và thử

Chuẩn bị Node 22.19 trở lên, Cargo cùng đích Rust `wasm32-unknown-unknown`. Cài công cụ vào ổ phát triển đã chọn. Từ thư mục này chạy lần lượt các lệnh sau.

```sh
npm ci
npm run wasm
npm test
npm run compute
npm run sample -- 3 1
npm run sample -- 3 5
node paired.mjs 1 2 50
node paired.mjs 5 2 50
node paired.mjs 5 2 50 --isolated
node cost/verify.mjs
node cost/probe.mjs
```

- `npm run wasm` dựng lại bảng ID, mô-đun Rust và dấu SHA-256 nhận dạng phiên bản. Dựng lại sau khi sửa luật. `npm run dev` mở máy chủ phát triển cục bộ, Ctrl+C để đóng. Bản thử chặn truy cập ra ngoài và yêu cầu đến từ trình duyệt. Nó không có giao diện cho người chơi. Các phép đo tự mở rồi đóng máy chủ riêng.
- `npm test` kiểm hai ghế và quyền xem, gửi lại nước, hai bên rớt cùng lúc, khôi phục khi khởi động lại, tách phòng và hết hạn.
- `node adapter/verify.mjs "đường-dẫn-Unity/Editor/Data"` dùng Mono trong Unity để đọc và so kết quả trên Windows. Cần `arena/out/guide/library.json` do bản dựng game tạo. Không mở trình biên tập. [Mã thử](adapter/verify.mjs) kiểm cả các góc nhìn sau khi đảo ghế.
- `node cost/verify.mjs` kiểm công thức bằng Node. `node cost/probe.mjs` đo hai ván từ bộ cố định bằng cách gắn bộ đếm vào một bản Worker dùng riêng cho kiểm thử. Sau khi dựng hướng dẫn bằng `node scripts/arena/album.mjs` từ gốc kho, chạy `node experiments/rooms/cost/screen.mjs` để kiểm bảng chi phí ngoại tuyến. Phép kiểm màn hình dùng Playwright trong dự án chính.

## Quy tắc của phòng thử

[Worker](worker.mjs) cấp hai ghế, mỗi ghế có vé riêng. Mã phòng 12 ký tự dẫn đến cùng một Durable Object. Ghế gửi `rev` và chỉ số nước đi. Sau khi kiểm đúng lượt và đúng phiên bản, lõi Rust trả về hai bàn riêng. Phòng chỉ nhận nước khi SQLite ghi được bản cập nhật có điều kiện đúng `rev`. Biên nhận của từng ghế đi cùng bản ghi. Ngắt kết nối giữa lúc đã ghi và lúc nhận câu trả lời vẫn có thể kiểm lại lệnh trước. Đọc [kiểm thử hai người chơi](room.test.mjs) để xem đầy đủ các tình huống.

Không đưa vé, địa chỉ cá nhân hay mảng nước đi kín vào báo cáo. Hai góc nhìn phải khớp phần công khai. Mỗi ghế chỉ nhận những lựa chọn hợp lệ cho nó. Phòng hết hạn hai giờ sau khi tạo. Bản thử dùng 35 bộ mẫu, chưa tích hợp tái đấu, xin thua, bốn bộ đủ ảnh và giao diện Unity của bản LAN.

## Phân biệt ba phép đo

Các số sau lấy tại một máy Windows chạy Node 26.12.1 và Miniflare 5.20261208.1, bản WASM `a3c33da59910`. Có những công việc khác cùng chạy trên máy trong đợt đo ván tự do. Không suy ra độ trễ mạng từ đây.

**Tính luật.** `compute.mjs` chạy riêng mô-đun WASM. Trong 35 ván, 2.422 nước, p95 là 0,249 ms ở lượt chạy một luồng. Phép này không gồm gửi tin, SQLite hay vẽ bàn.

**Hai máy khách Node.** `measure.mjs` đo từ lúc chọn gửi tới lúc cả hai góc nhìn được đọc và kiểm. Các ván có hạt giống ngẫu nhiên. Hai bên chơi liên tục, bỏ thời gian suy nghĩ, nâng giới hạn tin nhắn trong bản đo. Mỗi ván thử nối lại một lần. Xem `build/summary-1.json` và `build/summary-5.json` sau khi chạy lệnh.

| Phòng cùng lúc | Ván | Nước | p50 nước (ms) | p95 | p99 | Lớn nhất | p95 nối lại (ms) | Dữ liệu trung bình mỗi ván, hai bên (byte) |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 105 | 7.404 | 26,28 | 66,69 | 109,93 | 316,40 | 3,39 | 574.058 |
| 5 | 105 | 7.308 | 150,29 | 541,51 | 1.342,76 | 4.735,47 | 495,54 | 564.612 |

Số byte tính thông điệp ở tầng ứng dụng. Kết quả dao động giữa các lần chạy. Khi kiểm lại với bộ khác, giữ lại dấu phiên bản và điều kiện tải cùng báo cáo. Tách riêng 105 ván và 27 băng trong phép kiểm bộ chuyển đổi cho 8.305 trạng thái và 127.949 lựa chọn đã đối chiếu.

**Cùng một chuỗi nước đi.** [paired.mjs](paired.mjs) đặt thử nghiệm riêng trong bộ nhớ của trình chạy với hạt giống 148, Mèo gặp Ai Hỏi, người thứ nhất đi trước. Mã thật vẫn chọn ngẫu nhiên và ghi SQLite. Từng bước gồm hai lượt đọc song song, một lần gửi nước mới và một lượt gửi lặp. Kiểm cả biên nhận, bàn, danh sách nguồn, vật liệu và gợi ý. Cả năm lần dưới đây có cùng dấu kết quả `55538cc47d87` sau 50 nước. Bản Unity đã dừng trong đợt này.

| Phòng | Tiến trình workerd | Bước | p95 đọc cả hai (ms) | p50 ghi | p95 ghi | p95 lệnh lặp |
|---:|---:|---:|---:|---:|---:|---:|
| 1 | 1 | 100 | 1,08 | 25,22 | 39,62 | 0,83 |
| 5 | 5 | 500 | 1,22 | 162,27 | 237,02 | 0,93 |
| 5 | 1 | 500 | 75,00 | 116,94 | 186,74 | 141,35 |
| 5 | 5 | 500 | 1,24 | 214,74 | 256,79 | 0,93 |
| 1 | 1 | 100 | 1,34 | 21,89 | 48,21 | 0,99 |

Năm phòng tách tiến trình phục hồi độ trễ đọc gần mức một phòng. Thời gian xác nhận ghi vẫn cao. Chưa đo riêng hàng chờ của trình chạy, ổ lưu trữ hay chi phí đồng bộ từng giao dịch. **Giữ bước ghi trước khi xác nhận.** Bỏ qua bước ấy sẽ làm thay đổi cam kết đối với một người chơi vừa mất mạng. Chạy `--isolated` để chẩn đoán trên máy phát triển. Không dùng kết quả này để suy ra số tiến trình phải thuê.

Bước kế tiếp là thử từ hai đường mạng thực với cùng bản luật, kiểm số liệu lúc rảnh và lúc bận, sau đó mới tính phạm vi thử công khai. Chưa triển khai ra ngoài hoặc phát sinh phí dịch vụ.
