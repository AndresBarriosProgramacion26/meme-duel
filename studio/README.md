# Meme Duel Studio

[Tài liệu tiếng Anh](README.en.md) · [Quy trình đóng góp](../CONTRIBUTING.md) · [Lõi thử Rust](sim/README.md)

Studio là một ứng dụng soạn thẻ độc lập, chạy trên máy trong trình duyệt. Mở **Meme-Duel-Studio.html** sau khi giải nén. Dùng Chromium, Firefox hoặc trình duyệt hỗ trợ WebAssembly và Web Worker. Không cần cài game hoặc chạy máy chủ. Mã Rust, bộ mẫu, phông chữ, công thức và khung in đều đi kèm. Chỉ các liên kết tư liệu do bạn chọn mở mới cần Internet.

## Tìm đúng meme

Mặc định kho mở 929 lá đang chơi. Chọn **Tạm rút** hoặc nhập đúng mã BR-12, BR-13, N4, N22 để xem bốn bản lưu riêng. Bốn mã này không có trong bộ mẫu và không mở nút đấu thử. Ghi chú, tên, mã và đề xuất cũ vẫn tra cứu được.

Gõ **Kẻ Nhảy Múa** hoặc `ke nhay mua` để tìm sáu mảnh Phong Ấn từ X1 đến X6. Gõ cả tên cũ, chẳng hạn **Tay Phải của Kẻ Nhảy Múa**, để chọn riêng X2. Trong **Đề xuất**, mở **Hồ sơ cũ và ghi công ảnh** để xem tên in trước đây.

Tìm **Ricardo Milos** sẽ thấy thêm phép trang bị US18. Trong mục **Đề xuất**, thẻ nguồn ghi riêng tình trạng câu đùa và độ khớp hình. Bấm vào hai mốc **Arisu** và **Flex Air** để đối chiếu. Riêng X1 có thêm liên kết **Dancin · Tham chiếu X1**. Bạn có thể [căn đoạn MP4 của mình trong game](../docs/rust/CLIP-X1.md). Bộ lọc **Khớp cả hai** yêu cầu có nguồn nhận diện lẫn hình khớp. Xem [quy ước nguồn](../docs/rust/NGUON-MEME.md) khi góp ảnh.

## Thử sửa một lá

1. Gõ `MM-01` hoặc `meo ha` ở **Kho bài**. Ghi lại công gốc rồi đổi sang 800. Bấm **Gốc** và **Bản thử** để đối chiếu.
2. Mở **Hiệu ứng** để tìm “rút”, “đổi thế” hoặc một tên hiệu ứng. Mỗi loại có danh sách riêng. Khi đổi loại, xem lại gợi ý của bộ luật trước khi bấm **Áp dụng gợi ý**. Đề nghị một cơ chế hoàn toàn mới ở ô cuối của **Đề xuất**.
3. Trong **Đấu thử**, chọn Mèo Meme đấu Ai Hỏi. Mỗi cặp gồm bốn ván. Máy đấu cả hai thứ tự đi trước trên lá gốc rồi làm lại trên bản thử với cùng mã xáo. Hai bản của MM-01 bên Mèo Meme cùng được thay. Đối thủ dùng nguyên bộ. Mở hai nhật ký để kiểm tra lúc lá được dùng.
4. Trong **Đề xuất**, giải thích vì sao sửa và cách đối thủ đáp trả. **Lưu nháp** cho phép tiếp tục sau, kể cả khi lá chưa hợp lệ. **Xuất đề xuất** tạo JSON cho người duyệt. Tệp chứa dữ liệu và cách lặp lại trận thử. Ảnh đi riêng.

Phím Ctrl + S lưu nháp, Ctrl + O mở tệp. Phím mũi tên chuyển mục khi đang chọn thanh soạn. Esc đóng hộp thoại. Có thể mở trực tiếp một lá bằng cách thêm `#MM-E1` sau tên tệp HTML. Đóng trang khi chưa lưu có thể làm mất thay đổi.

Bạn có thể lưu nháp khi đang nhập chỉ số, số cặp hoặc mã xáo. Hãy mở nháp bằng cùng bản Studio và hoàn tất các ô này trước khi đấu thử hoặc xuất đề xuất. Kiểm tra tệp JSON đã tải về trước khi đóng trang.

## Góp một meme khác

