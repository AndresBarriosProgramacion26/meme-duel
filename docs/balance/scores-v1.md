# Điểm cân bằng — v1

Sinh tự động bởi `node docs/balance/build.mjs` (đừng sửa tay). Công thức: `budget.md`.

**Đọc bảng:** "Điểm" = giá trị chỉ số (ATK + DEF/2; Link chỉ ATK) + tổng giá hiệu ứng. "%" = lệch so với ngân sách. Mục tiêu ±15%. "Gốc" = bản trước chỉnh sửa (xem `changelog.md`), "Mới" = bản hiện tại trong `card-list-v1.md`.

## Ai Hỏi

| Mã | Lá | Loại | Ngân sách | Điểm gốc | % gốc | Điểm mới | % mới | Đánh giá | Chi tiết giá (mới) / ghi chú |
|---|---|---|---|---|---|---|---|---|---|
| AH-01 | Ai hỏi? | effect L4 | 2500 | 2550 | +2% | 2550 | +2% | ổn | chỉ số 2200 · khoá 1 lá úp tới hết lượt kế +350 |
| AH-02 | Seen không rep | effect L3 | 1900 | 2400 | +26% | 2000 | +5% | ổn | chỉ số 1500 · vô hiệu hiệu ứng quái trên tay (hẹp) +400; tự về tay (né phá) +100 · **đã chỉnh** |
| AH-03 | Bộ trưởng trả lời? | effect L6 | 3400 | 4140 | +22% | 3840 | +13% | ổn | chỉ số 3000 · tự triệu hồi đặc biệt (khả năng 0.6) +300; vô hiệu hiệu ứng chọn mục tiêu lá Ai Hỏi ×1.5 (mỗi lượt) +540 · **đã chỉnh** |
| AH-04 | Hỏi chấm | effect L2 | 1300 | 1250 | -4% | 1250 | -4% | ổn | chỉ số 900 · gọi thêm 1 quái từ tay +350 |
| AH-05 | Ủa alo? | effect L4 | 2500 | 2600 | +4% | 2600 | +4% | ổn | chỉ số 2250 · tự triệu hồi đặc biệt (khả năng 0.7) +350 |
| AH-06 | Khum quan tâm | effect L4 | 2500 | 2100 | -16% | 2500 | 0% | ổn | chỉ số 2200 · không bị chọn làm mục tiêu +300 · **đã chỉnh** |
| AH-07 | Đang soạn tin… *(trước: Đã đọc)* | effect L1 | 700 | 450 | -36% | 600 | -14% | ổn | bốc 1 +400; quái Link đó không bị phá do chiến đấu lượt này +200 · **đã chỉnh** |
| AH-08 | Cạn lời | effect L4 | 2500 | 2380 | -5% | 2380 | -5% | ổn | chỉ số 2200 · +300 ATK cả hệ mỗi Phép đối thủ +180 |
| AH-09 | Thuê bao quý khách… *(trước: Chặn luôn)* | effect L5 | 3000 | 3150 | +5% | 2850 | -5% | ổn | chỉ số 2700 · loại bỏ 1 lá trong mộ +150 · **đã chỉnh** |
| AH-10 | Hỏi gì nói nấy | normal L4 | 2500 | 2500 | 0% | 2500 | 0% | ổn | chỉ số 2500 |
| AH-11 | Bơ đẹp *(trước: Ai hỏi (bẫy))* | Bẫy counter | 500 | 500 | 0% | 500 | 0% | ổn | vô hiệu Phép +450; phá lá đó +50 · **đã chỉnh** |
| AH-12 | Ý kiến hay đấy nhưng… | Bẫy counter | 500 | 325 | -35% | 450 | -10% | ổn | vô hiệu triệu hồi +700; trả 1000 LP -250 · **đã chỉnh** |
| AH-13 | Ai mượn? | Bẫy normal | 550 | 545 | -1% | 545 | -1% | ổn | vô hiệu đòn tấn công +300; gọi thêm 1 quái từ tay ×0.7 (nếu có trên tay) +245 |
| AH-14 | Tắt thông báo | Bẫy continuous | 650 | 600 | -8% | 600 | -8% | ổn | khoá hiệu ứng mộ đối thủ (lâu dài, tuỳ đối thủ) +600 |
| AH-15 | Block | Phép quickplay | 450 | 350 | -22% | 350 | -22% | yếu | vô hiệu hiệu ứng 1 quái tới hết lượt +350 · Hơi yếu nhưng là Phép Nhanh dùng được trong lượt đối thủ; giữ. |
| AH-16 | Hóng biến *(trước: Đọc mà không rep)* | Phép normal | 500 | 450 | -10% | 450 | -10% | ổn | tìm 1 lá từ bộ +450 · **đã chỉnh** |
| AH-17 | Chế độ không làm phiền | Phép continuous | 650 | 720 | +11% | 576 | -11% | ổn | đốt 400 ×2.4 (~3 lượt đối thủ) +576 · **đã chỉnh** |
| AH-18 | Phòng chat bị khoá | Phép field | 650 | 840 | +29% | 640 | -2% | ổn | +300 ATK cho cả hệ +240; bốc 1 +400 · **đã chỉnh** |
| AH-19 | Hỏi lắm thế | Bẫy continuous | 650 | 360 | -45% | 540 | -17% | yếu | đối thủ bỏ 1 lá khi tìm bài ×1.5 +540 · **đã chỉnh** |
| AH-20 | Im lặng là vàng | Phép normal | 500 | 500 | 0% | 500 | 0% | ổn | bốc 1 +400; khoá Bẫy hai bên 1 lượt +100 |
| AH-E1 | Seen 9 giờ trước | link Link-1 | 1100 | 1250 | +14% | 1250 | +14% | ổn | chỉ số 800 · tìm 1 lá từ bộ +450 |
| AH-E2 | Rep tin nhắn | link Link-2 | 2200 | 1820 | -17% | 2020 | -8% | ổn | chỉ số 1700 · bốc 1 ×0.8 (cần nguyên liệu Ai Hỏi) +320 · **đã chỉnh** |
| AH-E3 | Ai Hỏi – Bộ Trưởng | link Link-2 | 2200 | 2140 | -3% | 2140 | -3% | ổn | chỉ số 1600 · vô hiệu hiệu ứng chọn mục tiêu ×1.5 +540 |
| AH-E4 | Không Ai Hỏi | link Link-3 | 3300 | 2400 | -27% | 3000 | -9% | ổn | chỉ số 2400 · khoá tối đa 2 ô quái của đối thủ +600 · **đã chỉnh** |
| AH-E5 | Hội Đồng Không Ai Hỏi | link Link-4 | 4400 | 3900 | -11% | 3900 | -11% | ổn | chỉ số 3000 · trả 2 lá về tay +900 |

