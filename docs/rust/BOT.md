# Ba đối thủ trong Meme Duel

**Luật v2 · Đo ngày 15/12/2026.** Khi gặp Chiến thuật, Cao thủ giành **64,00% điểm**, Tập sự giành **33,80% điểm**. Các bot lần lượt cầm đủ 35 bộ mẫu, theo cùng cách chia bài và cùng bắt đầu với 8.000 LP. Một trận thắng được 1 điểm, hòa được 0,5 và thua được 0.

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

[Chương trình bot_match](../../arena/core/examples/bot_match.rs) chạy với [35 bộ mẫu](../../arena/data/presets.json), 24 vòng và mốc `1926081703`. Mỗi vòng có 595 cặp bộ khác nhau. Chương trình trộn số vòng và chỉ số hai bộ thành seed. Đã đối chiếu 14.280 seed riêng của loạt bot, không có seed nào trùng 26.180 seed của [hai tập cân bằng v2](CAN-BANG.md). Năm loạt bot cùng dùng một lịch để có thể so trực tiếp. V1 đã dùng mốc này, nên kết quả v2 cũng có thể dùng để kiểm hồi quy.

1. Giữ cố định hai bộ, ghế và seed. Chạy một ván rồi đổi bot giữa hai ghế, vẫn giữ nguyên người đi trước. Đây là một cặp đối chứng.
2. Cho ghế còn lại đi trước và lặp lại cặp đối chứng. Mỗi loạt có 28.560 cặp, tức 57.120 lượt chạy.
3. Khi hai bot cùng cấp, đổi ghế điều khiển sẽ tái hiện đúng ván cũ. Mỗi loạt cùng cấp có 28.560 ván sau khi loại phần lặp. Trong bảng so từng bộ, mỗi ô tính trên 1.632 ván.

## Kết quả trước Chiến thuật

Các cột điểm là phần trăm số điểm tối đa. Hai cột cuối tách riêng 28.560 ván đi trước và 28.560 ván đi sau của cấp được thử.

| Cấp thử | Thắng | Hòa | Thua | Điểm | Đi trước | Đi sau |
|---|---:|---:|---:|---:|---:|---:|
| Cao thủ | 36.553 | 4 | 20.563 | 64,00% | 67,77% | 60,22% |
| Tập sự | 19.304 | 9 | 37.807 | 33,80% | 37,71% | 29,90% |

Khi cộng điểm của hai ván trong từng cặp đối chứng, Cao thủ hơn điểm ở 9.371 cặp, bằng điểm ở 17.813 và kém điểm ở 1.376. Với Tập sự, các số tương ứng là 1.914, 15.476 và 11.170. Nếu mỗi bot thắng một trong hai ván, cặp đó được tính là bằng điểm.

### Khi hai bên cùng cấp

| Cấp | Bộ đạt 40–60% điểm | Thấp nhất | Cao nhất | Điểm của người đi trước | Lượt trung bình mỗi ván |
|---|---:|---|---|---:|---:|
| Chiến thuật | 35/35 | Cà Khịa 43,01% | Triều Đình 59,62% | 54,07% | 9,28 |
| Cao thủ | 30/35 | HoYoverse 37,32% | Chiikawa 66,18% | 54,28% | 8,27 |
| Tập sự | 25/35 | Toang 33,43% | Truyện Tranh Mạng 64,03% | 55,45% | 14,59 |

Bảng này đo **điểm** với lịch seed của `bot_match`. Bảng [cân bằng 35 bộ](CAN-BANG.md) đo **tỉ lệ thắng** trên lịch seed khác. Đó là lý do mức Chiến thuật ở đây có 54,07% điểm khi đi trước, trong khi người đi trước ở tập kiểm cân bằng thắng 53,98% số ván.

## So từng bộ

Mỗi ô là phần trăm điểm khi cấp được thử điều khiển bộ ở đầu dòng. Hai cột đầu gặp Chiến thuật, ba cột sau là đấu cùng cấp. Ví dụ, ở dòng Mèo Meme, ô đầu đo Cao thủ cầm Mèo Meme gặp Chiến thuật lần lượt cầm 34 bộ còn lại.

