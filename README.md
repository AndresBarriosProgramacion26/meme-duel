# Meme Duel

Tiếng Việt · [English](README.en.md) · [Cách đóng góp](CONTRIBUTING.md) · [Luật v2](docs/rust/LUAT.md)

**Đấu bằng meme.** Gọi Mèo “Hả?” để kéo Mèo Xoay Vòng Vòng ra sân, dùng cả hai để gọi Hoàng Thượng rồi xem các mèo còn lại được tăng công. Meme Duel là một game thẻ bài cộng đồng về văn hoá Internet toàn cầu, với giao diện tiếng Việt.

## Chọn chỗ bắt đầu

| Bạn muốn | Bắt đầu từ đây |
|---|---|
| Chơi với máy trên Windows | [Dựng bản chơi](#dựng-bản-windows). Vào **Chơi cốt truyện** và dùng `H` để xem lời gợi ý đầu tiên. |
| Đọc hiệu ứng | **Kho bài → Phóng to → Xem trên sân** phát một ví dụ hợp lệ của từng lá. **Lá phối hợp** tìm các lá có liên hệ. |
| Tập một bộ | **Đấu tự do → Học cách đánh**. Mỗi bộ có bài tập mở màn và bản lưu riêng. Bạn có thể đánh tiếp với máy. |
| Xem chuyển động | **Xem triệu hồi** có 19 đoạn từ ván thật. Màn triệu hồi dùng chính mặt bài hoặc tranh 2D. Bàn và [bốn linh thú](docs/rust/LINH-THU.md) là 3D. |
| Căn clip của X1 | **Xem triệu hồi → Clip X1 của bạn**. [Dùng MP4 cục bộ, tua từng khung và xem cảnh thắng](docs/rust/CLIP-X1.md) với bộ sáu ảnh gốc. |
| Đấu với bạn | [Tạo phòng hoặc vào phòng qua mạng riêng](docs/rust/LAN.md). Mỗi người chọn một bộ, một linh thú và nửa sân của mình. |
| Đối chiếu ảnh meme | Mở **Doi-chieu-meme.html** cạnh game. Tra mã, tìm tên meme, xem bản in và xuất góp ý cho nhiều lá trong một tệp. [Cách đọc hồ sơ](docs/rust/NGUON-MEME.md). |
| Soạn lá độc lập | [Meme Duel Studio](studio/README.md) chạy ngoại tuyến. Chọn một mẫu, thử hiệu ứng, so hai bản bằng máy rồi xuất đề xuất chờ duyệt. |
| Góp lá, đổi hiệu ứng, cân bằng | Đọc [quy trình đề xuất](CONTRIBUTING.md) và [kết quả 35 bộ](docs/rust/CAN-BANG.md). Ý tưởng cộng đồng được thử riêng trước khi nhà phát triển chốt thông số. |
| Làm giao diện web | Xem [bản thử TypeScript](design/) hoặc chạy `npx vite design` sau `npm ci`. Bản web và bản Windows có luật, dữ liệu lưu và tình trạng mạng riêng. |

**Nhánh `rust/arena`** có **929 lá đang chơi**, gồm 511 quái, 276 phép và 142 bẫy. Bốn mã tạm rút vẫn giữ trong [kho 933 hồ sơ](arena/data/meme-review.json) để tra cứu và đọc lại ván cũ. [Ảnh hưởng của lần thay bộ](docs/rust/CAN-BANG-TAM-RUT.md) đã được đo trên 30.720 cặp ván. Có 35 bộ mẫu, [4 bộ đủ ảnh đã đối chiếu](docs/rust/BON-BO.md), 8 tập truyện và 3 độ khó. Trong **Kho bài**, gõ tên meme hoặc mã lá rồi mở **Gốc meme** để xem nguồn. Có thể đấu với máy hoặc thử LAN. Đã thử hai tiến trình Windows và ghép máy chủ Linux trong WSL với bản chơi Windows trên cùng máy. Chưa xác nhận trên hai máy vật lý. Một số lá chờ đúng ảnh, vẫn xem được luật và sử dụng được trong trận.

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
.\scripts\arena\build.ps1 -ReleaseZip
.\arena\out\Windows\MemeDuel.exe
```

Nếu Unity nằm ngoài thư mục Hub mặc định, truyền `-Unity 'đường-dẫn-tới-Unity.exe'`. Dùng `-StageOnly` để tạo DLL, bản in và dữ liệu Unity mà chưa mở Editor. `arena/out/Windows/Choi-ngay.html` là hướng dẫn đi kèm. Khi chuyển máy, giải nén **cả** `arena/out/Meme-Duel-Windows.zip` vào một thư mục.

## Tìm đúng phần cần sửa

| Thành phần | Nơi bắt đầu |
|---|---|
| Lượt, chi phí, chuỗi, kết quả và thông tin ẩn | [Luật Rust](arena/core/src/) · [Các hiệu ứng](arena/core/src/skills.rs) · [Góc nhìn](arena/core/src/view.rs) |
| Loại, vai trò, chỉ số và bộ mẫu | [Quy tắc từng mã](arena/data/rules.tsv) · [Bộ mẫu](arena/data/presets.json) · [Lối chơi](arena/data/strategy.tsv) |
| Đối thủ và hướng dẫn | [Máy chọn nước](docs/rust/BOT.md) · [Gợi ý tám tập](docs/rust/GOI-Y-CHUONG.md) |
| Giao diện, chuyển động và âm thanh | [Unity](unity/MemeDuel/Assets/Scripts/) · [Nguồn Blender](arena/blender/) · [Nhận diện](arena/brand/) |
| Ảnh, mẫu in và ghi công | [Kiểm nguồn](scripts/images/README.md) · [Khung lá](arena/print/) · [Ghi công](docs/rust/credit/Ghi-cong.md) |

## Cộng đồng và giấy phép

[Gửi lỗi hoặc đề xuất](https://github.com/JameSteven404/meme-duel/issues/new/choose). Đừng đưa tệp lưu cá nhân, thông tin nhận diện hay mã phòng lên issue. Người có quyền với hình ảnh có thể yêu cầu sửa ghi công hoặc gỡ ảnh bằng mã lá và nguồn.

Mã nguồn và nội dung chữ của dự án dùng [GNU AGPL v3](LICENSE). Phông chữ và hình ảnh đi kèm có thông tin nguồn và điều khoản riêng. Dự án do cộng đồng thực hiện, độc lập với Konami và Yu-Gi-Oh!.
