# Meme Duel — Danh sách bài v1

Ngày: 2026-12-01 · Tổng: **166 lá** (5 hệ × 25 lá + 15 lá trung lập + 20 lá meme quốc tế + 6 mảnh Bị Phong Ấn)

**Cách đọc:**
- **Loại:**
  - Q = quái hiệu ứng, QT = quái thường (không hiệu ứng), Tuner = quái Tuner.
  - P = quái Pendulum, ghi kèm Scale, ví dụ `P[S5]`.
  - Phép: Thường / Duy trì / Nhanh (Quick-Play) / Sân (Field) / Nghi lễ / Dung hợp.
  - Bẫy: Thường / Duy trì / Phản (Counter).
- **Chỉ số:** `L4 1700/1000` là 4 sao, ATK 1700, DEF 1000. Quái Xyz ghi R (hạng), quái Link ghi LINK-n kèm mũi tên.
- **"1 lần/lượt"** tính theo tên lá.
- Cột "Meme gốc" cho biết lá lấy từ meme nào, để bạn tìm ảnh gắn vào.
- **Thuật ngữ thống nhất:** "triệu hồi thường", "triệu hồi đặc biệt", "triệu hồi Link / Xyz / Synchro / Pendulum / Dung hợp / Nghi lễ" (không viết "Link Summon"…). "Hội AE" = hệ Hội Anh Em. "Thêm … từ bộ lên tay" = tìm bài; "bốc" chỉ dùng cho lấy lá trên cùng bộ. "Loại bỏ" = banish. "Tháo 1 nguyên liệu" = detach của Xyz.
- Kho bài đã đóng băng; giới hạn số bản và banlist ở `docs/balance/meta-v1.md`.
- **v1.1 (2026-12-01):** đã chỉnh cân bằng theo ngân sách — lý do từng lá ở `docs/balance/changelog.md`, điểm ở `docs/balance/scores-v1.md`, hiệu ứng dạng dữ liệu ở `docs/balance/effects-v1.json`.

---

## 1. Hệ AI HỎI — Khoá đối thủ (Link)

**Lối chơi:** vô hiệu phép, triệu hồi và hiệu ứng mộ của đối thủ. Mũi tên của quái Link được dùng để khoá ô trên sân đối thủ. Hệ thắng bằng cách khiến đối thủ "nói mà không ai nghe".
**Thuộc tính:** Ánh sáng · **Tộc:** Người Hóng

| # | Tên | Loại | Chỉ số | Hiệu ứng | Meme gốc |
|---|---|---|---|---|---|
| 1 | Ai hỏi? | Q | L4 1700/1000 | Khi được triệu hồi: chọn 1 lá úp của đối thủ; lá đó không thể kích hoạt cho tới hết lượt kế tiếp. | Lá "Ai hỏi" / "Ai hỏi mà Bộ trưởng trả lời?" |
| 2 | Seen không rep | Q | L3 1000/1000 | Nhanh (1 lần/lượt): khi đối thủ kích hoạt hiệu ứng của quái trên tay, vô hiệu nó, rồi trả lá này về tay. | Tin nhắn "Đã xem" |
| 3 | Bộ trưởng trả lời? | Q | L6 2200/1600 | Có thể triệu hồi đặc biệt từ tay nếu đối thủ đã kích hoạt từ 2 hiệu ứng trở lên trong lượt này. Nhanh (1 lần/lượt): vô hiệu 1 hiệu ứng chọn mục tiêu lá Ai Hỏi. | Ảnh chế bản tin "Ai hỏi mà Bộ trưởng trả lời" |
| 4 | Hỏi chấm | Q | L2 600/600 | Khi được triệu hồi thường: triệu hồi đặc biệt 1 quái Ai Hỏi từ 4 sao trở xuống từ tay. | Dấu "?" / "hỏi chấm" |
| 5 | Ủa alo? | Q | L4 1500/1500 | Nếu đối thủ có quái mà bạn không có: triệu hồi đặc biệt lá này từ tay. | "Ủa alo?" |
| 6 | Khum quan tâm | Q | L4 1800/800 | Không thể bị chọn làm mục tiêu bởi hiệu ứng của đối thủ. | "Khum quan tâm" |
| 7 | Đang soạn tin… | Q | L1 0/0 | Nếu lá này vào mộ làm nguyên liệu Link: bốc 1 lá; quái Link đó không bị phá bởi chiến đấu ở lượt này. | Dấu "đang soạn tin…" rồi im |
| 8 | Cạn lời | Q | L4 1400/1600 | Mỗi lần đối thủ kích hoạt Phép: quái Ai Hỏi của bạn +300 ATK cho tới hết lượt. | "Cạn lời" |
| 9 | Thuê bao quý khách… | Q | L5 2100/1200 | Khi được triệu hồi: loại bỏ 1 lá trong mộ đối thủ. | "Thuê bao quý khách vừa gọi tạm thời không liên lạc được" |
| 10 | Hỏi gì nói nấy | QT | L4 1900/1200 | *(Không hiệu ứng.)* "Người duy nhất trả lời khi không ai hỏi." | Kiểu "thánh trả lời" |
| 11 | Bơ đẹp | Bẫy Phản | — | Khi đối thủ kích hoạt Phép: vô hiệu và phá lá đó. | "Cho ăn bơ" |
| 12 | Ý kiến hay đấy nhưng… | Bẫy Phản | — | Trả 1000 LP. Khi đối thủ triệu hồi quái: vô hiệu lần triệu hồi đó và phá quái. | "Ý kiến hay đấy nhưng có vấn đề là ai hỏi" |
| 13 | Ai mượn? | Bẫy Thường | — | Khi quái đối thủ tuyên bố tấn công: vô hiệu đòn tấn công, rồi có thể triệu hồi đặc biệt 1 quái Ai Hỏi từ tay. | "Ai mượn mà nói?" |
| 14 | Tắt thông báo | Bẫy Duy trì | — | Đối thủ không thể kích hoạt hiệu ứng của lá trong mộ. | "Tắt thông báo nhóm" |
| 15 | Block | Phép Nhanh | — | Chọn 1 quái ngửa của đối thủ; vô hiệu hiệu ứng của nó cho tới hết lượt. | "Block" |
| 16 | Hóng biến | Phép Thường | — | Thêm 1 quái Ai Hỏi từ bộ lên tay. | "Hóng biến" |
| 17 | Chế độ không làm phiền | Phép Duy trì | — | Lần đầu mỗi lượt đối thủ kích hoạt Phép: đối thủ mất 400 LP. | Chế độ DND trên điện thoại |
| 18 | Phòng chat bị khoá | Phép Sân | — | Quái Ai Hỏi +300 ATK. 1 lần/lượt, khi quái Link Ai Hỏi từ Link-2 trở lên được triệu hồi: bốc 1 lá. | "Nhóm đã bị khoá chat" |
| 19 | Hỏi lắm thế | Bẫy Duy trì | — | 1 lần/lượt, khi đối thủ thêm lá từ bộ lên tay ngoài lượt bốc: họ phải bỏ 1 lá. | "Hỏi lắm thế" |
| 20 | Im lặng là vàng | Phép Thường | — | Lượt này hai bên không thể kích hoạt Bẫy. Bạn bốc 1 lá. | "Im lặng là vàng" |
| **E1** | Seen 9 giờ trước | Link-1 | 800 ↓ | 1 quái Ai Hỏi từ 4 sao trở xuống. Khi được triệu hồi Link: thêm 1 Bẫy Ai Hỏi từ bộ lên tay. | — |
| **E2** | Rep tin nhắn | Link-2 | 1700 ↙↘ | 2 quái. Khi được triệu hồi Link có dùng quái Ai Hỏi: bốc 1 lá. | — |
| **E3** | Ai Hỏi – Bộ Trưởng | Link-2 | 1600 ←→ | 2 quái Ai Hỏi. Nhanh (1 lần/lượt): khi đối thủ kích hoạt hiệu ứng chọn mục tiêu lá bạn điều khiển, vô hiệu nó. | — |
| **E4** | Không Ai Hỏi | Link-3 | 2400 ←↓→ | 2+ quái hiệu ứng. **Đối thủ không thể dùng các ô Main Monster Zone của họ nằm cùng cột với ô mà mũi tên ← → của lá này chỉ tới (tối đa 2 ô).** | — |
| **E5** | Hội Đồng Không Ai Hỏi | Link-4 | 3000 ↖↗↙↘ | 3+ quái, có ít nhất 1 quái Link Ai Hỏi. Khi được triệu hồi Link: trả tối đa 2 lá của đối thủ về tay. | — |

