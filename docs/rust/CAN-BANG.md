# Cân bằng 35 bộ mẫu Meme Duel

Đây là mốc đo trước khi [tạm rút bốn mã](CAN-BANG-TAM-RUT.md). Lần kiểm sau đối chiếu sáu vị trí thay thế trong năm bộ trên 30.720 cặp ván. Kho đang mở có 929 lá.

**Bộ mẫu v2.1 · Luật Rust v2 · Đo ngày 15/12/2026.** Trên 28.560 ván kiểm giữa hai bot Chiến thuật, cả 35 bộ đều nằm trong khoảng 40–60% thắng. Toang thấp nhất với **43,87%**, Triều Đình cao nhất với **58,82%**. Người đi trước thắng **53,98%** số ván.

Phiên bản này chỉ đổi lá thứ 38 trong bộ chính Phong Ấn, từ Chằm Zn sang Fainting Goats. Trên cùng lịch kiểm 1.632 ván của bộ này, số lần thắng nhờ đủ sáu mảnh tăng từ **695 lên 749**, còn tổng số ván thắng tăng từ **782 lên 784**. [Phép thử riêng với 34 đối thủ](PHONG-AN.md) dùng thêm 34.816 ván cho mỗi phương án để phân biệt thay đổi nhỏ với dao động của tay bài.

Độ lệch theo cặp vẫn cao. Ở 34 trong 595 cặp, một bên thắng ít nhất 34/48 ván. Cặp lệch nhất là Ai Hỏi gặp Brainrot, kết quả 7–41. Xem [kết quả theo độ khó](BOT.md) trước khi suy rộng sang mức Tập sự và Cao thủ.

## Cách đọc số liệu

[Chương trình đo](../../arena/src/main.rs) chạy [35 bộ mẫu](../../arena/data/presets.json) với [luật v2](../../arena/core/src/catalog.rs) và `decide` ở [cấp 1](../../arena/core/src/bot.rs). Bản đầu nằm tại `arena/out/baseline`, trước khi chỉnh bộ, luật, cách máy chọn nước và cách đếm. Hai cột v2 giữ số liệu từ `arena/out/v2-tune` và `arena/out/v2-verify`. Hai cột v2.1 dùng cùng lịch với v2 và cùng cách đo, xuất riêng bằng các lệnh cuối trang.

| Phép đo | Bản đầu | Chỉnh v2 | Kiểm v2 | Chỉnh v2.1 | Kiểm v2.1 |
|---|---:|---:|---:|---:|---:|
| Ván đấu | 4.760 | 23.800 | 28.560 | 23.800 | 28.560 |
| Mốc seed | 20261215 | 20261215 | 32028014 | 20261215 | 32028014 |
| Seed mỗi cặp | 4 | 20 | 24 | 20 | 24 |
| Ván mỗi bộ | 272 | 1.360 | 1.632 | 1.360 | 1.632 |
| Bộ thắng trong khoảng 40–60% | 14/35 | 35/35 | 35/35 | 35/35 | 35/35 |
| Độ lệch chuẩn giữa các bộ, điểm phần trăm | 18,02 | 1,87 | 3,46 | 1,90 | 3,46 |
| Tỉ lệ thắng khi đi trước | 44,62% | 53,61% | 53,98% | 53,66% | 53,98% |
| Trung vị số lượt / phân vị 95 | 9 / 19 | 9 / 17 | 9 / 17 | 9 / 17 | 9 / 17 |
| Ván hòa / ván chạm giới hạn 60 lượt | 1 / 0 | 6 / 0 | 8 / 0 | 6 / 0 | 8 / 0 |
| Bộ đã gọi được quái bộ phụ ít nhất một lần | 31/35 | 35/35 | 35/35 | 35/35 | 35/35 |
| Mã xuất hiện trong lựa chọn của bot | 742 | 933 | 933 | 933 | 933 |
| Mã được bot chọn | 734 | 933 | 933 | 933 | 933 |

