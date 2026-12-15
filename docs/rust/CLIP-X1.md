# Sáu mảnh và đoạn phim của X1

**Vũ Công Người Brazil** là tên hiển thị của bộ sáu mảnh Kẻ Nhảy Múa. Mặt X1 có khăn đỏ, 1.300 ATK, 1.800 DEF. X2 đến X6 vẫn mang các mảnh của cùng meme. Giữ nguyên mã lưu và bản in. Đối chiếu [cảnh gọi bài của Arisu ở giây 22](https://www.youtube.com/watch?v=zIGbnt-3HIg&t=22s) và [lúc ra đòn ở giây 35](https://www.youtube.com/watch?v=zIGbnt-3HIg&t=35s). Ở [phút 5 của Flex Air](https://www.youtube.com/watch?v=pyo1KyCpa0Y&t=301s), nụ cười, cảnh người xem, nhịp nhảy rồi phản ứng dồn dập tạo thành trò đùa.

## Trong game

Máy chủ Rust xử lý [điều kiện thắng](PHONG-AN.md). Unity chỉ diễn cảnh sau khi đã nhận kết luận **Đủ 6 mảnh Phong Ấn**. Sáu mặt được trình bày theo mã X1–X6 ở cả hai đầu máy, kể cả khi vừa chia xong đã thắng. Thứ tự tay đối thủ và các lá kín khác vẫn được giữ kín. Người xem có thể bỏ qua cảnh.

| Giây trong cảnh | Hình và tiếng |
| --- | --- |
| 0,00–1,58 | Sáu lá lần lượt vào chỗ, mỗi mốc cách nhau 0,2 giây. |
| 1,58–2,44 | Các mặt tụ về tâm. Tiếng giấy nhường chỗ cho đoạn lấy đà. |
| 2,44–2,80 | X1 nổi lên, hiện đúng bản in trong album. |
| 2,80–8,14 | Nếu có MP4 cục bộ, phát tối đa 5,34 giây đầu. Khung dọc và ngang giữ đủ nội dung. Nếu thiếu tệp, mặt X1 vẫn ở giữa năm mảnh kia. |
| 8,00–9,65 | Đòn kết thúc ở nhịp 8,00 rồi hiện bên thắng. Nếu chuẩn bị clip đủ dài, đặt thời điểm va chạm ở giây 5,20 của tệp. |

Nhạc và tiếng động trong game có thanh chỉnh riêng. MP4 chỉ cung cấp hình. Không lấy âm thanh, clip hoặc tài nguyên từ trò chơi tham khảo.

## Thử tệp gốc trên máy riêng

1. Nhận đúng đoạn phim qua [gói ảnh](NHAN-ANH.md). Kiểm tra người gửi, xuất xứ, quyền dùng, nội dung và thời điểm cắt. Chương trình nhận chỉ kiểm tra cấu trúc MP4, số byte và mã băm. Chưa có bước xác minh danh tính nhân vật tự động.
2. Dùng một **bản giải nén riêng** của game. Việc ghép clip chỉ dành cho bản riêng đó. Giữ tệp nguồn nguyên trạng. Để tương thích Windows, ưu tiên MP4 H.264 8-bit 4:2:0, dưới 64 MiB, tối đa 1.920 × 1.080 hoặc 1.080 × 1.920, tối đa 120 hình/giây.
3. Đặt tệp đã duyệt ở `MemeDuel_Data/StreamingAssets/Local/X1.mp4` cạnh bản chơi riêng. Khởi động lại màn xem. Game đọc file cục bộ khi cần, không gửi video cho người cùng phòng. Nếu tệp không phát được thì phần thắng, âm thanh và bộ sáu mặt bài vẫn chạy.
4. Bỏ tệp ở bản chơi riêng để quay về sáu mặt bài. Giữ thư mục `Local` bên ngoài dự án Unity. Lệnh đóng gói chặn thư mục này và MP4 trong bản phát hành.

## Kiểm tra khi phát triển

```powershell
.\scripts\arena\check-film.ps1
.\scripts\arena\check-player.ps1 -Scenario impact
```

Bài thử đầu sao chép bản chơi công khai sang `arena/out/qa`, dùng FFmpeg tạo hai mẫu sọc chuyển động dài 6 giây ở 30 hình/giây, thử tệp thiếu và tệp lỗi. Mẫu thử phải qua ít nhất 145 bước hình riêng trong đoạn phát, tính riêng lượt vẽ lặp lúc tạm dừng. Bài thử sau kiểm cả hai ghế, thắng từ tay mở đầu, nhặt lại mảnh, phản ứng, bỏ qua và kết thúc do LP.

Đã thử với clip chuẩn ngang và dọc. Đoạn meme thật cần duyệt sau khi có bản gốc. Khi ghi tại tốc độ cố định, dùng [đồng hồ Game Time của Unity](https://docs.unity.com/en-us/engine/6000.0/manual/video/player/clock) để khung video đi cùng bước thời gian của bản ghi.