---

## 2. Hệ LẬT KÈO — Phản đòn, mạnh khi đang thua (Pendulum)

**Lối chơi:** quái bị phá thì quay về Extra Deck ngửa, sau đó gọi lại hàng loạt bằng triệu hồi Pendulum. Hệ phản sát thương, và càng thua thì càng mạnh.
**Thuộc tính:** Bóng tối · **Tộc:** Dân Quay Xe

| # | Tên | Loại | Chỉ số | Hiệu ứng | Meme gốc |
|---|---|---|---|---|---|
| 1 | Quay xe | P[S2] | L4 1500/1500 | **Pendulum** (1 lần/lượt): nếu LP bạn thấp hơn đối thủ, chọn 1 quái ngửa và hoán đổi ATK/DEF gốc của nó cho tới hết lượt. **Quái:** khi bị phá, đặt lá này vào ô Pendulum. | "Quay xe" |
| 2 | Uno Reverse | P[S8] | L5 1600/1200 | **Pendulum** (1 lần/lượt): lần đầu bạn nhận sát thương hiệu ứng mỗi lượt, đối thủ nhận thay. **Quái** (1 lần/lượt): khi bạn nhận sát thương chiến đấu, gây cùng lượng đó cho đối thủ. | Lá Uno Reverse |
| 3 | Plot twist | P[S1] | L7 2400/2000 | Có thể triệu hồi đặc biệt từ tay nếu LP bạn không quá một nửa LP đối thủ. **Quái:** khi được triệu hồi, hoán đổi ATK/DEF của mọi quái ngửa của đối thủ. | "Plot twist" |
| 4 | Hú hồn chim én | P[S3] | L3 1200/600 | **Quái:** khi bị chọn làm mục tiêu tấn công, đổi sang thế thủ. Không bị phá bởi chiến đấu 1 lần mỗi lượt. | "Hú hồn chim én" |
| 5 | Tới công chuyện | P[S7] | L6 2400/1200 | **Quái:** khi được triệu hồi Pendulum, quái Lật Kèo +500 ATK cho tới hết lượt. | "Tới công chuyện luôn" |
| 6 | Tôi biết nhưng không thể chứng minh | P[S5] | L4 1400/1600 | **Pendulum** (1 lần/lượt): xem lá trên cùng bộ bài của đối thủ, rồi đặt lại trên cùng hoặc dưới đáy. | Trend "Tôi biết nhưng không thể chứng minh" |
| 7 | Gậy ông đập lưng ông | P[S4] | L5 1800/1600 | **Quái** (Nhanh, 1 lần/lượt): khi đối thủ kích hoạt hiệu ứng gây sát thương cho bạn, họ nhận sát thương đó thay bạn. | Thành ngữ |
| 8 | Chọn sai nền văn minh | P[S6] | L1 300/300 | **Quái:** khi được triệu hồi Pendulum, đổi thế 1 quái của đối thủ. | "Chọn sai nền văn minh" |
| 9 | Tưởng thế nào | Q | L4 1600/1200 | Khi bị phá bởi chiến đấu: thêm 1 quái Pendulum Lật Kèo từ bộ lên tay. | "Tưởng thế nào, hoá ra…" |
| 10 | Ăn hành | Tuner | L2 800/800 | Khi bạn nhận từ 1000 sát thương chiến đấu trở lên: triệu hồi đặc biệt lá này từ tay. | "Ăn hành ngập mặt" |
| 11 | Đổi trắng thay đen | Bẫy Thường | — | Nếu LP bạn thấp hơn đối thủ từ 3000 trở lên: hoán đổi LP hai bên; sau đó lượt kế tiếp của bạn không có Battle Phase, và đối thủ không nhận sát thương hiệu ứng cho tới hết lượt đó. Mỗi trận chỉ kích hoạt được 1 lá có tên này. *(Chỉ được 1 bản trong bộ.)* | Lá "Đổi Trắng Thay Đen" của bạn *(chỉ dùng tên thành ngữ, ảnh để trống cho bạn tự gắn)* |
| 12 | Gáy sớm | Bẫy Phản | — | Trả 800 LP. Khi đối thủ kích hoạt hiệu ứng chọn mục tiêu lá bạn điều khiển: vô hiệu nó; nếu đó là quái, trả nó về tay đối thủ. | "Gáy sớm" |
| 13 | Lươn lẹo | Bẫy Thường | — | Khi quái đối thủ tuyên bố tấn công: đổi mọi quái thế công trên sân (cả hai bên) sang thế thủ. | "Lươn lẹo" |
| 14 | Tưởng ngon | Bẫy Thường | — | Khi đối thủ triệu hồi quái từ Extra Deck: ATK của nó thành 0 cho tới hết lượt kế tiếp. | "Tưởng ngon ăn" |
| 15 | Plot armor | Phép Nhanh | — | 1 quái Lật Kèo không thể bị phá và +500 ATK cho tới hết lượt. | "Hào quang nhân vật chính" |
| 16 | Quay đầu là bờ | Phép Thường | — | Thêm 1 quái Pendulum Lật Kèo ngửa từ Extra Deck lên tay; nếu LP bạn thấp hơn đối thủ, thêm tối đa 2 lá. | Thành ngữ |
| 17 | Ván này tui gánh | Phép Duy trì | — | Mỗi lần bạn nhận sát thương, đặt 1 counter lên lá này (tối đa 5). Gửi lá này xuống mộ: gây 300 sát thương cho mỗi counter. | "Ván này tui gánh" |
| 18 | Sân khấu lật kèo | Phép Sân | — | 1 lần/lượt, nếu LP bạn thấp hơn đối thủ: bạn có thể triệu hồi Pendulum thêm 1 lần. Quái Lật Kèo được triệu hồi Pendulum không bị phá bởi chiến đấu ở lượt đó. | — |
| 19 | Còn thở là còn gỡ | Phép Thường | — | Chỉ dùng được khi LP bạn thấp hơn đối thủ. Bốc 2 lá. Mỗi lượt chỉ kích hoạt được 1 lá có tên này. | "Còn thở là còn gỡ" |
| 20 | Đừng tưởng bở | Bẫy Thường | — | Khi đối thủ triệu hồi đặc biệt từ 2 lần trở lên trong lượt: phá 1 quái được triệu hồi đặc biệt; nếu đó là quái Extra Deck, bạn bốc 1 lá. | "Đừng tưởng bở" |
| **E1** | Cú lừa | Link-2 | 1500 ↙↘ | 2 quái, có ít nhất 1 quái Pendulum. Khi được triệu hồi Link: đặt 1 quái Pendulum Lật Kèo từ bộ vào ô Pendulum. | "Cú lừa" |
| **E2** | Quay xe 180° | Synchro L8 | 2700/2200 | 1 Tuner + 1+ quái Pendulum. 1 lần/lượt: hoán đổi ATK hiện tại của lá này với 1 quái của đối thủ. | — |
| **E3** | Bị lừa rồi | Xyz R5 | 2600/2000 | 2 quái 5 sao. Tháo 1 nguyên liệu: lật úp 1 quái của đối thủ. | — |
| **E4** | Lật Kèo Vương | Dung hợp L8 | 2800/2500 | "Uno Reverse" + "Plot twist". Triệu hồi bằng cách đưa 2 nguyên liệu trên sân hoặc ô Pendulum của bạn về Extra Deck ngửa (không cần phép Dung hợp). 1 lần/lượt: lần đầu bạn nhận sát thương trong lượt, đối thủ nhận thay. | — |
| **E5** | Thánh lật kèo | Link-3 | 2600 ←↑→ | 2+ quái Pendulum. Ô mà lá này chỉ tới có thể dùng làm vùng triệu hồi Pendulum từ Extra Deck. | — |