## Lật Kèo

| Mã | Lá | Loại | Ngân sách | Điểm gốc | % gốc | Điểm mới | % mới | Đánh giá | Chi tiết giá (mới) / ghi chú |
|---|---|---|---|---|---|---|---|---|---|
| LK-01 | Quay xe | effect+P L4 | 2500 | 2850 | +14% | 2850 | +14% | ổn | chỉ số 2250 · Pendulum: bị phá thì về Extra Deck +200; Scale: đổi ATK/DEF 1 quái khi đang thua +200; bị phá thì lên ô Pendulum +200 |
| LK-02 | Uno Reverse | effect+P L5 | 3000 | 4120 | +37% | 3420 | +14% | ổn | chỉ số 2200 · Pendulum: bị phá thì về Extra Deck +200; Scale: phản sát thương hiệu ứng đầu tiên mỗi lượt ×1.5 +540; phản sát thương chiến đấu 1 lần/lượt ×0.8 +480 · **đã chỉnh** |
| LK-03 | Plot twist | effect+P L7 | 3800 | 4500 | +18% | 4300 | +13% | ổn | chỉ số 3400 · Pendulum: bị phá thì về Extra Deck +200; tự triệu hồi đặc biệt (khả năng 0.4) +200; đổi ATK/DEF mọi quái đối thủ +500 · **đã chỉnh** |
| LK-04 | Hú hồn chim én | effect+P L3 | 1900 | 2350 | +24% | 2150 | +13% | ổn | chỉ số 1500 · Pendulum: bị phá thì về Extra Deck +200; bị nhắm thì về thủ +200; không bị phá do chiến đấu 1 lần/lượt +250 · **đã chỉnh** |
| LK-05 | Tới công chuyện | effect+P L6 | 3400 | 3650 | +7% | 3650 | +7% | ổn | chỉ số 3000 · Pendulum: bị phá thì về Extra Deck +200; +500 cả hệ khi Pendulum Summon +450 |
| LK-06 | Tôi biết nhưng không thể chứng minh | normal+P L4 | 2500 | 2625 | +5% | 2625 | +5% | ổn | chỉ số 2200 · Pendulum: bị phá thì về Extra Deck +200; Scale: xem + sắp lá trên cùng bộ đối thủ ×1.5 +225 |
| LK-07 | Gậy ông đập lưng ông | effect+P L5 | 3000 | 3550 | +18% | 3300 | +10% | ổn | chỉ số 2600 · Pendulum: bị phá thì về Extra Deck +200; phản sát thương hiệu ứng 1 lần/lượt +500 · **đã chỉnh** |
| LK-08 | Chọn sai nền văn minh | effect+P L1 | 700 | 850 | +21% | 850 | +21% | mạnh | chỉ số 450 · Pendulum: bị phá thì về Extra Deck +200; đổi thế 1 quái +200 · +21% chỉ vì lá 1 sao có ngân sách rất nhỏ; giá trị tuyệt đối thấp, giữ. |
| LK-09 | Tưởng thế nào | effect L4 | 2500 | 2470 | -1% | 2470 | -1% | ổn | chỉ số 2200 · tìm 1 lá từ bộ ×0.6 (phải chết trong chiến đấu) +270 |
| LK-10 | Ăn hành | effect Tuner L2 | 1300 | 1450 | +12% | 1450 | +12% | ổn | chỉ số 1200 · tự triệu hồi đặc biệt (khả năng 0.5) +250 |
| LK-11 | Đổi trắng thay đen | Bẫy normal | 550 | 1530 | +178% | 930 | +69% | RẤT MẠNH | hoán đổi LP khi thua ≥3000 (đổi chiều ≥6000 LP, khả năng 0.6) +1530; mất Battle Phase lượt sau + đối thủ miễn sát thương hiệu ứng -600 · **đã chỉnh** |
| LK-12 | Gáy sớm *(trước: Uno Reverse Card)* | Bẫy counter | 500 | 870 | +74% | 445 | -11% | ổn | vô hiệu hiệu ứng quái ×0.7 (chỉ hiệu ứng chọn mục tiêu) +420; trả 1 lá về tay ×0.5 (chỉ khi là quái) +225; trả 800 LP -200 · **đã chỉnh** |
| LK-13 | Lươn lẹo *(trước: Quay xe gấp)* | Bẫy normal | 550 | 700 | +27% | 500 | -9% | ổn | đổi thế mọi quái thế công (cả hai bên) +500 · **đã chỉnh** |
| LK-14 | Tưởng ngon | Bẫy normal | 550 | 400 | -27% | 550 | 0% | ổn | ATK quái Extra Deck thành 0 tới hết lượt kế +550 · **đã chỉnh** |
| LK-15 | Plot armor | Phép quickplay | 450 | 350 | -22% | 500 | +11% | ổn | không bị phá 1 lượt +350; +500 ATK tới hết lượt +150 · **đã chỉnh** |
| LK-16 | Quay đầu là bờ | Phép normal | 500 | 350 | -30% | 525 | +5% | ổn | lấy 1 lá từ mộ/Extra +350; lấy 1 lá từ mộ/Extra ×0.5 (nếu đang thua) +175 · **đã chỉnh** |
| LK-17 | Ván này tui gánh | Phép continuous | 650 | 1500 | +131% | 720 | +11% | ổn | đốt 300/counter, tối đa 5 (~4 counter) +720 · **đã chỉnh** |
| LK-18 | Sân khấu lật kèo | Phép field | 650 | 900 | +38% | 550 | -15% | ổn | quái vừa Pendulum Summon không chết do chiến đấu +200; Pendulum Summon thêm 1 lần/lượt ×0.5 (chỉ khi đang thua) +350 · **đã chỉnh** |
| LK-19 | Còn thở là còn gỡ | Phép normal | 500 | 560 | +12% | 560 | +12% | ổn | bốc 2 ×0.7 (chỉ khi đang thua) +560 · **đã chỉnh** |
| LK-20 | Đừng tưởng bở | Bẫy normal | 550 | 330 | -40% | 640 | +16% | mạnh | phá 1 lá ×0.8 +440; bốc 1 ×0.5 (nếu là quái Extra Deck) +200 · **đã chỉnh** |
| LK-E1 | Cú lừa | link Link-2 | 2200 | 1950 | -11% | 1950 | -11% | ổn | chỉ số 1500 · tìm 1 lá từ bộ +450 |
| LK-E2 | Quay xe 180° | synchro L8 | 4250 | 4550 | +7% | 4550 | +7% | ổn | chỉ số 3800 · đổi ATK với quái đối thủ ×1.5 +750 |
| LK-E3 | Bị lừa rồi | xyz R5 | 5100 | 4300 | -16% | 4400 | -14% | ổn | chỉ số 3600 · úp 1 quái đối thủ ×2 (2 nguyên liệu) +800 · **đã chỉnh** |
| LK-E4 | Lật Kèo Vương | fusion L8 | 6647 | 8550 | +17% | 5400 | -19% | yếu | chỉ số 4050 · chuyển lần sát thương đầu tiên mỗi lượt sang đối thủ ×1.5 +1350 · **đã chỉnh** |
| LK-E5 | Thánh lật kèo | link Link-3 | 3300 | 2700 | -18% | 3000 | -9% | ổn | chỉ số 2600 · ô được chỉ tới nhận Pendulum Summon từ Extra +400 · **đã chỉnh** |

