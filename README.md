# Meme Duel

<!-- languages -->
**Tiếng Việt** · [English](README.en.md) · [日本語](docs/i18n/ja/README.md) · [한국어](docs/i18n/ko/README.md) · [简体中文](docs/i18n/zh-Hans/README.md) · [繁體中文](docs/i18n/zh-Hant/README.md) · [Español (Latinoamérica)](docs/i18n/es-419/README.md) · [Português (Brasil)](docs/i18n/pt-BR/README.md) · [Français](docs/i18n/fr/README.md) · [Deutsch](docs/i18n/de/README.md) · [Italiano](docs/i18n/it/README.md)
<!-- /languages -->

**Đấu bằng meme.** Gọi Mèo “Hả?” để kéo Mèo Xoay Vòng Vòng ra sân. Dùng cả hai gọi Hoàng Thượng để tăng công cho cả đàn. Meme Duel là game thẻ bài mã nguồn mở về văn hoá Internet toàn cầu, với phần luật viết bằng Rust, bản Windows dựng bằng Unity và giao diện 11 ngôn ngữ.

**[Tải bản Windows x64](https://github.com/JameSteven404/meme-duel/releases/latest)** · [Chơi thử bản web](https://jamesteven404.github.io/meme-duel/home.html) · [Trang cộng đồng](https://jamesteven404.github.io/meme-duel/#community) · [Discord](https://discord.gg/dYGuRfzauB) · [GitHub Discussions](https://github.com/JameSteven404/meme-duel/discussions)

**Cùng làm game** · [Chọn việc cho người mới](https://github.com/JameSteven404/meme-duel/issues?q=is%3Aissue%20is%3Aopen%20label%3A%22good%20first%20issue%22) · [Hướng dẫn đóng góp](CONTRIBUTING.md)

Bạn có thể [thử một ván LAN trên hai máy](docs/rust/QA.md#thử-trên-hai-máy-riêng), [sửa một câu dịch](https://github.com/JameSteven404/meme-duel/issues/new?template=dich-thuat.md) hoặc [tìm nguồn cho một meme](https://github.com/JameSteven404/meme-duel/issues/new?template=nguon-anh.md). Muốn thử hiệu ứng mới? Dùng [Meme Duel Studio](studio/README.md) để soạn bản nháp. Đội phát triển kiểm tra tương tác và chốt cân bằng.

<img src="docs/community/field-sets.jpg" width="640" alt="Màn hình chọn bộ sân với bốn linh thú Turbo, Lân, Mực và Luna trên bệ riêng">

[Chơi ngay](docs/rust/CHOI-NGAY.md) · [Luật v2](docs/rust/LUAT.md) · [Lộ trình](docs/rust/LO-TRINH.md) · [Kiểm thử](docs/rust/QA.md) · [Bản đồ dự án](docs/BAN-DO.md)

## Chơi ngay trên Windows

**Bản 0.2.0** có tám linh thú và bốn bệ 3D theo sân. Vào **Linh thú → Bộ sân** để dùng trọn bộ hoặc ghép riêng. Giao diện mặc định là tiếng Việt. Chọn **VI · Tiếng Việt** trong sảnh để đổi ngôn ngữ. Khi đấu LAN, cả hai người cần dùng cùng phiên bản.

Trong **Assets** của bản phát hành, tải gói **Meme-Duel-Windows-x64** có đuôi `.zip`. Nhấp phải tệp ZIP, chọn **Extract All / Giải nén tất cả** vào một thư mục mới và đợi cửa sổ giải nén đóng. Mở **MemeDuel.exe** từ thư mục có **UnityPlayer.dll** bên cạnh. [Cách xử lý nếu thiếu tệp](docs/rust/CHOI-NGAY.md#khi-windows-báo-thiếu-unityplayerdll). Game chạy trực tiếp, không cần cài Rust hay Unity. Trong sảnh, vào **Hướng dẫn chơi** để tập ra bài hoặc **Đấu tự do → 4 bộ đủ ảnh** để chơi với máy.

## Chọn chỗ bắt đầu

| Bạn muốn | Bắt đầu từ đây |
|---|---|
| Lần đầu chơi trên Windows | Ở sảnh, chọn **HƯỚNG DẪN CHƠI**. [15 bài với 39 bước thực hành](docs/rust/HUONG-DAN-CHOI.md) được chia thành 3 cấp **Cơ bản**, **Phối hợp** và **Nâng cao**. Chọn sai thì thử lại ngay. Nhấn `H` để bật hoặc tắt gợi ý, `Esc` để về danh sách bài. Game nhớ bước bạn đang tập. |
| Chơi với máy trên Windows | Vào **Chơi cốt truyện** và dùng `H` để xem lời gợi ý đầu tiên. |
| Soi một lá | Vào **Kho bài → Phóng to** rồi giữ và kéo trên mặt thẻ. Bấm ngắn để lật. Nhũ đổi theo góc nghiêng. Bật **Giảm chuyển động** để dừng ánh tự chuyển. |
| Đọc hiệu ứng | **Kho bài → Phóng to → Xem trên sân** phát một ví dụ hợp lệ của từng lá. **Lá phối hợp** tìm các lá có liên hệ. |
| Tập một bộ | **Đấu tự do → Học cách đánh**. Mỗi bộ có bài tập mở màn và bản lưu riêng. Bạn có thể đánh tiếp với máy. |
| Xem chuyển động | **Xem triệu hồi** có 19 đoạn từ ván thật. Màn triệu hồi dùng chính mặt bài hoặc tranh 2D. Bàn cùng [tám linh thú và bốn bệ theo sân](docs/rust/LINH-THU.md) là 3D. |
| Xem cảnh thắng sáu mảnh | **Xem triệu hồi → Xem Phá Phong Ấn**. Từ **Clip X1 của bạn**, bạn có thể [đánh dấu khung va chạm trong MP4 của mình](docs/rust/CLIP-X1.md). |
| Đấu với bạn | [Tạo phòng hoặc vào phòng qua mạng riêng](docs/rust/LAN.md). Mỗi người chọn một bộ, một linh thú và nửa sân của mình. |
| Đối chiếu ảnh meme | Mở **Doi-chieu-meme.html** cạnh game. Tra mã, tìm tên meme, xem bản in và xuất góp ý cho nhiều lá trong một tệp. [Cách đọc hồ sơ](docs/rust/NGUON-MEME.md). |
| Soạn lá độc lập | [Meme Duel Studio](studio/README.md) chạy ngoại tuyến. Chọn một mẫu, thử hiệu ứng, so hai bản bằng máy rồi xuất đề xuất chờ duyệt. |
| Góp lá, đổi hiệu ứng, cân bằng | Đọc [quy trình đề xuất](CONTRIBUTING.md) và [kết quả 35 bộ](docs/rust/CAN-BANG.md). Ý tưởng cộng đồng được thử riêng trước khi nhà phát triển chốt thông số. |
| Làm giao diện web | Xem [bản thử TypeScript](design/) hoặc chạy `npx vite design` sau `npm ci`. Bản web và bản Windows có luật, dữ liệu lưu và tình trạng mạng riêng. |

**Nhánh `main`** có **929 lá đang chơi**, gồm 511 quái, 276 phép và 142 bẫy. Bốn mã tạm rút vẫn giữ trong [kho 933 hồ sơ](arena/data/meme-review.json) để tra cứu và đọc lại ván cũ. [Ảnh hưởng của lần thay bộ](docs/rust/CAN-BANG-TAM-RUT.md) đã được đo trên 30.720 cặp ván. Có 35 bộ mẫu, [4 bộ đủ ảnh đã đối chiếu](docs/rust/BON-BO.md), 8 tập truyện và 3 độ khó. Trong **Kho bài**, gõ tên meme hoặc mã lá rồi mở **Gốc meme** để xem nguồn. Có thể đấu với máy hoặc thử LAN. Đã thử hai tiến trình Windows và ghép máy chủ Linux trong WSL với bản chơi Windows trên cùng máy. Chưa xác nhận trên hai máy vật lý. Một số lá chờ đúng ảnh, vẫn xem được luật và sử dụng được trong trận.

Xem [bảng đối chiếu 35 bộ](docs/rust/DOI-CHIEU-BOT.md) để biết mỗi mức máy chơi tốt với bộ nào và cách một lá hỗ trợ thay đổi tỉ lệ gom đủ sáu mảnh. Dùng `node scripts/arena/balance-book.mjs` rồi mở `arena/out/guide/Can-bang.html` để lọc từng đối thủ mà không cần dựng game.

### Nhận đúng sáu mảnh

Gõ **Kẻ Nhảy Múa** hoặc **Vũ Công Người Brazil** để thấy X1–X6. Đây là cùng sáu lá. Gõ **Ricardo Milos** để xem thêm lá Trang Bị US18. Chỉ sáu mã X, tính trên tay và ngửa trên sân của bạn, mới [hợp thành Phong Ấn](docs/rust/PHONG-AN.md). Lá úp, bản trùng và US18 không cộng thêm mảnh.

**Đã khớp** trong kho có 649 lá đã xác nhận cả meme và ảnh. 133 lá đang chờ đúng tư liệu. Bạn có thể [gửi một ZIP theo số](docs/rust/NHAN-ANH.md), kèm nguồn và mốc của clip nếu có. Hãy giữ nguyên hình gốc khi góp ảnh.

## Chạy thử phần luật

Chỉ cần Rust ổn định và Cargo. Lệnh này dùng bộ dữ liệu trong Git và chạy độc lập với Unity.

```sh
cargo test --locked -p meme-duel-core
cargo run --locked --release -p meme-duel-core --example album_lines -- --check
```

## Dựng bản Windows

Dùng Windows x64, Rust, Node.js 24 trở lên, PowerShell và Unity Editor **6000.3.30f1** có hỗ trợ build Windows. Đóng dự án đang mở trong Editor trước khi chạy batch. Mở PowerShell ở thư mục gốc repo.

```powershell
npm ci
npx playwright install chromium
.\scripts\arena\build.ps1
.\arena\out\Windows\MemeDuel.exe
```

Nếu Unity nằm ngoài thư mục Hub mặc định, truyền `-Unity 'đường-dẫn-tới-Unity.exe'`. Dùng `-StageOnly` để tạo DLL, bản in và dữ liệu Unity mà chưa mở Editor. `arena/out/Windows/Choi-ngay.html` là hướng dẫn đi kèm. Để chuyển máy, chạy `.\scripts\arena\build.ps1 -ReleaseZip`. Lệnh này dựng vào một thư mục phát hành mới, kiểm nội dung rồi tạo `arena/out/Meme-Duel-Windows.zip`. Giải nén toàn bộ gói trên mỗi máy. Vào **Đấu với bạn** và kiểm tra hai bên có cùng mã **BẢN** trước khi tạo phòng. [Cách kiểm tra trên hai máy](docs/rust/LAN.md).

## Tìm đúng phần cần sửa

| Thành phần | Nơi bắt đầu |
|---|---|
| Lượt, chi phí, chuỗi, kết quả và thông tin ẩn | [Luật Rust](arena/core/src/) · [Các hiệu ứng](arena/core/src/skills.rs) · [Góc nhìn](arena/core/src/view.rs) |
| Loại, vai trò, chỉ số và bộ mẫu | [Quy tắc từng mã](arena/data/rules.tsv) · [Bộ mẫu](arena/data/presets.json) · [Lối chơi](arena/data/strategy.tsv) |
| Đối thủ và hướng dẫn | [Máy chọn nước](docs/rust/BOT.md) · [Gợi ý tám tập](docs/rust/GOI-Y-CHUONG.md) |
| Giao diện, chuyển động và âm thanh | [Unity](unity/MemeDuel/Assets/Scripts/) · [Nguồn Blender](arena/blender/) · [Nhận diện](arena/brand/) |
| Bản Windows, đồng bộ và tốc độ | [Kiểm thử](docs/rust/QA.md) · [Đo kho](docs/rust/HIEU-NANG-KHO.md) · [Công cụ](docs/rust/REFRAME-TOI-UU.md) · [Chơi khác mạng](docs/rust/CHOI-VOI-BAN.md) |
| Ảnh, mẫu in và ghi công | [Kiểm nguồn](scripts/images/README.md) · [Khung lá](arena/print/) · [Ghi công](docs/rust/credit/Ghi-cong.md) |

## Cộng đồng và giấy phép

[Gửi lỗi hoặc đề xuất](https://github.com/JameSteven404/meme-duel/issues/new/choose). Đừng đưa tệp lưu cá nhân, thông tin nhận diện hay mã phòng lên issue. Người có quyền với hình ảnh có thể yêu cầu sửa ghi công hoặc gỡ ảnh bằng mã lá và nguồn.

Mã nguồn và nội dung chữ của dự án dùng [GNU AGPL v3](LICENSE). Phông chữ và hình ảnh đi kèm có thông tin nguồn và điều khoản riêng. Dự án do cộng đồng thực hiện, độc lập với Konami và Yu-Gi-Oh!.
