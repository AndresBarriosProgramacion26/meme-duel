# Kiểm tra ngôn ngữ trên bản phát triển

Giao diện thử có 11 lựa chọn, mặc định tiếng Việt. Chọn **Ngôn ngữ** ở sảnh hoặc **Tạm dừng → Tùy chọn → Ngôn ngữ** trong ván. Bản Windows lưu lựa chọn trong hồ sơ. Bản web lưu trong trình duyệt. Gói Windows v0.1.1 trên GitHub vẫn dùng tiếng Việt.

## Khi sửa lời trong game Windows

1. Tìm cụm từ trong [bảng chung](../../arena/data/i18n/common.json), [giao diện](../../arena/data/i18n/unity-ui.json) hoặc [các câu của trận đấu](../../arena/data/i18n/events.json). Mỗi dòng theo thứ tự mã trong `locales`. Với bài học, giữ nguyên khóa, đáp án và mã nước đi trong từng `academy.json`.
2. Với một câu thay đổi theo trận, thêm trọn câu và khai báo kiểu từng tham số trong `parameters`. Tiếng Việt đánh số từ `{0}` theo thứ tự xuất hiện. Các tiếng khác có thể đảo vị trí nhưng phải giữ đủ biến. Chỉ dùng `raw` cho tên meme, tên bộ do người chơi đặt hoặc mã cần giữ nguyên. Dùng `num` cho số, `label` cho nhãn đã có bản dịch, `zone` cho ô trên bàn và `coin` cho kết quả tung đồng xu.
3. Chạy `node scripts/arena/languages.mjs`. Kiểm thư viện hiệu ứng sau khi đã dựng dữ liệu thẻ. Khi đổi ký tự, xem [cách tạo lại bộ phông](../../scripts/arena/fonts/README.md). Bản dựng Windows tự gọi `--unity` và chỉ nạp từ điển của tiếng được chọn.
4. Chạy bài thử dưới đây trên máy đã cài Unity và Rust.

```powershell
.\scripts\arena\build.ps1
.\scripts\arena\check-player.ps1 -Scenario languages -Label languages-review -Width 1366 -Height 768
```

Trong `arena/out/qa/languages-review`, xem `messages.tsv` để kiểm câu ghép, `labels.tsv` để so văn bản đầu vào và đầu ra, `overflow.tsv` để tìm nhãn quá chỗ. Đọc lại các ảnh chụp, nhất là đoạn chữ trên hình thẻ và nút tiếng Đức, Pháp. Bài thử tự đổi qua 11 ngôn ngữ, mở bài học, vào trận, chọn cách ra bài và kéo nút xuống sân. Nó còn kiểm tên thẻ trong nhật ký, hiệu ứng và công thức ghép. Các phép đo chỉ đại diện cho những màn đã mở.

## Khi sửa bản web

Giữ thuật ngữ chung với Windows. Văn bản thẻ riêng của web nằm trong [src/i18n](../../src/i18n). Khi đối chiếu mô tả, dùng đúng luật và chỉ số của từng phiên bản. Một số lá có chỉ số khác nhau giữa hai máy luật. Tên meme, mã thẻ, chữ trong ảnh và tên bộ người dùng tự đặt luôn giữ cách viết ban đầu.

```sh
npm run build:pages
node design/check-languages.mjs
node design/check-foil.mjs
node design/check-play.mjs
npm test
```

Các phép kiểm trình duyệt dùng Playwright. Bài kiểm ngôn ngữ mở trang đã đóng gói ở hai kích thước. Bài kiểm nhũ so lớp nền và chủ thể khi kéo, thả và bật giảm chuyển động. Bài kiểm chơi thử cả chuột và mô phỏng cảm ứng. Trước khi phát hành, cần người đọc thành thạo từng tiếng rà thêm lời ghép ít gặp, thử trên điện thoại thật và thử LAN giữa hai máy dùng hai ngôn ngữ khác nhau.