| Bộ | Cao thủ gặp Chiến thuật | Tập sự gặp Chiến thuật | Cùng Chiến thuật | Cùng Cao thủ | Cùng Tập sự |
|---|---:|---:|---:|---:|---:|
| Ai Hỏi | 71,20 | 23,84 | 47,37 | 59,99 | 36,03 |
| Cà Khịa | 60,36 | 37,90 | 43,01 | 47,79 | 52,57 |
| Toang | 55,02 | 18,87 | 44,09 | 37,62 | 33,43 |
| Hội Anh Em | 65,62 | 35,72 | 53,25 | 51,65 | 56,07 |
| Lật Kèo | 64,40 | 43,11 | 49,66 | 52,02 | 61,27 |
| Brainrot | 71,94 | 51,96 | 50,67 | 58,21 | 61,67 |
| Mèo Meme | 58,52 | 22,03 | 46,81 | 43,57 | 38,82 |
| Sinh Viên | 70,22 | 27,36 | 50,12 | 56,43 | 47,09 |
| Túi Thần Kỳ | 68,26 | 33,03 | 48,65 | 49,45 | 54,90 |
| Triều Đình | 66,48 | 41,54 | 59,62 | 53,55 | 58,76 |
| Bộ Tộc Mixi | 79,96 | 44,61 | 49,75 | 63,85 | 63,30 |
| Chicken Gang | 63,79 | 29,11 | 49,82 | 51,29 | 46,48 |
| Ngọt | 60,85 | 31,74 | 50,55 | 47,49 | 43,93 |
| F1 | 57,72 | 32,05 | 47,73 | 43,75 | 44,91 |
| Vocaloid | 63,85 | 34,25 | 53,12 | 48,16 | 48,77 |
| Chiikawa | 79,60 | 38,42 | 54,41 | 66,18 | 55,94 |
| Project Sekai | 61,12 | 25,18 | 49,91 | 44,49 | 33,82 |
| Đấu Đồ | 59,68 | 37,13 | 51,13 | 45,53 | 54,90 |
| JoJo | 67,10 | 40,69 | 51,44 | 56,74 | 53,31 |
| 500BRO | 67,71 | 23,22 | 50,55 | 52,27 | 37,62 |
| One Piece | 65,81 | 33,82 | 53,62 | 51,23 | 48,74 |
| VTuber | 62,25 | 25,43 | 50,37 | 49,02 | 40,50 |
| Bóng Đá Việt | 58,95 | 33,03 | 51,90 | 44,12 | 54,29 |
| HoYoverse | 54,72 | 23,22 | 46,02 | 37,32 | 40,62 |
| Pokémon | 57,97 | 33,58 | 44,98 | 42,89 | 48,53 |
| Streamer | 66,61 | 31,56 | 50,55 | 52,27 | 43,69 |
| Naruto | 60,91 | 34,80 | 51,78 | 49,26 | 53,74 |
| CS | 65,87 | 47,06 | 53,12 | 55,94 | 62,59 |
| Minecraft & Roblox | 59,90 | 25,34 | 45,25 | 42,77 | 42,00 |
| Truyện Tranh Mạng | 64,71 | 46,26 | 51,84 | 52,08 | 64,03 |
| Murica | 65,81 | 40,56 | 51,04 | 53,74 | 59,62 |
| Liên Minh | 69,00 | 39,58 | 51,72 | 55,09 | 57,90 |
| Genshin | 62,62 | 27,51 | 49,94 | 46,81 | 42,59 |
| Lướt Reels | 61,58 | 29,84 | 46,14 | 48,84 | 48,96 |
| Phong Ấn | 49,82 | 39,77 | 50,06 | 38,60 | 58,58 |

