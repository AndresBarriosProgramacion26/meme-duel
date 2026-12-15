# Đối chiếu nguồn meme của 933 lá

**Chưa có đủ căn cứ để xác nhận cả 933 lá.** Trong kho Rust hiện hành, 319 mã có kết luận cũ **Đạt**, 19 mã đã mang đúng tên được đề nghị, 594 mã còn **Chưa xác nhận** và riêng **PK13** từng được đề nghị loại. Thiếu chứng cứ trong kho vẫn để ngỏ khả năng cộng đồng đã dùng meme đó.

Lần rà này đối chiếu văn bản, liên kết lưu trong repo và mã băm tệp WebP. Chưa mở lại các trang bên ngoài hay so bằng mắt từng hình với bài đăng. Kết luận cũ thuộc về [lượt đối soát trước](../cards/MEME-AUDIT.md). Mã băm khớp chỉ xác nhận hai tệp trùng dữ liệu.

## Mở bảng tra

Chạy từ gốc repo với Node.js 24 trở lên. Lệnh đầu tạo `arena/out/guide/Doi-chieu-meme.csv`. Lệnh thứ hai kiểm tra tệp vừa tạo còn khớp dữ liệu. Lệnh cuối kiểm tra mã băm các ảnh đã lưu bản gốc.

```sh
node scripts/arena/meme-evidence.mjs
node scripts/arena/meme-evidence.mjs --check
node scripts/arena/sources.mjs --inputs-only
```

CSV có một dòng cho mỗi mã. Trong Excel, chọn UTF-8 và dấu phẩy nếu dữ liệu dồn vào một cột. Những ô có nhiều URL dùng dấu `|` để phân cách. **41 dòng đầu** giữ thứ tự [đợt nhận ảnh MD-01](../../arena/data/art-inbox.json). Khi lọc xong, dùng cột **Mã nhận ảnh** để đối chiếu danh sách cũ. Tệp tạo cục bộ sẽ được ghi lại ở lần chạy sau.

## Đọc chứng cứ về câu đùa

[Chương trình](../../scripts/arena/meme-evidence.mjs) lấy mã đang dùng từ [kho Rust](../../arena/data/source.json), đối chiếu tên và ID với [bảng luật](../../arena/data/rules.tsv), rồi tra đúng mã trong [sổ meme](../cards/meme-registry.md) và bảng đối soát. Hai tài liệu cũ còn chứa lá đã rút. Cả 933 mã hiện tại đều khớp một dòng ở mỗi tài liệu.

| Dạng tư liệu trong CSV | Số mã | Nên kiểm gì tiếp? |
| --- | ---: | --- |
| Đối soát cũ có dẫn chứng | 338 | 319 mã Đạt và 19 mã đã đổi tên. Xem nội dung trang còn khớp tên, câu đùa và ảnh hiện hành không. |
| Đầu mối đối soát | 272 | Có liên kết từng được ghi để tra tiếp. Tìm dấu vết cộng đồng dùng lại đúng mẫu. |
| Trang trong hồ sơ | 87 | Có trang từ sổ meme hoặc chú thích của bản mở rộng. Phân biệt một đoạn phim, bản nhạc hay sự kiện gốc với bản chế. |
| Chỉ có trang ngữ cảnh | 8 | Xem bài giải thích có dẫn đến đúng biến thể của lá không. |
| Chỉ có trang ảnh | 204 | Ghi công giúp lần theo hình, kể cả hình cũ. Tìm bằng chứng riêng cho câu đùa. |
| Chỉ có danh sách hoặc tìm kiếm | 19 | Tìm bài đăng cụ thể trong bảng ghim, danh mục hoặc kết quả tìm kiếm. |
| Chỉ có mô tả | 4 | NG3 và X4–X6 có ghi nhận ảnh do người dùng gửi. Chưa có trang công khai gắn trực tiếp với tệp. |
| Xét lại tiêu chí meme | 1 | PK13 còn phụ thuộc luật Nghi lễ. Xem riêng trường hợp này trước khi quyết định. |

Mỗi mã chỉ vào một nhóm. Các cờ trong **Điểm cần rà** có thể trùng nhau. Cột **Lý do ghi trước đây** giữ ngữ cảnh của lần tra cũ. Ví dụ, MM-01 dẫn đến hồ sơ Huh Cat và có trang ảnh riêng. Với BD12, hồ sơ có bài về sự kiện nhưng ảnh vẫn đang chờ. Một mã có căn cứ về meme cũng có thể thiếu ảnh, như CE1-BR1, JJ5, PJ3, PN22 và US13.

## Các trường hợp nên xem trước

