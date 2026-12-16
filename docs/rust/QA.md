# Kiểm thử Meme Duel

Để chơi thử, chỉ cần giải nén bản Windows và đọc [Chơi ngay](CHOI-NGAY.md). Các lệnh ở dưới dành cho người phát triển. Chạy từ thư mục gốc kho sau khi đã cài các thành phần ghi trong [README](../../README.md).

## Thử trên hai máy riêng

Dùng cùng tệp ZIP, giải nén vào thư mục mới trên mỗi máy. Trên cả hai, mở **Đấu với bạn**. Phiên bản, mã mời và mã bàn có ba nhiệm vụ riêng.

- **BẢN** xác định hai bên đang dùng bộ luật và dữ liệu tương thích. Nếu hai giá trị khác nhau, giải nén lại cùng bản chơi.
- **Lời mời** chỉ gửi riêng cho người chơi cùng. Bấm Esc một lần để che. Đừng dán cả dòng này vào báo cáo lỗi.
- **Mã bàn** nằm trong menu khi đang chơi. Chờ cả hai hết hoạt ảnh, so cùng lượt, cùng pha và cùng thời điểm. Mã này dùng để đối chiếu phần công khai.

| Bước | Máy A | Máy B | Kết quả cần có |
| --- | --- | --- | --- |
| 1 | Chọn Mèo Meme, một linh thú và nửa sân | Chọn Ai Hỏi, linh thú và nửa sân khác | Mỗi máy giữ cấu hình vừa chọn |
| 2 | **Tạo phòng**, chọn đúng bộ điều hợp mạng, sao chép lời mời | **Vào phòng → Dán lời mời** | Hai bên nhìn đúng sân của mình và sân đối phương. Bài kín chỉ hiện mặt sau ở phía bên kia |
| 3 | Đi một nước hợp lệ, đợi bàn dừng | Đọc lượt, pha và mã bàn rồi đáp lại | Trạng thái công khai khớp sau từng nước và không phải nhập lại lệnh |
| 4 | Giữ game và phòng mở | Tạm ngắt kết nối mạng của máy thử rồi nối lại trước khi hết 45 giây | Bàn tiếp tục đúng lượt, không rút hai lần hoặc mất nước đã được nhận |
| 5 | Chơi tới kết quả hoặc xin thua trong menu phòng | Kiểm bên thắng rồi chọn tái đấu | Hai màn hình cùng xác định người thắng. Chọn được bộ mới |
| 6 | Vào phòng do B mở | Tạo một phòng mới | Kiểm lại chiều ngược với Phong Ấn và Đấu Đồ |

Ghi rõ bản Windows, vai trò, Wi-Fi hay mạng dây, bước cuối, lượt, pha, thông báo ở hai đầu và cách làm lại. Chỉ gửi ảnh đã che mã mời, IP, cổng, tên máy, bài kín và đường dẫn tệp riêng. Không cần tắt tường lửa. Xem [cách xử lý khi không vào được phòng](LAN.md).

## Chọn phép thử theo thay đổi