- **Lịch đấu.** Mỗi bộ gặp 34 bộ còn lại. Với mỗi seed, giữ nguyên ghế và thứ tự xào, rồi cho từng ghế đi trước. Mỗi bộ có 816 ván đi trước và 816 ván đi sau ở tập kiểm. Hai ván cùng seed có liên hệ với nhau.
- **Độ tách của các tập.** Tập chỉnh có 11.900 seed, gồm 2.380 seed của bản đầu. Tập kiểm dùng 14.280 seed riêng. Vì v2 và v2.1 cùng lịch, hai cột kiểm phục vụ so sánh trên cùng tay bài. Phép thử độc lập Phong Ấn dùng mốc khác.
- **Tỉ lệ thắng** bằng số ván thắng chia cho tổng số ván, kể cả hòa. Độ lệch chuẩn tính trên 35 tỉ lệ chưa làm tròn, chia cho 35. [Báo cáo bot](BOT.md) cho mỗi ván hòa nửa điểm.
- **Diễn biến v2.1.** Tập kiểm có 15.418 ván người đi trước thắng, 13.134 ván người đi sau thắng và 8 ván hòa. Có 27.709 ván kết thúc do LP về 0, 749 ván đủ sáu mảnh Phong Ấn và 102 ván cạn bộ khi rút. Ván dài nhất là 44 lượt.
- **So với v2.** Trong 1.632 ván có Phong Ấn, 172 ván đổi bên thắng. Bộ này thắng thêm 87 ván và mất 85 ván. Chỉ số gọi quái bộ phụ của Phong Ấn giảm từ 34,13% xuống 19,73%. Toàn bộ 26.928 dòng kết quả của các cặp khác khớp từng trường với v2.

## Thiết kế theo tình huống meme

Ở đợt đo này cả 933 mã đều đang mở. [Bảng luật](../../arena/data/rules.tsv) phân 515 quái, 276 phép và 142 bẫy vào 91 hiệu ứng chính cùng 21 nhánh bổ sung ngoài `Base`. Có 96 quái bộ phụ. So với [dữ liệu web](../../arena/data/source.json), 21 lá đổi giữa quái, phép hoặc bẫy, 163 lá đổi kiểu, 20 lá đổi cấp hoặc hạng và 195 lá đổi công hoặc thủ. Các nhóm có thể trùng nhau.

Mỗi bộ có 40 lá chính với 21–37 mã khác nhau và 1–10 lá phụ. Cả 35 bộ có [đường chơi chính và dự phòng](../../arena/data/strategy.tsv) cùng [bài tập mở màn](../../arena/data/practice.json). Khi theo đúng các gợi ý, cả 35 bài chỉ lộ những mặt đã khớp nguồn và ảnh, kể cả các lá rút thêm cùng các nguyên liệu. Ra khỏi hướng dẫn hoặc chủ động mở toàn bộ danh sách bài phụ có thể thấy thêm các mã khác. Các ván đo dùng tay bài xào theo seed của giải.

Lần cập nhật 16/12 thay 12 đường mở màn, giữ nguyên bộ và luật. Kiểm 139 nước và 174 trạng thái bằng [kịch bản Python](../../scripts/arena/practice.py). [Gợi ý bản trước](../../arena/data/practice-archive.json) vẫn hoạt động khi tải ván cũ có cùng bộ, thứ tự và các nước đã đi. Trong cửa sổ học, **Tiếp tục ván tập** giữ bài cũ. **Tập lại từ đầu** mở bài mới sau khi người chơi xác nhận.

| Bộ | Nước đi và điều kiện cần nhớ |
|---|---|
| Ai Hỏi và Lật Kèo | Seen không rep chặn phép hoặc bẫy. Uno Reverse chặn đòn và trả nửa công thành sát thương, tối đa 1.200. Cả hai có thể bật từ tay trong lượt đối thủ khi bạn hết quái. Nếu còn quái, hãy úp bẫy từ lượt trước. |
| Mèo Meme và Triều Đình | Gọi thường Tuner Mèo “Hả?” cấp 2 để kéo Mèo Xoay Vòng Vòng cấp 4, rồi Đồng bộ Hoàng Thượng. Triều Đình có thể dùng Thần Lĩnh Chỉ và Tuner Mèo Thỉnh Kinh, cùng cấp 3. Song hành lấy quái hợp lệ đầu tiên trên tay. Quái đi cùng ra thủ, bỏ hiệu ứng vào sân. |
| Murica | Tiếng Thét Đại Bàng Hói là Tuner cấp 3, ghép Florida Man cấp 5 lên Đại Bàng Tự Do. Dùng Chuối Để So Sánh cấp 1 ghép Đại Bàng Hói Kêu Thật cấp 3 ra Grimace Shake. |
| Chicken Gang | Hai cấp 2 gọi CKG Mất Chất, ba cấp 2 gọi CKG But Weezer. Ba cấp 3 gọi Winner Winner Chicken Dinner! Với cấp 4, dùng hai quái để lấy khiên của Gà Chiên Vàng hoặc chờ đủ ba để gọi Absolute Sangtraan đứng chắn. |
| Brainrot và Lướt Reels | Bảy Câu Prompt cho phép dùng cả quái trên tay. Ba nguyên liệu gọi Brainrot Hợp Thể đánh hai lần, bốn gọi Hội Đồng Brainrot kéo thêm quái. Để kích hoạt Khách mời, cần đồng đội ngửa cùng chủ đề và khác hệ. |
| Sinh Viên | Lớp Trưởng tăng công cho đồng đội. Đồ Án Nhóm Một Người Gánh được thêm 500 công khi là quái ngửa duy nhất. Bảo Vệ Đồ Án cấp khiên và thêm 350 công khi còn trang bị. |
| Toang và Pokémon | Lễ cúng deadline cần đủ tổng cấp và không hiến thừa quái. Tiến Hoá cần Magikarp cho Gyarados, Eevee hoặc Ditto cho Charizard. Tập kiểm có 698/1.632 ván Toang gọi được quái Nghi lễ (42,77%) và 500/1.632 ván Pokémon làm được điều đó (30,64%). |
| Phong Ấn | Cần đủ sáu mã khác nhau trên tay và ngửa trên sân cộng lại. Press F lấy lại mảnh trong mộ. Mất ngủ kết thúc pha đánh. Fainting Goats cấp 3 ghép với Nghe Nói Mà Vã Cả Mồ Hôi cấp 3 lên Hội người ổn. Khi bị phá, Fainting Goats cho rút 1 lá. |