Trên bản thử, **MỚI** cho biết lá chưa có mã riêng. Hồ sơ gốc thuộc về mã mẫu. Studio nhắc bạn khi tên meme đã có trong kho hoặc tệp ảnh trùng khớp từng byte với ảnh đã ghi nhận. Nếu đang đề xuất một bản chế khác, hãy chỉ rõ điểm khác biệt. Khi đổi sang tệp ảnh khác hoặc gỡ ảnh, Studio sẽ gỡ luôn ghi công của ảnh cũ. Căn lại cùng tệp vẫn giữ ghi công.

Chọn một mẫu có hệ và cách gọi gần nhất rồi bấm **Đề xuất lá mới**. Mặt thử để trống ảnh. Đặt đúng tên meme gốc, dẫn đến **một ví dụ cộng đồng dùng lại** và giải thích câu đùa. Ảnh của người nổi tiếng, ảnh trong game hoặc tuyến nhân vật tự nghĩ chưa đủ để xác nhận một meme. Nguồn meme, nguồn ảnh và quyền dùng là ba việc người duyệt cần kiểm tra riêng. Với các mảnh Phong Ấn, giữ nguyên đúng sáu mặt, gửi góp ý ở Đề xuất.

**Căn ảnh** nhận PNG, JPEG, WebP tĩnh tối đa 20 MiB, 32 triệu điểm ảnh và 12.000 px mỗi chiều. Kéo bằng chuột hoặc dùng ba thanh trượt. Giữ trọn ảnh đặt tệp gốc vào ô vuông 600 × 600. Phần dư là màu phẳng. JSON chỉ chứa SHA-256, kích thước, nền và vị trí. Khi mở lại, chọn đúng tệp để khớp bản căn. Xem lại EXIF, khuôn mặt người ngoài cuộc, tài khoản và bình luận trước khi chia sẻ riêng. [Gom nhiều ảnh theo số](../docs/rust/NHAN-ANH.md) khi làm việc với đợt MD-01.

Đề xuất mới chạy dưới dạng thay từng bản của mã mẫu trong một thử nghiệm tách biệt. Nó giữ ID, hệ và ràng buộc nguyên liệu của mẫu. Số liệu này chưa dự báo được tác động khi thêm hẳn mã mới. Chỉ các hiệu ứng đã có trong lõi mới chạy được. 19 mã có điều kiện riêng chỉ nhận ghi chú. [Cách viết hiệu ứng mới](../docs/rust/VIET-HIEU-UNG.md) và [kịch bản kiểm tra](../docs/rust/KIEM-THU-THE.md) dành cho người làm luật.

## Dựng từ kho mã

Chạy từ gốc kho với Node.js 24 trở lên và Rust ổn định có đích `wasm32-unknown-unknown`. Nếu cần cài đích, dùng `rustup target add wasm32-unknown-unknown` trên toolchain ở ổ dữ liệu. Đặt thư mục bộ đệm theo [hướng dẫn Rust](sim/README.md).

```sh
npm ci
npm run studio -- --zip
```

Bản cộng đồng ở `arena/out/Meme-Duel-Studio.zip`. Mở `arena/out/studio/portable/Meme-Duel-Studio.html` để thử trực tiếp. Bản gọn sẵn sàng cho người đóng góp chọn ảnh tại máy. Gói cục bộ tùy chọn đọc bản in đã dựng từ game bằng `npm run studio -- --art --zip`. Kết quả ở `arena/out/Meme-Duel-Studio-Local.zip`, trang ở `arena/out/studio/local/`. Gói này chỉ dành cho việc đối chiếu nội bộ khi chưa rõ quyền dùng ảnh. Bản dựng liệt kê từng tệp cần đưa vào gói. Thư mục riêng của người chơi, ảnh gửi đến, đề xuất và clip không đi theo. Dùng `--offline` sau khi đã lưu các thư viện Cargo.

```sh
cargo test --locked --release --manifest-path studio/sim/Cargo.toml
node studio/sim/tests/wasm.mjs --all
node studio/test/packet.mjs
npx playwright install chromium-headless-shell
node studio/test/browser.mjs
```

Thêm `--art` ở lệnh cuối để kiểm tra bản cục bộ. Biến `STUDIO_BROWSER` nhận `chromium`, `firefox` hoặc `webkit` sau khi cài trình duyệt tương ứng của Playwright. Bài kiểm tra ngắt mạng, chạy các cỡ khung, kiểm tra bằng axe, chỉnh lá, đổi loại, xem nguồn, căn ảnh, xuất, mở lại và chạy lại ván. Kiểm tra tự động chưa thay thế thử nghiệm với người dùng trình đọc màn hình.