## Cà Khịa

| Mã | Lá | Loại | Ngân sách | Điểm gốc | % gốc | Điểm mới | % mới | Đánh giá | Chi tiết giá (mới) / ghi chú |
|---|---|---|---|---|---|---|---|---|---|
| CK-01 | Thì? | effect L4 | 2500 | 2860 | +14% | 2860 | +14% | ổn | chỉ số 2000 · khiêu khích (taunt) +300; +2000 ATK lâu dài ×0.4 (cần lá mat-cuoi) +560 |
| CK-02 | Còn cái nịt | effect L4 | 2500 | 2225 | -11% | 2225 | -11% | ổn | chỉ số 2000 · đối thủ bỏ 1 lá ×0.5 +225 |
| CK-03 | Ối dồi ôi | effect L3 | 1900 | 1900 | 0% | 1900 | 0% | ổn | chỉ số 1600 · đốt 500 +300 |
| CK-04 | Gét gô | effect L4 | 2500 | 2350 | -6% | 2350 | -6% | ổn | chỉ số 2000 · gọi thêm 1 quái từ tay +350 |
| CK-05 | Báo thủ | effect L2 | 1300 | 1230 | -5% | 1230 | -5% | ổn | chỉ số 750 · đốt 800 +480 |
| CK-06 | Ủa em? | effect L4 | 2500 | 2460 | -2% | 2460 | -2% | ổn | chỉ số 2100 · đốt 300 ×2 +360 |
| CK-07 | Gà | effect L1 | 700 | 750 | +7% | 750 | +7% | ổn | chỉ số 450 · thay thế nguyên liệu Dung hợp +300 |
| CK-08 | Hóng drama | effect L4 | 2500 | 2720 | +9% | 2360 | -6% | ổn | chỉ số 2000 · đốt 200 ×3 (~3 quái đối thủ vào mộ) +360 · **đã chỉnh** |
| CK-09 | Thân chưa mà giỡn | effect L5 | 3000 | 2902 | -3% | 2902 | -3% | ổn | chỉ số 2650 · đốt 600 ×0.7 +252 |
| CK-10 | Bóc phốt | effect L3 | 1900 | 1800 | -5% | 1800 | -5% | ổn | chỉ số 1650 · xem tay đối thủ +150 |
| CK-11 | Cà khịa | Phép fusion | 700 | 760 | +9% | 640 | -9% | ổn | Dung hợp (giá trị nằm ở ngân sách quái Fusion) +400; đốt 400 +240 · **đã chỉnh** · Lá trụ của hệ. |
| CK-12 | Khẩu nghiệp | Phép normal | 500 | 672 | +34% | 504 | +1% | ổn | đốt 600 +360; đốt 600 ×0.4 (nếu có quái Fusion) +144 · **đã chỉnh** |
| CK-13 | Ét ô ét | Bẫy normal | 550 | 960 | +75% | 600 | +9% | ổn | vô hiệu đòn tấn công +300; đốt 500 +300 · **đã chỉnh** |
| CK-14 | Livestream flex *(trước: Livestream bóc phốt)* | Phép continuous | 650 | 720 | +11% | 720 | +11% | ổn | đốt 300 ×4 (~4 lần trong 3 lượt) +720 · **đã chỉnh** |
| CK-15 | Đỉnh nóc kịch trần bay phấp phới | Phép quickplay | 450 | 440 | -2% | 440 | -2% | ổn | +1000 ATK tới hết lượt +300; xuyên thủ ×0.7 +140 |
| CK-16 | Làm gì khó coi vậy trời | Bẫy normal | 550 | 720 | +31% | 480 | -13% | ổn | đốt 1000 ×0.8 +480 · **đã chỉnh** |
| CK-17 | Group anti-fan | Phép field | 650 | 520 | -20% | 520 | -20% | yếu | +200 ATK cho cả hệ +160; đốt 200 ×3 +360 · Hơi yếu, cố ý: đốt chậm, không cần thêm. |
| CK-18 | Mãi đỉnh | Phép normal | 500 | 750 | +50% | 450 | -10% | ổn | tìm 2 lá từ bộ +900; bỏ 1 lá (chi phí) -300; không tấn công lượt này -150 · **đã chỉnh** |
| CK-19 | Cà khịa đến cùng | Bẫy continuous | 650 | 200 | -69% | 200 | -69% | RẤT YẾU | đốt bằng lượng đối thủ hồi (ít lá hồi máu) +200 · Lá tech chống hồi máu; yếu khi đối thủ không hồi máu. |
| CK-20 | Nói ít hiểu nhiều | Phép quickplay | 450 | 720 | +60% | 360 | -20% | yếu | đốt 600 +360 · **đã chỉnh** |
| CK-E1 | Thì? Max cấp | fusion L7 | 5572 | 4700 | -16% | 4700 | -16% | yếu | chỉ số 3500 · khiêu khích (taunt) +300; đốt 1000 ×1.5 +900 |
| CK-E2 | Còn cái nịt Tối Thượng | fusion L8 | 6970 | 4700 | -33% | 5675 | -19% | yếu | chỉ số 4000 · đối thủ bỏ 2 lá ngẫu nhiên +1000; đối thủ bỏ 1 lá ×1.5 (mỗi lần đánh trúng) +675 · **đã chỉnh** |
| CK-E3 | Báo thủ vô đối | fusion L6 | 4399 | 3950 | -10% | 3950 | -10% | ổn | chỉ số 3050 · đốt 1500 +900 |
| CK-E4 | Trùm khẩu nghiệp | fusion L9 | 8015 | 6050 | -25% | 5330 | -33% | RẤT YẾU | chỉ số 4250 · đốt 300 ×6 (~6 lần kích hoạt trong 2 lượt) +1080 · **đã chỉnh** |
| CK-E5 | Anti-fan cứng | fusion L5 | 4335 | 2860 | -34% | 3680 | -15% | ổn | chỉ số 3200 · đốt 800 +480 · **đã chỉnh** |

