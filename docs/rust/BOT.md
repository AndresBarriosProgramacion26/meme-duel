# Ba đối thủ trong Meme Duel

Xem [kết quả ngày 16/12 trên 35 bộ](DOI-CHIEU-BOT.md) sau khi đổi danh sách chơi và điều chỉnh cách Tập sự phản ứng. Các phép đo dưới đây dành cho bản ngày 15/12.

**Bộ mẫu v2.1 · Luật v2 · Đo ngày 15/12/2026.** Khi gặp Chiến thuật, Cao thủ giành **64,02% điểm**, Tập sự giành **33,80% điểm**. Các bot lần lượt cầm đủ 35 bộ mẫu, theo cùng cách chia bài và cùng bắt đầu với 8.000 LP. Một trận thắng được 1 điểm, hòa được 0,5 và thua được 0.

| Mã Rust | Tên trong game | Máy ưu tiên gì |
|---|---|---|
| `3` | Tập sự | So công, thủ và tìm một đòn có lợi. Thường chọn phản ứng hữu ích đầu tiên. Vẫn biết kết thúc bằng sát thương trực tiếp và giữ mảnh Phong Ấn ngửa. |
| `1` | Chiến thuật | Cân nhắc vai trò lá, chi phí nguyên liệu và các đòn có thể đánh trong lượt. Là mức mặc định của `decide`. |
| `2` | Cao thủ | So nhiều thứ tự đánh, cân nhắc bẫy đã lộ, giữ chủ lực và tính sát thương để kết thúc ván. |

[Màn hình đấu tự do](../../unity/MemeDuel/Assets/Scripts/Client/Lobby.cs) dùng ba tên trên. [Hai chương đầu](../../unity/MemeDuel/Assets/Scripts/Client/MatchFlow.cs) dùng riêng mã `0` để giữ đường chơi của cốt truyện. Mức này cộng điểm ưu tiên theo vị trí lệnh và số bước đã đi. Các chương sau dùng độ khó người chơi chọn.

## Cách bot ra quyết định

[Lõi Rust](../../arena/core/src/bot.rs) nhận [góc nhìn của bên được hành động](../../arena/core/src/view.rs) rồi trả về một chỉ số trong [danh sách nước đi hợp lệ](../../arena/core/src/choices.rs). Máy biết số lá trên tay và số lá còn trong bộ đối phương. Máy không thấy danh tính các lá trên tay, lá còn trong bộ phụ úp hoặc quái đang úp của đối thủ. Lá úp hàng sau chỉ có mã khi từng được hiệu ứng cho xem. Máy không biết thứ tự rút hay trạng thái bộ sinh số ngẫu nhiên.

Các tình huống sau lấy từ nhóm kiểm thử `bot::levels`. Một số chỉ số được đặt riêng để tách từng quyết định.

- **Dọn đường cho đòn cuối.** Có ba quái 2.600, 1.800 và 1.300 công. Địch còn 1.200 LP, có hai quái thế công 2.500 và 1.700. Cao thủ dùng quái 2.600 hạ quái 2.500, dùng quái 1.800 hạ quái 1.700 và giữ quái 1.300 để đánh thẳng.
- **Giữ bài trên tay.** Trong thế thử, Tralalero Tralala có 1.600 công và được đánh hai lần. Đòn sau giảm 600 công. Khi đối thủ còn 2.600 LP và sân trống, Cao thủ vào pha đánh để kết thúc ván mà vẫn giữ lá trên tay.
- **Xử lý bẫy.** Với 1.050 LP, đánh bằng quái 2.600 công vào bẫy Phản dame đã lộ có thể phải nhận 1.200 sát thương. Cao thủ thử quái 900 công trước. Khi hai bẫy khác nhau đều chưa lộ và mọi thông tin khác giống nhau, cả bốn mức đều giữ nguyên lựa chọn của mình.
- **Chọn phản ứng.** Đối thủ còn hai quái có thể đánh. Trong thế thử, Tập sự dùng Phục kích để chặn và phá quái đầu. Cao thủ chọn Kéo thời gian để kết thúc cả pha đánh.
- **Thắng không cần giao tranh.** Khi đã có năm mảnh Phong Ấn khác nhau và mảnh cuối nằm đầu bộ, Tập sự và Cao thủ đều gọi ngửa một mảnh để lấy thêm bài. Hai mức này cũng nhận ra khi Oof có thể gây đủ sát thương để thắng ngay.

