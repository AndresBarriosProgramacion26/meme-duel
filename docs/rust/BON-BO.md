# Bốn bộ đủ ảnh để thử ngay

Mở **Đấu tự do → 4 bộ đủ ảnh**. Hồ sơ mới vào thẳng nhóm này, với Mèo Meme đấu Ai Hỏi. Bấm **Bộ của bạn** hoặc **Bộ của máy** để chọn bên, rồi bấm **Xem từng lá** để kiểm tra số bản. Tại sảnh LAN, chọn nhóm và bộ riêng cho máy mình.

Bản Windows nhớ hai bộ đủ ảnh vừa chọn theo mã bộ. Hồ sơ cũ vẫn mở nhóm thường lần đầu, còn bộ đã tự chỉnh được ưu tiên khi quay lại Đấu tự do. Nút nhỏ cuối sảnh mở nhanh nhóm còn lại nếu không có ván dở. Thẻ **35 bộ mẫu** có bài tập **Học cách đánh**. Ở đây số **Đã khớp** tính cả các bản lặp trong bộ chính và phụ. Dấu **?** cạnh mã trong danh sách báo ảnh hoặc nguồn cần kiểm tra. Nếu cần xem một tấm lớn hơn, mở **Kho bài**, gõ tên meme hoặc mã lá và chọn **Gốc meme**.

| Bộ | Chính + phụ | Nước chơi để thử |
| --- | --- | --- |
| Mèo Meme | 40 + 6 | Khi đã có một mèo cấp 4 ngửa, gọi đặc biệt Mèo Thỉnh Kinh để Đồng bộ thành Mèo To Đùng. |
| Ai Hỏi | 40 + 3 | Gọi Hỏi chấm, kéo một quái Đối đáp khác mã rồi ghép Link 2. |
| Đấu Đồ | 40 + 5 | Đặt DD1 và DD2 ở hai thang. Gọi Pendulum hai quái cấp 4 rồi dùng chúng cho Xyz. |
| Phong Ấn | 40 + 1 | Gọi một mảnh để tìm mảnh kế tiếp. Dùng Press F lấy lại mảnh từ mộ. Cần sáu mã X1–X6 trên tay và ngửa trên sân cộng lại. |

[Danh sách](../../arena/data/curated.json) dùng 96 mã trong kho hiện hành cho 175 vị trí. Mỗi mã phải có hồ sơ nhận diện đã xác nhận và ảnh khớp. Thay tệp ảnh làm mất xác nhận theo SHA-256 cho tới khi người duyệt đối chiếu lại. Kết quả nhận diện chỉ cho biết ảnh có đúng trò đùa hay không. [Quyền sử dụng](NGUON-MEME.md) vẫn cần kiểm tra riêng. Bản chỉ có mã nguồn cần bổ sung tệp cục bộ để xem ảnh.

## Thử bốn bộ trên cùng lịch đấu

Đọc [số liệu theo từng cặp](curated-pairs-tap-su.csv). Mỗi dòng có dấu `*` gom ba đối thủ. Mỗi mức gồm sáu cặp, mỗi cặp chạy 2.048 hạt giống, đổi cả ghế lẫn bên đi trước. Tổng cộng 147.456 ván, mỗi bộ tham gia 24.576 ván mỗi mức. Tỷ lệ tính theo số thắng chia cho tổng số ván, hòa vẫn tính vào mẫu. Hai phía của cùng một ván đều có một dòng thống kê nên không cộng các dòng với nhau.

| Bộ | Chiến thuật | Cao thủ | Tập sự |
| --- | ---: | ---: | ---: |
| Mèo Meme | 49,75% | 49,61% | 54,51% |
| Ai Hỏi | 49,53% | 55,11% | 39,54% |
| Đấu Đồ | 48,05% | 49,80% | 48,39% |
| Phong Ấn | 52,61% | 45,49% | 57,52% |

Trong 12.930 trận thắng ở mức Chiến thuật của Phong Ấn, 12.900 kết thúc do đủ sáu mảnh. Ở mức Cao thủ, đi trước thắng 53,17%, đi sau 37,80%. Để thử bốn bộ với kết quả chung gần nhau nhất, chọn **Chiến thuật**.

### Máy Tập sự đã thay đổi ra sao?

Trong [lần chạy trước](curated-pairs.csv), Phong Ấn thắng 81,48% ở mức Tập sự. Máy mới biết giữ mảnh trên tay khi có thể dựng hàng thủ, tránh dùng mảnh đang bị khóa hiệu ứng làm nguyên liệu và ưu tiên xử lý mảnh lộ trên sân đối phương. Nó chỉ biết các lá bên mình và thông tin công khai. Cách đếm sáu mã, tỷ lệ rút, chỉ số và hiệu ứng của lá đều giữ nguyên. Hai mức Chiến thuật và Cao thủ cho kết quả từng dòng giống lần trước.

Phong Ấn thắng 14.135/24.576 ván ở mức Tập sự, tất cả nhờ đủ sáu mảnh. Đi trước thắng 63,52%, đi sau 51,51%. Vẫn còn cặp lệch, ví dụ Mèo Meme thắng Ai Hỏi 67,07% ở mức này. Máy có thể đánh giá thiếu một đòn xuyên thủ tạm thời. Kết quả chỉ đo bốn danh sách với các cách chơi của máy. Cần xem người chơi thật chọn giữ hay phá mảnh thế nào trước khi đổi sức mạnh của lá.

Chạy từ thư mục gốc bằng PowerShell 7.4 trở lên, ghi ra tệp riêng để so với kết quả lưu. Có thể giảm số luồng cuối xuống 1. Thêm hai số mức độ (`1` Chiến thuật, `2` Cao thủ, `3` Tập sự) để tách một cặp mức cụ thể.

```powershell
cargo run --locked --release -p meme-duel-core --example curated_pairs -- 83215513 2048 2 > check-pairs.csv
git diff --no-index --ignore-space-at-eol docs/rust/curated-pairs-tap-su.csv check-pairs.csv
node --test scripts/arena/review.test.mjs
```
