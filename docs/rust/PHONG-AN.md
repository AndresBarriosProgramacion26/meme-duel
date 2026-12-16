# Phong Ấn và cơ hội gom đủ sáu mảnh

**Đối chiếu ngày 16/12** sau khi tạm rút bốn mã và cập nhật Tập sự nằm ở [bảng 34 đối thủ](DOI-CHIEU-BOT.md). Các con số dưới đây được giữ để so với bản cũ.

**Bộ mẫu v2.1 · Luật v2 · Đo ngày 15/12/2026.** Gặp đủ 34 đối thủ ở mức Chiến thuật, Phong Ấn thắng nhờ gom đủ sáu mảnh trong **48,49%** tổng số ván, tăng từ **42,93%**. Tỉ lệ thắng bằng mọi cách tăng từ **48,12% lên 51,03%**. Mỗi phương án được kiểm trên cùng 34.816 ván.

Lần đo này diễn ra trước khi tạm rút bốn mã. Phong Ấn giữ nguyên danh sách sau lần đó. Năm bộ đối thủ có thay đổi được đo riêng trong [kiểm tra sau tạm rút](CAN-BANG-TAM-RUT.md).

## Cách giữ mảnh

- **Tay bài.** [Lõi Rust](../../arena/core/src/resolve.rs) cộng các mã X1 đến X6 khác nhau trên tay và các quái Phong Ấn ngửa trên sân của cùng một người. Bạn có thể giữ cả sáu trên tay, hoặc giữ một mảnh trên tay và năm mảnh ngửa trên sân. Quái úp, lá dưới quái Xyz, trong mộ hoặc đã bị loại đều không tính.
- **Thời điểm.** Máy kiểm sau lần rút đầu ván và sau mỗi lệnh khi chuỗi phản ứng đã giải quyết xong. Chỉ khi kết lượt với hơn sáu lá trên tay mới phải bỏ từng lá đến khi còn sáu. Nếu đã đủ mã sau khi rút, bạn có thể thắng ngay cả khi đang cầm tám lá.
- **Tìm hay lấy lại.** Gọi ngửa một mảnh để tìm một mảnh khác trong bộ. Dùng Lương về để rút một lá và có thêm lượt gọi thường nếu chưa nhận lượt gọi thêm. Mảnh đã xuống mộ thì dùng Press F lấy về tay. Thức Tỉnh Đê đưa mảnh về sân ở thế thủ, bỏ qua hiệu ứng tìm bài nhưng vẫn tính mảnh ngửa.
- **Phản ứng.** Nếu đối thủ đang có mảnh ngửa, trả mảnh đó về tay họ vẫn giữ nguyên số mã đang được tính. Phá quái hoặc lật úp nó sẽ giảm số mảnh đang tính. Hãy chừa cách xử lý khi họ gọi lại quái từ mộ.
- **Kết quả.** Cạn bộ khi phải rút tiếp, hoặc LP về 0, có thể kết thúc ván trước lần kiểm đủ sáu mã. Giao diện xem lại cần dùng người thắng và lý do kết thúc. [Góc nhìn của đối thủ](../../arena/core/src/view.rs) vẫn ẩn tên lá trên tay, kể cả lúc thắng.

## Vì sao đổi một lá

Ở vị trí thứ 38 trong [bộ chính](../../arena/data/presets.json), **Fainting Goats (N15)** thay **Chằm Zn (TG-03)**. Cả hai là Tuner cấp 3, 1.000 công, cùng chủ đề Trở lại. Chằm Zn có thể tự gọi bằng cách loại một quái trong mộ. Nếu chọn nhầm mảnh Phong Ấn, bộ này không còn cách lấy lại. Trong 34.816 ván đối chứng, bot trả phí bằng một mảnh ở 6.393 ván, rồi thua 5.616 ván trong số đó. Bot chưa từng bỏ mảnh để giảm tay về sáu trong tập này.

Mỗi mã X chỉ được dùng một bản. [Trình kiểm bộ](../../arena/core/src/catalog.rs) chặn bản thứ hai, nên ưu tiên tìm mã chưa có sẽ không giúp các bộ hợp lệ. Giữ nguyên số mảnh, cách chia bài, điều kiện thắng và giới hạn tay. Các bộ khác vẫn dùng được Chằm Zn.

