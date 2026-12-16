# Mở ván đầu tiên

[Tải ZIP Windows 64 bit trong mục Assets](https://github.com/JameSteven404/meme-duel/releases/latest).

1. Nhấp phải vào **Meme-Duel-Windows-x64-…zip**, chọn **Extract All / Giải nén tất cả** và chọn thư mục mới mà bạn có quyền ghi, chẳng hạn `D:\Game\MemeDuel`.
2. Chờ giải nén hoàn tất. Dù bạn đã thấy biểu tượng game, hãy đợi cửa sổ tiến trình đóng.
3. Trong thư mục vừa giải nén, mở **MemeDuel.exe**. Giữ **UnityPlayer.dll**, **MemeDuel_Data**, **MonoBleedingEdge** và các tệp khác cùng chỗ. Muốn mở nhanh ở màn hình nền, hãy tạo lối tắt cho `MemeDuel.exe`.

Mở **Choi-ngay.html** để xem hướng dẫn có hình khi ngoại tuyến.

## Khi Windows báo thiếu UnityPlayer.dll

- Bấm **OK**, đợi giải nén xong, nhấn **F5** trong thư mục đích và tìm `UnityPlayer.dll` ngay cạnh `MemeDuel.exe`. Nếu mở từ bên trong tệp ZIP hoặc đã kéo riêng file chạy ra ngoài, hãy mở lại từ thư mục đã giải nén.
- Nếu thiếu, giải nén **toàn bộ ZIP** vào một thư mục trống có đường dẫn ngắn. Không cần cài Unity hay tải DLL lẻ. Nếu có lỗi khi giải nén, kiểm tra dung lượng trống và tải lại gói từ GitHub. Có thể dùng `Get-FileHash` trong PowerShell để so mã SHA-256 của ZIP với `SHA256SUMS.txt` cùng phiên bản.
- Nếu tệp xuất hiện rồi biến mất, xem **Windows Security → Protection history** và giữ nguyên cài đặt bảo vệ. Khi [báo lỗi](https://github.com/JameSteven404/meme-duel/issues/new/choose), gửi phiên bản, kết quả kiểm tra và ảnh thông báo, che đường dẫn riêng tư.

## Thử trong vài phút

- **Hướng dẫn chơi → Cơ bản → Lá đầu tiên**. [15 bài hướng dẫn](https://github.com/JameSteven404/meme-duel/blob/main/docs/rust/HUONG-DAN-CHOI.md) có câu hỏi và 39 bước thực hành trên bàn. Nhấn **H** để xem vị trí cần bấm và **Esc** để trở về danh sách.

- **Ra bài** bằng cách bấm lá rồi chọn lệnh, hoặc giữ chuột kéo lá vào ô sáng. Có thể bấm chọn thế rồi kéo nút lệnh vàng đến ô muốn đặt. Khi kéo, dùng **R** để đổi cách nếu có nhiều lựa chọn. Chuột phải hoặc **Esc** để hủy.

- **Đấu tự do → 4 bộ đủ ảnh**. Thử Mèo Meme đấu với Ai Hỏi, chọn độ khó Chiến thuật. Bốn bộ này đã được đối chiếu cả hình và nguồn. Một số lá trong nhóm 35 bộ mẫu còn chờ ảnh.
- **Đấu tự do → 35 bộ mẫu → Học cách đánh**. Mở Bộ Tộc Mixi để tập gọi đồng đội theo thứ tự, hoặc chọn Chicken Gang để thử ghép ba quái cấp 2. Mọi mặt bài hiện trong 35 đường hướng dẫn đã được đối chiếu. Tự đổi nước, xem bộ phụ hoặc chơi tiếp có thể gặp những lá còn chờ ảnh.
- **Chơi cốt truyện**. Lấy bộ Mèo Meme ở chương đầu. Nhấn **H** để xem cách đánh rồi **Enter** để đi nước gợi ý. Thử đổi nước khi bạn muốn.
- **Xem triệu hồi → Đồng bộ**. Xem hai mèo gọi Hoàng Thượng. Để xem hết chuyển động, vào **Tùy chọn** và chọn **Triệu hồi 2D → Đầy đủ**. Có thể chọn **Giảm chuyển động**.
- Chọn **Kho bài → Phóng to**. Bấm ngắn để lật hoặc giữ và kéo chuột lên xuống, sang trái, sang phải để soi mặt thẻ. R có tên bạc, SR có ánh lam và UR có viền cầu vồng. Bật **Giảm chuyển động** nếu bạn chỉ muốn soi bằng tay.
- Trong **Kho bài**, tìm “Kẻ Nhảy Múa” hoặc “Vũ Công Người Brazil” để thấy X1–X6. Tên cũ có thể gõ không dấu. **Ricardo Milos** còn trả về Trang Bị US18.
- Bấm **Xem triệu hồi → Xem Phá Phong Ấn** để xem đủ sáu mặt gốc của Vũ Công Người Brazil. Trong trận thật, bạn cần đủ sáu mã X1–X6 tính cả trên tay và ngửa trên sân.
- Muốn ghép clip thật, chọn **Xem triệu hồi → Clip X1 của bạn**. Gói này không kèm video cá nhân. Bạn có thể mở MP4 có sẵn trên máy, dừng ở đúng nhịp ra đòn rồi chọn **Áp dụng và xem**. Tiếng clip chỉ bật khi bạn chọn.

## Đấu với bạn

1. Hai máy Windows giải nén cùng bản, dùng chung mạng riêng. Mỗi người vào **Linh thú** để chọn bạn đồng hành và nửa sân, sau đó vào **Đấu với bạn** chọn bộ. So tám ký tự sau chữ **BẢN** trên hai máy. Để xem đủ ảnh, cả hai cùng dùng nhóm 4 bộ.
2. Chủ phòng chọn **Tạo phòng**, chọn đúng Wi-Fi hoặc Ethernet rồi bấm **Tạo phòng LAN**. Sao chép lời mời và gửi riêng cho bạn.
3. Khách chọn **Vào phòng**, dán nguyên dòng bằng **Ctrl+V**. Giữ máy chủ mở suốt ván. Nếu muốn đối chiếu sau khi nối lại, chờ bàn cập nhật rồi cùng mở **Phòng LAN**, so số ván, nước và mã bàn. Nếu mất kết nối, xem mục **Đấu LAN trên hai máy** trong **Choi-ngay.html**. Không cần mở cổng ra Internet.

## Tra cứu và gửi tư liệu

| Tệp bên cạnh game | Việc bạn có thể làm |
| --- | --- |
| [Luật chơi](LUAT.md) | Xem điều kiện thắng, cách gọi quái, cách đáp trả và xử lý giao tranh. |
| `Bo-bai.html` | Tra mã in, xem từng bộ và những lá phối hợp. |
| `Doi-chieu-meme.html` | Xem bằng chứng, ghi góp ý và xuất ra tệp riêng. |
| `Gom-anh.html` | Lấy danh sách đã đánh số, kiểm trước ảnh và gửi chung một ZIP. Có thể bỏ qua số chưa tìm thấy. |

Các trang hướng dẫn mở được ngoại tuyến. Những đường dẫn đến tư liệu bên ngoài cần kết nối Internet.
