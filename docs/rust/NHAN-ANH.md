# Nhận ảnh Meme Duel theo số

## Người gửi

**Chỉ cần một ảnh đúng số là gửi được.** Đợt MD-01 giữ nguyên số đã phát. Ưu tiên các dòng **Chờ ảnh**, còn dòng **Thay ảnh** là tùy chọn. Bỏ qua số **03** đang giữ chỗ cho BR-13. Thiếu số nào cứ để trống số đó.

1. Mở `Danh-sach-anh.csv` hoặc `Gom-anh.html` để đối chiếu số, tên lá và điều cần thấy trong ảnh.
2. Chọn một ảnh tĩnh JPG, JPEG, PNG hoặc WebP cho mỗi số. Ưu tiên đúng meme, đủ mặt và chữ, cạnh ngắn từ 600 px. Không cần cắt vuông.
3. Đặt tên như `01.jpg` và `104_ten.webp`. Nén hai ảnh thành **một tệp ZIP** rồi gửi cho đội Meme Duel. Giữ đúng 104 ngay cả khi bỏ qua tất cả các số từ 02 đến 103.

Không cần cài ứng dụng. Nếu muốn giữ tên cũ, giải nén `Thu-muc-anh.zip`, thả từng ảnh vào thư mục đúng số rồi nén các thư mục lại. Chẳng hạn `01/anh.png` là ảnh số 01. Nếu tên ảnh bắt đầu bằng một số khác, hãy đổi tên trước. Đừng gửi tệp ZIP lồng trong ZIP.

### Dùng trang Gom ảnh để kiểm tra trước

- Giải nén `Gom-anh.zip` rồi mở `Gom-anh.html` bằng Chrome hoặc Edge. Trang chạy độc lập khi không có mạng. Có thể chọn nhiều ảnh, chọn lần lượt từng thư mục hoặc kéo cùng lúc nhiều thư mục vào trang.
- Tên `1.JPG`, `01_ten.png` và `01/anh.webp` đều chỉ số 01. Khi có xung đột, chọn số đúng hoặc bỏ tệp dư. Ảnh vừa bị thay sẽ quay về danh sách cần xử lý.
- Nếu ảnh chưa có số, chọn số thủ công. Nút **Xếp ảnh chưa có số** cho xem trước cách xếp theo tên, chẳng hạn ảnh 2 đứng trước ảnh 10. Chỉ xác nhận khi các ảnh khớp đúng lá. Nếu thiếu một số ở giữa, hãy tự gán từng ảnh.
- Bấm ảnh nhỏ để xem lớn. Lọc **Cần xem** để kiểm tra ảnh nhỏ, khung quá dài hay ảnh có dữ liệu EXIF. Cảnh báo chất lượng vẫn cho phép gửi. Tệp hỏng, trùng hoặc chưa có số phải được xử lý trước.
- Có thể gửi riêng một MP4 hoặc kèm ảnh trong cùng gói. Bấm **Đính kèm clip** ở mục **X1 · Vũ Công Người Brazil**. Nếu tự nén ZIP, đặt tên `X1.mp4` ở ngoài các thư mục đánh số. Tên X1 dành cho đúng nhân vật đeo khăn đỏ. [Xem cách duyệt và thử clip](CLIP-X1.md).
- Với đúng nhân vật X1, có thể chọn **Căn nhịp ra đòn** rồi dừng ở khung muốn khớp tiếng đánh. Bấm **Đánh dấu cú đánh** và **Xem đoạn đã chọn**. Việc này giữ nguyên MP4, kể cả phần âm thanh. Nếu không đặt mốc, game dùng từ đầu tệp. Mục này vẫn cho phép gửi nguyên bản khi trình duyệt thiếu bộ giải mã.
- Bấm **Tải tệp ZIP** rồi gửi `Meme-Duel-MD-01.zip` trong mục tải xuống. Trang không tự gửi. Đừng gửi lại gói hướng dẫn `Gom-anh.zip`.

Trang đổi tên trong gói theo số và giữ nguyên từng byte của ảnh, kể cả thông tin máy ảnh, vị trí hoặc hướng xoay nếu có. **Chỉ gửi ảnh được phép dùng và đã kiểm tra thông tin riêng tư.** Gửi kèm nguồn và điều kiện sử dụng trong tin nhắn nếu có. Đóng hoặc tải lại trang sẽ xóa lựa chọn trên trang. Tệp nguồn và ZIP đã tải vẫn nằm trên máy.

## Đội nhận ảnh

