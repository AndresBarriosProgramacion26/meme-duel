# Đóng góp cho Meme Duel

<!-- languages -->
**Tiếng Việt** · [English](CONTRIBUTING.en.md) · [日本語](docs/i18n/ja/CONTRIBUTING.md) · [한국어](docs/i18n/ko/CONTRIBUTING.md) · [简体中文](docs/i18n/zh-Hans/CONTRIBUTING.md) · [繁體中文](docs/i18n/zh-Hant/CONTRIBUTING.md) · [Español (Latinoamérica)](docs/i18n/es-419/CONTRIBUTING.md) · [Português (Brasil)](docs/i18n/pt-BR/CONTRIBUTING.md) · [Français](docs/i18n/fr/CONTRIBUTING.md) · [Deutsch](docs/i18n/de/CONTRIBUTING.md) · [Italiano](docs/i18n/it/CONTRIBUTING.md)
<!-- /languages -->

[Chơi thử](README.md) · [Luật](docs/rust/LUAT.md) · [Trang cộng đồng](https://jamesteven404.github.io/meme-duel/#community) · [Discord](https://discord.gg/dYGuRfzauB) · [GitHub Discussions](https://github.com/JameSteven404/meme-duel/discussions)

## Chọn việc đầu tiên

[Xem việc dành cho người mới](https://github.com/JameSteven404/meme-duel/issues?q=is%3Aissue%20is%3Aopen%20label%3A%22good%20first%20issue%22) hoặc chọn một mẫu dưới đây nếu bạn đã có ý tưởng. Bạn có thể viết tiếng Việt hoặc tiếng Anh ngay trên GitHub mà không cần cài Git.

| Bạn muốn | Gửi gì để mọi người kiểm tra được |
|---|---|
| [Góp ý sau một ván](https://github.com/JameSteven404/meme-duel/issues/new?template=choi-thu.md) | Nêu một nước khó hiểu hoặc một điểm bạn thích. Có hai máy Windows? [Thử tạo phòng và nối lại](docs/rust/QA.md#thử-trên-hai-máy-riêng). |
| [Báo lỗi khi chơi](https://github.com/JameSteven404/meme-duel/issues/new?template=bao-loi.md) | Phiên bản, chế độ, các bước và kết quả. Che địa chỉ mạng và mã mời. |
| [Sửa một câu dịch](https://github.com/JameSteven404/meme-duel/issues/new?template=dich-thuat.md) | Ngôn ngữ, màn hình, nguyên văn và câu bạn đề xuất. |
| [Sửa nguồn hoặc ghi công](https://github.com/JameSteven404/meme-duel/issues/new?template=nguon-anh.md) | Mã lá in trên thẻ, liên kết gốc và mốc thời gian nếu là video. Chỉ gửi liên kết khi chưa rõ quyền dùng ảnh. |
| [Góp lá hoặc hiệu ứng](https://github.com/JameSteven404/meme-duel/issues/new?template=de-xuat-la-bai.md) | Meme gốc, một nước phối hợp và cách đối thủ có thể chặn. Có thể gửi kèm bản nháp từ Studio. |
| [Góp ý cân bằng](https://github.com/JameSteven404/meme-duel/issues/new?template=can-bang.md) | Mã lá, hai bộ bài, bên đi trước và tình huống khiến trận đấu lệch hẳn. |
| [Sửa mã nguồn](#làm-việc-với-mã-nguồn) | Chọn một hành vi cần sửa, mô tả cách kiểm tra trước và sau thay đổi trong pull request. |

Đội phát triển kiểm tra tương tác và chốt cân bằng. Bạn có thể hỏi về luật hoặc bàn ý tưởng trong [GitHub Discussions](https://github.com/JameSteven404/meme-duel/discussions) trước khi viết đề xuất.

Nếu bạn góp ý về cách lá hiển thị, hãy cho biết mã lá, góc kéo và bạn có bật **Giảm chuyển động** không. Có thể thử từ [bản Windows](https://github.com/JameSteven404/meme-duel/releases/latest). Khi thay ảnh công khai của SR hoặc UR, [kiểm tra vùng nhũ của chủ thể](scripts/arena/foil/README.md) trước khi gửi thay đổi.

## Mở xưởng thẻ

Dùng [Meme Duel Studio](studio/README.md) độc lập để thử thay chỉ số, cách gọi và hiệu ứng. **Đề xuất lá mới** dùng một mã làm mẫu. Ghi tên meme gốc, đưa ví dụ cộng đồng sử dụng và nêu tình huống phản đòn. Đính kèm JSON khi mở đề xuất. Giữ ảnh chưa rõ quyền và clip cá nhân ngoài kho công khai. Người duyệt dùng `node studio/review.mjs ten-tep.json` để chạy lại thử nghiệm từ mã nguồn đã kiểm tra.

### Bắt đầu bằng một meme đã có thật

Trước khi tạo thẻ, tìm cả tên từng dùng lẫn tên quốc tế. Chẳng hạn **Kẻ Nhảy Múa** trả về sáu mảnh, còn **Ricardo Milos** có thêm US18. Khi đề xuất đổi tên, giữ mã, hình và ván cũ. Đưa tên cũ vào [danh sách tra cứu](arena/data/print-aliases.json) và bổ sung phép thử tìm có dấu, không dấu và theo từng mã. Một cách gọi khác của cùng câu đùa có thể chỉ cần thêm tên tra cứu.

Gắn một nguồn giúp nhận ra bản gốc và một lần cộng đồng dùng lại meme. Ghi mốc nếu đó là video. Nêu chi tiết cần nhìn thấy trên mặt in. Khi chưa có đúng ảnh, gửi nguồn hoặc quy tắc trước và để trống ô ảnh. [Cách gửi theo số](docs/rust/NHAN-ANH.md) cho phép chọn nhiều tệp một lần. Việc dán đường dẫn vào Studio hay lưu ZIP trên máy chưa gửi đề xuất cho ai.

## Từ ý tưởng đến lá chính thức

1. **Tìm ý tưởng gần nhất** trong Kho bài hoặc [danh sách mã](arena/data/rules.tsv). Nếu đã có cùng meme, mô tả điểm muốn sửa và một tình huống mà phiên bản cũ xử lý chưa tốt. Một lá hoàn toàn mới vẫn có thể thử ở dạng bản nháp.
2. **Viết một nước đi cụ thể.** Nêu tên, loại, điều kiện, chi phí, mục tiêu, thời điểm xử lý, giới hạn mỗi lượt và điều gì xảy ra khi mất mục tiêu. Cho một ví dụ phối hợp và một cơ hội chặn. Chỉ số đề xuất có thể để trống.
3. **Thử trên nhánh riêng.** Gửi bản nháp kèm nguồn tham khảo và cách lặp lại tình huống. Có thể đóng góp luật trước khi có ảnh. Nêu rõ cơ chế nào cần viết thêm thay vì gắn nhãn một hiệu ứng có hành vi khác.
4. **Đội phát triển quyết định cân bằng.** Thành viên phụ trách luật kiểm tra cả hai lượt đi trước, bài trùng, vòng lặp, thông tin ẩn và các cặp bộ dễ áp đảo. Ghi mã phiên bản, bộ đối thủ, số ván, hạt giống và chỉ số trước/sau theo [cách đo của đội](docs/rust/CAN-BANG.md). Thắng vài ván với máy chưa đủ để kết luận.
5. **Đưa vào kho chính thức** bằng thay đổi dữ liệu có kiểm thử và đánh giá của người bảo trì. Bản nháp, kết quả mô phỏng và tệp đính kèm đều không tự sửa kho trò chơi. Để hoàn tác, giữ mã ổn định, ghi lại thay đổi và kiểm tra bản lưu cũ.

Ví dụ về đề xuất có thể xét ngay

> Khi quái cùng hệ vừa rời sân vì giao tranh, trả 500 LP để gọi một quái cấp 3 trở xuống từ mộ ở thế thủ. Mỗi tên lá chỉ dùng một lần mỗi lượt. Nếu mục tiêu rời mộ trước lúc xử lý thì không gọi quái. Có thể phối hợp với lá cần nguyên liệu. Đối thủ có thể loại mục tiêu khỏi mộ.

## Ảnh và nội dung

- Giữ được chất hài khi người đọc ở một nước khác. Tránh chuyện đùa dựa trên chủng tộc, sắc tộc, chế độ nô lệ hoặc miệt thị một nhóm.
- Không nhắm vào cá nhân bình thường hay bịa chuyện về người nổi tiếng. Nếu nhắc một vụ việc, đừng chế giễu nạn nhân, lấy tội danh làm trò cười hay cổ vũ phạm tội.
- Không gửi ảnh khiêu dâm, máu me thật hay hình của người riêng tư. Chỉ gửi ảnh bạn có quyền chia sẻ. Nếu chưa rõ quyền, gửi đường dẫn và mô tả. Ghi tác giả, trang gốc, điều khoản và phần đã chỉnh. Có thể báo sai nguồn hoặc yêu cầu gỡ bằng mã lá.
- Giữ tệp gốc. Ưu tiên đủ mặt, câu chữ và chi tiết gây cười. Ghi vị trí muốn căn trong khung vuông. Không vẽ lại chủ thể, kéo giãn hay chèn mép nhòe để lấp khung. Xem [hướng dẫn tìm và duyệt ảnh](scripts/images/README.md).

## Làm việc với mã nguồn

Tạo nhánh từ bản `main` mới nhất và chọn `main` làm nhánh đích khi mở PR. Bản thử trên web có hệ luật riêng. Mỗi PR nên giải quyết một thay đổi có thể thử và hoàn tác độc lập.

| Muốn sửa | Đọc và kiểm tra |
|---|---|
| Hiệu ứng, loại và chi phí | [Gán hiệu ứng](arena/data/rules.tsv), [kỹ năng](arena/core/src/skills.rs), [phân giải](arena/core/src/resolve.rs). Kiểm tra cả nước hợp lệ, nước bị cấm và nước phản ứng. |
| Bộ mẫu và bot | [Bộ mẫu](arena/data/presets.json), [chiến thuật](arena/data/strategy.tsv), [bot](docs/rust/BOT.md). So với cùng bộ, thứ tự và seed. |
| Trận đấu, lưu ván và mạng | [Góc nhìn](arena/core/src/view.rs), [phòng hai người](arena/room/README.md). Lõi Rust chỉ nhận quyết định hợp lệ, phát lại được từ seed. Không cho bot hay máy khách đọc tay đối thủ. |
| Hiển thị, âm thanh và chuyển động | [Client](unity/MemeDuel/Assets/Scripts/Client/), [tranh](unity/MemeDuel/Assets/Scripts/Illustrations/). Kiểm tra cửa sổ nhỏ, giảm chuyển động và tắt tiếng. Kèm ảnh so sánh không chứa dữ liệu cá nhân. |
| Web | [Mã nguồn](src/), [kiểm thử](tests/). TypeScript strict. Luật thuần trong `src/engine/` không phụ thuộc DOM, mạng hay `Math.random`. |

Chạy các lệnh liên quan ở thư mục gốc. Rust ổn định và Cargo đủ để sửa luật. [README](README.md) hướng dẫn dựng Windows.

```sh
cargo fmt --all -- --check
cargo clippy --locked --workspace --all-targets -- -D warnings
cargo test --locked --workspace --release
cargo run --release --locked -p meme-duel-core --example album_lines -- --check
```

Dữ liệu dùng chung và giao diện web cần Node.js 24 trở lên. Kiểm thử ảnh dùng thêm `ffmpeg` và `ffprobe` trong PATH.

```sh
npm ci
node scripts/arena/export.mjs --check
node scripts/arena/sources.mjs --inputs-only
node --test scripts/images/*.test.mjs
npm run typecheck
npm test
```

Giữ `.meta` của Unity cùng tệp nguồn. Tạo lại tệp sinh tự động từ nguồn. Đặt bản thử riêng ở `arena/local/` và bản dựng ở `arena/out/`. Không commit khóa, mã mời, bản lưu thật, ảnh chưa rõ quyền hoặc nhật ký có đường dẫn riêng.

## Tự kiểm trước khi gửi

[Chọn phép thử theo phần mình vừa sửa](docs/rust/QA.md). Nếu đổi ảnh hoặc điều kiện lọc kho, đo cả lần mở ngay từ sảnh và lần mở sau khi đọc menu. Nếu sửa mạng, thử hai vai chủ, khách và một lần nối lại. Trong báo cáo, tách kết quả hai tiến trình trên cùng máy khỏi thử nghiệm hai máy riêng.

Khi sửa bản dịch, giữ nguyên nhãn nút tiếng Việt kèm lời giải thích và các lệnh trong bản tiếng Anh. Kiểm tra liên kết bằng `node scripts/arena/community-docs.mjs`. Thêm `--write` để cập nhật thanh chọn ngôn ngữ sau khi thêm một bản dịch.

## Báo lỗi và đánh giá

[Viết báo lỗi](https://github.com/JameSteven404/meme-duel/issues/new?template=bao-loi.md) với phiên bản, mã lá, bộ bài, bước lặp lại và kết quả mong đợi. Nếu lỗi làm lộ dữ liệu, dùng mục báo cáo riêng trong Security nếu có. Chỉ mô tả tác động chung ở nơi công khai. Khi gửi PR, ghi lệnh đã chạy, kiểm thử còn thiếu và cách kiểm lại. Mã và nội dung chữ đóng góp theo [giấy phép dự án](LICENSE). Phông chữ, ảnh và âm thanh cần điều khoản riêng phù hợp.
