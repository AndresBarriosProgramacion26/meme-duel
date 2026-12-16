# Vùng phản sáng trên tranh thẻ

Khi chạy game, lớp nhũ chỉ cần các mặt nạ alpha 256 × 256 có sẵn trong [arena/assets/foil](../../../arena/assets/foil). Lệnh `node scripts/arena/foil/pack.mjs` kiểm tra mã lá, ảnh, SHA-256, kích thước và số mặt nạ. Thêm `--unity` để ghi tệp nhị phân vào thư mục dữ liệu dựng game. Bản dựng Windows tự chạy bước này. Không cần tải mô hình để chơi hoặc biên dịch game.

## Thay tranh SR hoặc UR

1. Duyệt nguồn, căn ảnh và cập nhật dấu vân tay theo [quy trình góp ảnh](../../../docs/rust/NHAN-ANH.md). Không thay ảnh trong lúc thử màu nhũ.
2. Nếu thẻ có đường bao trong `SpotlightMask.cs`, bộ tạo dùng đường bao ấy. Với tranh nhiều ô hoặc ảnh chụp màn hình, có thể chỉ định vùng cần nhấn trong [scenes.json](scenes.json) theo toạ độ 640 × 640. Các ảnh còn lại dùng phân đoạn chủ thể chạy cục bộ.
3. So ảnh và mặt nạ ở hai góc trái, phải. Chú ý mắt, tóc, tai, chữ và mép khung. Khi chưa có ảnh hoặc dùng ảnh nhập riêng, game không áp mặt nạ của tranh cũ.
4. Dùng `node scripts/arena/foil/pack.mjs --accept` sau khi duyệt, xem lại thay đổi trong hai tệp JSON và chạy lại lệnh kiểm tra không có cờ. Dựng game rồi chạy `.\scripts\arena\check-player.ps1 -Scenario foils` và `.\scripts\arena\check-player.ps1 -Scenario rarity`. Không đưa mô hình, bộ nhớ đệm hoặc ảnh riêng vào Git.

### Công cụ tùy chọn cho người duyệt

Từ thư mục gốc, đặt biến môi trường `MD_COATING` trỏ tới thư mục công cụ riêng nằm ngoài dự án. Tại đó, cài `onnxruntime-node@1.23.2`, `jpeg-js@0.4.4`, `pngjs@7.0.0` và lưu [BiRefNet Lite bản ONNX](https://huggingface.co/clevr-tools/birefnet-lite-web/blob/f01535dcce4c28a8688ee631ca15719b779b3f86/birefnet_lite_768_fp16w.onnx) theo đúng tên gốc. `bake.cjs` kiểm SHA-256 trước khi chạy. Sau khi dựng bản in JPEG, chạy `node scripts/arena/foil/bake.cjs`. Các đề xuất mới nằm tại `MD_COATING/subjects`. Công cụ không sửa ảnh nguồn và không gửi ảnh ra ngoài.

[Thiết kế bốn độ hiếm](../../../docs/rust/REFRAME-SOI-BAI.md) · [Hướng dẫn đóng góp](../../../CONTRIBUTING.md)