Fainting Goats có 1.000 thủ gốc, thấp hơn 200 so với Chằm Zn. Khi có một mảnh ngửa cùng chủ đề khác hệ trên sân của bạn, Fainting Goats nhận thêm 500 công và thủ. Khi bị phá, nó cho rút một lá. Khi cần chuyển sang tấn công, ghép nó với Nghe Nói Mà Vã Cả Mồ Hôi cấp 3 để Đồng bộ Hội người ổn mà vẫn giữ đủ mảnh. Đổi lại, bộ mất cách tự gọi Tuner từ tay và giảm 500 công của quái đối phương.

## Đối chứng cùng tay bài

[Chương trình Rust](../../arena/core/examples/seal_match.rs) dựng bản cũ bằng cách trả TG-03 về đúng vị trí trong bộ nhớ. Mỗi seed dùng cùng hai bộ, ghế và thứ tự xào ở cả hai phương án. Mỗi bên được đi trước một lần. Bot chỉ nhận góc nhìn của bên đang hành động. Số ván ở bảng dưới tính **cho từng phương án**. Mẫu số của cả hai tỉ lệ là tất cả các ván, kể cả hòa.

| Lịch đo | Mức hai bên | Ghế Phong Ấn | Số ván | Thắng đủ sáu, TG-03 → N15 | Thắng chung, TG-03 → N15 |
|---|---|---:|---:|---:|---:|
| Thử phương án | Chiến thuật | 1 | 5.440 | 43,75% → 48,81% | 50,20% → 52,11% |
| Kiểm độc lập | Chiến thuật | 1 | 34.816 | 42,93% → 48,49% | 48,12% → 51,03% |
| Đổi ghế, seed mới | Chiến thuật | 0 | 13.056 | 42,63% → 48,05% | 48,20% → 50,61% |
| Kiểm mức Cao thủ | Cao thủ | 1 | 13.056 | 36,83% → 40,74% | 38,51% → 41,82% |
| Kiểm mức Tập sự | Tập sự | 1 | 13.056 | 61,24% → 67,00% | 61,75% → 67,33% |
| Lịch kiểm 35 bộ đã dùng ở v2 | Chiến thuật | 1 | 1.632 | 42,59% → 45,89% | 47,92% → 48,04% |

Tập kiểm độc lập gồm 512 seed mỗi đối thủ. Mỗi seed đóng góp một quan sát bằng chênh lệch kết quả trung bình của hai thứ tự đi trước. Khoảng tin cậy 95% xấp xỉ bằng chênh lệch trung bình cộng trừ 1,96 lần sai số chuẩn trên 17.408 quan sát ghép cặp. Phép đo phản ánh dao động theo seed với đúng các bot và bộ đang thử. Chúng tôi chọn seed mới cho tập kiểm sau khi khảo sát nhiều phương án. Hiện chưa có dữ liệu người chơi thật.

| Chỉ số trên 34.816 ván | TG-03 | N15 | Chênh lệch |
|---|---:|---:|---|
| Thắng đủ sáu | 14.946 | 16.883 | +5,56 điểm phần trăm, khoảng 95% từ +5,20 đến +5,92 |
| Thắng chung | 16.752 | 17.765 | +2,91 điểm phần trăm, khoảng 95% từ +2,54 đến +3,28 |
| Thắng khi đi trước, 17.408 ván | 52,74% | 55,57% | +2,83 điểm phần trăm |
| Thắng khi đi sau, 17.408 ván | 43,49% | 46,48% | +2,99 điểm phần trăm |
| Đạt tối đa năm mảnh rồi thua | 9.407 | 8.572 | Giảm 835 ván |
| Đủ sáu ngay lượt 1 | 15 | 15 | Giữ nguyên số lần |

Phong Ấn tăng số ván thắng đủ sáu trước cả 34 đối thủ. Tính cả các cách thắng khác, bộ này tiến bộ ở 30 cặp, hòa mức cũ trước Ai Hỏi và giảm trước Ngọt, CS, Brainrot. Với 1.024 ván mỗi đối thủ, **Ngọt** vẫn khó nhất, 246 → 245 ván thắng cho Phong Ấn. **Lật Kèo** vẫn là đối thủ dễ thắng nhất, 734 → 760. Trước CS, số ván thắng giảm từ 357 xuống 339. Trước Mèo Meme, kết quả tăng từ 453 lên 479.