Trong pha đánh, Cao thủ xét đòn hiện tại và tối đa ba đòn tiếp theo. Khi đã dọn sạch hàng chắn, máy có thể cộng công còn lại để ước lượng đòn trực tiếp. Giới hạn tìm kiếm phụ thuộc số lệnh hợp lệ. Máy tính lại sau từng nước vì bẫy úp, hào quang, đồng xu và lần đánh thứ hai có thể thay đổi kết quả. Cách tính ngắn hạn vẫn có thể bỏ sót đường thắng hoặc tiêu nguyên liệu quá sớm.

## Cách đo

[Chương trình bot_match](../../arena/core/examples/bot_match.rs) chạy với [35 bộ mẫu](../../arena/data/presets.json), 24 vòng và mốc `1926081703`. Mỗi vòng có 595 cặp bộ khác nhau. Chương trình trộn số vòng và chỉ số hai bộ thành seed. Đã đối chiếu 14.280 seed riêng của loạt bot, không có seed nào trùng 26.180 seed của [hai tập cân bằng v2.1](CAN-BANG.md). Năm loạt bot cùng dùng một lịch để có thể so trực tiếp. Ba đợt v1, v2 và v2.1 giữ nguyên mốc này để kiểm hồi quy. Khi chuyển từ v2 sang v2.1, chỉ bộ Phong Ấn đổi một lá. Mã quyết định của các bot giữ nguyên.

1. Giữ cố định hai bộ, ghế và seed. Chạy một ván rồi đổi bot giữa hai ghế, vẫn giữ nguyên người đi trước. Đây là một cặp đối chứng.
2. Cho ghế còn lại đi trước và lặp lại cặp đối chứng. Mỗi loạt có 28.560 cặp, tức 57.120 lượt chạy.
3. Khi hai bot cùng cấp, đổi ghế điều khiển sẽ tái hiện đúng ván cũ. Mỗi loạt cùng cấp có 28.560 ván sau khi loại phần lặp. Trong bảng so từng bộ, mỗi ô tính trên 1.632 ván.

## Kết quả trước Chiến thuật

Các cột điểm là phần trăm số điểm tối đa. Hai cột cuối tách riêng 28.560 ván đi trước và 28.560 ván đi sau của cấp được thử.

| Cấp thử | Thắng | Hòa | Thua | Điểm | Đi trước | Đi sau |
|---|---:|---:|---:|---:|---:|---:|
| Cao thủ | 36.565 | 4 | 20.551 | 64,02% | 67,73% | 60,30% |
| Tập sự | 19.300 | 9 | 37.811 | 33,80% | 37,73% | 29,87% |

Khi cộng điểm của hai ván trong từng cặp đối chứng, Cao thủ hơn điểm ở 9.375 cặp, bằng điểm ở 17.817 và kém điểm ở 1.368. Với Tập sự, các số tương ứng là 1.909, 15.482 và 11.169. Nếu mỗi bot thắng một trong hai ván, cặp đó được tính là bằng điểm.

### Khi hai bên cùng cấp

| Cấp | Bộ đạt 40–60% điểm | Thấp nhất | Cao nhất | Điểm của người đi trước | Lượt trung bình mỗi ván |
|---|---:|---|---|---:|---:|
| Chiến thuật | 35/35 | Cà Khịa 43,08% | Triều Đình 59,38% | 54,09% | 9,26 |
| Cao thủ | 31/35 | HoYoverse 37,25% | Chiikawa 65,93% | 54,27% | 8,25 |
| Tập sự | 24/35 | Toang 33,12% | Phong Ấn 65,38% | 55,43% | 14,54 |