---

## 3. Hệ CÀ KHỊA — Đốt máu, khiêu khích (Dung hợp)

**Lối chơi:** gây sát thương thẳng vào LP, ép đối thủ tấn công vào quái mình chọn, sau đó Dung hợp thành quái "trùm khẩu nghiệp".
**Thuộc tính:** Lửa · **Tộc:** Anh Hùng Bàn Phím

| # | Tên | Loại | Chỉ số | Hiệu ứng | Meme gốc |
|---|---|---|---|---|---|
| 1 | Thì? | Q | L4 1000/2000 | Nếu có thể tấn công, quái đối thủ phải tấn công lá này. Nếu bạn điều khiển lá có tag `mat-cuoi`: lá này +2000 ATK. | Lá gốc "Thì?" (combo mặt cười) |
| 2 | Còn cái nịt | Q | L4 1500/1000 | Khi gây sát thương chiến đấu: đối thủ bỏ ngẫu nhiên 1 lá trên tay. | "Còn cái nịt" |
| 3 | Ối dồi ôi | Q | L3 1200/800 | Khi được triệu hồi: gây 500 sát thương. | "Ối dồi ôi" |
| 4 | Gét gô | Q | L4 1700/600 | Khi được triệu hồi thường: triệu hồi đặc biệt 1 quái Cà Khịa 3 sao từ tay. | "Gét gô" |
| 5 | Báo thủ | Q | L2 500/500 | Khi bị phá: gây 800 sát thương. | "Báo thủ" |
| 6 | Ủa em? | Q | L4 1400/1400 | Nhanh (1 lần/lượt): khi đối thủ kích hoạt một lá, gây 300 sát thương. | "Ủa em?" |
| 7 | Gà | Q | L1 300/300 | Có thể thay thế cho bất kỳ 1 nguyên liệu Dung hợp nào của quái Cà Khịa. | "Gà" |
| 8 | Hóng drama | Q | L4 1200/1600 | Mỗi lần một quái của đối thủ vào mộ: gây 200 sát thương. | "Hóng drama" |
| 9 | Thân chưa mà giỡn | Q | L5 2000/1300 | Khi bị tấn công: gây 600 sát thương. | "Thân chưa mà giỡn kiểu đó" |
| 10 | Bóc phốt | Q | L3 1300/700 | Khi được triệu hồi: xem toàn bộ bài trên tay đối thủ. | "Bóc phốt" |
| 11 | Cà khịa | Phép Dung hợp | — | Dung hợp 1 quái Cà Khịa, nguyên liệu lấy từ tay hoặc sân. Sau đó gây 200 sát thương cho mỗi nguyên liệu đã dùng (tối đa 600). | — |
| 12 | Khẩu nghiệp | Phép Thường | — | Gây 600 sát thương. Gây 1200 nếu bạn điều khiển quái Dung hợp Cà Khịa. Mỗi lượt chỉ kích hoạt được 1 lá có tên này. | "Khẩu nghiệp" |
| 13 | Ét ô ét | Bẫy Thường | — | Khi quái đối thủ tuyên bố tấn công: vô hiệu đòn tấn công, rồi gây 500 sát thương. | "Ét ô ét" (SOS) |
| 14 | Livestream flex | Phép Duy trì | — | Mỗi lần đối thủ triệu hồi đặc biệt: gây 300 sát thương. | "Flex" khi livestream |
| 15 | Đỉnh nóc kịch trần bay phấp phới | Phép Nhanh | — | 1 quái +1000 ATK cho tới hết lượt. Nếu là quái Cà Khịa, nó gây sát thương xuyên thủ. | "Đỉnh nóc kịch trần bay phấp phới" |
| 16 | Làm gì khó coi vậy trời | Bẫy Thường | — | Khi đối thủ triệu hồi đặc biệt lần thứ 2 trong lượt: gây 1000 sát thương. | "Làm cái gì khó coi vậy trời" |
| 17 | Group anti-fan | Phép Sân | — | Quái Cà Khịa +200 ATK. Ở End Phase của bạn: gây 200 sát thương. | — |
| 18 | Mãi đỉnh | Phép Thường | — | Bỏ 1 lá: thêm 1 quái Cà Khịa và 1 "Cà khịa" từ bộ lên tay. Lượt này bạn không thể tấn công. | "Mãi đỉnh" |
| 19 | Cà khịa đến cùng | Bẫy Duy trì | — | Mỗi lần đối thủ hồi LP: gây sát thương bằng lượng LP đó. | — |
| 20 | Nói ít hiểu nhiều | Phép Nhanh | — | Lượt này 3 lần gây sát thương hiệu ứng tiếp theo của bạn, mỗi lần +200. | — |
| **E1** | Thì? Max cấp | Dung hợp L7 | 2500/2000 | "Thì?" + 1 quái Cà Khịa. Quái đối thủ phải tấn công lá này. Khi gây sát thương chiến đấu: gây thêm 1000. | — |
| **E2** | Còn cái nịt Tối Thượng | Dung hợp L8 | 3000/2000 | 3 quái Cà Khịa. Khi được triệu hồi Dung hợp: đối thủ bỏ ngẫu nhiên 2 lá trên tay. Khi gây sát thương chiến đấu: đối thủ bỏ ngẫu nhiên 1 lá. | — |
| **E3** | Báo thủ vô đối | Dung hợp L6 | 2300/1500 | "Báo thủ" + 1 quái Lửa. Khi bị phá: gây 1500 sát thương. | — |
| **E4** | Trùm khẩu nghiệp | Dung hợp L9 | 3000/2500 | "Hóng drama" + 2 quái Cà Khịa. Mỗi lần đối thủ kích hoạt một lá: gây 300 sát thương. | — |
| **E5** | Anti-fan cứng | Dung hợp L5 | 2400/1600 | 1 quái Cà Khịa + 1 quái bất kỳ. Khi được triệu hồi Dung hợp: gây 800 sát thương. | — |

