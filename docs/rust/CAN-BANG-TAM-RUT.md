# Cân bằng khi tạm rút bốn mã

Ngày 16/12/2026, phương án `mixed` thay sáu vị trí trong [35 bộ mẫu](../../arena/data/presets.json). Cả sáu lá thay vào đều giữ cấp và chủ đề của lá cũ. Mỗi bộ vẫn có 40 lá chính và giữ nguyên bộ phụ. **Hội Anh Em giảm nhiều nhất, 0,93 điểm phần trăm.** Tác động có thể lớn hơn ở một cặp cụ thể. Gặp Toang, Brainrot thắng 84/192 ván sau khi thay, so với 94/192 trước đó.

## Kết quả trên 61.440 ván

Vị trí tính từ 1 trong bộ chính. Mỗi hàng có 6.528 ván cho từng phương án. Tỷ lệ thắng tính trên mọi ván kể cả hòa. Hai cột cuối dùng **điểm phần trăm**, lấy mới trừ cũ trước khi làm tròn.

| Bộ | Vị trí | Mã cũ → mã mới | Thắng cũ | Thắng mới | Chênh lệch | Khoảng 95% |
|---|---|---|---|---|---|---|
| Ai Hỏi | 37 | N4 → CK-02 | 3.148 (48,22%) | 3.096 (47,43%) | −0,80 | −1,32 đến −0,27 |
| Hội Anh Em | 32 | N22 → AE-08 | 3.424 (52,45%) | 3.363 (51,52%) | −0,93 | −1,47 đến −0,40 |
| Brainrot | 17 và 18 | BR-12 → BR-06, BR-13 → US5 | 3.277 (50,20%) | 3.242 (49,66%) | −0,54 | −1,19 đến +0,12 |
| 500BRO | 32 | N22 → AE-08 | 3.196 (48,96%) | 3.183 (48,76%) | −0,20 | −0,66 đến +0,26 |
| Naruto | 39 | N22 → AE-08 | 3.502 (53,65%) | 3.523 (53,97%) | +0,32 | −0,27 đến +0,92 |

Trong 30.720 cặp ván cùng lịch, 1.490 cặp đổi bên thắng hoặc đổi trạng thái hòa. Số ván hòa giảm từ 5 xuống 3. Số đòn đánh (`attack`) giảm từ 246.146 xuống 245.674. Trong hai lượt đầu, Brainrot có ít hơn 23 ván đưa quái lên sân (`summon`, `setunit` hoặc `extra`), nhưng số ván gọi từ bộ phụ tăng từ 5.037 lên 5.168. Bốn bộ kia giữ nguyên số ván mở sân.

## Cách đo và giới hạn

Cả hai phía dùng bot cấp 1 trên cùng lõi Rust luật v2. Có 160 cặp bộ liên quan, mỗi cặp dùng 96 seed. Mỗi seed giữ nguyên ghế và đổi bên đi trước một lần. Từng bộ gặp đủ 34 đối thủ. Khi hai bộ trong bảng gặp nhau, cả hai hàng cùng tính ván đó.

Khoảng 95% là xấp xỉ chuẩn cho chênh lệch ghép cặp. Với mỗi đối thủ, lấy trung bình chênh lệch thắng của hai thứ tự đi trước theo từng seed, rồi ước lượng phương sai trên 96 seed. Các đối thủ có trọng số bằng nhau. Mẫu này chỉ đo bot cấp 1 trên lịch đã chọn. Chưa thể suy ra kết quả khi người thật chơi hoặc tách riêng tác động từng lá của Brainrot.

## Chạy lại bằng PowerShell

Từ gốc dự án có bộ mẫu mới, dùng Git có commit `a0a077c`, tar, Rust và Python 3.10 trở lên. Chọn thư mục đầu ra chưa tồn tại. Các lệnh sau tách riêng mã nguồn của lõi cũ để cả hai phương án cùng qua kiểm tra bộ bài.

```powershell
$dir = 'arena/out/meme-holds'
New-Item -ItemType Directory -Path $dir -ErrorAction Stop | Out-Null
git archive --format=tar --output="$dir/base.tar" a0a077c Cargo.toml Cargo.lock arena/Cargo.toml arena/src arena/data arena/core arena/room arena/lan
tar -xf "$dir/base.tar" -C $dir
cargo build --locked --release -p meme-duel-core --manifest-path "$dir/Cargo.toml" --target-dir "$dir/target"
python -B scripts/arena/experiments/meme-holds/compare.py --dll "$dir/target/release/meme_duel_core.dll" --csv "$dir/games.csv"
```

[Chương trình đo](../../scripts/arena/experiments/meme-holds/compare.py) hoàn tác sáu ô trong bộ nhớ để dựng bản cũ. Nó gọi `validate` cho cả 70 danh sách và đối chiếu bản cũ với DLL trước khi gọi `resume` với lịch sử rỗng. Nếu DLL chặn bốn mã tạm rút, phép đo dừng. Để thử nhanh 640 ván, bỏ `--csv` cùng tên tệp và thêm `--seeds 1`. Tệp CSV đầy đủ ghi từng ván và không ghi đè tệp đã có.