| Phần vừa sửa | Kiểm tra nhanh | Kiểm tra trước khi giao |
| --- | --- | --- |
| Tên, ảnh hoặc ghi công | Tìm mã, tên cũ có dấu và không dấu, tên meme quốc tế. Đối chiếu hồ sơ gốc. | `node --test scripts/arena/review.test.mjs`, `node scripts/arena/sources.mjs --check`, `node scripts/arena/check-guide.mjs` và cảnh `framing` |
| Lệnh, bộ, luật thắng | `cargo test --locked -p meme-duel-core` | Kiểm toàn workspace, phát lại các ván cũ, chạy `album`, `practice` và `long` |
| Bộ mẫu và độ khó | `node --test scripts/arena/balance-book.test.mjs scripts/arena/balance-replay.test.mjs` | [Chạy lại 17 lịch trên Rust](DOI-CHIEU-BOT.md) và ghi riêng các cặp có thay đổi |
| Studio | `node studio/test/packet.mjs` | [Dựng hai gói](../../studio/README.md), thử nhập, xuất và mô phỏng trên Chromium, Firefox, WebKit |
| Ảnh chờ và gói đóng góp | `python -B -X utf8 scripts/arena/inbox/test_ingest.py` | `node scripts/arena/inbox/test.mjs --timing` gồm thử mã thời gian với FFmpeg |
| Kho bài | `firstopen` thử ngay từ khung sảnh đầu tiên, `click` thử các nút | [Ba lần đo sau khi ở sảnh](HIEU-NANG-KHO.md) và `node --test scripts/arena/performance.test.mjs` |
| Cảnh và âm | `impact`, `festival` | [Đồng hồ clip, thử khựng và âm thanh](CLIP-X1.md), kiểm trực tiếp phản ứng của từng linh thú |
| Mạng | `cargo test --locked -p meme-duel-lan` | `lan` với cả hai nhóm bộ, [Linux và Windows](LAN.md), sau đó thực hiện phiếu hai máy |
| Web | `npm run typecheck` và `npm test` | `npm run build`, `npm run build:pages`, `node scripts/arena/check-pages.mjs` |

## Luật, bản lưu và mạng

```powershell
cargo fmt --all -- --check
cargo clippy --workspace --all-targets --locked -- -D warnings
cargo test --release --locked --workspace
cargo test --release --locked -p meme-duel-lan --example lan_peer
cargo test --release --locked -p meme-duel-lan --test receipt unread_result_keeps_the_full_rejoin_window -- --ignored --exact
cargo run --release --locked -p meme-duel-core --example album_lines -- --check
python -B -X utf8 scripts/arena/check-saves.py
```

Phép thử chờ nối lại mất hơn 45 giây. Bộ mặc định bỏ qua phép thử này. Trong phần kiểm trò chơi, chạy cả hai bên đi trước, kiểm ván đầu hàng, lệnh trùng và phản ứng từ tay. Đừng kết luận rằng cả hai tay bài giống nhau từ việc mã bàn khớp.

## Kiểm chính bản vừa giải nén

Dùng thư mục mới để tránh đọc nhầm DLL, ảnh hoặc dữ liệu riêng còn sót. Gói thật được dựng bằng `-ReleaseZip`. Cài Python và FFmpeg nếu chạy các bài kiểm ảnh động và clip.

```powershell
.\scripts\arena\build.ps1 -ReleaseZip
$batch = 'qa-' + (Get-Date -Format 'yyyyMMdd-HHmmss')
$folder = Join-Path 'arena\out\qa' ("Bản thử " + $batch)
Expand-Archive -LiteralPath 'arena\out\Meme-Duel-Windows.zip' -DestinationPath $folder
$player = (Resolve-Path (Join-Path $folder 'MemeDuel.exe')).Path
node scripts/arena/check-guide.mjs $folder
node scripts/arena/check-prints.mjs --assets (Join-Path $folder 'MemeDuel_Data\StreamingAssets')
foreach ($case in 'firstopen','curated','all','tactics','chain','languages','click','framing','practice','recovery','album','impact','festival','lan') {
    .\scripts\arena\check-player.ps1 -Player $player -Scenario $case -Label "$batch-$case" -Timeout 600
}
.\scripts\arena\check-player.ps1 -Player $player -Scenario lan -FullArt -Label "$batch-full"
.\scripts\arena\check-player.ps1 -Player $player -Scenario long -Rounds 6 -Label "$batch-long" -Timeout 2500
```

Mỗi nhãn có một thư mục trong `arena/out/qa`. Kiểm tệp kết quả, nhật ký và ảnh cùng nhãn. Khi thay đổi giao diện, xem cả 1280×720, 1440×1080 và 1600×900. Khi sửa một lỗi, giữ một tình huống có thể tái hiện lỗi trên mã cũ.

## Kiểm chuỗi đáp trả