Bảng này đo **điểm** với lịch seed của `bot_match`. Bảng [cân bằng 35 bộ](CAN-BANG.md) đo **tỉ lệ thắng** trên lịch seed khác. Đó là lý do mức Chiến thuật ở đây có 54,09% điểm khi đi trước, trong khi người đi trước ở tập kiểm cân bằng thắng 53,98% số ván.

## So từng bộ

Mỗi ô là phần trăm điểm khi cấp được thử điều khiển bộ ở đầu dòng. Hai cột đầu gặp Chiến thuật, ba cột sau là đấu cùng cấp. Ví dụ, ở dòng Mèo Meme, ô đầu đo Cao thủ cầm Mèo Meme gặp Chiến thuật lần lượt cầm 34 bộ còn lại.

| Bộ | Cao thủ gặp Chiến thuật | Tập sự gặp Chiến thuật | Cùng Chiến thuật | Cùng Cao thủ | Cùng Tập sự |
|---|---:|---:|---:|---:|---:|
| Ai Hỏi | 71,14 | 23,90 | 47,37 | 59,93 | 35,78 |
| Cà Khịa | 60,29 | 38,02 | 43,08 | 47,79 | 52,33 |
| Toang | 55,02 | 18,87 | 43,96 | 37,38 | 33,12 |
| Hội Anh Em | 65,69 | 35,72 | 53,49 | 51,59 | 55,94 |
| Lật Kèo | 64,40 | 42,68 | 49,60 | 52,08 | 60,78 |
| Brainrot | 72,12 | 51,90 | 50,37 | 58,09 | 61,61 |
| Mèo Meme | 58,39 | 22,15 | 46,81 | 43,57 | 38,76 |
| Sinh Viên | 70,10 | 27,24 | 50,37 | 56,43 | 46,66 |
| Túi Thần Kỳ | 68,26 | 32,97 | 48,59 | 49,45 | 54,72 |
| Triều Đình | 66,48 | 41,48 | 59,38 | 53,43 | 58,76 |
| Bộ Tộc Mixi | 80,02 | 44,55 | 49,88 | 63,73 | 63,30 |
| Chicken Gang | 63,79 | 29,04 | 49,69 | 51,35 | 46,35 |
| Ngọt | 60,72 | 31,62 | 50,61 | 47,49 | 43,75 |
| F1 | 57,60 | 32,05 | 47,55 | 43,81 | 44,73 |
| Vocaloid | 63,79 | 34,25 | 53,00 | 48,10 | 48,71 |
| Chiikawa | 79,35 | 38,24 | 54,41 | 65,93 | 55,76 |
| Project Sekai | 60,94 | 25,12 | 49,97 | 44,30 | 33,76 |
| Đấu Đồ | 59,74 | 37,01 | 51,07 | 45,47 | 54,78 |
| JoJo | 67,16 | 40,56 | 51,38 | 56,86 | 53,12 |
| 500BRO | 67,83 | 23,16 | 50,74 | 52,08 | 37,56 |
| One Piece | 65,69 | 33,64 | 53,68 | 50,98 | 48,62 |
| VTuber | 62,01 | 25,25 | 50,55 | 48,77 | 40,32 |
| Bóng Đá Việt | 58,95 | 33,03 | 52,02 | 44,00 | 54,11 |
| HoYoverse | 54,53 | 23,16 | 45,89 | 37,25 | 40,50 |
| Pokémon | 57,84 | 33,46 | 45,04 | 42,89 | 48,22 |
| Streamer | 66,73 | 31,43 | 50,43 | 52,45 | 43,38 |
| Naruto | 60,91 | 34,62 | 51,78 | 49,20 | 53,62 |
| CS | 65,50 | 46,81 | 52,94 | 55,82 | 62,29 |
| Minecraft & Roblox | 59,96 | 25,21 | 45,19 | 42,46 | 41,70 |
| Truyện Tranh Mạng | 64,71 | 46,08 | 51,84 | 52,02 | 63,79 |
| Murica | 65,93 | 39,95 | 50,92 | 53,49 | 59,19 |
| Liên Minh | 68,93 | 39,40 | 51,47 | 54,96 | 57,72 |
| Genshin | 62,62 | 27,27 | 50,12 | 46,81 | 42,34 |
| Lướt Reels | 61,58 | 29,90 | 45,83 | 48,96 | 48,53 |
| Phong Ấn | 51,90 | 43,14 | 50,98 | 41,05 | 65,38 |

