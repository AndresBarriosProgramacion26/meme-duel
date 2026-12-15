# Sáu mảnh và đoạn phim của X1

**Vũ Công Người Brazil** là tên hiển thị của bộ sáu mảnh Kẻ Nhảy Múa. Mặt X1 có khăn đỏ, 1.300 ATK, 1.800 DEF. X2 đến X6 vẫn mang các mảnh của cùng meme. Giữ nguyên mã lưu và bản in. Đối chiếu [cảnh gọi bài của Arisu ở giây 22](https://www.youtube.com/watch?v=zIGbnt-3HIg&t=22s) và [lúc ra đòn ở giây 35](https://www.youtube.com/watch?v=zIGbnt-3HIg&t=35s). Ở [phút 5 của Flex Air](https://www.youtube.com/watch?v=pyo1KyCpa0Y&t=301s), nụ cười, cảnh người xem, nhịp nhảy rồi phản ứng dồn dập tạo thành trò đùa.

## Trong game

Máy chủ Rust xử lý [điều kiện thắng](PHONG-AN.md). Unity chỉ diễn cảnh sau khi đã nhận kết luận **Đủ 6 mảnh Phong Ấn**. Sáu mặt được trình bày theo mã X1–X6 ở cả hai đầu máy, kể cả khi vừa chia xong đã thắng. Thứ tự tay đối thủ và các lá kín khác vẫn được giữ kín. Người xem có thể bỏ qua cảnh.

| Giây trong cảnh | Hình và tiếng |
| --- | --- |
| 0,00–1,58 | Sáu lá lần lượt vào chỗ, mỗi mốc cách nhau 0,2 giây. |
| 1,58–2,44 | Các mặt tụ về tâm. Tiếng giấy nhường chỗ cho đoạn lấy đà. |
| 2,44–2,80 | X1 nổi lên, hiện đúng bản in trong album. |
| 2,80–8,14 | Nếu có MP4 cục bộ, phát đoạn đã đánh dấu hoặc tối đa 5,34 giây đầu. Khung dọc và ngang giữ đủ nội dung. Nếu thiếu tệp, mặt X1 vẫn ở giữa năm mảnh kia. |
| 8,00–9,65 | Đòn kết thúc ở nhịp 8,00 rồi hiện bên thắng. Khi chưa đánh dấu, giây 5,20 của một clip đủ dài khớp với cú đánh. |

Nhạc và tiếng động trong game có thanh chỉnh riêng. MP4 chỉ cung cấp hình. Không lấy âm thanh, clip hoặc tài nguyên từ trò chơi tham khảo.

## Căn cú đánh trên đoạn phim thật

Mở **Gom-anh.html**, bấm **Đính kèm clip → Căn nhịp ra đòn**. Tua tới lúc động tác chạm đích. Hai phím trên màn hình cho dịch 33 mili giây mỗi lần. Bước này xấp xỉ một khung ở tốc độ 30 hình/giây. Bấm **Đánh dấu cú đánh** rồi **Xem đoạn đã chọn**. Chỉ khi bấm vào công cụ này trình duyệt mới giải mã video. [Thanh trượt dùng thời gian phát của tệp](https://developer.mozilla.org/en-US/docs/Web/API/HTMLMediaElement/currentTime). Khung xem được tắt tiếng. ZIP giữ nguyên từng byte của MP4, kèm một con số trong bản kê. **Bỏ mốc** để quay về cách phát từ đầu.

| Mốc trong tệp | Đoạn được phát | Cách khớp nhịp 8,00 trong game |
| --- | --- | --- |
| 1,20 giây | 0,00–1,34 | Mặt X1 ở lại đến 6,80, rồi clip bắt đầu. |
| 5,20 giây | 0,00–5,34 | Phát từ đầu ở 2,80. |
| 8,20 giây | 3,00–8,34 | Tua sẵn tới 3,00 khi đang xếp sáu mảnh. |

Thời lượng kết thúc sớm hơn nếu hết clip. Không lặp, đổi tốc độ hay tạo thêm khung để kéo dài đoạn gốc. Khi tua, [Unity báo đã tới mốc trước khi khung hình sẵn sàng](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/video/videoplayer/time). Màn thắng giữ bản in đến khi nhận được khung gần đúng thời điểm.

## Thử tệp gốc trên máy riêng

1. Nhận đúng đoạn phim qua [gói ảnh](NHAN-ANH.md). Kiểm tra người gửi, xuất xứ, quyền dùng, nội dung và thời điểm cắt. Chương trình nhận chỉ kiểm tra cấu trúc MP4, số byte và mã băm. Chưa có bước xác minh danh tính nhân vật tự động.
2. Dùng một **bản giải nén riêng** của game. Việc ghép clip chỉ dành cho bản riêng đó. Giữ tệp nguồn nguyên trạng. Để tương thích Windows, ưu tiên MP4 H.264 8-bit 4:2:0, dưới 64 MiB, tối đa 1.920 × 1.080 hoặc 1.080 × 1.920, tối đa 120 hình/giây.
3. Đặt tệp đã duyệt ở `MemeDuel_Data/StreamingAssets/Local/X1.mp4` cạnh bản chơi riêng. Nếu đã đánh dấu, chép cả tệp **X1.json** do bước nhận ảnh tạo vào cùng thư mục. Mã băm khác, mốc ngoài thời lượng hoặc tệp JSON hỏng sẽ khiến game dùng đoạn đầu. Khởi động lại màn xem. Game đọc file cục bộ khi cần, không gửi video cho người cùng phòng. Nếu tệp không phát được thì phần thắng, âm thanh và bộ sáu mặt bài vẫn chạy.
4. Bỏ tệp ở bản chơi riêng để quay về sáu mặt bài. Giữ thư mục `Local` bên ngoài dự án Unity. Lệnh đóng gói chặn thư mục này và MP4 trong bản phát hành.

## Kiểm tra khi phát triển

```powershell
.\scripts\arena\check-film.ps1
.\scripts\arena\check-player.ps1 -Scenario impact
```

Bài thử đầu sao chép bản chơi sang `arena/out/qa`. FFmpeg cung cấp hai mẫu dọc và ngang dài sáu giây cùng một thước thời gian dài mười giây ở 30 hình/giây. Kiểm cả tệp thiếu, tệp hỏng, mốc sớm, mốc muộn, thay nhầm MP4, mốc ngoài thời lượng và JSON hỏng. Đo số bước hình riêng, khung đầu và khung gần tiếng va chạm nhất. Mẫu đủ dài cần ít nhất 145 bước hình, mẫu có mốc 1,20 cần ít nhất 30 bước. Bài thử sau kiểm cả hai ghế, thắng từ tay mở đầu, nhặt lại mảnh, phản ứng, bỏ qua và kết thúc do LP.

Đã thử với clip chuẩn ngang và dọc. Đoạn meme thật cần duyệt sau khi có bản gốc. Khi ghi tại tốc độ cố định, dùng [đồng hồ Game Time của Unity](https://docs.unity.com/en-us/engine/6000.0/manual/video/player/clock) để khung video đi cùng bước thời gian của bản ghi.