### Những tương tác cần kiểm riêng ở v2

- **PK14 và PK13.** Bấm B Huỷ Tiến Hoá chặn phép Nghi lễ lúc đối phương kích hoạt phép. Nếu chặn thành công, phép xuống mộ, quái và vật hiến vẫn ở chỗ cũ. Trong giải, Pokémon có thể gặp Nghi lễ của Toang. Để thử PK14 chặn chính Tiến Hoá, xem `press_b_cancels_pokemon_evolution_at_the_spell_window_only` trong [kiểm thử Rust](../../arena/core/src/tests.rs).
- **PN25 và Q6.** Khi Chống Rickroll ngửa, đối thủ bị khóa Rickroll kể cả từ tay. Có thể bật Chống Rickroll khi không có mục tiêu, nhưng chỉ rút nếu phá được lá. Cả hai mã chỉ nằm trong Lật Kèo. Giải loại trừ hai bên cầm cùng bộ, nên hai ca `rickroll_ward_*` trong [kiểm thử Rust](../../arena/core/src/tests.rs) là nơi xác nhận tương tác.
- **So cùng lịch v1 và v2.** Trong `arena/out/balance-verify/games.csv` và `arena/out/v2-verify/games.csv`, 47/28.560 ván đổi bên thắng. Lật Kèo có mặt ở 46 ván trong số đó, thắng thêm 8 và mất 38, từ 48,96% xuống 47,12%. Ván còn lại là Toang gặp Pokémon. Cần tách riêng từng thay đổi luật nếu muốn xác định nguyên nhân.

## Kết quả từng bộ

Đơn vị là %. Năm cột đầu sau tên bộ đo tỉ lệ thắng theo từng tập. Ba cột cuối lấy từ tập kiểm v2.1. **Gọi bộ phụ** là tỉ lệ ván trong đó bộ này gọi thành công ít nhất một quái từ bộ phụ.