---

## 4. Hệ TOANG — Mộ và hồi sinh (Synchro + Nghi lễ)

**Lối chơi:** quái bị phá thì lấy lại được lợi thế. Hệ tự gửi bài xuống mộ, dùng mộ làm nguyên liệu để Synchro hoặc Nghi lễ, và luôn ra vẻ "Tôi ổn :)".
**Thuộc tính:** Nước · **Tộc:** Dân Văn Phòng

| # | Tên | Loại | Chỉ số | Hiệu ứng | Meme gốc |
|---|---|---|---|---|---|
| 1 | Toang rồi | Tuner | L2 800/400 | 1 lần/lượt, khi lá này vào mộ: bốc 1 lá. | "Toang" |
| 2 | Tôi ổn :) | Q (tag `mat-cuoi`) | L4 1600/1000 | Khi bị phá: triệu hồi đặc biệt 1 quái Toang từ 4 sao trở xuống, khác tên, từ mộ. | Mặt cười gượng "Tôi ổn" |
| 3 | Chằm Zn | Tuner | L3 1000/1200 | (Trong mộ, 1 lần/lượt) Loại bỏ lá này: triệu hồi đặc biệt 1 quái Toang từ 4 sao trở xuống từ mộ. | "Chằm Zn" (trầm cảm) |
| 4 | Deadline | Q | L5 2100/1000 | Có thể triệu hồi đặc biệt từ tay nếu trong mộ bạn có từ 3 quái Toang trở lên. | "Deadline dí" |
| 5 | Thứ Hai | Q | L4 1400/1600 | Ở Standby Phase của bạn: gửi lá trên cùng của bộ bài xuống mộ. Nếu đó là lá Toang, lá này +500 ATK. | "Ghét thứ Hai" |
| 6 | Cuối tháng hết tiền | Tuner | L1 0/0 | Khi được triệu hồi: gửi 3 lá trên cùng của bộ bài xuống mộ. | "Cuối tháng ăn mì gói" |
| 7 | Chết chùm | Q | L4 1500/1500 | Khi bị phá bởi chiến đấu: phá quái vừa phá lá này. | "Chết chùm" |
| 8 | Cứu | Q | L2 600/1000 | Nhanh (từ tay): gửi lá này xuống mộ; 1 quái Toang không bị phá ở lượt này. | "Cứu tui" |
| 9 | Vô tri | QT | L4 2000/600 | *(Không hiệu ứng.)* "Không nghĩ gì cả." | "Vô tri" |
| 10 | Ra đê mà ở | Q | L3 1300/800 | Khi được triệu hồi đặc biệt từ mộ: trả 1 Phép/Bẫy của đối thủ về tay. | "Ra đê mà ở" |
| 11 | Cột sống của team | Nghi lễ L8 | 2800/2600 | Triệu hồi bằng "Lễ cúng deadline". 1 lần/lượt: triệu hồi đặc biệt 1 quái Toang từ mộ. | "Cột sống" |
| 12 | Hồi sinh sau deadline | Nghi lễ L6 | 2400/2000 | Triệu hồi bằng "Lễ cúng deadline". Khi được triệu hồi Nghi lễ: thêm 1 quái Toang từ mộ lên tay. | — |
| 13 | Lễ cúng deadline | Phép Nghi lễ | — | Triệu hồi Nghi lễ 1 quái Nghi lễ Toang. Có thể loại bỏ quái Toang trong mộ để dùng làm nguyên liệu tế. | — |
| 14 | Thôi xong | Phép Thường | — | Gửi 3 lá trên cùng của bộ bài xuống mộ. Nếu trong đó có lá Toang, bốc 1 lá. | "Thôi xong" |
| 15 | Quá là mệt mỏi | Phép Duy trì | — | Mỗi lần quái Toang bị phá: hồi 800 LP. | "Quá là mệt mỏi" |
| 16 | Lương về | Phép Nhanh | — | Thêm 1 quái Toang từ mộ lên tay. | "Lương về" |
| 17 | Phòng trọ 8 mét vuông | Phép Sân | — | Quái Toang +300 ATK. Đối thủ không thể loại bỏ lá trong mộ của bạn. | — |
| 18 | Hồi sinh | Bẫy Thường | — | Triệu hồi đặc biệt 1 quái từ mộ của bạn. | — |
| 19 | Mất ngủ | Bẫy Duy trì | — | 1 lần/lượt, khi một quái Toang được gửi xuống mộ: đối thủ gửi 2 lá trên cùng của bộ bài của họ xuống mộ. | — |
| 20 | Nghỉ việc | Phép Thường | — | Gửi 1 quái Toang trên sân xuống mộ, rồi bốc 2 lá. Mỗi lượt chỉ kích hoạt được 1 lá có tên này. | "Nghỉ việc đi" |
| **E1** | Toang Toàn Tập | Synchro L8 | 2800/2200 | 1 Tuner + 1+ quái không phải Tuner. Khi được triệu hồi Synchro: triệu hồi đặc biệt 1 quái Toang từ mộ. | — |
| **E2** | Chằm Zn Cuối Tuần | Synchro L6 | 2000/1800 | 1 Tuner Toang + 1+ quái không phải Tuner. Nhanh (1 lần/lượt): loại bỏ 1 quái Toang trong mộ để vô hiệu 1 hiệu ứng của quái. | — |
| **E3** | Ổn mà :) | Synchro L4 | 1500/1000 | 1 Tuner + 1 quái không phải Tuner (tag `mat-cuoi`). Khi bị phá: bốc 1 lá. | — |
| **E4** | Đi làm như đi đày | Synchro L5 | 1900/1400 | 1 Tuner + 1+ quái không phải Tuner. Khi bị phá: triệu hồi đặc biệt 1 Tuner từ mộ. | — |
| **E5** | Deadline Vô Tận | Synchro L10 | 3300/3000 | 1 Tuner + 2+ quái Toang. +100 ATK cho mỗi quái trong mộ của bạn (tối đa +1500). | — |

