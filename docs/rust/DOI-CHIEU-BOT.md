# Đối chiếu 35 bộ và sáu mảnh Phong Ấn

Đo ngày 16/12/2026 trên nhánh `rust/arena`, sau khi tạm rút BR-12, BR-13, N4 và N22. Lõi Rust v2 giữ 929 mã chơi được. Bài đo dùng [35 bộ mẫu](../../arena/data/presets.json). [Bốn bộ đủ ảnh](BON-BO.md) có danh sách riêng.

**Để xem ngay**, chạy lệnh sau ở gốc kho với Node.js 24. Mở `arena/out/guide/Can-bang.html` trên máy. Trang chạy ngoại tuyến, có tìm kiếm không dấu, đổi độ khó, so từng đối thủ và tải số liệu của riêng những hàng đang hiện.

```sh
node scripts/arena/balance-book.mjs
```

## Đổi một lá có giúp gom đủ sáu mảnh?

**Có, trong cả năm lịch so sánh.** Ở vị trí thứ 38, Fainting Goats (N15) thay Chằm Zn (TG-03). Hai lá cùng là Tuner cấp 3, 1.000 công. Chằm Zn có thể loại một quái trong mộ để tự gọi. Nếu mất một mảnh ở bước đó, bộ hiện tại không thể lấy lại. Giữ nguyên sáu mã, điều kiện thắng và giới hạn sáu lá khi kết lượt. Xem [các cách giữ và thu hồi mảnh](PHONG-AN.md#cách-giữ-mảnh).

Mỗi cột lấy số ván thắng tương ứng chia cho toàn bộ ván của phương án đó, gồm cả hòa và thua. **Thắng đủ sáu** nằm trong **thắng chung**. Với cùng thứ tự xào, mỗi bên được đi trước một lần. Số ghế ghi vị trí của Phong Ấn trong dữ liệu. Mỗi lần đổi ghế trong bảng cũng đổi mốc xào.

| Độ khó hai bên | Mốc xào | Ghế | Ván mỗi phương án | Đủ sáu với TG-03 → N15 | Thắng chung với TG-03 → N15 |
| --- | ---: | ---: | ---: | ---: | ---: |
| Chiến thuật, mẫu mới | 914121671 | 0 | 34.816 | 43,40% → 48,45% | 48,90% → 51,30% |
| Chiến thuật, mẫu gốc | 215184787 | 1 | 34.816 | 42,95% → 48,49% | 48,18% → 51,05% |
| Chiến thuật | 343184227 | 0 | 13.056 | 42,71% → 48,31% | 48,23% → 50,85% |
| Cao thủ | 443184227 | 1 | 13.056 | 36,88% → 40,79% | 38,56% → 41,85% |
| Tập sự | 543184227 | 1 | 13.056 | 42,33% → 44,19% | 42,81% → 44,70% |

Ở mẫu mới, số ván thắng đủ sáu tăng từ 15.109 lên 16.867. Chênh lệch **+5,049 điểm phần trăm** có khoảng tin cậy xấp xỉ 95% từ +4,698 đến +5,401. Thắng chung tăng từ 17.025 lên 17.862, tức +2,404 điểm, khoảng +2,042 đến +2,766. [Mã đo](../../arena/core/examples/seal_match.rs) tính một chênh lệch ghép cặp cho mỗi lượt xào sau khi lấy trung bình hai thứ tự đi trước. Khoảng này chỉ mô tả độ biến thiên theo lượt xào với các bot và bộ bài đã chọn.

**Điểm cần thử với người chơi** là khác biệt giữa các đối thủ. Trong cùng 1.024 ván mỗi cặp ở mẫu mới, bản N15 chỉ thắng Ngọt 212 ván, trong đó 173 ván đủ sáu. Cũng bản này thắng Lật Kèo 789 ván, trong đó 761 ván đủ sáu. Nên thử cả hai cặp khi duyệt lá hỗ trợ mới. Việc cộng thêm sức mạnh đồng loạt có thể khiến cặp dễ càng chênh lệch.

Hai lịch cuối trong [bảng theo đối thủ](phong-an-16-12.csv) thay cách phản ứng của Tập sự khi sắp vào giao tranh và thấy mảnh ngửa ở phía kia. Cả hai đều dùng N15 và cùng 13.056 ván đối chứng ở mốc 733869299. Phong Ấn thắng chung 44,78% với cách đánh hiện hành, 44,20% khi thử ưu tiên gọi quái và 44,81% khi thử úp bài. Hai thử nghiệm chỉ nằm trong chương trình đo.

## Mức máy nào làm lộ chênh lệch giữa các bộ?

Với **120 vòng ở mốc 2026121607**, mỗi bộ có 8.160 ván gặp 34 bộ còn lại ở mỗi mức đang đo. Thắng tính một điểm, hòa nửa điểm. Bảng dùng phần trăm số điểm tối đa. Khoảng 40–60% là cách lọc các bộ nên xem trước khi đánh thử. Kết quả của người chơi có thể khác.

| Hai bên cùng cấp | Đi trước | Đi sau | Phong Ấn | Bộ trong khoảng 40–60% | Thấp nhất | Cao nhất |
| --- | ---: | ---: | ---: | ---: | --- | --- |
| Tập sự | 54,96% | 45,04% | 44,09% | 23/35 | Project Sekai 33,81% | Bộ Tộc Mixi 65,59% |
| Chiến thuật | 53,90% | 46,10% | 51,32% | 35/35 | Cà Khịa 44,42% | Triều Đình 55,43% |
| Cao thủ | 54,19% | 45,81% | 41,41% | 32/35 | HoYoverse 39,14% | Bộ Tộc Mixi 67,54% |

Ở Cao thủ, Chiikawa cũng đạt 66,95%. Nên kiểm xem người thật có tìm được cùng cách khai thác Bộ Tộc Mixi và Chiikawa, đồng thời thử những nước mà bot HoYoverse thường bỏ qua. Người đi trước có lợi ở cả ba mức. Khi so hai bản của một lá, hãy đổi người đi trước và giữ nguyên thứ tự xào.

Khi gặp Chiến thuật, Cao thủ đạt **64,18%** điểm và Tập sự đạt **33,96%**. Mỗi hàng trong [bảng theo bộ](bot-bo-16-12.csv) so hai mức máy **khi cầm cùng bộ**. Ví dụ, Cao thủ cầm Phong Ấn đạt 52,51% khi đối đầu Chiến thuật. Khi hai bot đổi vai, Chiến thuật cầm Phong Ấn đạt 37,41%. Hai điểm thuộc hai ván khác nhau.

[Chương trình đấu máy](../../arena/core/examples/bot_match.rs) ghép 595 cặp bộ, đổi bên đi trước, rồi cho hai bot đổi vai trong từng thứ tự. Một lịch 120 vòng chạy 285.600 lượt. Nếu hai bên cùng cấp, mỗi ván lặp ở hai góc nhìn, còn 142.800 ván riêng và điểm chung tất yếu là 50%. Trong [bảng tổng](bot-16-12.csv), `paired_w`, `paired_d` và `paired_l` đếm các cặp đổi vai theo tổng điểm trên hai ván. Một thắng, một thua được tính là cặp ngang. Lịch 24 vòng ở mốc 1926081703 là phép kiểm ngắn riêng.

## Đo lại và kiểm dữ liệu

Dùng Rust ổn định và Node.js 24 từ thư mục gốc. Phép kiểm đầu chỉ đọc dữ liệu và thử bộ phân tích. Lệnh thứ hai chạy đủ 17 lịch, dùng ba luồng mỗi lịch, so từng ô kể cả dấu kiểm kết quả ván. Giữ lại cột thời gian riêng trong nhật ký vì cấu hình máy làm thay đổi thời gian xử lý.

```sh
node --test scripts/arena/balance-book.test.mjs scripts/arena/balance-replay.test.mjs
node scripts/arena/balance-replay.mjs
```

Khi thử sửa luật, dùng `node scripts/arena/balance-replay.mjs --out arena/out/do-lai-01` để lưu 17 báo cáo và 3 CSV vào thư mục mới mà không ghi đè mốc cũ. Công cụ báo những ô khác và yêu cầu thư mục đích chưa tồn tại.

Để kiểm riêng một lịch, chọn một trong hai lệnh sau.

```sh
cargo run --release --locked -p meme-duel-core --example seal_match -- 512 914121671 1 0 3
cargo run --release --locked -p meme-duel-core --example bot_match -- 2 1 120 2026121607 3
```

Xem thêm [tác động riêng của lần tạm rút](CAN-BANG-TAM-RUT.md) và [cách ba mức máy chọn nước](BOT.md).