## Toang

| Mã | Lá | Loại | Ngân sách | Điểm gốc | % gốc | Điểm mới | % mới | Đánh giá | Chi tiết giá (mới) / ghi chú |
|---|---|---|---|---|---|---|---|---|---|
| TG-01 | Toang rồi | effect Tuner L2 | 1300 | 1400 | +8% | 1400 | +8% | ổn | chỉ số 1000 · bốc 1 +400 · **đã chỉnh** |
| TG-02 | Tôi ổn :) | effect L4 | 2500 | 2560 | +2% | 2560 | +2% | ổn | chỉ số 2100 · hồi sinh 1 ×0.8 +360; tag mat-cuoi +100 |
| TG-03 | Chằm Zn | effect Tuner L3 | 1900 | 2050 | +8% | 2050 | +8% | ổn | chỉ số 1600 · hồi sinh 1 +450 |
| TG-04 | Deadline | effect L5 | 3000 | 2900 | -3% | 2900 | -3% | ổn | chỉ số 2600 · tự triệu hồi đặc biệt (khả năng 0.6) +300 |
| TG-05 | Thứ Hai | effect L4 | 2500 | 2675 | +7% | 2675 | +7% | ổn | chỉ số 2200 · gửi 1 lá trên cùng bộ của mình xuống mộ (nhiên liệu) ×2 +300; +500 nếu ra lá Toang +175 |
| TG-06 | Cuối tháng hết tiền | effect Tuner L1 | 700 | 300 | -57% | 450 | -36% | RẤT YẾU | gửi 3 lá trên cùng bộ của mình xuống mộ (nhiên liệu) +450 · **đã chỉnh** · Giá trị thật là Tuner 1 sao cho phép tính sao Synchro; điểm thấp chấp nhận. |
| TG-07 | Chết chùm *(trước: Gòi xong)* | effect L4 | 2500 | 2580 | +3% | 2580 | +3% | ổn | chỉ số 2250 · phá 1 lá ×0.6 +330 · **đã chỉnh** |
| TG-08 | Cứu | effect L2 | 1300 | 1550 | +19% | 1550 | +19% | mạnh | chỉ số 1100 · bảo vệ 1 quái 1 lượt +350; tự vào mộ (nhiên liệu) +100 · +19%: lá 2 sao ngân sách nhỏ; hand trap phòng thủ, giữ. |
| TG-09 | Vô tri | normal L4 | 2500 | 1900 | -24% | 2300 | -8% | ổn | chỉ số 2300 · **đã chỉnh** |
| TG-10 | Ra đê mà ở | effect L3 | 1900 | 2015 | +6% | 2015 | +6% | ổn | chỉ số 1700 · trả 1 lá về tay ×0.7 +315 |
| TG-11 | Cột sống của team | ritual L8 | 4505 | 5000 | +11% | 5000 | +11% | ổn | chỉ số 4100 · hồi sinh 1 ×2 +900 · Quái Nghi lễ. |
| TG-12 | Hồi sinh sau deadline | ritual L6 | 3825 | 3750 | -2% | 3750 | -2% | ổn | chỉ số 3400 · lấy 1 lá từ mộ/Extra +350 |
| TG-13 | Lễ cúng deadline | Phép ritual | 700 | 700 | 0% | 700 | 0% | ổn | Nghi lễ +400; tế bằng quái Toang trong mộ +300 · Lá trụ của hệ. |
| TG-14 | Thôi xong | Phép normal | 500 | 850 | +70% | 690 | +38% | RẤT MẠNH | gửi 3 lá trên cùng bộ của mình xuống mộ (nhiên liệu) +450; bốc 1 ×0.6 (nếu có lá Toang bị gửi) +240 · **đã chỉnh** · Vẫn +38% vì giá "nhiên liệu mộ" chỉ đúng cho Toang; với hệ khác lá này yếu. |
| TG-15 | Quá là mệt mỏi *(trước: Cười trong đau khổ)* | Phép continuous | 650 | 375 | -42% | 600 | -8% | ổn | hồi 800 LP ×3 +600 · **đã chỉnh** |
| TG-16 | Lương về | Phép quickplay | 450 | 350 | -22% | 350 | -22% | yếu | lấy 1 lá từ mộ/Extra +350 · Hơi yếu (−22%) nhưng là Phép Nhanh; giữ. |
| TG-17 | Phòng trọ 8 mét vuông *(trước: Phòng trọ cuối tháng)* | Phép field | 650 | 460 | -29% | 540 | -17% | yếu | +300 ATK cho cả hệ +240; chống loại bỏ mộ +300 · **đã chỉnh** |
| TG-18 | Hồi sinh | Bẫy normal | 550 | 450 | -18% | 450 | -18% | yếu | hồi sinh 1 +450 |
| TG-19 | Mất ngủ | Bẫy continuous | 650 | 300 | -54% | 600 | -8% | ổn | đối thủ gửi 2 lá từ bộ xuống mộ ×3 +600 · **đã chỉnh** |
| TG-20 | Nghỉ việc | Phép normal | 500 | 500 | 0% | 500 | 0% | ổn | bốc 2 +800; mất 1 quái trên sân (thường hồi lại được) -300 · **đã chỉnh** |
| TG-E1 | Toang Toàn Tập | synchro L8 | 4250 | 4350 | +2% | 4350 | +2% | ổn | chỉ số 3900 · hồi sinh 1 +450 |
| TG-E2 | Chằm Zn Cuối Tuần | synchro L6 | 3230 | 4200 | +30% | 3575 | +11% | ổn | chỉ số 2900 · vô hiệu hiệu ứng quái, trả bằng mộ ×1.5 +675 · **đã chỉnh** |
| TG-E3 | Ổn mà :) | synchro L4 | 2210 | 2950 | +33% | 2400 | +9% | ổn | chỉ số 2000 · bốc 1 +400 · **đã chỉnh** |
| TG-E4 | Đi làm như đi đày | synchro L5 | 2720 | 3350 | +23% | 3050 | +12% | ổn | chỉ số 2600 · hồi sinh 1 +450 · **đã chỉnh** |
| TG-E5 | Deadline Vô Tận | synchro L10 | 5355 | 5360 | 0% | 5360 | 0% | ổn | chỉ số 4800 · +100/quái trong mộ, tối đa +1500 (~8 quái) +560 · **đã chỉnh** |

