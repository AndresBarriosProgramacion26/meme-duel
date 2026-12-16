# Viết và kiểm hiệu ứng Meme Duel

Lấy **mã lá** làm điểm bắt đầu. Tìm `AH-02` trong [rules.tsv](../../arena/data/rules.tsv) sẽ thấy `Counter`, `Hand`, `counter`. Dữ liệu web cũ vẫn ghi quái. Trong bản Rust đây là **bẫy phản công tốc độ 3**. Muốn biết chính xác lá được phép làm gì, đi từ mã đến nước hợp lệ rồi kiểm kết quả trên bàn.

## Sửa ở đâu?

[Bộ luật hiện tại](LUAT.md) dùng **515 quái, 276 phép và 142 bẫy**. Có 96 quái bộ phụ trong số 515 quái. Phân biệt giới hạn số bản khi xếp bộ với giới hạn kích hoạt trong lượt. Ví dụ, mỗi mã phép chỉ dùng một lần mỗi lượt dù có nhiều bản.

| Cần thay | Nơi sở hữu |
| --- | --- |
| Hiệu ứng của một mã đã có | [rules.tsv](../../arena/data/rules.tsv) có 10 cột cách nhau bằng tab, theo thứ tự `code, skill, route, style, theme, level, id, name, atk, def`. [Catalog::read](../../arena/core/src/catalog.rs) ghép theo `code` và đối chiếu `id, name`. Bộ bài lưu `id`, ví dụ MM-01 có ID `meo-ha`. Tên hiển thị có thể trùng. |
| Loại, đích, thời điểm, phí | [skills.rs](../../arena/core/src/skills.rs) gắn mỗi `Skill` với quái, phép hoặc bẫy, đích `Aim`, cửa đáp `Window` và mô tả. `activation_cost` giữ phí LP. `style` phân biệt loại nhỏ và quyết định tốc độ. `Card::rules_text` và `recipe_text` tạo lời in, tối đa 200 ký tự mỗi phần theo kiểm thử hiện có. |
| Phối hợp | [traits.rs](../../arena/core/src/traits.rs) đặt tên và lời cho từng `Route`. `Card::related` nhận các lá trùng chủ đề, cùng hệ khác trung lập hoặc chung nhãn khác trung lập. Đổi `theme` vẫn giữ hai đường sau. |
| Số bản, Tuner, thang, mũi tên và liên kết Nghi lễ | [Nguồn gốc](../balance/effects-v1.json) và [các gói mở rộng](../balance/effects-expansion/) đi qua [bộ lọc](../../src/game/decks.ts) và [trình xuất](../../scripts/arena/export.mjs) sang [source.json](../../arena/data/source.json). `limit` mặc định 3. [MM-10](../balance/effects-expansion/chain-effects.json) cho 2 bản, [SV-14](../balance/effects-expansion/summon-procedures.json) cho 1. Sửa nguồn rồi chạy `node scripts/arena/export.mjs` khi cần đồng bộ. |
| Danh sách bộ thử | [presets.json](../../arena/data/presets.json) giữ 35 bộ chính thức của Rust. `Catalog::validate` yêu cầu đúng 40 lá chính có ít nhất 1 quái, tối đa 15 lá phụ, đúng vùng và giới hạn bản sao theo ID. [strategy.tsv](../../arena/data/strategy.tsv) giữ lời hướng dẫn. |

## Từ một nước đi đến kết quả

1. [choices.rs](../../arena/core/src/choices.rs) tạo lệnh qua `Game::actions`. Kiểm điều kiện, phí và đích ở đây trước khi cho chọn. [materials.rs](../../arena/core/src/materials.rs) kiểm nguyên liệu và ô đặt. Mặt nạ nguyên liệu dùng bit 0–6 cho sân, bit 7+h cho lá thứ h trên tay, đếm từ 0.
2. [Game::select](../../arena/core/src/lib.rs) kiểm `rev` và chỉ mục. `play` xác nhận lệnh rồi gọi [commit](../../arena/core/src/resolve.rs). Trả LP hoặc bỏ bài ngay. LP còn lại phải dương. Gọi trực tiếp dùng nguyên liệu ngay, còn phép Dung hợp và Nghi lễ chỉ lấy nguyên liệu khi phép thành công.
3. `actor()` chỉ người đang được chọn, có thể khác chủ lượt `active()`. Sau mỗi đáp trả, quyền chọn sang bên kia. Điều kiện cửa đáp và tốc độ đều phải hợp lệ. Sau tốc độ 3 chỉ tốc độ 3 được nối. Khi bỏ qua hoặc hết nước đáp, `resolve_chain` xử lý từ cuối về đầu. `refresh_target` theo đúng bản vật lý và lần vào sân, tránh đánh nhầm quái mới đứng cùng ô.
4. Chọn đúng thời điểm trong [resolve.rs](../../arena/core/src/resolve.rs). `on_entry` xử lý vào sân, `pair` gọi kèm, `spell` xử lý phép, `after_support` áp nhánh hỗ trợ, `consume` trả nguyên liệu, `attack` xử lý giao tranh, `destroyed` xử lý bị phá, `advance` chuyển lượt. Chỉ số phụ thuộc đội hình được tính trong [Game::stats](../../arena/core/src/lib.rs). `check` kiểm điều kiện thắng.
5. [view.rs](../../arena/core/src/view.rs) xuất thông tin từng ghế và các sự kiện `Cue`. Chỉ người có quyền chọn nhận danh sách lệnh. Cả hai bên đều nhận sự kiện công khai, nên tránh ghi danh tính bài vừa rút hoặc chỉ số tay bí mật. [Máy chơi](../../arena/core/src/bot.rs) cũng đọc góc nhìn này.

