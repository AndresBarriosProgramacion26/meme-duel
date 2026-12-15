# Meme Duel · Tìm đúng meme, căn ảnh và gửi clip gốc

## Khi bạn bảo “lá này trông sai”, sai ở đâu?

- **Reconciliation** · Xem cả ảnh vẫn chưa thấy câu đùa. Lá N19 hỏi ai thắng nếu 100 người đấu với một con khỉ đột. Ảnh cũ chỉ có con vật trong tự nhiên.
- **Region** · Mở tệp thì đọc đủ câu, lên mặt bài lại mất dòng cuối. Lúc này hãy kiểm tra phần ảnh nằm trong khung.
- **Marker** · Đúng vũ công, đúng động tác, nhưng tiếng đánh vang lên khi nhân vật còn lấy đà. Hãy kiểm tra mốc đã chọn trong MP4.

**Hãy nhận diện trước khi căn ảnh** vì đổi khung cũng không thể làm hiện ra vế “100 người” bị thiếu. N19 đã có nguồn cho câu đùa và vẫn mang nhãn **Chờ ảnh**. Vào **Kho bài → Gốc meme**, đọc dấu hiệu nhận diện rồi mới chọn tệp. Bộ lọc **Đã khớp** chỉ hiện những lá có nguồn xác nhận meme và có hình đúng bản đã duyệt. Quyền dùng tệp cần kiểm riêng.

## 12 thuật ngữ xếp theo mức ảnh hưởng đến bản chơi