- Khi hai mức lần lượt cầm **cùng một bộ** trong các cặp đổi ghế, Cao thủ đạt điểm cao hơn Chiến thuật ở cả 35 bộ. Tập sự đạt điểm thấp hơn Chiến thuật ở cả 35 bộ. Chẳng hạn, Cao thủ cầm Phong Ấn gặp Chiến thuật đạt 49,82%. Khi đổi ghế, Chiến thuật cầm Phong Ấn gặp Cao thủ chỉ đạt 35,54%.
- Khi cả hai bên cùng ở mức Cao thủ, HoYoverse, Toang và Phong Ấn dưới 40%. Bộ Tộc Mixi và Chiikawa trên 60%. Khi cả hai cùng ở mức Tập sự, Toang, Project Sekai, Ai Hỏi, 500BRO và Mèo Meme dưới 40%. Lật Kèo, Brainrot, CS, Bộ Tộc Mixi và Truyện Tranh Mạng trên 60%.
- **Độ khó thực tế phụ thuộc bộ.** Tập sự cầm Brainrot vẫn đạt 51,96% trước Chiến thuật. Tập sự cầm Toang chỉ đạt 18,87%. Khi thử với người mới, nên quan sát cách máy giữ nguyên liệu Nghi lễ và thời điểm chuyển sang pha đánh trước khi chỉnh chỉ số lá. Kết quả máy đấu máy chưa dự báo được tỉ lệ thắng của người chơi thật.

## Thời gian chọn nước và kiểm thử

Đo ngày 15/12/2026 trên Windows x86-64, Intel Core i5-12400F, Rust 1.100.1 GNU, bản `release`. Năm lệnh chạy tuần tự, mỗi lệnh ba luồng chơi ván. Bảng sau đo riêng `decide_level` theo đơn vị microgiây (µs) ở hai loạt khác cấp. P50 là trung vị, P95 và P99 là phân vị 95 và 99. Số đo loại trừ thời gian dựng góc nhìn, xử lý luật, truyền dữ liệu và hiển thị Unity.

| Cặp cấp | Bên chọn | Lần chọn | Trung bình | P50 | P95 | P99 | Cao nhất |
|---|---|---:|---:|---:|---:|---:|---:|
| 2 / 1 | Cao thủ | 1.825.787 | 2,14 | 0,50 | 7,80 | 19,40 | 459,00 |
| 2 / 1 | Chiến thuật | 1.777.332 | 0,77 | 0,20 | 2,90 | 6,00 | 137,90 |
| 3 / 1 | Tập sự | 1.944.695 | 1,03 | 0,30 | 3,80 | 8,40 | 291,30 |
| 3 / 1 | Chiến thuật | 2.282.211 | 0,76 | 0,20 | 2,90 | 6,40 | 150,00 |

Cả năm loạt thực hiện 285.600 lượt chạy, tổng cộng **20.345.127 lệnh** qua `Game::play`. Hai loạt khác cấp chiếm 7.830.025 lệnh. Không có lệnh sai, ván thiếu nước hợp lệ hay lỗi vượt ngưỡng kiểm tra 4.096 bước. Số lượt chạy bao gồm các ván lặp khi hai bên cùng cấp. Thời gian đo chịu ảnh hưởng của tải máy.

Đợt kiểm lõi đạt **66/66** ca, gồm bảy ca `bot::levels` và ca [phát lại tám hướng dẫn cốt truyện](../../arena/core/src/bridge.rs) qua giao thức của game. Băng hướng dẫn dùng Mèo Meme, cấp 0 ở hai chương đầu và cấp 1 ở sáu chương sau. Đổi bộ hoặc độ khó có thể khiến nước tiếp theo rẽ nhánh. Đợt kiểm này chạy ở lõi Rust, chưa thử trực tiếp trên màn hình Unity.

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

| Tham số sau `--` | Lệnh | Lượt | Giây | Dấu kiểm v2 |
|---|---:|---:|---:|---|
| `2 1 24 1926081703 3` | 3.603.119 | 492.224 | 7,021 | `b59e64a576c34333` |
| `3 1 24 1926081703 3` | 4.226.906 | 626.043 | 7,073 | `6dfc9e1ff7722c76` |
| `1 1 24 1926081703 3` | 3.858.776 | 530.164 | 6,213 | `cc28975e5c2c251b` |
| `2 2 24 1926081703 3` | 3.472.252 | 472.370 | 7,254 | `b1234ece49b22701` |
| `3 3 24 1926081703 3` | 5.184.074 | 833.282 | 8,263 | `8caaa82e5298739a` |