## Hai băng mẫu chạy được

**Gọi Đồng bộ** · [Băng synchro](../../arena/data/showcase.json) dùng Mèo Meme gặp Ai Hỏi, seed 1488. MM-01 `Reveal + Pair` cấp 2 là Tuner. Gọi thường ở ô 1, xem hàng sau và rút 1 lá. `Pair` gọi MM-03 cấp 4 vào ô 0 ở thế thủ và bỏ qua `Highroll`. Còn 33 lá trong bộ chính. Nước `Fuse` dùng mặt nạ 3, tức hai ô 0 và 1, để gọi MM-E1 cấp 6. Sự kiện `extra` ghi đúng hai nguyên liệu ở `paid`.

**Đáp trả** · Trong **Xem triệu hồi → Bốn mắt xích**, [ván mẫu `chain`](../../arena/data/showcase.json) dùng Brainrot gặp Ai Hỏi với mã xáo 2178. Ở bước 15, ghế 0 còn 5.800 LP, ghế 1 còn 8.000 LP.

| Bước trước lệnh | Ghế | Nước đi |
| ---: | ---: | --- |
| 15 | 0 | Gọi thường BR-01 vào ô 2. Đối thủ có cơ hội đáp trước khi quái vào sân. |
| 16 | 1 | Mở TN15. `Surprise` tốc độ 2 sẽ gây 600 sát thương và cho người mở rút một lá. |
| 17 | 0 | Mở BR-17. `Counter` tốc độ 3 nhắm vào TN15. |
| 18 | 1 | Mở CP20. `Counter` tốc độ 3 nhắm vào BR-17. |

Xử lý từ mắt xích cuối lên. Nhờ có quái cùng chủ đề, `Sting` của CP20 gây 300 sát thương. CP20 chặn BR-17 nên TN15 vẫn gây 600 sát thương và ghế 1 rút một lá. BR-01 vào ô 2. Ghế 0 còn **4.900 LP**, ghế 1 còn **8.000 LP**. Cả ba bẫy đều vào mộ.

Nếu ghế 1 chọn `Pass` ở bước 18, BR-17 chặn TN15. CP20 vẫn úp. BR-01 vào sân, cả hai bên giữ nguyên LP. [Kiểm thử](../../studio/sim/tests/recipes.rs) chạy cả hai lựa chọn và giữ thêm một ván cũ trong đó bẫy còn ngửa sau khi xử lý.

## Thử một ý tưởng

- **Tái dùng luật đã có.** Trong [Studio](../../studio/sim/README.md), thử trên MM-01 với `{"name":"Mèo xin thêm 5 phút","skill":"Focus","route":"Cover","atk":900,"def":1200}`. Đầu mỗi lượt của mình tăng 250 công, tối đa 1.000. Có bài ở hàng sau thì thêm 500 thủ. Đây là bản thử trong bộ sao chép. Kho chính vẫn có 933 mã.
- **Cần hành vi mới.** [Điệu nhảy kẹt ở 99%](DE-XUAT.md) muốn giữ lá vừa tìm ở đầu bộ. `Shrink` có thể khóa hiệu ứng vào sân nhưng không thực hiện việc giữ lá. Nếu triển khai, cần xác định cửa đáp, phí, cách `seek` xử lý lá tìm được, nhánh bị chặn và điều kiện thắng Phong Ấn. Thêm kiểm thử trước khi gán mã. Với ngoại lệ theo mã, xem `PK14` trong `responses`, `PN25/Q6` trong `cast_list` và `responses`, `TL-03` trong `spell`, hoặc `BR-E4` trong `fusion_count`.

Từ thư mục gốc, chạy hai ví dụ rồi kiểm toàn bộ lõi. Nếu kết quả luật thay đổi, rà lại `RULESET`, tính tương thích băng và các bộ mẫu trước khi phát hành.

```powershell
cargo test --locked --manifest-path studio/sim/Cargo.toml --test recipes -- --nocapture
cargo test --locked -p meme-duel-core -p meme-duel-room
```