---

## 5. Hệ HỘI ANH EM — Gọi đông (Xyz)

**Lối chơi:** gọi quái 3 sao hoặc 4 sao liên tục, tạo token, rồi chồng thành Xyz. Càng đông thì càng mạnh.
**Thuộc tính:** Đất · **Tộc:** Anh Em Xã Hội

| # | Tên | Loại | Chỉ số | Hiệu ứng | Meme gốc |
|---|---|---|---|---|---|
| 1 | Anh em ơi | Q | L4 1500/1200 | Khi được triệu hồi thường: triệu hồi đặc biệt 1 quái Hội AE 4 sao từ tay. | "Anh em ơi!" |
| 2 | Gọi hội | Q | L3 1000/1000 | Khi được triệu hồi thường: tạo 2 token "Thằng bạn" (3 sao, 0/0). | "Gọi hội ra" |
| 3 | Ae mình cứ thế thôi hẹ hẹ | Q | L4 1700/1300 | Nếu bạn điều khiển một quái Hội AE khác: triệu hồi đặc biệt lá này từ tay. | "Ae mình cứ thế thôi hẹ hẹ hẹ" |
| 4 | Đại đại đi | Q | L4 1600/800 | Khi được dùng làm nguyên liệu Xyz: quái Xyz đó +500 ATK. | "Đại đại đi" |
| 5 | Tẻn tẻn | Q | L3 900/1500 | Khi được triệu hồi: thêm 1 quái Hội AE 3 sao từ bộ lên tay. | "Tẻn tẻn" |
| 6 | Hội chị em bạn dì | Q | L4 1400/1600 | Các quái Hội AE khác của bạn +200 ATK. | "Hội chị em bạn dì" |
| 7 | Chill guy | Q | L4 1200/2000 | Không bị phá bởi chiến đấu 1 lần mỗi lượt. | "Chill guy" |
| 8 | City boy | Q | L3 1400/600 | Khi được triệu hồi đặc biệt: bốc 1 lá, rồi bỏ 1 lá. | "City boy" |
| 9 | Quẩy lên | Q | L4 1800/600 | Khi được triệu hồi: quái Hội AE +300 ATK cho tới hết lượt. | "Quẩy lên anh em" |
| 10 | Thằng bạn thân | Q | L3 1200/1200 | Khi vào mộ làm nguyên liệu Xyz: tạo 1 token "Thằng bạn". | "Thằng bạn thân" |
| 11 | Tập hợp anh em | Phép Thường | — | Triệu hồi đặc biệt tối đa 2 quái Hội AE cùng số sao từ tay. Lượt này bạn chỉ được triệu hồi đặc biệt từ Extra Deck quái Xyz. | — |
| 12 | Kèo nhậu | Phép Thường | — | Thêm 1 quái Hội AE từ bộ lên tay. | "Kèo nhậu tối nay" |
| 13 | Quán nhậu vỉa hè | Phép Sân | — | Quái Hội AE nhận +100 ATK cho mỗi quái bạn điều khiển. | — |
| 14 | Anh em chí cốt | Phép Nhanh | — | Gắn 1 quái Hội AE từ mộ vào 1 quái Xyz Hội AE làm nguyên liệu. | — |
| 15 | Đánh hội đồng | Bẫy Thường | — | Nếu bạn điều khiển từ 3 quái trở lên: vô hiệu 1 đòn tấn công và phá quái tấn công. | "Đánh hội đồng" |
| 16 | Ae đâu hết rồi | Bẫy Thường | — | Khi một quái Hội AE bị phá: tạo 2 token "Thằng bạn". | "Ae đâu hết rồi?" |
| 17 | Group Zalo 100 người | Phép Duy trì | — | 1 lần/lượt, khi bạn triệu hồi Xyz: bốc 1 lá. | — |
| 18 | Đi đâu cũng có nhau | Phép Thường | — | Triệu hồi đặc biệt 1 quái Hội AE từ mộ. Lượt này nó không thể tấn công. | — |
| 19 | Tới luôn bác tài | Phép Nhanh | — | Quái Xyz Hội AE được tấn công thêm 1 lần trong lượt này. | "Tới luôn bác tài" |
| 20 | Anh em bốn bể | Bẫy Duy trì | — | Token của bạn không thể bị phá bởi chiến đấu. | — |
| **E1** | Đông như kiến | Xyz R4 | 2200/1800 | 2 quái 4 sao. +300 ATK cho mỗi nguyên liệu. 1 lần/lượt, tháo 1 nguyên liệu: phá 1 lá. | "Đông như kiến" |
| **E2** | Hội Anh Em Cột Chèo | Xyz R3 | 1800/1500 | 2 quái 3 sao. 1 lần/lượt, tháo 1 nguyên liệu: tạo 2 token "Thằng bạn". | — |
| **E3** | Đại ca khu phố | Xyz R4 | 3000/2000 | 3 quái 4 sao. Tháo 1 nguyên liệu: lượt này quái Hội AE không thể bị chọn làm mục tiêu và không bị phá bởi hiệu ứng. | — |
| **E4** | Ae mình cứ thế thôi | Xyz R4 | 2000/2000 | 2 quái Hội AE 4 sao. Nhanh (1 lần/lượt), tháo 1 nguyên liệu: lượt này, khi quái Hội AE của bạn sắp bị phá, bạn có thể phá 1 token "Thằng bạn" thay thế. | — |
| **E5** | Tiệc tất niên | Xyz R3 | 2400/1700 | 3 quái 3 sao. Tháo 1 nguyên liệu: mọi quái Hội AE +500 ATK cho tới hết lượt. | — |