## Hội Anh Em

| Mã | Lá | Loại | Ngân sách | Điểm gốc | % gốc | Điểm mới | % mới | Đánh giá | Chi tiết giá (mới) / ghi chú |
|---|---|---|---|---|---|---|---|---|---|
| AE-01 | Anh em ơi | effect L4 | 2500 | 2450 | -2% | 2450 | -2% | ổn | chỉ số 2100 · gọi thêm 1 quái từ tay +350 |
| AE-02 | Gọi hội | effect L3 | 1900 | 2100 | +11% | 2100 | +11% | ổn | chỉ số 1500 · 2 token +600 · **đã chỉnh** |
| AE-03 | Ae mình cứ thế thôi hẹ hẹ | effect L4 | 2500 | 2750 | +10% | 2750 | +10% | ổn | chỉ số 2350 · tự triệu hồi đặc biệt (khả năng 0.8) +400 |
| AE-04 | Đại đại đi | effect L4 | 2500 | 2350 | -6% | 2350 | -6% | ổn | chỉ số 2000 · +500 ATK lâu dài +350 |
| AE-05 | Tẻn tẻn | effect L3 | 1900 | 2100 | +11% | 2100 | +11% | ổn | chỉ số 1650 · tìm 1 lá từ bộ +450 |
| AE-06 | Hội chị em bạn dì | effect L4 | 2500 | 2520 | +1% | 2520 | +1% | ổn | chỉ số 2200 · +200 ATK cho cả hệ ×2 +320 |
| AE-07 | Chill guy | effect L4 | 2500 | 2450 | -2% | 2450 | -2% | ổn | chỉ số 2200 · không bị phá do chiến đấu 1 lần/lượt +250 |
| AE-08 | City boy | effect L3 | 1900 | 1850 | -3% | 1850 | -3% | ổn | chỉ số 1700 · bốc 1 bỏ 1 +150 |
| AE-09 | Quẩy lên | effect L4 | 2500 | 1980 | -21% | 2280 | -9% | ổn | chỉ số 2100 · +300 ATK tới hết lượt ×2 +180 · **đã chỉnh** |
| AE-10 | Thằng bạn thân | effect L3 | 1900 | 2100 | +11% | 2100 | +11% | ổn | chỉ số 1800 · 1 token +300 |
| AE-11 | Tập hợp anh em | Phép normal | 500 | 700 | +40% | 600 | +20% | mạnh | gọi 2 quái từ tay +700; lượt này Extra Deck chỉ ra Xyz -100 · **đã chỉnh** · Vẫn +20%: lá trụ của hệ. |
| AE-12 | Kèo nhậu | Phép normal | 500 | 450 | -10% | 450 | -10% | ổn | tìm 1 lá từ bộ +450 |
| AE-13 | Quán nhậu vỉa hè | Phép field | 650 | 480 | -26% | 480 | -26% | yếu | +100/quái cho cả hệ (~3 quái, 2 quái hưởng) +480 · Hơi yếu (−26%) nhưng tăng mạnh khi đông quái; giữ. |
| AE-14 | Anh em chí cốt | Phép quickplay | 450 | 450 | 0% | 450 | 0% | ổn | thêm 1 nguyên liệu Xyz = 1 lần dùng hiệu ứng +450 |
| AE-15 | Đánh hội đồng | Bẫy normal | 550 | 595 | +8% | 595 | +8% | ổn | chặn + phá quái tấn công ×0.7 (cần 3 quái) +595 |
| AE-16 | Ae đâu hết rồi | Bẫy normal | 550 | 480 | -13% | 480 | -13% | ổn | 2 token ×0.8 +480 |
| AE-17 | Group Zalo 100 người | Phép continuous | 650 | 800 | +23% | 800 | +23% | mạnh | bốc 1 ×2 +800 · +23%: chấp nhận vì hệ cần nhiên liệu; theo dõi trong mô phỏng. |
| AE-18 | Đi đâu cũng có nhau | Phép normal | 500 | 400 | -20% | 400 | -20% | yếu | hồi sinh 1 +450; không tấn công lượt này -50 |
| AE-19 | Tới luôn bác tài | Phép quickplay | 450 | 500 | +11% | 500 | +11% | ổn | thêm 1 đòn tấn công +500 |
| AE-20 | Anh em bốn bể | Bẫy continuous | 650 | 400 | -38% | 400 | -38% | RẤT YẾU | token không chết do chiến đấu +400 · Lá tech; yếu chấp nhận. |
| AE-E1 | Đông như kiến | xyz R4 | 4250 | 4620 | +9% | 4345 | +2% | ổn | chỉ số 3100 · +300/nguyên liệu (~2) +420; phá 1 lá ×1.5 +825 · **đã chỉnh** |
| AE-E2 | Hội Anh Em Cột Chèo | xyz R3 | 3230 | 3750 | +16% | 3450 | +7% | ổn | chỉ số 2550 · 2 token ×1.5 +900 · **đã chỉnh** |
| AE-E3 | Đại ca khu phố | xyz R4 | 6375 | 4400 | -31% | 5000 | -22% | yếu | chỉ số 4000 · cả hệ né mục tiêu + không bị phá bởi hiệu ứng 1 lượt ×2 +1000 · **đã chỉnh** · Vẫn −22%: Xyz 3 nguyên liệu rẻ với hệ gọi đông. |
| AE-E4 | Ae mình cứ thế thôi | xyz R4 | 4250 | 3720 | -12% | 3800 | -11% | ổn | chỉ số 3000 · quái Hội AE sắp bị phá: phá 1 token thay (1 lượt) ×2 +800 · **đã chỉnh** |
| AE-E5 | Tiệc tất niên | xyz R3 | 4845 | 3850 | -21% | 4150 | -14% | ổn | chỉ số 3250 · +500 cả hệ (~3 quái) tới hết lượt ×2 +900 · **đã chỉnh** |