- Khi hai mức lần lượt cầm **cùng một bộ** trong các cặp đổi ghế, Cao thủ đạt điểm cao hơn Chiến thuật ở cả 35 bộ. Tập sự đạt điểm thấp hơn Chiến thuật ở cả 35 bộ. Chẳng hạn, Cao thủ cầm Phong Ấn gặp Chiến thuật đạt 51,90%. Khi đổi ghế, Chiến thuật cầm Phong Ấn gặp Cao thủ chỉ đạt 36,89%.
- Khi cả hai cùng ở mức Cao thủ, HoYoverse và Toang dưới 40%. Bộ Tộc Mixi và Chiikawa trên 60%. Cùng ở mức Tập sự, Toang, Project Sekai, Ai Hỏi, 500BRO và Mèo Meme dưới 40%. Lật Kèo, Brainrot, CS, Bộ Tộc Mixi, Truyện Tranh Mạng và Phong Ấn trên 60%.
- **Độ khó phụ thuộc bộ.** Tập sự cầm Brainrot đạt 51,90% trước Chiến thuật. Tập sự cầm Toang đạt 18,87%. Khi thử với người mới, cần xem cách máy giữ nguyên liệu Nghi lễ và thời điểm vào pha đánh. Kết quả máy đấu máy chưa dự báo được tỉ lệ thắng của người chơi thật.

## Khi Tập sự gặp Phong Ấn

Trên cùng lịch `bot_match`, khi cả hai bên đều là Tập sự, Phong Ấn tăng từ **58,58% điểm ở v2 lên 65,38% ở v2.1**. Khi cùng là Chiến thuật, mức thay đổi là 50,06% lên 50,98%. Khi cùng là Cao thủ, con số tương ứng là 38,60% và 41,05%. Nếu bên kia là Chiến thuật, Tập sự cầm Phong Ấn đạt 43,14% ở v2.1.