Từ thư mục gốc dự án, dùng Python 3 có Pillow hỗ trợ JPEG, PNG và WebP. Lệnh đầu chỉ kiểm tra và in báo cáo. Lệnh thứ hai in cùng kết quả dạng JSON. Lệnh cuối kiểm tra lại toàn bộ rồi mới lưu nếu đạt.

```powershell
python -B scripts/arena/ingest.py .\Meme-Duel-MD-01.zip
python -B scripts/arena/ingest.py .\Meme-Duel-MD-01.zip --json
python -B scripts/arena/ingest.py .\Meme-Duel-MD-01.zip --stage
```

- ZIP tự nén có thể chứa một thư mục bọc ngoài. Số được đọc ở đầu tên trước dấu chấm, dấu gạch dưới, dấu gạch nối hoặc khoảng trắng, hay từ tên thư mục chỉ gồm chữ số. Tên có thể dùng chữ hoa. Mọi số trên cùng đường dẫn phải khớp nhau.
- ZIP của trang có thêm `manifest.json` phiên bản 1 với mã đợt và một dòng cho từng ảnh. Mỗi dòng lưu `no`, `code`, `file`, `bytes`, `width`, `height`, `crc32`. Kích thước là số điểm ảnh trong tệp trước khi áp dụng hướng EXIF. Nếu có video, mục `film` lưu `file`, `bytes`, `crc32` và có thể có `impactMs` là số mili giây tính từ đầu đoạn phim. Với mốc hợp lệ, `--stage` tạo thêm `X1.json` gắn với SHA-256 của MP4. Mỗi mốc có thư mục duyệt riêng. Bản kê không lưu tên gốc hay đường dẫn máy người gửi. Khi có bản kê, mọi trường và toàn bộ danh sách phải khớp ZIP cùng [danh sách nhận ảnh](../../arena/data/art-inbox.json).
- Chỉ nhận ZIP chuẩn, không mã hóa, dùng STORE hoặc DEFLATE. Giới hạn 400 mục, 20 MiB mỗi ảnh, tối đa một clip 64 MiB, 256 MiB tổng ảnh và clip, 32 triệu điểm ảnh và 12.000 px mỗi chiều. Tệp hướng dẫn và một số tệp hệ thống thông dụng được đếm, bỏ qua và giới hạn dung lượng. Tệp ngoài danh sách, đường dẫn bất thường, liên kết, tỷ lệ nén quá cao, số sai, ảnh trùng hoặc không giải mã được sẽ làm cả gói bị từ chối.
- Mã thoát 0 là đạt, 2 là gói không hợp lệ. `--stage` tạo thư mục riêng `arena/local/anh-den/MD-01-<dấu-gói>/` với các ảnh nguyên byte mang tên chuẩn và `bao-cao.json`. Báo cáo có SHA-256 của từng ảnh và cảnh báo cần xem. Chạy lại cùng gói không ghi đè bản cũ.
- Công cụ **không tự đưa ảnh vào game**. Đội duyệt phải đối chiếu ý nghĩa meme, thông tin riêng tư, nguồn và quyền dùng. Hãy giữ gói nhận và báo cáo ở khu vực riêng. CRC32 và SHA-256 giúp đối chiếu nội dung, không xác nhận xuất xứ hay quyền sử dụng.

## Tạo lại bộ gửi và tự kiểm

```powershell
node scripts/arena/inbox/build.mjs
python -B scripts/arena/inbox/test_ingest.py
node scripts/arena/inbox/test.mjs
```

Bộ tạo dùng Node.js và tài nguyên cục bộ. Mặc định xuất bốn tệp vào `arena/out/guide/`. Có thể thêm `--output <thư-mục>` để tạo bản thử riêng. Chạy sau bước tạo JPEG trong `StreamingAssets/Art` để có hình đối chiếu cho các lá cần thay. Chỉ dùng ảnh công khai của bản game hiện tại. Các mục còn thiếu, đang chờ duyệt hoặc có `preview: false` không hiện ảnh mẫu.

Bài kiểm trình duyệt dùng Playwright và axe-core trong dự án, một trình duyệt Chromium cài sẵn và Python như trên. Có thể đặt biến môi trường `MEME_CHROMIUM` trỏ đến trình duyệt. Bài kiểm chạy với mạng tắt, mở riêng tệp HTML, kéo thư mục, thử xung đột và so SHA-256 sau khi đóng gói cả danh sách lẫn gói thiếu số. Dữ liệu thử dùng thư mục tạm của hệ điều hành. Kiểm tự động không thay thế việc đọc nội dung ảnh và dùng thử với người chơi.
