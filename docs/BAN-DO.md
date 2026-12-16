# Bản đồ mã nguồn Meme Duel

[Trang chính](../README.md) · [Cách đóng góp](../CONTRIBUTING.md) · [Luật chơi](rust/LUAT.md) · [Kiểm thử](rust/QA.md) · [Lộ trình](rust/LO-TRINH.md)

**Nếu bạn chỉ muốn chơi**, hãy giải nén toàn bộ `Meme-Duel-Windows.zip`, mở `MemeDuel.exe` và giữ thư mục `MemeDuel_Data` bên cạnh. Xem [Chơi ngay](rust/CHOI-NGAY.md) hoặc [Đấu với bạn](rust/LAN.md). Bản tải xuống bằng **Code → Download ZIP** trên GitHub chứa mã nguồn. Để tạo bản chạy từ đó, làm theo [hướng dẫn dựng Windows](../README.md#dựng-bản-windows).

**Nếu bạn muốn sửa game**, bắt đầu ở [gốc kho](../). Các đường dẫn dưới đây tính từ đó. [Cargo.toml](../Cargo.toml) liệt kê các gói Rust. [package.json](../package.json) liệt kê lệnh dành cho web, Studio và các công cụ Node.js. Hãy mở đúng dự án theo việc bạn muốn làm.

[Chọn việc](#chọn-việc) · [Rust và Unity](#rust-và-unity) · [Dữ liệu và ảnh](#dữ-liệu-và-ảnh) · [Studio và web](#studio-và-web) · [Công cụ và kiểm thử](#công-cụ-và-kiểm-thử) · [Bản dựng](#bản-dựng)

## Chọn việc

| Tôi muốn | Mở trước | Nơi làm việc |
|---|---|---|
| Góp một hoặc nhiều ảnh | [Gửi một ZIP theo số](rust/NHAN-ANH.md) | Mở `Gom-anh.html`. Đối chiếu số trong `Danh-sach-anh.csv` và thêm nguồn nếu có. |
| Nhận diện meme hoặc sửa ghi công | [Quy ước nguồn](rust/NGUON-MEME.md) | Tra mã trong [hồ sơ meme](../arena/data/meme-review.json), kiểm [nguồn ảnh](../public/cards/credits.json) và [ghi công](rust/credit/Ghi-cong.md). |
| Thử ý tưởng cho một lá | [Meme Duel Studio](../studio/README.md) | Mở `Meme-Duel-Studio.html`. Lưu nháp hoặc xuất đề xuất JSON để người duyệt xem lại. |
| Sửa luật hoặc cân bằng | [Viết hiệu ứng](rust/VIET-HIEU-UNG.md) · [Kiểm thử thẻ](rust/KIEM-THU-THE.md) | Tìm mã ở [rules.tsv](../arena/data/rules.tsv), sau đó xem [lõi trận đấu](../arena/core/src/). |
| Sửa sảnh, bàn chơi hoặc bài tập | [Dự án Unity](../unity/MemeDuel/) | Xem [giao diện](../unity/MemeDuel/Assets/Scripts/Client/), [bàn chơi](../unity/MemeDuel/Assets/Scripts/Studio/) và [bài tập mở màn](../scripts/arena/practice.py). |
| Dựng bản chơi để gửi bạn | [Dựng Windows](../README.md#dựng-bản-windows) | Chạy [build.ps1](../scripts/arena/build.ps1) với `-ReleaseZip`. Gửi ZIP đã kiểm tra. |
| Sửa bản chơi thử trên GitHub Pages | [Giao diện web](../design/README.md) | Bắt đầu từ [home.html](../design/home.html) và [mã TypeScript](../src/). |

## Rust và Unity

Trên Windows, Unity nhận thao tác và vẽ bàn. Rust liệt kê nước hợp lệ, xử lý quyết định và trả về những gì người chơi được thấy. Để lần theo một lần bấm, đi từ [Decisions.cs](../unity/MemeDuel/Assets/Scripts/Client/Decisions.cs) qua [MatchFlow.cs](../unity/MemeDuel/Assets/Scripts/Client/MatchFlow.cs) và [DuelData.cs](../unity/MemeDuel/Assets/Scripts/Client/DuelData.cs) tới [bridge.rs](../arena/core/src/bridge.rs).

| Phần cần sửa | Tệp và thư mục nguồn |
|---|---|
| Luật, lượt, nguyên liệu, chuỗi | [Trạng thái và phát lại](../arena/core/src/lib.rs) · [Nước hợp lệ](../arena/core/src/choices.rs) · [Nguyên liệu](../arena/core/src/materials.rs) · [Phân giải](../arena/core/src/resolve.rs) · [Thông tin được thấy](../arena/core/src/view.rs) |
| Đối thủ máy | [bot.rs](../arena/core/src/bot.rs) · [Các phép đo](../arena/core/examples/) · [Cách máy chọn nước](rust/BOT.md) · [Cân bằng](rust/CAN-BANG.md) |
| Chơi cùng bạn | [Lõi phòng](../arena/room/README.md) · [Kết nối LAN](../arena/lan/README.md) · [Lời mời, bàn và nối lại](../unity/MemeDuel/Assets/Scripts/Network/). Xem riêng [thử nghiệm phòng Internet chạy tại máy](../experiments/rooms/README.md). |
| Khởi động, sảnh, kho và lưu ván | [DuelClient.cs](../unity/MemeDuel/Assets/Scripts/Client/DuelClient.cs) · [Lobby.cs](../unity/MemeDuel/Assets/Scripts/Client/Lobby.cs) · [CollectionRoom.cs](../unity/MemeDuel/Assets/Scripts/Client/CollectionRoom.cs) · [Progress.cs](../unity/MemeDuel/Assets/Scripts/Client/Progress.cs) · [Journal.cs](../unity/MemeDuel/Assets/Scripts/Client/Journal.cs) |
| Bàn 3D, triệu hồi 2D và âm thanh | [Nguồn Blender](../arena/blender/) · [Bàn và diễn biến](../unity/MemeDuel/Assets/Scripts/Studio/) · [Chuyển động tranh](../unity/MemeDuel/Assets/Scripts/Illustrations/) · [Shader](../unity/MemeDuel/Assets/Resources/Illustrations/) · [Âm thanh](../unity/MemeDuel/Assets/Scripts/Sound/) |
| Linh thú và clip thắng X1 | [Bốn linh thú](rust/LINH-THU.md) · [Cử động bên bàn](../unity/MemeDuel/Assets/Scripts/Familiars/) · [Trang phục trưng bày](../unity/MemeDuel/Assets/Scripts/Headliner/) · [Đọc MP4](../arena/clip/src/) · [Phát cảnh thắng](../unity/MemeDuel/Assets/Scripts/Studio/Festival/) · [Cách dùng clip riêng](rust/CLIP-X1.md) |

Trong Unity, mở thư mục [unity/MemeDuel](../unity/MemeDuel/) có [ProjectSettings](../unity/MemeDuel/ProjectSettings/), [Packages](../unity/MemeDuel/Packages/) và cảnh [Arena.unity](../unity/MemeDuel/Assets/Arena.unity). Khi thêm hoặc di chuyển tài sản, giữ tệp `.meta` đi cùng. [ArenaBuild.cs](../unity/MemeDuel/Assets/Editor/ArenaBuild.cs) tạo bản chạy từ Editor.

## Dữ liệu và ảnh

Ví dụ [MM-01](../arena/data/rules.tsv) là mã in trên thẻ. **meo-ha** là ID mà bộ bài lưu. Khi chỉ đổi tên hiển thị, giữ nguyên hai giá trị này để ván cũ vẫn trỏ đúng lá.

| Muốn thay đổi | Sửa ở đâu | Cách kiểm hoặc tạo lại |
|---|---|---|
| Tên đã đối chiếu, tên cũ, mã tạm rút | [Tên theo ID](../src/cards/meme-titles.json) · [Tên tra cứu](../arena/data/print-aliases.json) · [Mã tạm rút](../src/cards/held.json) | [titles.mjs](../scripts/arena/titles.mjs) đồng bộ tên. Sau đó chạy [export.mjs](../scripts/arena/export.mjs). Cả hai có `--check` để đối chiếu mà giữ nguyên tệp. |
| Thuộc tính chung, Tuner, thang, mũi tên | [Hiệu ứng gốc](balance/effects-v1.json) · [Các gói mở rộng](balance/effects-expansion/) · [Danh sách đầu](card-list-v1.md) · [Các tập bài](cards/) | [export.mjs](../scripts/arena/export.mjs) sinh [arena/data/source.json](../arena/data/source.json) và ba tệp trong [src/cards](../src/cards/) gồm `pending-art.json`, `web-pictures.json` và `web-rarity.json`. |
| Hiệu ứng và chỉ số của bản Rust | [rules.tsv](../arena/data/rules.tsv) · [skills.rs](../arena/core/src/skills.rs) · [traits.rs](../arena/core/src/traits.rs) · [Nhãn](../arena/data/tags.json) | [catalog.rs](../arena/core/src/catalog.rs) ghép dữ liệu khi biên dịch. Kiểm tra bằng [các bài thử của lõi](../arena/core/tests/). |
| Bộ mẫu, bộ đủ ảnh, lời gợi ý | [presets.json](../arena/data/presets.json) · [curated.json](../arena/data/curated.json) · [strategy.tsv](../arena/data/strategy.tsv) | Rust đọc danh sách lá của bộ mẫu từ `presets.json`. Khi thay bộ hãy thử lại các ván ghi sẵn và [đối chiếu bot](rust/DOI-CHIEU-BOT.md). |
| Ảnh gốc, vùng được dùng và mặt in | [Kho ảnh](../public/cards/) · [Bản gốc đã chốt](../arena/data/originals.json) · [Cách đặt ảnh](../arena/data/illustrations.json) · [Khung in](../arena/print/) | [Kiểm nguồn](../scripts/arena/sources.mjs) · [Xử lý ảnh Rust](../arena/src/art.rs) · [Tạo mặt in](../scripts/arena/print.mjs) · [Kiểm vùng ảnh cho web](../scripts/arena/web-frames.mjs) |
| Biểu trưng, huy hiệu và phông chữ | [brand.mjs](../scripts/arena/brand.mjs) · [souvenirs.mjs](../scripts/arena/souvenirs.mjs) · [Phông chữ và giấy phép](../arena/assets/fonts/) | Xem [bộ nhận diện](../arena/brand/) và [tài sản dùng trong game](../arena/assets/). |
| Ảnh cộng đồng gửi theo số | [Danh sách nhận](../arena/data/art-inbox.json) · [Trang gom ảnh](../scripts/arena/inbox/) | [Nhận tệp](../scripts/arena/ingest.py) · [Quy trình duyệt ảnh](../scripts/images/README.md). Giữ riêng ảnh gửi đến trong lúc chờ duyệt. |

**Cốt truyện và ván mẫu** có hai phần riêng. Lời thoại ở [story.mjs](../scripts/arena/story.mjs) sinh [Season.json](../unity/MemeDuel/Assets/Resources/Season.json). Các nước đi và lời gợi ý của từng tập ở [tutorials.json](../arena/data/tutorials.json), kiểm lại bằng [check-story.py](../scripts/arena/check-story.py). Xem [gợi ý từng chương](rust/GOI-Y-CHUONG.md).

| Mục trong game | Nguồn dựng | Dữ liệu để phát lại |
|---|---|---|
| [Hướng dẫn chơi](rust/HUONG-DAN-CHOI.md) | [15 bài và 39 bước](../arena/data/academy.json) · [Điều khiển](../unity/MemeDuel/Assets/Scripts/Client/Academy.cs) | [Danh sách](../unity/MemeDuel/Assets/Scripts/Client/StudyMenu.cs) · [Sân tập](../unity/MemeDuel/Assets/Scripts/Client/StudyBoard.cs) · [Kiểm luật](../arena/core/tests/academy.rs) |
| Học cách đánh | [practice.py](../scripts/arena/practice.py) | [practice.json](../arena/data/practice.json) · [Bài cũ cho ván đã lưu](../arena/data/practice-archive.json) |
| Xem triệu hồi | [showcase.py](../scripts/arena/showcase.py) | [showcase.json](../arena/data/showcase.json) |
| Xem trên sân | [album_lines.rs](../arena/core/examples/album_lines.rs) | [album-lines.json](../arena/data/album-lines.json) |

## Studio và web

- **Meme Duel Studio** là [ứng dụng soạn thẻ độc lập](../studio/README.md). Sửa [giao diện](../studio/ui/), [quy tắc đề xuất](../studio/shared/proposal.mjs) hoặc [bộ mô phỏng Rust riêng](../studio/sim/README.md). [build.mjs](../studio/build.mjs) tạo bản ngoại tuyến. [review.mjs](../studio/review.mjs) giúp người duyệt chạy lại đề xuất. Việc xuất JSON chưa thay đổi kho chính thức.
- **Scripts/Studio** trong [dự án Unity](../unity/MemeDuel/Assets/Scripts/Studio/) điều khiển cảnh đấu. Muốn sửa cách lá bay lên hay đòn đánh chạm bàn, bắt đầu ở đây.
- **Bản web** có [trang và bố cục](../design/), [giao diện thẻ](../src/ui/card/), [mở gói](../src/ui/gacha/), [luật TypeScript](../src/engine/), [điều phối ván](../src/game/), [bot](../src/bot/) và [kết nối riêng](../src/net/). Web và Windows chia sẻ một phần dữ liệu lá. Hai bản có luật, mạng và bản lưu riêng. [Cấu hình Pages](../vite.pages.config.ts) chọn các trang và tài sản để đưa lên web.

## Công cụ và kiểm thử

Chạy lệnh từ gốc kho. Xem [hướng dẫn chuẩn bị](../README.md) và [ma trận kiểm thử](rust/QA.md) để chọn bài phù hợp.

| Công việc | Công cụ và kết quả |
|---|---|
| Thử luật Rust | `cargo test --locked -p meme-duel-core` chạy độc lập với Unity. Xem [kiểm thử nội bộ](../arena/core/src/tests.rs) và [kiểm thử tích hợp](../arena/core/tests/). |
| Dựng dữ liệu cho Unity | [build.ps1](../scripts/arena/build.ps1) với `-StageOnly` biên dịch Rust và chuẩn bị tài sản trước khi mở Editor. [meme-lab](../arena/src/main.rs) xuất danh mục và ảnh. |
| Thử trên bản Windows | [check-player.ps1](../scripts/arena/check-player.ps1) chạy các kịch bản của [PlayerAudit.cs](../unity/MemeDuel/Assets/Scripts/Client/PlayerAudit.cs). Chọn `academy` để bấm qua lộ trình, `practice` để thử bài tập, `recovery` để thử lưu ván, `lan` để thử phòng. [Đo tốc độ kho](rust/HIEU-NANG-KHO.md). |
| Thử Studio và web | [Kiểm Studio](../studio/test/) · [Kiểm web](../tests/) với `npm test` · [Kiểm trang đã dựng](../scripts/arena/check-pages.mjs) |
| Duyệt trước khi gửi | [Đóng góp](../CONTRIBUTING.md) · [Kiểm tra tự động](../.github/workflows/arena.yml) · [Đưa bản thử lên Pages](../.github/workflows/pages.yml) · [Mẫu báo lỗi và đề xuất](../.github/ISSUE_TEMPLATE/) |
| Sửa tài liệu | [Hướng dẫn bản Windows](rust/) · [Thiết kế web](design/) · [Các bản dịch](i18n/) · [Kiểm liên kết của README và CONTRIBUTING](../scripts/arena/community-docs.mjs) |

## Bản dựng

Các đường dẫn dưới đây xuất hiện sau khi chạy công cụ tương ứng. [Danh sách Git bỏ qua](../.gitignore) phân biệt tệp cục bộ với mã và tài sản theo dõi trong kho.

| Đường dẫn | Dùng để làm gì |
|---|---|
| `arena/out/Windows/` | Bản Windows để chạy thử. Mở `MemeDuel.exe`, `Choi-ngay.html` hoặc `Doi-chieu-meme.html`. |
| `arena/out/Meme-Duel-Windows.zip` | Gói chuyển máy do `-ReleaseZip` tạo từ một thư mục mới. [Kiểm nội dung](../scripts/arena/check-release.mjs) và [nén theo danh sách đã duyệt](../scripts/arena/pack-player.ps1). |
| `arena/out/Releases/Release-…/` | Mỗi lần đóng gói có một thư mục riêng gồm `Windows/`, `manifest.json`, `media.json` và `previous.zip` nếu có gói cũ. Nhật ký Unity ở `arena/out/Logs/`. |
| `arena/out/guide/` | Danh mục `library.json`, trang `Bo-bai.html`, `Doi-chieu-meme.html` và các trang do [album.mjs](../scripts/arena/album.mjs) tạo từ [mẫu trang](../arena/print/). [Bộ gom ảnh](../scripts/arena/inbox/build.mjs) tạo `Gom-anh.html` và `Gom-anh.zip` ở đây. |
| `arena/out/studio/portable/` và `arena/out/Meme-Duel-Studio.zip` | Bản Studio cộng đồng do `npm run studio -- --zip` tạo. Gói `Meme-Duel-Studio-Local.zip` có ảnh dành cho đối chiếu nội bộ. |
| `arena/out/qa/` | Ảnh, nhật ký và kết quả từng lần thử, chia theo nhãn. `arena/out/Timings/` và `arena/out/RoomLab/` là các bản chạy phục vụ đo đạc và thử phòng. |
| `unity/MemeDuel/Assets/Plugins/x86_64/` và `unity/MemeDuel/Assets/Resources/GameArt/` | `build.ps1` chép DLL từ Rust cùng dữ liệu và tài sản dùng trong Unity. Sửa nguồn tương ứng rồi dựng lại. |
| `unity/MemeDuel/Assets/StreamingAssets/` | `Art/` chứa tranh, `Print/` chứa mặt in, `Source/` chứa nguồn ảnh được phép kèm theo. [card_thumbnails.rs](../arena/examples/card_thumbnails.rs) sinh `CardThumbs.bin` để duyệt kho nhanh. |
| `dist/` và `dist-pages/` | Kết quả của `npm run build` và `npm run build:pages`. Chỉnh [nguồn web](../design/) rồi dựng lại. |
| `target/`, `node_modules/` và `unity/MemeDuel/Library/` | Sản phẩm biên dịch, thư viện phụ thuộc và dữ liệu Unity nhập vào máy phát triển. |

Giữ thử nghiệm cá nhân ở `arena/local/`. Khi chia sẻ, chọn đúng gói ZIP cần gửi. Tách ảnh chưa duyệt, clip riêng, bản lưu và nhật ký có thông tin máy khỏi gói công khai.