## Trung lập

| Mã | Lá | Loại | Ngân sách | Điểm gốc | % gốc | Điểm mới | % mới | Đánh giá | Chi tiết giá (mới) / ghi chú |
|---|---|---|---|---|---|---|---|---|---|
| TL-01 | Tôi hỏi | effect L4 | 2500 | 3000 | +20% | 2700 | +8% | ổn | chỉ số 2100 · hand trap: vô hiệu lá vô hiệu hoá +500; phá nếu là lá Ai Hỏi +100 · **đã chỉnh** |
| TL-02 | Mặt cười :) | effect Tuner L1 | 700 | 900 | +29% | 900 | +29% | mạnh | chỉ số 450 · tìm 1 lá từ bộ +450 · **đã chỉnh** · +29% vì lá 1 sao; theo dõi cùng "Thì? :)". |
| TL-03 | Gọi đồng bọn | Phép normal | 500 | 450 | -10% | 450 | -10% | ổn | tìm 1 lá từ bộ +450 |
| TL-04 | Tuyệt đối điện ảnh | Phép normal | 500 | 500 | 0% | 500 | 0% | ổn | bốc 2 +800; bỏ 1 lá (chi phí) -300 · **đã chỉnh** |
| TL-05 | Sao kê | Phép normal | 500 | 500 | 0% | 500 | 0% | ổn | bốc 1 +400; công khai tay 2 bên +100 |
| TL-06 | 6-7 | effect+P L7 | 3800 | 3825 | +1% | 3825 | +1% | ổn | chỉ số 3500 · Pendulum: bị phá thì về Extra Deck +200; Scale 6/7 +100; xúc xắc: 1/6 phá 1 lá đối thủ, 1/6 tự huỷ +25 |
| TL-07 | Liêm | effect L4 | 2500 | 2750 | +10% | 2750 | +10% | ổn | chỉ số 2500 · miễn Bẫy +250 |
| TL-08 | Dính chiêu 2 Điêu Thuyền | Bẫy normal | 550 | 450 | -18% | 450 | -18% | yếu | vô hiệu đòn tấn công +300; đổi quái tấn công sang thế thủ +150 |
| TL-09 | Đen thôi đỏ quên đi | Phép normal | 500 | 250 | -50% | 475 | -5% | ổn | ½ bốc 2, ½ bốc 1 bỏ 1 +475 · **đã chỉnh** |
| TL-10 | Phiên chợ đông | Phép continuous | 650 | 800 | +23% | 600 | -8% | ổn | thêm 1 lần triệu hồi thường mỗi lượt (đối thủ cũng được; hệ gọi đông lợi gấp rưỡi) +600 · **đã chỉnh** |
| TL-11 | Trà xanh | effect L3 | 1900 | 2350 | +24% | 2050 | +8% | ổn | chỉ số 1550 · cướp quái tới hết lượt +500 · **đã chỉnh** |
| TL-E1 | Thì? :) | fusion L8 | 3812 | 5200 | +36% | 4050 | +6% | ổn | chỉ số 3500 · khiêu khích (taunt) +300; không bị phá bởi hiệu ứng 1 lần/lượt +250 · **đã chỉnh** |
| TL-E2 | Bạn bè xã giao | link Link-2 | 2200 | 2000 | -9% | 2000 | -9% | ổn | chỉ số 1800 · đổi thế 1 quái +200 · **đã chỉnh** |
| TL-E3 | Tổng tài | xyz R4 | 4250 | 3900 | -8% | 3900 | -8% | ổn | chỉ số 3400 · 1 quái đối thủ không tấn công ×2 +500 |
| TL-E4 | Hội người ổn | synchro L6 | 3230 | 3825 | +18% | 3625 | +12% | ổn | chỉ số 3100 · lấy 1 lá từ mộ/Extra ×1.5 +525 · **đã chỉnh** |