---

## 6. Trung lập / Liên kết (15 lá)

Đây là các lá ghép được với mọi hệ, hoặc nối hai hệ với nhau.

| # | Tên | Loại | Chỉ số | Hiệu ứng | Meme gốc |
|---|---|---|---|---|---|
| 1 | Tôi hỏi | Q (tag `lat-keo` + `ai-hoi`) | L4 1600/1000 | Nhanh (từ tay): khi đối thủ kích hoạt lá vô hiệu hoá, bỏ lá này để vô hiệu lá đó. Nếu là lá Ai Hỏi: phá nó. | Lá gốc "Tôi hỏi" ("Vô hiệu hoá (ai hỏi)") |
| 2 | Mặt cười :) | Tuner (tag `mat-cuoi`) | L1 300/300 | 1 lần/lượt, khi được triệu hồi: thêm 1 lá nhắc tới `mat-cuoi` từ bộ lên tay. | Emoji :) |
| 3 | Gọi đồng bọn | Phép Thường | — | Thêm 1 quái từ 4 sao trở xuống có tag hệ từ bộ lên tay. *(Chỉ được 1 bản trong bộ.)* | — |
| 4 | Tuyệt đối điện ảnh | Phép Thường | — | Bốc 2 lá, rồi bỏ 1 lá. *(Chỉ được 1 bản trong bộ.)* | "Tuyệt đối điện ảnh" |
| 5 | Sao kê | Phép Thường | — | Hai bên công khai bài trên tay. Bạn bốc 1 lá. | "Sao kê" |
| 6 | 6-7 | P[S6] | L7 2500/2000 | **Pendulum:** Scale bên phải của lá này tính là 7. **Quái:** khi được triệu hồi, tung 1 xúc xắc. Ra 6: phá 1 lá của đối thủ. Ra 1: phá lá này. | Trend "6-7" |
| 7 | Liêm | Q | L4 1800/1400 | Không bị ảnh hưởng bởi Bẫy. | "Liêm" |
| 8 | Dính chiêu 2 Điêu Thuyền | Bẫy Thường | — | Khi quái đối thủ tuyên bố tấn công: vô hiệu đòn tấn công và đổi quái đó sang thế thủ. | "Dính chiêu 2 Điêu Thuyền" |
| 9 | Đen thôi đỏ quên đi | Phép Thường | — | Tung đồng xu. Ngửa: bốc 2 lá. Sấp: bốc 1 lá, rồi bỏ 1 lá. | "Đen thôi, đỏ quên đi" |
| 10 | Phiên chợ đông | Phép Duy trì | — | Mỗi người được triệu hồi thường thêm 1 quái từ 4 sao trở xuống mỗi lượt. *(Chỉ được 1 bản trong bộ.)* | Trend thơ "Phiên chợ đông" |
| 11 | Trà xanh | Q | L3 1100/900 | Khi được triệu hồi thường: chiếm quyền điều khiển 1 quái từ 4 sao trở xuống của đối thủ cho tới End Phase. Quái đó không thể tấn công và không thể dùng làm nguyên liệu. | "Trà xanh" |
| **E1** | Thì? :) | Dung hợp L8 (tag `ca-khia` + `mat-cuoi`) | 2500/2000 | "Thì?" + "Mặt cười :)". Quái đối thủ phải tấn công lá này. 1 lần/lượt: không bị phá bởi hiệu ứng. | Combo gốc "Thì?" + mặt cười |
| **E2** | Bạn bè xã giao | Link-2 | 1800 ↓→ | 2 quái có tag hệ khác nhau. Khi được triệu hồi Link: mỗi bên hồi 500 LP, rồi bạn đổi thế 1 quái của đối thủ. | — |
| **E3** | Tổng tài | Xyz R4 | 2400/2000 | 2 quái 4 sao bất kỳ. Tháo 1 nguyên liệu: lượt này 1 quái của đối thủ không thể tấn công. | Trend "tổng tài" |
| **E4** | Hội người ổn | Synchro L6 | 2200/1800 | 1 Tuner + 1+ quái không phải Tuner. 1 lần/lượt: thêm 1 lá có tag `mat-cuoi` từ mộ lên tay. | — |

---

## 7. Meme quốc tế (20 lá, xếp vào 5 hệ sẵn có)

Mỗi lá mang tag của hệ tương ứng nên dùng chung combo với các lá Việt. Lá nào mà meme gốc gắn với nhân vật có bản quyền (Pikachu, SpongeBob, Thanos…) thì chỉ lấy câu nói, không lấy nhân vật.