- **PK13 Tiến Hoá.** Hồ sơ cũ chỉ ra tên cơ chế và màn hình tiến hóa. Cần một bản chế hoặc cách dùng lại cụ thể. [Bản mở rộng 22](../cards/expansion-22.md) và [luật Nghi lễ](VIET-HIEU-UNG.md) giúp kiểm các lá liên kết trước khi đụng tới mã.
- **BR-12, BR-13, N4 và N22.** [Bản mở rộng 01](../cards/expansion-01.md) ghi rõ bốn ý tưởng sáng tác. Chẳng hạn, trang ảnh ba dấu hỏi của N4 chưa chứng minh câu “Hỏi Câu Nào Khó Câu Đó” từng được dùng lại. Với **BR-E1 đến BR-E5**, [bản mở rộng 03](../cards/expansion-03.md) nói về tên ghép tự đặt. BR-E5 vẫn có hồ sơ dẫn chứng về Chimpanzini Bananini. Bốn lá kia cần bằng chứng cho đúng kiểu ghép.
- **41 mã chỉ ghi khái niệm theo tên** ở sổ meme. Đối soát cũ đã tìm được dẫn chứng cho 14 mã. Lọc cờ **Mới có khái niệm theo tên** để xem 27 mã còn lại, chẳng hạn AH-E5, TG-18 và TL-03. Tương tự, trong 200 hồ sơ ghi `KĐ` (kinh điển), chỉ 133 mã còn thuộc nhóm chưa xác nhận.
- **GI10.** Bảng đối soát mô tả Nahida trong rừng. Ghi chú ứng viên trùng địa chỉ ảnh và trang nguồn lại nói Venti. Bản in thực tế là Nahida tóc bạc và trang phục xanh bên gốc cây. Ghi chú Venti không khớp bản in. Chưa có tệp nguồn trùng mã băm. **TG-14** cũng có trang nhưng thiếu bản gốc đối chiếu. Ghi chú cũ chê độ nét 315 × 315. Với **AH-15, SV-08, CE1-SV-E2 và RL16**, ứng viên từng bị đánh dấu cần xem lại. Kiểm bản đã nới viền trước khi kết luận còn mất chữ.
- **CK-01 và RL6.** Ghi chú mô tả ảnh chữ dựng lại. Tìm đúng ảnh hoặc lời chơi chữ được cộng đồng dùng lại. Riêng RL6 có video, nhưng tiêu đề một tập chưa cho biết câu đó có thành mẫu chế hay chưa.

## Căn ảnh mà không kéo nhòe

Giữ tranh vuông 600 × 600. Trong bản kiểm ngày 15/12 có 364 lá đặt ảnh chữ nhật lên một nền phẳng và 3 lá có phần mở rộng từ trước. Với `extend`, trình nhập [kiểm từng dòng RGBA](../../arena/src/art.rs) ở kích thước gốc trước khi thu phóng đồng đều và nén JPEG. [Nền giấy](../../arena/src/art/paper.rs) dùng màu chỉ định hoặc đo màu mép. Khoảng trống có thể còn thấy rõ khi ảnh quá ngang hoặc quá dọc. Màu nền không phục hồi chi tiết bị mất trong tệp gốc.

Năm mã AE-E4, CS12, GI4, TL-10 và SV-07 có `sourceRegion`. [Bước xuất ảnh để căn](../../scripts/arena/sources.mjs) lấy đúng khung đó ở độ phân giải nguồn. Phần giao diện điện thoại, bình luận bên phải SV-07 và các dải mờ đã có từ trước nằm ngoài khung được duyệt. Ảnh riêng cũ trên máy vẫn giữ cách căn đã lưu cho đến khi người chơi chọn **Bỏ mờ cũ** rồi lưu lại.

## Đọc chứng cứ về ảnh

Trong [kế hoạch ảnh](../../arena/data/illustrations.json), 26 lá chờ ảnh. Trong 907 lá có ảnh, 15 lá đang xin thay. Có 25 mã chờ vẫn giữ trang ảnh cũ. BD12 thiếu cả khóa ảnh lẫn dòng ghi công. Khi đọc cột **Trang ảnh ghi công**, luôn xem kèm **Trạng thái ảnh**.

- **897** ảnh có [tệp đối chiếu](../../arena/data/originals.json). Tra [ghi công](../../public/cards/credits.json) và [lịch sử ứng viên](../../public/cards/_candidates/) bằng khóa `art`. Có 34 khóa khác ID lá và 13 mã ghi công viết rút gọn. Cột **Ứng viên chưa đối chiếu** chỉ là gợi ý để tìm tiếp.
- **10** ảnh còn lại gồm GI10, TG-14, ba mảnh X4–X6 và năm lá Ngọt **NG1, NG3, NG8, NG10, CE1-NG1**. NG6 và NG7 đã truy đến cùng một ảnh. Năm lá Ngọt còn lại có trang ứng viên nhưng chưa nối được với tệp in. [Chú thích N5 và N6](../cards/expansion-07.md) phân biệt ảnh chụp trang tìm kiếm với ảnh NG3 người dùng gửi. Riêng NG8 đã có dẫn chứng về câu đùa trong đối soát cũ.
- **Giữ nguyên ảnh X1–X6.** Ghi công dẫn đến khung hình video cho X1–X3 và ghi rõ X4–X6 cắt từ bộ ảnh người dùng gửi. Khi xét nguồn, tìm đúng bản chế ghép sáu mảnh. Đừng thay bằng các điệu nhảy khác trong những lượt tìm ảnh cũ.
- **31 lá thuộc 13 nhóm trùng tệp.** Có 889 mã băm khác nhau trên 907 WebP đang dùng. MX1 và MX13–MX17 cùng một tệp, cần bằng chứng riêng cho từng câu. N13 và N14 có thể dùng chung một mẫu cho hai vế lời thoại. Trùng tệp không quyết định hai lá có trùng ý hay không.

Khi tìm được căn cứ tốt hơn, gửi mã lá, URL công khai, phần nào của trang cho thấy cộng đồng dùng lại câu đùa và ảnh hiện tại khớp hay lệch ở đâu. Ghi riêng điều chưa kiểm được. Dùng [mẫu góp ý](../../.github/ISSUE_TEMPLATE/de-xuat-la-bai.md) cho ý tưởng hoặc [hướng dẫn nhận ảnh](NHAN-ANH.md) cho tệp ảnh.
