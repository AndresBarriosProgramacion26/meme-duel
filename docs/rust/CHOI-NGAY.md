# Mở ván đầu tiên

Tải tệp **Meme-Duel-Windows-x64** có đuôi ZIP từ [bản phát hành trên GitHub](https://github.com/JameSteven404/meme-duel/releases/latest). Từ bản 0.2.0, bạn có thể chọn **VI · Tiếng Việt** ở sảnh để đổi ngôn ngữ. Hai bên cần dùng cùng phiên bản khi chơi LAN.

1. Nhấp phải vào **Meme-Duel-Windows-x64-…zip**, chọn **Extract All / Giải nén tất cả** và chọn thư mục mới mà bạn có quyền ghi, chẳng hạn `D:\Game\MemeDuel`.
2. Chờ giải nén hoàn tất. Dù bạn đã thấy biểu tượng game, hãy đợi cửa sổ tiến trình đóng.
3. Trong thư mục vừa giải nén, mở **MemeDuel.exe**. Giữ **UnityPlayer.dll**, **MemeDuel_Data**, **MonoBleedingEdge** và các tệp khác cùng chỗ. Muốn mở nhanh ở màn hình nền, hãy tạo lối tắt cho `MemeDuel.exe`.

Mở **Choi-ngay.html** để xem hướng dẫn có hình khi ngoại tuyến.

## Khi Windows báo thiếu UnityPlayer.dll

- Bấm **OK**, đợi giải nén xong, nhấn **F5** trong thư mục đích và tìm `UnityPlayer.dll` ngay cạnh `MemeDuel.exe`. Nếu mở từ bên trong tệp ZIP hoặc đã kéo riêng file chạy ra ngoài, hãy mở lại từ thư mục đã giải nén.
- Nếu thiếu, giải nén **toàn bộ ZIP** vào một thư mục trống có đường dẫn ngắn. Không cần cài Unity hay tải DLL lẻ. Nếu có lỗi khi giải nén, kiểm tra dung lượng trống và tải lại gói từ GitHub. Có thể dùng `Get-FileHash` trong PowerShell để so mã SHA-256 của ZIP với `SHA256SUMS.txt` cùng phiên bản.
- Nếu tệp xuất hiện rồi biến mất, xem **Windows Security → Protection history** và giữ nguyên cài đặt bảo vệ. Khi [báo lỗi](https://github.com/JameSteven404/meme-duel/issues/new/choose), gửi phiên bản, kết quả kiểm tra và ảnh thông báo, che đường dẫn riêng tư.

## Thử trong vài phút

1. Ở sảnh, chọn **Hướng dẫn chơi**. Lần đầu, bấm **Swole Doge → Triệu hồi thường** theo mũi tên vàng. Đọc **Kết quả**, bấm **Bước tiếp theo** rồi kéo **Cheems** vào ô sáng. **Thả tay rồi chọn Gọi đặc biệt • Công**. Bạn vừa gọi hai quái trong một lượt.
2. Chọn **Xem tổng kết → Tập đấu với máy** để giữ bộ vừa học. Bấm **Bắt đầu bài tập** hoặc **Tiếp tục ván tập** nếu đã lưu. Trong ván với máy, nhấn **H** để xem gợi ý, **Enter** để làm theo hoặc tự đi nước khác. **F1** mở luật chơi.
3. Trong pha Chính, **kéo lá vào ô sáng rồi thả**. Bảng **Chọn cách ra bài** hiện các lệnh hợp lệ. Với quái gọi thường, bạn có thể ngửa công hoặc úp thủ. Nhấn **Esc** hoặc bấm chuột phải để hủy trước khi xác nhận.
4. Muốn đặt nhanh, **bấm lá rồi bấm lệnh** để game tự xếp ô thông thường. Chỉ cần chọn thêm khi vị trí có tác dụng, có mục tiêu hoặc cần nguyên liệu. Muốn cố định cả lệnh và ô, kéo chính nút lệnh vào ô sáng.
5. Nhìn **Lượt của bạn** hoặc **Lượt đối thủ** để biết ai đang đi. Khi thấy **Bạn có thể đáp trả**, chọn hiệu ứng hoặc **Không đáp trả** ngay cả trong lượt đối thủ. Trỏ vào lá rồi bấm **Đọc toàn bộ** nếu lời hiệu ứng dài.
6. Nếu đi đầu, sau khi ra bài hãy bấm **Kết thúc lượt**. Từ lượt 2, khi đến lượt bạn, chọn **Vào giao tranh**. Kéo quái thế công đến quái địch. Khi sân bên kia trống quái, kéo đến linh thú dưới thanh LP để đánh trực tiếp. Hạ LP đối thủ từ 8.000 về 0 để thắng.
7. Sau ván, vào **Ván đã chơi** ở sảnh. Dùng **←** và **→** để xem lại từng nước. Ván LAN không được ghi lại.

## Đọc chuỗi ba mắt xích

1. **LẬP CHUỖI 1 → 2 → 3.** Mỗi lần đáp trả thêm một mắt xích. Chọn **Không đáp trả** một lần là đủ để **CHỐT CHUỖI**. Hết cách đáp, game tự chốt.
2. **GIẢI QUYẾT 3 → 2 → 1.** Game xét lá cuối trước. Nếu lá 3 vô hiệu bẫy 2, quái bạn gọi ở bước 1 vẫn vào sân.

Bấm một lá lúc đang lập hoặc giải chuỗi để tạm dừng và đọc hiệu ứng. Đóng phần chi tiết để trở lại đúng mắt xích đó. Sau khi giải xong, bấm **Đã giải chuỗi** cạnh thanh lượt để xem nguyên nhân.

Mở **Nhật ký → Đã giải chuỗi → Xem chuỗi** để phân biệt **bị vô hiệu** (lá khác chặn), **mất mục tiêu** (đích không còn hợp lệ) và **ván kết thúc** (chưa kịp xử lý). **Chuyển động → Giảm** tắt phim chuỗi nhưng vẫn giữ nhật ký.

Từ sảnh, vào **Xem triệu hồi → Giao tranh và đáp trả** hoặc **Hướng dẫn chơi → Danh sách bài → Nâng cao → Bài 12 “Mắt xích thứ ba”**, rồi bấm **Thử đáp trả**. Lần này bạn trả trước 600 LP cho Y U NO (#2). Chọn **Dừng ở #3** thì #3 chặn #2, Swole Doge vào sân. Bấm **Thử cách khác** để quay về #3 rồi chọn **Nối #4**. Lúc này #4 chặn #3, #2 chặn #1, Swole Doge xuống mộ. Bấm **Xem chuỗi** để xem nguyên nhân. Bài thử không ghi vào ván chơi.

## Tra cứu ngay trên bàn

- Trong **Trạng thái sân**, chọn quái ngửa để so chỉ số **Gốc** và **Hiện tại**. Mục **Giới hạn và hiệu ứng** cho biết vì sao quái chưa thể đánh. Bấm tên lá làm thay đổi chỉ số để đọc hiệu ứng của nó. **Thay đổi tích lũy** gộp phần tăng giảm không ghi riêng theo từng lá.
- **Nhật ký → Xem nguyên liệu** cho biết từng lá đã dùng đến từ tay hay từ ô nào trên sân.
- Khi đấu với máy, **Tạm dừng → Xem bộ của bạn** hiện bộ chính và bộ phụ lúc vào trận, không theo thứ tự rút.

## Điều chỉnh cho dễ chơi

Mở **Cài đặt** ở góc trên bên phải sảnh. Trong trận với máy, bạn cũng có thể vào **Tạm dừng → Cài đặt**.

- Trong **Trận đấu → Cỡ chữ hiệu ứng**, chọn **Thường (18)**, **Lớn (21)** hoặc **Rất lớn (24)**. Bạn cũng có thể bật **Gợi ý trên bàn**, chỉnh **Rung bàn** hoặc chọn **Chuyển động → Giảm** để tắt rung và rút gọn hoạt ảnh.
- Vào **Linh thú → Bộ sân** để thử Turbo, Lân, Mực hoặc Luna. **Dùng trọn bộ** lưu linh thú và sân đi kèm. **CHỌN** kèm tên chỉ đổi linh thú. Bạn cũng có thể chọn một trong bốn bạn ở **Ban đầu**. Bệ luôn theo nửa sân của chủ nhân. Trong **Xem gần**, kéo để xoay, bấm **Góc trên sân** để nhìn từ cao và **Thử bệ** để xem bệ phản ứng.
- Vào **Linh thú → Xem thử sân**. Chọn riêng **Sân của bạn** ở dưới và **Sân đối thủ** ở trên. Bạn có thể phối **Toàn cầu**, **Phố đèn lồng**, **Vịnh san hô** và **Trạm quỹ đạo**. **Dùng sân này** chỉ lưu nửa của bạn. Khi vào trận, mỗi người dùng kiểu sân mình đã chọn.
- Chọn **Phố đèn lồng** ở hàng trên, bấm mái hiên góc trên trái rồi chọn **Xem gần**. Kéo chuột để xoay, bấm **Phát lại** để xem ba đèn lồng đung đưa. Dùng **←** và **→** để đổi món, **Home** để về góc mặc định và **Esc** để trở về sân.
- Trong trận, bấm trực tiếp vào vật trang trí khi rảnh tay. Nếu bảng thông tin che mất một góc, bấm **Góc toàn sân** ở dưới bên trái. Bấm **Trở về sân** để hiện lại các bảng. Âm thanh và phản ứng khi bấm chỉ phát trên máy của bạn.
- **Âm thanh** có thanh riêng cho âm lượng tổng, nhạc và hiệu ứng. Bấm **Lật bài** để nghe thử.
- **Hiển thị** cho phép chỉnh kích thước cửa sổ, chất lượng đồ họa và giới hạn FPS. Nhấn **F11** để đổi chế độ toàn màn hình.

## Thử một bộ khác

- Vào **Đấu tự do → 4 bộ đủ ảnh**. Thử Mèo Meme đấu với Ai Hỏi ở mức **Tập sự**. Bốn bộ này đã được đối chiếu cả hình và nguồn. Muốn theo cốt truyện, chọn **Chơi cốt truyện** ở sảnh.
- Vào **Đấu tự do → 35 bộ mẫu**, chọn bộ của bạn rồi bấm **Học cách đánh**. Mở Bộ Tộc Mixi để tập gọi đồng đội theo thứ tự, hoặc chọn Chicken Gang để thử ghép ba quái cấp 2. Tự đổi nước, xem bộ phụ hoặc chơi tiếp có thể gặp những lá còn chờ ảnh.
- Trong **Kho bài**, bấm **Sửa bộ** để chỉnh bộ hiện tại. Mở **Tủ bộ bài** nếu muốn chọn bộ mẫu, bộ đã lưu hoặc tạo bộ trống. Tìm lá theo hiệu ứng như “rút 1 lá”. Khi bộ hợp lệ, bấm **Rút thử 5 lá** để xem tay mở đầu và **Rút lại** để thử tay khác mà vẫn giữ nguyên bộ.
- Chọn **Xem triệu hồi → Đồng bộ** để xem hai mèo gọi Hoàng Thượng. Muốn xem hết cảnh, vào **Cài đặt → Trận đấu** và chọn **Đầy đủ** cho cả **Chuyển động** và **Triệu hồi 2D**.
- Chọn **Kho bài → Phóng to**. Bấm ngắn để lật hoặc giữ và kéo chuột lên xuống, sang trái, sang phải để soi mặt thẻ. R có tên bạc, SR có ánh lam và UR có viền cầu vồng. Chọn **Chuyển động → Giảm** nếu bạn chỉ muốn soi bằng tay.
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