## Quốc tế

| Mã | Lá | Loại | Ngân sách | Điểm gốc | % gốc | Điểm mới | % mới | Đánh giá | Chi tiết giá (mới) / ghi chú |
|---|---|---|---|---|---|---|---|---|---|
| Q1 | Skill issue *(trước: Nobody asked)* | Bẫy counter | 500 | 820 | +64% | 570 | +14% | ổn | vô hiệu hiệu ứng quái +600; phá 1 lá ×0.4 (nếu có "Ai hỏi?") +220; trả 1000 LP -250 · **đã chỉnh** |
| Q2 | Ratio | effect L4 | 2500 | 2515 | +1% | 2515 | +1% | ổn | chỉ số 2200 · ATK 1 quái đối thủ giảm nửa tới hết lượt ×0.9 (có điều kiện, 1 lần/lượt) +315 · **đã chỉnh** |
| Q3 | Ight imma head out | Phép quickplay | 450 | 550 | +22% | 550 | +22% | mạnh | cứu 1 quái về tay +250; không bị chọn làm mục tiêu +300 · +22%: Phép Nhanh phòng thủ, giữ. |
| Q4 | To be continued | Bẫy normal | 550 | 750 | +36% | 600 | +9% | ổn | sống sót 1 lượt chết chắc ×0.8 (1 lần/trận) +600 · **đã chỉnh** |
| Q5 | Mission failed | effect+P L4 | 2500 | 2610 | +4% | 2610 | +4% | ổn | chỉ số 2050 · Pendulum: bị phá thì về Extra Deck +200; tìm 1 lá từ bộ ×0.8 +360 |
| Q6 | Rickroll | Bẫy normal | 550 | 400 | -27% | 400 | -27% | yếu | đổi lá đối thủ tìm thành lá ngẫu nhiên +400 · Lá tech (−27%), khắc chế tìm bài; giữ. |
| Q7 | Emotional damage | Phép normal | 500 | 810 | +62% | 540 | +8% | ổn | đốt 900 +540 · **đã chỉnh** |
| Q8 | Bruh | effect L3 | 1900 | 1970 | +4% | 1970 | +4% | ổn | chỉ số 1550 · đốt 700 ×1 +420 |
| Q9 | Trollface | effect L4 | 2500 | 2350 | -6% | 2350 | -6% | ổn | chỉ số 2150 · đối thủ tự đổi thế 1 quái +100; tag mat-cuoi +100 |
| Q10 | It's over 9000 | Phép quickplay | 450 | 1500 | +233% | 550 | +22% | mạnh | thắng chắc 1 trận chiến (phá 1 quái) +550 · **đã chỉnh** · +22%: Phép Nhanh chỉ cho hệ Cà Khịa; theo dõi. |
| Q11 | Task failed successfully *(trước: This is fine)* | effect L4 | 2500 | 2800 | +12% | 2800 | +12% | ổn | chỉ số 2300 · không nhận sát thương ở thế thủ +100; bốc 1 ×1 +400 · **đã chỉnh** |
| Q12 | Coffin dance | Bẫy normal | 550 | 400 | -27% | 600 | +9% | ổn | loại bỏ 1 lá trong mộ +150; hồi LP bằng ATK gốc (~1800) +450 · **đã chỉnh** |
| Q13 | Press F | Phép quickplay | 450 | 450 | 0% | 450 | 0% | ổn | hồi sinh 1 +450 |
| Q14 | Doomer | effect Tuner L2 | 1300 | 1140 | -12% | 1140 | -12% | ổn | chỉ số 1050 · gửi 1 lá trên cùng bộ của mình xuống mộ (nhiên liệu) ×0.6 +90 |
| Q15 | Swole Doge | effect L4 | 2500 | 2540 | +2% | 2540 | +2% | ổn | chỉ số 2400 · +500 ATK lâu dài ×0.4 +140 |
| Q16 | Cheems | effect L3 | 1900 | 1230 | -35% | 1680 | -12% | ổn | chỉ số 1200 · gọi 1 quái từ bộ ×0.8 +480 · **đã chỉnh** |
| Q17 | Sigma | effect L4 | 2500 | 2600 | +4% | 2600 | +4% | ổn | chỉ số 2300 · miễn hiệu ứng quái khác +300 |
| Q18 | Stonks | Phép continuous | 650 | 800 | +23% | 640 | -2% | ổn | bốc 2 ×0.8 (chậm 4 lượt) +640 · **đã chỉnh** |
| Q19 | Not stonks | Bẫy continuous | 650 | 225 | -65% | 540 | -17% | yếu | đối thủ bỏ 1 lá ngẫu nhiên khi bốc ≥2 bằng hiệu ứng ×1.2 +540 · **đã chỉnh** |
| Q20 | Gigachad | xyz R4 | 4250 | 4800 | +13% | 4800 | +13% | ổn | chỉ số 3800 · miễn hiệu ứng đối thủ ×2 +1000 |