| Bộ | Bản đầu | Chỉnh v2 | Kiểm v2 | Chỉnh v2.1 | Kiểm v2.1 | Đi trước | Đi sau | Gọi bộ phụ |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Ai Hỏi | 35,29 | 47,72 | 49,75 | 47,72 | 49,63 | 54,90 | 44,36 | 99,63 |
| Cà Khịa | 52,57 | 46,10 | 45,47 | 46,25 | 45,40 | 45,71 | 45,10 | 93,93 |
| Toang | 64,71 | 48,01 | 43,93 | 47,50 | 43,87 | 45,71 | 42,03 | 73,77 |
| Hội Anh Em | 71,69 | 51,47 | 52,51 | 51,62 | 52,57 | 56,00 | 49,14 | 90,99 |
| Lật Kèo | 55,51 | 48,75 | 47,12 | 48,68 | 47,18 | 46,94 | 47,43 | 87,87 |
| Brainrot | 22,43 | 50,37 | 51,10 | 50,15 | 51,29 | 54,41 | 48,16 | 97,92 |
| Mèo Meme | 60,29 | 47,79 | 46,75 | 47,65 | 47,00 | 50,37 | 43,63 | 94,55 |
| Sinh Viên | 31,99 | 48,24 | 48,84 | 48,31 | 49,02 | 55,02 | 43,01 | 97,18 |
| Túi Thần Kỳ | 57,35 | 51,18 | 49,45 | 51,03 | 49,14 | 54,41 | 43,87 | 95,89 |
| Triều Đình | 79,78 | 51,32 | 58,76 | 51,25 | 58,82 | 64,34 | 53,31 | 79,84 |
| Bộ Tộc Mixi | 37,87 | 52,50 | 53,74 | 52,72 | 53,80 | 59,68 | 47,92 | 97,55 |
| Chicken Gang | 87,50 | 47,50 | 47,00 | 47,06 | 46,75 | 49,26 | 44,24 | 73,96 |
| Ngọt | 20,96 | 48,01 | 48,77 | 48,09 | 48,84 | 57,11 | 40,56 | 63,36 |
| F1 | 58,46 | 48,09 | 50,98 | 48,09 | 50,86 | 54,04 | 47,67 | 68,38 |
| Vocaloid | 46,69 | 50,37 | 52,21 | 50,22 | 52,08 | 54,66 | 49,51 | 78,68 |
| Chiikawa | 11,76 | 52,50 | 56,00 | 52,57 | 55,88 | 62,50 | 49,26 | 98,35 |
| Project Sekai | 62,87 | 50,29 | 48,53 | 50,00 | 48,41 | 51,84 | 44,98 | 45,28 |
| Đấu Đồ | 43,38 | 50,15 | 49,26 | 50,15 | 49,02 | 52,82 | 45,22 | 77,57 |
| JoJo | 48,16 | 49,49 | 48,04 | 49,49 | 47,86 | 52,45 | 43,26 | 90,99 |
| 500BRO | 77,21 | 51,47 | 47,79 | 51,47 | 47,86 | 50,12 | 45,59 | 93,93 |
| One Piece | 33,82 | 51,84 | 55,82 | 51,62 | 55,70 | 61,40 | 50,00 | 94,73 |
| VTuber | 55,15 | 49,63 | 50,43 | 49,49 | 50,55 | 54,17 | 46,94 | 90,07 |
| Bóng Đá Việt | 52,57 | 50,66 | 53,43 | 50,44 | 53,31 | 56,86 | 49,75 | 85,29 |
| HoYoverse | 52,21 | 51,18 | 46,20 | 51,40 | 46,45 | 47,92 | 44,98 | 63,73 |
| Pokémon | 37,87 | 48,82 | 46,14 | 48,68 | 46,26 | 50,37 | 42,16 | 89,64 |
| Streamer | 56,25 | 49,56 | 50,12 | 49,56 | 50,31 | 54,78 | 45,83 | 94,85 |
| Naruto | 72,43 | 54,41 | 54,72 | 54,41 | 54,72 | 63,11 | 46,32 | 86,27 |
| CS | 67,65 | 52,87 | 54,72 | 52,94 | 55,15 | 62,62 | 47,67 | 97,98 |
| Minecraft & Roblox | 62,13 | 46,69 | 44,36 | 46,91 | 44,42 | 45,83 | 43,01 | 94,61 |
| Truyện Tranh Mạng | 31,62 | 50,66 | 48,77 | 50,59 | 48,77 | 53,19 | 44,36 | 95,28 |
| Murica | 51,10 | 51,03 | 48,90 | 51,32 | 49,02 | 49,14 | 48,90 | 77,82 |
| Liên Minh | 52,57 | 52,43 | 53,80 | 52,28 | 53,74 | 58,33 | 49,14 | 88,17 |
| Genshin | 20,22 | 49,56 | 50,43 | 49,26 | 50,18 | 54,66 | 45,71 | 78,19 |
| Lướt Reels | 54,04 | 50,00 | 47,73 | 49,85 | 47,61 | 50,86 | 44,36 | 76,65 |
| Phong Ấn | 23,53 | 48,90 | 47,92 | 50,81 | 48,04 | 53,92 | 42,16 | 19,73 |

## Điểm cần kiểm tiếp với người chơi

**Lợi thế lượt đầu.** Mỗi bên nhận năm lá, có ít nhất một quái có thể gọi thường không cần hiến nếu bộ có lá phù hợp. Cả hai bên rút một lá khi bắt đầu lượt của mình. Lượt 1 chưa được đánh. Trong 14.280 cặp ván đổi người đi trước, cùng một bộ thắng cả hai ván ở 9.445 cặp. Người đi trước thắng cả hai ở 2.984 cặp, người đi sau thắng cả hai ở 1.843 cặp, 8 cặp còn lại có ván hòa. Chênh lệch tỉ lệ thắng khi đi trước so với đi sau lớn nhất ở Naruto (16,79 điểm phần trăm), Ngọt (16,54) và CS (14,95), tính trước khi làm tròn.

