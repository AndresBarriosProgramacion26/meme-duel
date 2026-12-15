# Bốn bộ đủ ảnh để thử ngay

Trong bản Windows, chọn **4 bộ đủ ảnh** ở trang chủ. Bấm **Bạn** hoặc **Máy**, chọn bộ và mở danh sách nếu muốn xem số bản của từng lá. Có thể chọn lại ở phòng LAN. Bộ tự chỉnh, tiến độ tập chơi và 35 bộ mẫu vẫn được giữ riêng. Nếu cần xem một tấm lớn hơn, mở **Kho bài**, gõ tên meme hoặc mã lá và chọn **Gốc meme**.

| Bộ | Chính + phụ | Nước chơi để thử |
| --- | --- | --- |
| Mèo Meme | 40 + 6 | Khi đã có một mèo cấp 4 ngửa, gọi đặc biệt Mèo Thỉnh Kinh để Đồng bộ thành Mèo To Đùng. |
| Ai Hỏi | 40 + 3 | Gọi Hỏi chấm, kéo một quái Đối đáp khác mã rồi ghép Link 2. |
| Đấu Đồ | 40 + 5 | Đặt DD1 và DD2 ở hai thang. Gọi Pendulum hai quái cấp 4 rồi dùng chúng cho Xyz. |
| Phong Ấn | 40 + 1 | Gọi một mảnh để tìm mảnh kế tiếp. Dùng Press F lấy lại mảnh từ mộ. Cần sáu mã X1–X6 trên tay và ngửa trên sân cộng lại. |

[Danh sách](../../arena/data/curated.json) dùng 96 mã trong kho hiện hành cho 175 vị trí. Mỗi mã phải có hồ sơ nhận diện đã xác nhận và ảnh khớp. Thay tệp ảnh làm mất xác nhận theo SHA-256 cho tới khi người duyệt đối chiếu lại. Kết quả nhận diện chỉ cho biết ảnh có đúng trò đùa hay không. [Quyền sử dụng](NGUON-MEME.md) vẫn cần kiểm tra riêng. Bản chỉ có mã nguồn cần bổ sung tệp cục bộ để xem ảnh.

## Kết quả đấu máy lúc chọn danh sách

Đọc [số liệu theo từng cặp](curated-pairs.csv). Mỗi dòng có dấu `*` gom ba đối thủ. Mỗi mức gồm sáu cặp, mỗi cặp chạy 2.048 hạt giống, đổi cả ghế lẫn bên đi trước. Tổng cộng 147.456 ván, mỗi bộ tham gia 24.576 ván mỗi mức. Tỷ lệ tính theo số thắng chia cho tổng số ván, hòa vẫn tính vào mẫu. Hai phía của cùng một ván đều có một dòng thống kê nên không cộng các dòng với nhau.

| Bộ | Chiến thuật | Cao thủ | Tập sự |
| --- | ---: | ---: | ---: |
| Mèo Meme | 49,75% | 49,61% | 46,27% |
| Ai Hỏi | 49,53% | 55,11% | 30,97% |
| Đấu Đồ | 48,05% | 49,80% | 41,23% |
| Phong Ấn | 52,61% | 45,49% | 81,48% |

Trong 12.930 trận thắng ở mức Chiến thuật của Phong Ấn, 12.900 kết thúc do đủ sáu mảnh. Ở mức Cao thủ, đi trước thắng 53,17%, đi sau 37,80%. Máy Tập sự để đối phương đủ bộ quá thường xuyên. Cần tách chiến lược của máy khỏi sức mạnh của từng lá trước khi tăng khả năng tìm mảnh. Người chơi thật có thể chủ động phá thế khác máy. Kết quả này chỉ mô tả bốn danh sách và các cách chơi trên.

Chạy từ thư mục gốc bằng PowerShell 7.4 trở lên, ghi ra tệp riêng để so với kết quả lưu. Có thể giảm số luồng cuối xuống 1. Thêm hai số mức độ (`1` Chiến thuật, `2` Cao thủ, `3` Tập sự) để tách một cặp mức cụ thể.

```powershell
cargo run --locked --release -p meme-duel-core --example curated_pairs -- 83215513 2048 2 > check-pairs.csv
git diff --no-index --ignore-space-at-eol docs/rust/curated-pairs.csv check-pairs.csv
node --test scripts/arena/review.test.mjs
```