| # | Tên | Hệ | Loại | Chỉ số | Hiệu ứng | Meme gốc |
|---|---|---|---|---|---|---|
| Q1 | Skill issue | Ai Hỏi | Bẫy Phản | — | Trả 1000 LP. Khi đối thủ kích hoạt hiệu ứng của quái: vô hiệu nó. Nếu bạn điều khiển "Ai hỏi?": phá quái đó. | "Skill issue" |
| Q2 | Ratio | Ai Hỏi | Q | L4 1600/1200 | 1 lần/lượt, nếu bạn điều khiển nhiều lá hơn đối thủ: ATK của 1 quái đối thủ giảm một nửa cho tới hết lượt. | "Ratio" trên Twitter/X |
| Q3 | Ight imma head out | Ai Hỏi | Phép Nhanh | — | Trả 1 quái của bạn về tay. Lượt này đối thủ không thể chọn quái của bạn làm mục tiêu. | "Ight imma head out" |
| Q4 | To be continued | Lật Kèo | Bẫy Thường | — | Khi đòn tấn công trực tiếp sẽ khiến LP bạn về 0: vô hiệu đòn tấn công và kết thúc Battle Phase. Mỗi trận chỉ kích hoạt được 1 lá có tên này. | Mũi tên "To be continued" |
| Q5 | Mission failed | Lật Kèo | P[S3] | L4 1300/1500 | **Quái:** khi bị phá, thêm 1 lá "Lật Kèo" từ bộ lên tay. "We'll get 'em next time." | "Mission failed, we'll get 'em next time" |
| Q6 | Rickroll | Lật Kèo | Bẫy Thường | — | Khi đối thủ thêm lá từ bộ lên tay bằng hiệu ứng: lá đó bị loại bỏ, và đối thủ thêm lá trên cùng bộ bài lên tay thay vào. | Rickroll (chỉ lấy tên trò đùa, không dùng lời bài hát) |
| Q7 | Emotional damage | Cà Khịa | Phép Thường | — | Gây sát thương bằng 200 × số lá trên tay đối thủ (tối đa 1000). Mỗi lượt chỉ kích hoạt được 1 lá có tên này. | "Emotional damage!" |
| Q8 | Bruh | Cà Khịa | Q | L3 1100/900 | Khi đối thủ kích hoạt lá thứ 3 trong lượt: gây 700 sát thương. | "Bruh" |
| Q9 | Trollface | Cà Khịa | Q (tag `mat-cuoi`) | L4 1500/1300 | Khi được triệu hồi: đối thủ đổi thế 1 quái của họ. Combo được với "Thì?". | Trollface (vẽ lại kiểu riêng) |
| Q10 | It's over 9000 | Cà Khịa | Phép Nhanh | — | 1 quái Cà Khịa có ATK thành 9001 cho tới hết lượt. Lượt này đối thủ không nhận sát thương chiến đấu từ nó. | "It's over 9000!" |
| Q11 | Task failed successfully | Toang | Q (tag `mat-cuoi`) | L4 1400/1800 | Không nhận sát thương chiến đấu khi lá này ở thế thủ. Ở End Phase: nếu có lá Toang vào mộ trong lượt này, bốc 1 lá. | "Task failed successfully" |
| Q12 | Coffin dance | Toang | Bẫy Thường | — | Khi một quái của đối thủ bị phá: loại bỏ nó, rồi bạn hồi LP bằng ATK gốc của nó. | Đội khiêng quan tài nhảy múa |
| Q13 | Press F | Toang | Phép Nhanh | — | Khi một quái của bạn bị phá: triệu hồi đặc biệt nó ở thế thủ. Hiệu ứng của nó bị vô hiệu. | "Press F to pay respects" |
| Q14 | Doomer | Toang | Tuner | L2 700/700 | Khi vào mộ do bị phá: gửi lá trên cùng bộ bài xuống mộ. | Wojak Doomer (vẽ lại) |
| Q15 | Swole Doge | Hội AE | Q | L4 1900/1000 | +500 ATK nếu bạn điều khiển "Cheems". | Swole Doge vs Cheems |
| Q16 | Cheems | Hội AE | Q | L3 800/800 | Khi bị phá: triệu hồi đặc biệt 1 "Swole Doge" từ bộ. "Bonk." | Cheems / Bonk |
| Q17 | Sigma | Hội AE | Q | L4 1800/1000 | Không bị ảnh hưởng bởi hiệu ứng của quái khác (kể cả của bạn). | "Sigma male" |
| Q18 | Stonks | Hội AE | Phép Duy trì | — | Mỗi Standby Phase của bạn: đặt 1 counter. Gửi xuống mộ: bốc 1 lá cho mỗi 2 counter (tối đa 2). | "Stonks" |
| Q19 | Not stonks | Trung lập | Bẫy Duy trì | — | 1 lần/lượt, khi đối thủ bốc từ 2 lá trở lên bằng hiệu ứng trong một lượt: họ bỏ 1 lá ngẫu nhiên. | "Not stonks" |
| Q20 | Gigachad | Trung lập | Xyz R4 | 2700/2200 | 2 quái 4 sao. Tháo 1 nguyên liệu: lá này không bị ảnh hưởng bởi hiệu ứng của đối thủ cho tới hết lượt. | Gigachad |

---

## 8. Bộ BỊ PHONG ẤN — Thắng đặc biệt kiểu Exodia (6 lá)

**Cơ chế:** ở Standby Phase của bạn, nếu bạn có đủ cả 6 lá dưới đây trên tay (công khai chúng), **bạn thắng ván đấu**. *(Bộ meme gốc có 6 lá, gồm cả "Phần Giữa".)* Mỗi lá chỉ được 1 bản trong bộ. Bản này mô phỏng meme "X the Forbidden One"; ảnh do bạn tự gắn, ví dụ meme anh nhảy múa trong ảnh bạn gửi.

| # | Tên | Loại | Chỉ số | Hiệu ứng |
|---|---|---|---|---|
| X1 | Vũ Công Người Brazil | Q | L3 1000/1000 | Ở Standby Phase của bạn, nếu bạn có lá này cùng "Tay Phải", "Tay Trái", "Chân Phải", "Chân Trái", "Phần Giữa" của Vũ Công Người Brazil trên tay: công khai chúng, bạn thắng ván đấu. |
| X2 | Tay Phải của Vũ Công Người Brazil | QT | L1 200/300 | *(Mảnh phong ấn.)* |
| X3 | Tay Trái của Vũ Công Người Brazil | QT | L1 200/300 | *(Mảnh phong ấn.)* |
| X4 | Chân Phải của Vũ Công Người Brazil | QT | L1 200/300 | *(Mảnh phong ấn.)* |
| X5 | Chân Trái của Vũ Công Người Brazil | QT | L1 200/300 | *(Mảnh phong ấn.)* |
| X6 | Phần Giữa của Vũ Công Người Brazil | QT | L1 200/300 | *(Mảnh phong ấn.)* Phần giữa mặc quần cờ Mỹ. |