Tập sự thường vào giao tranh ngay khi thấy một đòn có lợi. Điều này có thể bỏ phí lần gọi thường trước khi đánh, nhất là khi trên sân đối phương có nhiều mảnh nhỏ. [Thử nghiệm riêng](PHONG-AN.md#thử-cách-đối-phó-ở-mức-tập-sự) cho cả hai bên áp dụng cùng một quy tắc. Khi thấy mảnh ngửa của đối thủ, thử gọi thêm một quái đủ mạnh trước khi vào giao tranh. Trên lịch khác gồm 13.056 ván mỗi phương án, tỉ lệ thắng của Phong Ấn giảm từ 67,96% xuống 59,51%. Chỉ ưu tiên úp bẫy trước khi đánh cho kết quả 68,01%.

Đây là thử nghiệm trong chương trình đo. Bot của game vẫn dùng cách chọn nước đã mô tả ở đầu trang. Hướng nên thử tiếp là dạy máy tận dụng lần gọi còn lại để xử lý nhiều mục tiêu, kiểm cả tình huống có thể kết thúc ngay và nguy cơ gặp bẫy. Một lá đã lộ trên sân đủ để cân nhắc, không cần xem tay đối phương.

## Thời gian chọn nước và kiểm thử

Đo ngày 15/12/2026 trên Windows x86-64, Intel Core i5-12400F, Rust 1.100.1 GNU, bản `release`. Năm lệnh chạy tuần tự, mỗi lệnh ba luồng chơi ván. Bảng sau đo riêng `decide_level` theo đơn vị microgiây (µs) ở hai loạt khác cấp. P50 là trung vị, P95 và P99 là phân vị 95 và 99. Số đo loại trừ thời gian dựng góc nhìn, xử lý luật, truyền dữ liệu và hiển thị Unity.

| Cặp cấp | Bên chọn | Lần chọn | Trung bình | P50 | P95 | P99 | Cao nhất |
|---|---|---:|---:|---:|---:|---:|---:|
| 2 / 1 | Cao thủ | 1.821.166 | 2,32 | 0,60 | 8,40 | 21,30 | 1.971,20 |
| 2 / 1 | Chiến thuật | 1.772.051 | 0,83 | 0,20 | 3,10 | 6,40 | 850,70 |
| 3 / 1 | Tập sự | 1.939.518 | 1,20 | 0,30 | 4,40 | 9,90 | 8.005,10 |
| 3 / 1 | Chiến thuật | 2.274.276 | 0,88 | 0,20 | 3,30 | 7,30 | 1.714,20 |

Cả năm loạt thực hiện 285.600 lượt chạy, tổng cộng **20.282.657 lệnh** qua `Game::play`. Hai loạt khác cấp chiếm 7.807.011 lệnh. Không có lệnh sai, ván thiếu nước hợp lệ hay lỗi vượt ngưỡng kiểm tra 4.096 bước. Số lượt chạy bao gồm các ván lặp khi hai bên cùng cấp. Thời gian đo chịu ảnh hưởng của tải máy. Các giá trị cao nhất là thời gian thực tế trôi qua trong từng lần chọn, có thể bao gồm lúc hệ điều hành tạm ngừng luồng.

Đợt kiểm lõi đạt **71/71** ca, gồm bảy ca `bot::levels`, năm ca mới cho [Phong Ấn](../../arena/core/src/tests.rs) và ca [phát lại tám hướng dẫn cốt truyện](../../arena/core/src/bridge.rs) qua giao thức của game. Băng hướng dẫn dùng Mèo Meme, cấp 0 ở hai chương đầu và cấp 1 ở sáu chương sau. Đổi bộ hoặc độ khó có thể khiến nước tiếp theo rẽ nhánh. Đợt kiểm này chạy ở lõi Rust, chưa thử trực tiếp trên màn hình Unity.

## Chạy lại

Từ gốc dự án, thực hiện lần lượt. Năm tham số của `bot_match` là cấp thử, cấp đối chứng, số vòng, mốc seed và số luồng.

```powershell
cargo test --locked -p meme-duel-core --lib
cargo run --release --locked -p meme-duel-core --example bot_match -- 2 1 24 1926081703 3
cargo run --release --locked -p meme-duel-core --example bot_match -- 3 1 24 1926081703 3
cargo run --release --locked -p meme-duel-core --example bot_match -- 1 1 24 1926081703 3
cargo run --release --locked -p meme-duel-core --example bot_match -- 2 2 24 1926081703 3
cargo run --release --locked -p meme-duel-core --example bot_match -- 3 3 24 1926081703 3
```

Dấu kiểm `fingerprint` tổng hợp seed, người đi trước, số lựa chọn hợp lệ, chỉ số được chọn và kết quả sau mỗi ván. Dùng dấu kiểm, số lệnh và số lượt để phát hiện sai khác trên cùng bản luật và dữ liệu. Thời gian tính bằng giây cho phần chạy ván của từng lệnh, không bao gồm biên dịch.

Chỉ cột dấu kiểm v2 lấy từ đợt trước. Các số lệnh, lượt và thời gian bên dưới đo lại trên v2.1.

| Tham số sau `--` | Lệnh | Lượt | Giây | Dấu kiểm v2 | Dấu kiểm v2.1 |
|---|---:|---:|---:|---|---|
| `2 1 24 1926081703 3` | 3.593.217 | 491.223 | 7,381 | `b59e64a576c34333` | `1e313d935e397093` |
| `3 1 24 1926081703 3` | 4.213.794 | 624.385 | 8,243 | `6dfc9e1ff7722c76` | `66f3cd17fba456b9` |
| `1 1 24 1926081703 3` | 3.845.014 | 528.672 | 7,685 | `cc28975e5c2c251b` | `424f0a16629ea007` |
| `2 2 24 1926081703 3` | 3.464.398 | 471.514 | 9,159 | `b1234ece49b22701` | `6daedb01e33edda3` |
| `3 3 24 1926081703 3` | 5.166.234 | 830.382 | 10,071 | `8caaa82e5298739a` | `3c2ff23c7c9f8c8a` |
