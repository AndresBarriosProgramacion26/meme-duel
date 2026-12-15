# Sáu mảnh và đoạn phim của X1

**Vũ Công Người Brazil** là tên hiển thị của bộ sáu mảnh Kẻ Nhảy Múa. Mặt X1 có khăn đỏ, 1.300 ATK, 1.800 DEF. X2 đến X6 vẫn mang các mảnh của cùng meme. Giữ nguyên mã lưu và bản in. Đối chiếu [cảnh gọi bài của Arisu ở giây 22](https://www.youtube.com/watch?v=zIGbnt-3HIg&t=22s) và [lúc ra đòn ở giây 35](https://www.youtube.com/watch?v=zIGbnt-3HIg&t=35s). Ở [phút 5 của Flex Air](https://www.youtube.com/watch?v=pyo1KyCpa0Y&t=301s), nụ cười, cảnh người xem, nhịp nhảy rồi phản ứng dồn dập tạo thành trò đùa.

## Căn trực tiếp trong bản Windows

1. Mở **Xem triệu hồi → Clip X1 của bạn**. Bấm **Chọn MP4** hoặc **Dán đường dẫn**. Chỉ dùng tệp có sẵn trên máy, tối đa 64 MiB. Kiểm tra đúng người, đúng phiên bản và quyền dùng trước khi thử.
2. Bấm **Phát**. Khi thấy cú đánh, bấm **Tạm dừng**. Kéo vạch vàng, dùng **Lùi 1 khung** và **Tới 1 khung** để so hai phía của điểm chạm. Dải xanh cho biết phần phim được dùng. Chọn một mốc từ 0,30 giây trở đi.
3. Bấm **Áp dụng và xem**. Game phát lại đúng ván đủ sáu mảnh. Sau khi trở lại, **Căn lại clip X1** mở đúng mốc đã chọn. Thoát khi chưa áp dụng sẽ giữ lựa chọn trước. **Chỉ dùng sáu lá** bỏ clip trong phiên hiện tại.
4. Khi chơi ván thường, chọn **Tùy chọn → Triệu hồi 2D → Đầy đủ**. **Nhanh** bỏ cảnh dài trong ván. **Giảm chuyển động** bỏ cảnh cả trong phần xem lại.

Lựa chọn này có hiệu lực đến khi thoát game. Không cần sửa thư mục cài đặt. Đường dẫn, mốc và video không được ghi vào bộ bài, hồ sơ người chơi, bản ghi ván hay dữ liệu LAN. Trình phát Windows có thể ghi đường dẫn vào nhật ký cục bộ khi cảnh báo về định dạng. Hãy xem qua nhật ký trước khi gửi báo lỗi.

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

## Căn trước khi gửi ZIP

Mở **Gom-anh.html**, bấm **Đính kèm clip → Căn nhịp ra đòn**. Tua tới lúc động tác chạm đích. Hai phím trên màn hình cho dịch 33 mili giây mỗi lần. Bước này xấp xỉ một khung ở tốc độ 30 hình/giây. Bấm **Đánh dấu cú đánh** rồi **Xem đoạn đã chọn**. Chỉ khi bấm vào công cụ này trình duyệt mới giải mã video. [Thanh trượt dùng thời gian phát của tệp](https://developer.mozilla.org/en-US/docs/Web/API/HTMLMediaElement/currentTime). Khung xem được tắt tiếng. ZIP giữ nguyên từng byte của MP4, kèm một con số trong bản kê. **Bỏ mốc** để quay về cách phát từ đầu.

| Mốc trong tệp | Đoạn được phát | Cách khớp nhịp 8,00 trong game |
| --- | --- | --- |
| 1,20 giây | 0,00–1,34 | Mặt X1 ở lại đến 6,80, rồi clip bắt đầu. |
| 5,20 giây | 0,00–5,34 | Phát từ đầu ở 2,80. |
| 8,20 giây | 3,00–8,34 | Tua sẵn tới 3,00 khi đang xếp sáu mảnh. |

Nếu tệp kết thúc ngay tại mốc đánh, game giữ hình cuối qua nhịp chạm tối đa 0,14 giây. Tệp ngắn chưa đặt mốc sẽ trở lại mặt bài khi phát xong. Không lặp hay tạo thêm hình để kéo dài đoạn gốc. Khi tua, [Unity báo đã tới mốc trước khi khung hình sẵn sàng](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/video/videoplayer/time). Màn thắng giữ bản in đến khi nhận được khung gần đúng thời điểm.

## Khi điện thoại ghi hình với tốc độ thay đổi

Có đoạn ghi 12 hình/giây rồi đổi sang 60 hình/giây. Cộng thêm một phần ba mươi giây có thể bỏ qua cả khung chạm đích. Với MP4 AVC một luồng hình, một vùng dữ liệu và thời gian bắt đầu từ 0 sau khi bù trễ, [bộ đọc Rust](../../arena/clip/src/clip_time.rs) dùng mốc trình chiếu của từng hình. Tối đa 108.000 hình và 24 giờ. Game dùng [Media Foundation của Windows](https://learn.microsoft.com/en-us/windows/win32/api/mfreadwrite/nf-mfreadwrite-imfsourcereader-setcurrentposition) để tìm khung khóa gần trước đó rồi đọc tiếp đến đúng mốc. Chỉ hình đã chọn được giữ cho cú đánh. Phần chuyển động đến từ chính video.

Cách này chưa bao gồm video phân mảnh, nhiều luồng hình, danh sách cắt ghép phức tạp hay mọi kiểu xoay và màu HDR. Khi thiếu bảng mốc, game tua bằng đồng hồ của trình phát, độ chính xác tùy bộ giải mã. Với định dạng Windows không đọc được, hãy giữ tệp gốc và thử một bản MP4 H.264 có tốc độ cố định. Ở trang Gom ảnh, hai phím 33 mili giây vẫn là bước thời gian xấp xỉ.

## Dùng lại clip sau khi khởi động game

1. Nhận đúng đoạn phim qua [gói ảnh](NHAN-ANH.md). Kiểm tra người gửi, xuất xứ, quyền dùng, nội dung và thời điểm cắt. Chương trình nhận chỉ kiểm tra cấu trúc MP4, số byte và mã băm. Chưa có bước xác minh danh tính nhân vật tự động.
2. Dùng một **bản giải nén riêng** của game. Việc ghép clip chỉ dành cho bản riêng đó. Giữ tệp nguồn nguyên trạng. Để tương thích Windows, ưu tiên MP4 H.264 8-bit 4:2:0, dưới 64 MiB, tối đa 1.920 × 1.080 hoặc 1.080 × 1.920, tối đa 120 hình/giây.
3. Đặt tệp đã duyệt ở `MemeDuel_Data/StreamingAssets/Local/X1.mp4` cạnh bản chơi riêng. Nếu đã đánh dấu, chép cả tệp **X1.json** do bước nhận ảnh tạo vào cùng thư mục. Mã băm khác, mốc ngoài thời lượng hoặc tệp JSON hỏng sẽ khiến game dùng đoạn đầu. Khởi động lại màn xem. Game đọc file cục bộ khi cần, không gửi video cho người cùng phòng. Nếu tệp không phát được thì phần thắng, âm thanh và bộ sáu mặt bài vẫn chạy.
4. Bỏ tệp ở bản chơi riêng để quay về sáu mặt bài. Giữ thư mục `Local` bên ngoài dự án Unity. Lệnh đóng gói chặn thư mục này và MP4 trong bản phát hành.

## Kiểm tra khi phát triển

```powershell
.\scripts\arena\check-film.ps1
.\scripts\arena\check-player.ps1 -Scenario clip -ClipRate 30
.\scripts\arena\check-player.ps1 -Scenario clip -ClipRate variable
.\scripts\arena\check-player.ps1 -Scenario clip -ClipRate variable-b
.\scripts\arena\check-player.ps1 -Scenario impact
```

Bài thử đầu sao chép bản chơi sang `arena/out/qa`. FFmpeg cung cấp hai mẫu dọc và ngang dài sáu giây cùng một thước thời gian dài mười giây ở 30 hình/giây. Kiểm cả tệp thiếu, tệp hỏng, mốc sớm, mốc muộn, thay nhầm MP4, mốc ngoài thời lượng và JSON hỏng. Đo số bước hình riêng, khung đầu và khung gần tiếng va chạm nhất. Mẫu đủ dài cần ít nhất 145 bước hình, mẫu có mốc 1,20 cần ít nhất 30 bước. Các lượt kiểm màn căn clip đọc số in trên ảnh, so hình được chọn với hình xuất hiện trên màn chơi tại nhịp đánh. Hai mẫu đổi tốc độ dùng 30, 12, 60 hình/giây. Mẫu `variable-b` còn lưu khung hình khác thứ tự trình chiếu. Mốc 8,216667 giây phải hiện số 493 và cho lùi về 492 rồi tới lại đúng 493. Bài thử cuối kiểm cả hai ghế, thắng từ tay mở đầu, nhặt lại mảnh, phản ứng, bỏ qua và kết thúc do LP.

Đã thử với clip chuẩn ngang và dọc. Đoạn meme thật cần duyệt sau khi có bản gốc. Khi ghi tại tốc độ cố định, dùng [đồng hồ Game Time của Unity](https://docs.unity.com/en-us/engine/6000.0/manual/video/player/clock) để khung video đi cùng bước thời gian của bản ghi.