Để bộ này chơi được, các lá bốc bài và tìm bài (Tuyệt đối điện ảnh, Stonks, Còn thở là còn gỡ…) là đồng minh tự nhiên của nó; các lá này đã bị giới hạn (1 bản, tối đa 2 lá, 1 lần/lượt) để bộ Phong Ấn không đào hết bộ trong 1 lượt. Còn "Not stonks" (giờ là Bẫy Duy trì), "Rickroll", "Còn cái nịt" và "Hỏi lắm thế" là các lá khắc chế; đối thủ có 1 lượt để dùng chúng vì điều kiện thắng chỉ kiểm tra ở Standby Phase. Engine cần action `winGame`, điều kiện `handHasAll`, và trigger kích hoạt từ tay.

---

## Các đường combo chéo giữa các hệ

| Hai hệ | Lá nối | Combo |
|---|---|---|
| Ai Hỏi × Lật Kèo | "Tôi hỏi" | Một lá vừa chống lại các bộ khoá, vừa nằm được trong bộ Ai Hỏi. |
| Cà Khịa × Toang | "Mặt cười :)", "Tôi ổn :)", "Thì?" | Gọi "Mặt cười" để tìm "Thì?". "Thì?" được +2000 ATK, sau đó Dung hợp thành "Thì? :)". "Tôi ổn :)" cũng là lá `mat-cuoi`. |
| Toang × Hội AE | Token, Tuner | Token "Thằng bạn" 3 sao + Tuner Toang thành Synchro. "Ăn hành" (Tuner của Lật Kèo) cũng dùng được. |
| Hội AE × Ai Hỏi | Quái Link nhận 2 quái bất kỳ | Token của Hội AE làm nguyên liệu Link cho "Rep tin nhắn" và "Bạn bè xã giao". |
| Lật Kèo × Cà Khịa | Phản sát thương + đốt máu | "Uno Reverse" + "Gậy ông đập lưng ông" ghép với đốt máu của Cà Khịa: bộ "OTK bằng sát thương". Sau v1.1: đốt máu mỗi lá có trần/1 lần mỗi lượt, "Đổi trắng thay đen" chặn sát thương hiệu ứng 1 lượt sau khi đổi LP, nên không còn thắng ngay trong 1 lượt. |
| Mọi hệ | "Tổng tài", "Bạn bè xã giao", "Hội người ổn" | Quái Extra Deck trung lập, hệ nào cũng gọi được. |
| Toang × Trung lập (cặp có chủ đích) | "Ổn mà :)" + "Hội người ổn" | Cùng meme "ổn": "Ổn mà :)" (Synchro Toang `mat-cuoi`) là nguyên liệu tự nhiên, "Hội người ổn" lấy lại lá `mat-cuoi` từ mộ. |
| Hội AE × Trung lập (cặp có chủ đích) | "Stonks" + "Not stonks" | Cùng một template meme, hai mặt: "Stonks" bốc bài, "Not stonks" phạt đối thủ bốc nhiều. |

## Những lá mình lo bị quá mạnh (theo dõi khi chạy mô phỏng)
Trạng thái sau v1.1 (chi tiết: `docs/balance/changelog.md`, `docs/balance/analysis.md`):
- **Lật Kèo Vương:** chuyển toàn bộ sát thương sang đối thủ. → *Đã nerf:* chỉ lần sát thương đầu tiên mỗi lượt; đổi sang Dung hợp tiếp xúc vì trước đó không phép nào gọi được nó.
- **Đổi trắng thay đen:** hoán đổi LP hai bên, mỗi trận chỉ dùng 1 lá. → *Đã nerf:* 1 bản/bộ; lượt sau mất Battle Phase và đối thủ miễn sát thương hiệu ứng. Vẫn vượt ngân sách, cần mô phỏng.
- **Không Ai Hỏi:** khoá ô sân của đối thủ. → *Sửa lỗi:* mũi tên ←↓→ không chỉ vào ô đối thủ nên hiệu ứng cũ không bao giờ chạy; viết lại thành khoá tối đa 2 ô cùng cột.
- **Tôi hỏi:** hand trap. → *Nerf nhẹ:* 1800/1200 → 1600/1000.
- **Tuyệt đối điện ảnh:** tương tự lá Pot of Desires; có thể giới hạn 1 bản. → *Đã giới hạn 1 bản.*
- **Phiên chợ đông:** cho cả hai bên triệu hồi thường thêm, nên hệ swarm hưởng lợi nhiều nhất. → *Đã nerf:* chỉ quái từ 4 sao trở xuống, 1 bản/bộ.
- *Thêm sau khi chấm điểm:* **Thì? :)** (3000/3000 từ nguyên liệu 4 sao + 1 sao → 2500/2000), **It's over 9000** (ghép "Đỉnh nóc…" xuyên thủ = thắng ngay → không gây sát thương chiến đấu), **Emotional damage / Khẩu nghiệp / Nói ít hiểu nhiều** (đốt nửa LP trong lượt 1 → có trần, 1 lần/lượt).

## Meme trước đây để ngoài — nay chuyển sang `docs/cards/expansion-03.md`
Người dùng đã đổi quyết định (2026-12-01): các nhóm dưới đây được đưa vào, do phiên card-expansion làm trong `docs/cards/expansion-03.md` (không thêm vào file này; Italian Brainrot dùng tên gốc trong hệ Brainrot của `expansion-01.md`, thêm 7 lá ở expansion-03). Lá mới sẽ được chấm ở `docs/balance/scores-expansion.md`.
- **Italian Brainrot** (Bombardiro, Tralalero…).
- **Meme gắn với nhân vật có bản quyền** (Pikachu ngạc nhiên, SpongeBob, Thanos, Shrek, Big Chungus, Pepe…).
- **Meme dựa trên người thật có án tích:** chỉ những meme vui, không phản cảm.
- **"Concert quốc gia".**