## Phong Ấn

| Mã | Lá | Loại | Ngân sách | Điểm gốc | % gốc | Điểm mới | % mới | Đánh giá | Chi tiết giá (mới) / ghi chú |
|---|---|---|---|---|---|---|---|---|---|
| X1 | Vũ Công Người Brazil | effect L3 | 1900 | 1500 | — | 1500 | — | thắng đặc biệt | chỉ số 1500 · thắng đặc biệt +0 · **đã chỉnh** |
| X2 | Tay Phải của Vũ Công Người Brazil | normal L1 | 700 | 350 | — | 350 | — | thắng đặc biệt | chỉ số 350 |
| X3 | Tay Trái của Vũ Công Người Brazil | normal L1 | 700 | 350 | — | 350 | — | thắng đặc biệt | chỉ số 350 |
| X4 | Chân Phải của Vũ Công Người Brazil | normal L1 | 700 | 350 | — | 350 | — | thắng đặc biệt | chỉ số 350 |
| X5 | Chân Trái của Vũ Công Người Brazil | normal L1 | 700 | 350 | — | 350 | — | thắng đặc biệt | chỉ số 350 |
| X6 | Phần Giữa của Vũ Công Người Brazil | normal L1 | 700 | 350 | — | 350 | — | thắng đặc biệt | chỉ số 350 |

## Tổng hợp theo hệ

| Hệ | Số lá | Lệch TB gốc | Lệch TB mới | Lá ngoài ±15% (gốc → mới) | Lá đã chỉnh |
|---|---|---|---|---|---|
| Ai Hỏi | 25 | -5% | -4% | 10 → 2 | 13 |
| Lật Kèo | 25 | +19% | +6% | 17 → 4 | 17 |
| Cà Khịa | 25 | +2% | -9% | 11 → 6 | 11 |
| Toang | 25 | -1% | +1% | 12 → 6 | 13 |
| Hội Anh Em | 25 | -2% | -2% | 9 → 6 | 8 |
| Trung lập | 15 | +4% | +1% | 8 → 2 | 9 |
| Quốc tế | 20 | +15% | +2% | 10 → 4 | 10 |
| Phong Ấn | 6 | — | — | — | 1 |

Tổng: 166 lá.