`chain` phát lại từ nước đi thật. Chờ đủ mắt xích, kiểm thời điểm chốt chuỗi rồi mới kiểm kết quả từng lá từ cuối về đầu. Ở nhánh ba lá, #3 chặn #2 nên Swole Doge vào sân. Ở nhánh bốn lá, #4 chặn #3 rồi #2 chặn #1 nên quái xuống mộ. Cả hai nhánh đều đã trả 600 LP trước khi chọn. Thử tạm dừng, đọc lá đang chặn, quay lại đúng khung, bấm biểu ngữ vừa giải, đổi nhánh, giảm chuyển động và xem hai trang nhật ký của chuỗi chín lá. Khi mất mục tiêu phải thấy lý do riêng, không có dấu gạch chéo đỏ.

```powershell
.\scripts\arena\check-player.ps1 -Player $player -Scenario chain -Label "$batch-steps"
.\scripts\arena\movie.ps1 -Player $player -Take chain -Label "$batch-film" -Height 1080
```

Để kiểm riêng [quyền đáp trả trong lượt đối thủ](QUYEN-DAP-TRA.md), chạy `.\scripts\arena\movie.ps1 -Player $player -Take response -Label "$batch-response" -Height 1080` trên bản dựng có `ResponseMovie`. Hai nhánh xuất phát từ cùng trạng thái. Kiểm cả điểm gốc, đích của phép, quái đã về tay hay xuống mộ và phía được đi tiếp.

## Tự lưu giữa ván và đổi bộ

Trong ván ngoại tuyến, Unity chụp đúng trạng thái sau mỗi nước rồi giao một mảng byte cho luồng ghi đĩa. Hoạt ảnh vẫn chạy khi tệp tạm đang ghi. Sau khi ghi và đồng bộ dữ liệu, game thay tệp chính, giữ bản dự phòng. Nếu bấm rất nhanh, nước tiếp theo có thể phải chờ đĩa. Việc nhận thưởng, khôi phục bản hỏng và lưu kết quả được kiểm xong trước khi trở về sảnh. Ván LAN không dùng đường lưu này.

| Tình huống | Cách kiểm |
| --- | --- |
| Bấm hai nước sát nhau trong một khung | `recovery` đối chiếu nước thứ hai trong tệp chính và nước thứ nhất trong `.bak`. |
| Tạm dừng khi đang lưu | Dòng `Pause save` ghi thời gian thực hiện lệnh và giao việc ghi, rồi thời gian đến khung đầu tiên thấy ghi xong. Giá trị sau gồm cả thời gian chờ vẽ khung. |
| Thoát ngay sau khi kết lượt | Yêu cầu thoát thông thường phải đợi ghi và kiểm sai sót. Nếu tệp chỉ đọc, giao diện báo lỗi và cho phép thử lại. Lỗi bị xóa khi lưu thành công. |
| Đọc bản lưu có BR-12, BR-13, N4 hoặc N22 | Từng mã ở từng ghế đều mở tiếp được. Cả chia lại như cũ và xào mới đều phải dừng trước khi đổi ván, giữ nguyên trạng thái Rust và tệp trên đĩa. |
| Chạy `long` | Tại các mốc kiểm, đọc từ đĩa, so số nước n trong tệp chính với n−1 trong bản dự phòng sau hai lần tự lưu liên tiếp. Nạp lại cùng mốc rồi so góc nhìn công khai. |

Lưu thủ công thêm lần nữa có thể tạo hai tệp cùng số nước. Khi tiến trình bị dừng cưỡng bức trước khi thay tệp, lần mở tiếp theo có thể còn ở nước trước.

## Bằng chứng còn thiếu

Chạy hai tiến trình Windows hoặc ghép máy Linux ảo với máy Windows giúp kiểm giao thức. Thử trên phần cứng riêng mới cho biết tường lửa, bộ phát Wi-Fi và trình điều khiển mạng cụ thể có cho hai người kết nối hay không. Kiểm bằng đồng hồ đánh số khung cho biết thời điểm ra đòn. Cần tư liệu do người chơi cung cấp để đánh giá đúng động tác và cảm giác với clip thật.