## Kiểm tra ảnh đã dùng

Studio dò tệp trùng từng byte với WebP đã duyệt hoặc JPEG 600 × 600 trong game. Ảnh nén lại có thể không trùng mã băm. Bản gọn và công cụ duyệt đọc [chỉ mục](../arena/data/studio-art.json) mà không cần thư mục Art. Chạy `node studio/art-index.mjs --check` để kiểm nguồn. Chỉ mục bản in đang chơi bỏ qua các mã chờ ảnh và mã tạm rút.

Studio còn kiểm tra riêng bốn lá đã tạm rút. Khi bạn nhập tên lá, tên meme hoặc tệp ảnh của một trong bốn lá đó, Studio nhắc mã cũ ngay dưới ô tên và trong mục **Đề xuất**. Việc dò tên có xét cách gõ bỏ dấu. Việc dò ảnh so mã băm của hai tệp WebP đã lưu cho mỗi lá. Studio không kèm theo các ảnh đã rút. Ảnh đã cắt, đã nén lại và câu đùa viết khác cần người duyệt đối chiếu trực tiếp.

Bạn vẫn có thể lưu bản nháp. Quy tắc trùng tên in trong Rust tiếp tục áp dụng khi xuất đề xuất. Hãy dẫn bằng chứng cộng đồng dùng meme trước khi gửi người duyệt. Công cụ `review.mjs` hiển thị cùng cảnh báo với ứng dụng.

Sau khi duyệt thay đổi ảnh hoặc khung cắt, người bảo trì dựng lại bản in rồi cập nhật chỉ mục từ gốc kho.

```sh
cargo run --locked --release -p meme-duel-arena --bin meme-lab -- art unity/MemeDuel/Assets/StreamingAssets/Art
node studio/art-index.mjs --write
node studio/art-index.mjs --check-art
```

Nếu nguồn đổi mà JPEG vẫn giữ nguyên, hãy kiểm lại tệp và vùng cắt trước khi cập nhật. Chỉ sửa ghi chú `memo` không làm đổi dấu vân tay ảnh.

## Duyệt độc lập

```sh
node studio/review.mjs De-xuat-MM-01.json
node studio/review.mjs De-xuat-moi-MM-01.json anh-goc.webp
```

Trình kiểm tra chỉ đọc. JSON có hai mục đích `draft` và `review`. Chỉ nhận `review`, giới hạn 64 KiB. Từ chối khóa trùng, trường lạ, mã duyệt, kết quả tự khai, tham số mô phỏng quá mức hoặc sai phiên bản. Dựng lại WASM từ nhánh tin cậy. Nếu người gửi dùng bản Rust khác, `--recheck` chạy trên bộ luật hiện tại và ghi rõ hai dấu vân tay. Chạy thành công xác nhận dạng tệp, tính hợp lệ theo luật và các ván được lặp lại. Đối chiếu SHA-256 chỉ xác nhận tệp giống bản đã chọn.

Nếu chỉ đổi tên lá hoặc ghi đề nghị cơ chế mới, hai bản vẫn dùng cùng luật. Loạt đấu khi đó chỉ để đối chứng. Khi chỉnh cả chỉ số và viết đề nghị, kết quả chỉ phản ánh những thay đổi mà lõi đã thực thi.

Người duyệt xem lý do và nguồn, kiểm tra cách chặn, hai lượt đi trước, số ván có thực sự dùng lá, các bộ dễ bị áp đảo và [mốc cân bằng](../docs/rust/CAN-BANG.md). Không dùng tỉ lệ thắng của vài cặp làm căn cứ duyệt. Không có lệnh tự nhập đề xuất vào game. Mọi thay đổi chính thức đi qua dữ liệu, kiểm thử, người phát triển và quy trình duyệt của dự án.

## Điểm sửa mã

| Việc | Tệp |
|---|---|
| Khung thẻ dùng cùng trò chơi | [card.js](../arena/print/card.js) và [card.css](../arena/print/card.css) |
| Giao diện, căn ảnh và so sánh ván | [ui](ui/) |
| Giới hạn tệp, kiểu dữ liệu, điều kiện gửi | [proposal.mjs](shared/proposal.mjs) |
| Các lựa chọn theo loại lá và bộ thử | [options.rs](sim/src/options.rs) |
| Hiệu ứng mới trong bộ luật | [Lõi Rust](../arena/core/) |
| Dựng, thử lại trên máy người duyệt | [build.mjs](build.mjs) và [review.mjs](review.mjs) |