| Thuật ngữ và nơi dùng | Nghĩa trong Meme Duel | Ví dụ giao việc |
| --- | --- | --- |
| 1. **Reconciliation** · [OpenRefine](https://openrefine.org/docs/manual/reconciling) | Đối chiếu từng lá với tư liệu bên ngoài để tìm đúng meme mà lá nhắc đến. | “Tra N19, dẫn bài đăng có câu hỏi rồi kiểm riêng xem ảnh có giữ được hai phía hoặc câu hỏi ấy không.” |
| 2. **Visual template** · [Social Meme-ing](https://aclanthology.org/2024.naacl-long.166/) | Mẫu hình giữ những nét người xem vẫn nhận ra dù câu chữ thay đổi. | “Ở LK-17, tìm cặp chó một to một nhỏ của Swole Doge vs. Cheems, giữ đủ cả hai.” |
| 3. **Template instance** · [A Template Is All You Meme](https://aclanthology.org/2025.naacl-long.525/) | Mỗi bản chế dùng lại mẫu hình với nhân vật, câu chữ hoặc tình huống riêng. | “CE1-VT4 dùng bố cục từ chối rồi đồng ý của Drakeposting. Tìm đúng bản có Ina trong cả hai ô.” |
| 4. **Provenance** · [W3C PROV](https://www.w3.org/TR/prov-overview/) | Lịch sử tệp cho biết tác giả, nơi đăng và những lần chỉnh sửa. | “Với MM-11, gửi nơi đăng cảnh mèo Minette gật theo nhạc. Ghi rõ nếu bạn chỉ tìm được bản ghép nhạc đăng lại.” |
| 5. **Rights Usage Terms** · [IPTC Photo Metadata](https://www.iptc.org/std/photometadata/specification/IPTC-PhotoMetadata) | Điều kiện sử dụng cho biết bạn được phép dùng ảnh vào việc gì và cần làm gì khi chia sẻ. | “Ghi tên cần ghi công, nơi nêu điều kiện và phạm vi được chia sẻ. Đánh dấu phần chưa rõ trước khi phát hành.” |
| 6. **Persistent identifier** · [DOI](https://www.doi.org/the-identifier/what-is-a-doi/) | Mã cố định giúp tìm lại đúng lá kể cả sau khi tên in đã đổi. | “Chỉ đổi tên hiển thị của X1–X6. Giữ từng mã lá, ID trong bản lưu, hình gốc, chỉ số và hiệu ứng.” |
| 7. **Non-destructive editing** · [Photoshop](https://helpx.adobe.com/photoshop/desktop/create-manage-layers/create-layer-compositions/non-destructive-editing-techniques.html) | Bạn có thể chỉnh lại hoặc hoàn tác mà vẫn giữ nguyên dữ liệu ảnh gốc. | “Trong **Căn ảnh**, lưu cách đặt ảnh riêng cho lá, rồi thử **Đặt lại** để kiểm tra bản in cũ.” |
| 8. **Region** · [IIIF Image API](https://iiif.io/api/image/3.0/) | Đây là vùng được lấy ra từ ảnh nguồn để hiển thị. | “So **Trọn ảnh** với **Lấp khung** trên lá. Nếu mất chữ, mặt hoặc nhãn ở góc, thu nhỏ và căn tay trong vùng đã duyệt.” |
| 9. **Marker** · [Adobe Premiere](https://helpx.adobe.com/premiere/desktop/organize-media/apply-labeling/overview-of-markers.html) | Một dấu thời gian chỉ đúng khoảnh khắc quan trọng trong clip. | “Dừng ở khung X1 chạm đích, lùi hoặc tới một khung để kiểm tra, rồi khớp cú đánh với giây 8,00 của cảnh thắng.” |
| 10. **Clip.source_range** · [OpenTimelineIO](https://opentimelineio.readthedocs.io/en/latest/tutorials/time-ranges.html) | Khoảng phát tính trên tệp gốc cho biết đoạn nào sẽ xuất hiện trong cảnh. | “Nếu cú đánh ở giây 8,20, thử đoạn từ 3,00 đến 8,34 khi tệp đủ dài. Giữ nguyên tốc độ và tệp gốc.” |
| 11. **Payload manifest** · [BagIt, RFC 8493](https://www.rfc-editor.org/rfc/rfc8493.html) | Bản kê ghi tên từng tệp trong gói và mã kiểm tra đi kèm. | “Đối chiếu `manifest.json` do trang Gom ảnh tạo với số thứ tự, mã lá và tệp trong ZIP. Kiểm riêng `X1.mp4` nếu có.” |
| 12. **Fixity** · [Digital Preservation Coalition](https://www.dpconline.org/handbook/technical-solutions-and-tools/fixity-and-checksums) | Đây là khả năng xác nhận tệp vẫn nguyên vẹn đến từng byte kể từ lần kiểm trước. | “So SHA-256 của clip nhận được với bản đã căn. Nếu khác, kiểm lại mốc cú đánh trên đúng tệp.” |

## Ba nghề giải quyết những việc tương tự

- **Thư viện** lập hồ sơ tên chuẩn để tìm cùng một tác phẩm dưới nhiều tên. Trong game, áp dụng *Reconciliation* khi tra tên và giữ *Persistent identifier* cho lá. Nhiều bản chế có thể trùng tên nên vẫn cần chỉ ra chi tiết riêng của từng *Template instance*.
- **Kho lưu trữ ảnh** giữ hồ sơ bàn giao. Tách riêng *Provenance*, *Rights Usage Terms* và *Fixity* trong hồ sơ ấy. Hai tệp giống hệt nhau vẫn có thể cùng chứa bức ảnh sai cảnh.
- **Phòng dựng phim** căn hình theo tiếng bằng *Marker* và *Clip.source_range*. Trong Meme Duel, Rust đã xác nhận đủ sáu mảnh trước khi Unity diễn cảnh. Dù clip hỏng hay người chơi bỏ qua, kết quả ván vẫn giữ nguyên.

## Những điều dễ quên khi góp ảnh và clip

### Căn ảnh riêng trên máy

Ở **Kho bài → Căn ảnh**, bấm **Chọn tệp…** nếu muốn dùng ảnh riêng. Chọn **Trọn ảnh**, kéo và lăn chuột để căn, xem mặt bài rồi bấm **Lưu ảnh**. Game giữ nguyên tệp nguồn. Muốn bỏ bản riêng, chọn **Đặt lại → Khôi phục bản in**. Với sáu mảnh, tìm **Ricardo Milos** để đối chiếu tên **Vũ Công Người Brazil**, khăn đỏ và nụ cười của X1.

### Căn clip trong game

Vào **Xem triệu hồi → Clip X1 của bạn → Chọn MP4**. Chọn tệp trên máy có đúng vũ công đeo khăn đỏ như X1. Ưu tiên MP4 H.264, tối đa 1080p và 64 MiB.

Dùng phím cách để dừng, mũi tên trái và phải để dịch từng khung. Chọn mốc từ giây 0,30 trở đi. Nếu được, chừa 0,14 giây sau cú đánh để chuyển cảnh tự nhiên hơn. Bấm **Áp dụng và xem**. Khi bật **Giảm chuyển động**, nút là **Áp dụng clip**. Lựa chọn này chỉ ở máy bạn đến khi thoát game. Chọn **Chỉ dùng sáu lá** để trở về bản in.

### Góp tệp theo số đã phát

Mở `Gom-anh.html`, dùng số thứ tự (STT) đã phát của đợt MD-01. Mỗi số nhận một ảnh tĩnh JPG, PNG hoặc WebP tối đa 20 MiB. Tổng ảnh và clip tối đa 256 MiB.

N19 ở dòng **108**, nên ảnh PNG là `108.png`. Dòng **100** là lá mèo MM-13. Bỏ qua **03** đang giữ chỗ. Một ảnh đúng số cũng đủ gửi, cứ để trống các số còn thiếu.

Mốc trong game không tự chuyển sang ZIP. Để gửi cả mốc, dùng **Đính kèm clip → Căn nhịp ra đòn → Đánh dấu cú đánh** ngay trên trang. Chọn **Tải tệp ZIP**, tự gửi `Meme-Duel-MD-01.zip` và ghi nguồn, điều kiện sử dụng trong tin nhắn. Nếu tự nén, đặt `X1.mp4` ở ngoài các thư mục đánh số.

**Xem lại toàn bộ tệp trước khi gửi** vì ảnh trong ZIP có thể còn dữ liệu vị trí chụp. Game tắt tiếng clip theo mặc định. Người nhận ZIP vẫn có toàn bộ MP4, kể cả âm thanh và cảnh ngoài đoạn đã chọn. Chỉ gửi những tệp bạn được phép chia sẻ.

### Nếu bạn chỉ muốn góp nguồn

Trong `Doi-chieu-meme.html`, chọn **Góp ý cho lá này → Bổ sung nguồn**, ghi mốc và liên kết rồi bấm **Ghi vào danh sách**. Vào **Góp ý đã ghi → Xuất tệp góp ý** trước khi đóng trang. Gửi tệp JSON này riêng.

## Yêu cầu viết lại

### Tiếng Việt

Đối chiếu từng lá với đúng bản meme cộng đồng đã dùng. Ghi nguồn, dấu hiệu nhận ra bản chế và điều kiện sử dụng riêng cho từng tệp. Chỉ lấy ảnh và clip thật đang có. Thiếu đúng bản thì để chờ, đừng vẽ thêm hay thay nhân vật. Với X1–X6, chỉ sửa tên hiển thị. Giữ đủ sáu mã lá, ID trong bản lưu và hình gốc.

Cho người chơi căn khung thủ công, giữ đủ mặt và chữ. Lưu riêng để có thể trở về bản in. Dùng mốc người chơi chọn trong MP4 của X1 để khớp cú đánh với giây 8,00 của cảnh thắng. Clip chọn trong game chỉ dùng cho phiên hiện tại. Thiếu clip thì dùng sáu lá. Khi góp tư liệu, gửi một ZIP theo STT đã phát, giữ các khoảng trống và bỏ qua 03. Nếu góp clip, đặt `X1.mp4` ở gốc gói. Đối chiếu bản kê nếu có và kiểm tra tệp còn nguyên trước khi duyệt nội dung.

### English

Match each card to a documented meme template and the specific version the community used. Record the provenance, identifying details and usage terms of each file separately. Use only existing images and footage on hand. Leave missing artwork pending. Do not invent a replacement character or redraw the scene. For X1–X6, change only the display names. Keep all six card codes, persistent IDs and original images.

Let players frame each image manually without losing faces or captions. Save edits separately and keep the original print recoverable. Use a marker in the local X1 MP4 to line up the hit with the 8.00-second mark in the victory scene. Keep that choice local to the game session and show the six prints if the clip is unavailable. For contributions, send one ZIP using the assigned row numbers. Preserve gaps, skip reserved row 03 and place the optional `X1.mp4` at the archive root. Check the manifest when present and verify file integrity before reviewing the content.

## Khi nhìn mờ dù hai tệp cùng bề ngang

Có ba điểm cần đối chiếu. Mở bản người góp gửi ở 100%, mở bản vuông trong `StreamingAssets/Art` rồi đặt cạnh đúng vùng ảnh trong `StreamingAssets/Print`. Với ảnh 600 × 600, vùng này bắt đầu ở x = 30, y = 122 trong bản in 660 × 1.062. Nếu cả ba đã mềm, cần nguồn tốt hơn. Nếu chỉ phần hai bên bị nhòe, mở lại cách đặt nền. Nếu cả mặt in mất nét ngang, hãy kiểm tọa độ theo pixel của thiết bị.

Ở tỉ lệ in 1,5 lần, mốc 81 px của CSS rơi đúng vào 121,5 px. Trình duyệt nội suy hai hàng liền nhau. [Mẫu in](../../arena/print/sheet.html) dời riêng ô ảnh 1/3 px CSS. [Kiểm tra bố cục](../../arena/print/card.js) chặn sai kích thước lúc in. [Phép đo sau in](../../scripts/arena/check-prints.mjs) dùng Chromium đọc từng cặp JPEG ở kích cỡ thật, bỏ qua lá chưa có ảnh và phần khung. Dùng các lệnh sau khi đã dựng dữ liệu, Art và Print.

```powershell
node scripts/arena/check-prints.mjs
node scripts/arena/check-prints.mjs --codes MM-E1,X1,X2
node scripts/arena/check-prints.mjs --assets arena/out/Windows/MemeDuel_Data/StreamingAssets
```

Mỗi mặt có 37 × 37 mẫu. So độ sáng của bản in với hàng đúng và với trung bình của hai hàng kề nhau. `highMAE` lấy trung bình trị tuyệt đối sai số trên các điểm có độ chênh giữa hai hàng lớn hơn 60/255. Phép đo này chỉ kiểm xem quá trình in có làm lệch hình. Nó không đánh giá đúng meme, độ phân giải thật của ảnh gốc hay hình ở mức thu nhỏ trên bàn.

| Đợt kiểm | Mặt | Điểm tương phản cao | Sai số trung bình so với hàng gốc |
|---|---:|---:|---:|
| Trước khi căn hàng | 791 | 12.396 | 47,79 |
| Căn hàng, giữ đúng các tệp Art vừa so | 791 | 12.396 | 1,69 |
| Bản Windows sau khi dàn riêng sáu ảnh | 797 | 12.452 | 1,69 |

So sánh trước và sau loại PT4, Q2, AE-05, AH-E1, CK-12 và CS19 vì sáu lá này thay nền hoặc vị trí. Kiểm riêng chúng bằng mắt. Sau khi duyệt thay đổi JPEG, cập nhật [chỉ mục dành cho Studio](../../studio/README.md) để công cụ nhận ra cả bản góp bị trùng.