**Ba cặp lệch nhất.** Mỗi cặp dùng 24 seed. Với cùng một seed, cho bộ A đi trước một ván và bộ B đi trước một ván. Cột cuối đưa một seed mà bộ B thắng cả hai ván. Giữ nguyên thứ tự A và B khi thử lại bằng `Game::preset`.

| Bộ A | Bộ B | Số ván thắng A–B | Số seed mà B thắng cả hai ván | Seed ví dụ |
|---|---|---:|---:|---|
| Ai Hỏi | Brainrot | 7–41 | 18/24 | `32028219` |
| Lật Kèo | Phong Ấn | 8–40 | 16/24 | `32033444` |
| Pokémon | CS | 8–40 | 17/24 | `32158066` |

Trong 40 ván Phong Ấn thắng Lật Kèo, 38 ván kết thúc khi đủ sáu mảnh. Khi chơi thử cặp này, hãy ghi lại thời điểm đối phương lấy mảnh thứ năm và những cách Lật Kèo còn có thể can thiệp.

Đã chạy lại 240 ván, gồm ba cặp trên, Toang gặp Pokémon và Ngọt gặp Phong Ấn, qua [giao diện DLL Rust](../../arena/core/src/bridge.rs). Bên thắng, lý do kết thúc, số lượt, số lệnh và LP hai bên đều khớp `games.csv`.

**Độ phủ của 933 mã.** `offered_turns` đếm tối đa một lần cho mỗi mã, mỗi bên và mỗi lượt khi có nước đi hợp lệ dùng mã đó. `played` đếm số lần chọn lệnh có lá làm nguồn hoặc phép đi kèm, kể cả lệnh bị chặn. Năm lệnh `Turn`, `Attack`, `Discard`, `Detach` và `Set` không tăng số lần dùng lá nguồn. Úp quái bằng `Summon` vẫn được tính. Bản đầu chưa tính riêng phép đi kèm.

Năm mã có dưới 50 lần được chọn trong tập kiểm là CKG-E2 (9), CKG-E3 (18), DD-E2 (41), CK-E4 (42) và BR-E2 (49). Bot có thể chọn CKG-E2 ở 86 lượt và BR-E2 ở 4.708 lượt. Với CKG-E2, nên thử xem người chơi có dễ gom đủ ba quái cấp 2. Với BR-E2, nên so cách bot chọn giữa các quái Dung hợp cần hai nguyên liệu. Số lần chọn lệnh chưa cho biết mỗi hiệu ứng phụ đã kích hoạt bao nhiêu lần.

## Chạy lại

Đoạn PowerShell này tạo thư mục mới trong `arena/out` để giữ riêng kết quả từng lần, sau đó [đối chiếu với dữ liệu hiện tại](../../scripts/arena/balance.mjs). Để xem lại kết quả cũ cần dùng đúng dữ liệu tương ứng với phiên bản đó.

```powershell
$run = Join-Path "arena/out" ("v2.1-" + [guid]::NewGuid().ToString("N"))
$tune = Join-Path $run "tune"
$verify = Join-Path $run "verify"
cargo run --release --locked -p meme-duel-arena --bin meme-lab -- catalog $tune
cargo run --release --locked -p meme-duel-arena --bin meme-lab -- balance $tune 20 20261215
cargo run --release --locked -p meme-duel-arena --bin meme-lab -- catalog $verify
cargo run --release --locked -p meme-duel-arena --bin meme-lab -- balance $verify 24 32028014
node scripts/arena/balance.mjs $tune $verify
```

Mỗi thư mục có `library.json`, `summary.json`, `games.csv`, `decks.csv` và `cards.csv`. Seed bằng `mốc + vòng × 104729 + i × 1009 + j × 41`, với vòng và chỉ số hai bộ bắt đầu từ 0, `i < j`. Trình kiểm đối chiếu danh mục, 35 kế hoạch, giới hạn bản sao, nguyên liệu, đồng minh và sáu mã Phong Ấn. Nó kiểm lịch đổi bên, số ván thắng và seed trùng. Có đủ nguyên liệu trong bộ chưa bảo đảm sẽ rút đúng lúc, còn ô trống và vượt qua phản ứng của đối phương.

Các kết quả chỉ mô tả các bộ mẫu, chính sách bot và tập seed đã ghi. Người chơi thật, bộ tự xếp và mức máy khác cần được đánh giá riêng.