[Lịch 35 bộ](CAN-BANG.md) chỉ có 48 ván mỗi cặp. Trong 1.632 ván có Phong Ấn, tỉ lệ thắng chung tăng 0,12 điểm phần trăm với khoảng 95% từ −1,58 đến +1,82. Chỉ riêng lịch ngắn này chưa đủ để kết luận có tăng tỉ lệ thắng chung. Tần suất gọi quái bộ phụ giảm từ 34,13% xuống 19,73% trên lịch đó.

## Thử cách đối phó ở mức Tập sự

Đây là một phép thử riêng, dùng N15 cho cả hai phương án. Hai bot cùng là Tập sự. Mỗi khi bot định chọn Giao tranh và nhìn thấy một mảnh ngửa của địch, chương trình thử một ưu tiên khác trên danh sách lệnh hợp lệ. Mỗi phương án chạy 13.056 ván cùng lịch.

| Ưu tiên trước khi đánh | Số ván Phong Ấn thắng | Tỉ lệ |
|---|---:|---:|
| Giữ cách chọn của game | 8.873 | 67,96% |
| Gọi thường quái ngửa đầu tiên có ít nhất 1.300 công gốc, không cần hiến | 7.770 | 59,51% |
| Úp bẫy đầu tiên có thể chặn phép, chặn gọi hoặc khóa hiệu ứng quái vừa vào sân | 8.879 | 68,01% |

Ưu tiên gọi thêm quái giảm 8,45 điểm phần trăm cho Phong Ấn, khoảng 95% từ −9,07 đến −7,82. Chỉ ưu tiên úp bẫy thay đổi +0,05 điểm, khoảng 95% từ −0,02 đến +0,11. Cả hai lựa chọn chỉ tồn tại trong chương trình đo. Hướng thử tiếp là dạy máy tận dụng lần gọi còn lại trước khi đánh, đồng thời giữ cơ hội kết thúc ván ngay nếu đã đủ sát thương. Cần kiểm trên các bộ khác và với người mới trước khi đổi hành vi [bot trong game](BOT.md).

## Chạy lại

Tham số lần lượt là số vòng, mốc seed, mức bot, ghế Phong Ấn và số luồng. Giữ thứ tự 35 bộ hiện tại. Seed bằng `mốc + vòng × 104729 + i × 1009 + 34 × 41`, với `i` là chỉ số đối thủ từ 0 đến 33 và vòng bắt đầu từ 0. Chương trình in số ván từng cặp và tổng. Hai lệnh cuối dùng cùng lịch cho phép thử Tập sự.

```powershell
cargo run --locked --release -p meme-duel-core --example seal_match -- 80 75129103 1 1 3
cargo run --locked --release -p meme-duel-core --example seal_match -- 512 215184787 1 1 3
cargo run --locked --release -p meme-duel-core --example seal_match -- 192 343184227 1 0 3
cargo run --locked --release -p meme-duel-core --example seal_match -- 192 443184227 2 1 3
cargo run --locked --release -p meme-duel-core --example seal_match -- 192 543184227 3 1 3
cargo run --locked --release -p meme-duel-core --example seal_match -- 24 32028014 1 1 3
cargo run --locked --release -p meme-duel-core --example seal_match -- 192 733869299 3 1 3 --novice-summon
cargo run --locked --release -p meme-duel-core --example seal_match -- 192 733869299 3 1 3 --novice-set
```

Các [kiểm thử Rust](../../arena/core/src/tests.rs) bao gồm trường hợp thắng từ lần rút mở màn ở cả hai ghế, đủ sáu trước khi giảm tay, bẫy bị chặn hoặc kích hoạt thành công, cạn bộ ở lần rút thứ hai và Fainting Goats bị phá giúp thắng trong lượt đối thủ. Bản ghi vẫn dùng `RULESET = 2`. [Chương 8](GOI-Y-CHUONG.md) giữ seed 543 và đổi đoạn cuối để khớp lựa chọn của máy với bộ mẫu mới.
