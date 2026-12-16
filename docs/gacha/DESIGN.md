# Gacha / mở pack — đề xuất thiết kế

Ngày: 2026-12-01 · Phiên: gacha · Nghiên cứu: `RESEARCH.md` · Prototype: `design/gacha/index.html`, mã ở `src/ui/gacha/`.

**Không có thanh toán tiền thật.** Mọi tiền tệ chỉ nhận qua chơi. Không có cửa hàng nạp, không có quảng cáo.

## 0. Xây bộ: tự do hay phải sở hữu — **đã chốt: B, bắt buộc sở hữu** (người dùng, 2026-12-01)

Mọi chế độ chỉ dùng lá đã mở hoặc đã tạo. Hệ quả cần làm khi nối vào trò chơi:
- Spec mục 10 (xây bộ tự do) phải sửa theo quyết định này. Phiên gacha không sửa spec; việc này để phiên sở hữu spec làm.
- Màn Xây bộ (`design/deck.html`) cần lọc theo bộ sưu tập và giới hạn số bản theo số đã có. **Đã nối** (commit 21bcbc9): `design/deck.ts` đọc kho thật bằng `parseCatalog` và bộ sưu tập qua `src/ui/gacha/owned.ts` (`ownedCopies()`, `deckLimit()`); mỗi lá tối đa min(3, số bản đang có), lá chưa có xám kèm 🔒, lọc "Chỉ lá đã có" bật sẵn. Trận đấu (engine) chưa kiểm bộ theo bộ sưu tập; việc đó cần làm khi nối bộ đã lưu vào trận.
- Người mới cần đủ lá để ghép một bộ 40 lá ngay, nên có **bộ khởi đầu** (mục 4a, đã chốt).
- Vì bộ sưu tập nằm ở localStorage nên đây là luật danh dự giữa bạn bè, không chống gian lận được.

Ba phương án đã đưa ra để chọn:

| Phương án | Xây bộ | Ưu | Nhược |
|---|---|---|---|
| A. Song song | Đấu với bạn (phòng mã) mặc định **tự do**, toàn bộ kho. Chủ phòng bật được "Chỉ lá đã sở hữu". Đấu bot/xếp hạng (nếu có) dùng bộ sưu tập. | Bạn mới vào chơi ngay, không bị chặn; gacha là phần sưu tầm + khoe finish | Gacha bớt "ý nghĩa" khi đấu bạn bè |
| **B. Bắt buộc sở hữu** (đã chọn) | Mọi chế độ chỉ dùng lá đã có | Gacha có trọng lượng, có mục tiêu cày | Bạn mới bị thiệt; lưu localStorage nên ai cũng sửa được dữ liệu, không công bằng thật |
| C. Chỉ trang trí | Xây bộ tự do mọi nơi; gacha chỉ mở **finish** (bóng, holo…) | Không ảnh hưởng cân bằng | Mất cảm giác "mở được lá mới" |

Lưu ý kỹ thuật: dự án là web tĩnh, không backend, bộ sưu tập nằm ở localStorage. Ai cũng sửa được file xuất ra, nên phương án B chỉ là "luật danh dự" giữa bạn bè.

## 1. Tổng quan

- 4 bậc độ hiếm **N / R / SR / UR** gắn với từng lá (mục 2, bảng đầy đủ ở cuối).
- **Pack** 8 lá, giá 100 Like. 1 Gói Tổng Hợp + 1 pack cho mỗi hệ (37 hệ, mục 3).
- **Finish** tách khỏi độ hiếm: Thường, Bóng, Hoàng Gia, Vàng Kim, Khung Meme (mục 6).
- **Like** nhận khi đấu và làm nhiệm vụ, có trần ngày (mục 4).
- **Bụi Meme** để phá/tạo lá (mục 5).
- Bộ sưu tập ở localStorage, xuất/nhập file JSON (mục 7).

## 2. Độ hiếm từng lá

Tính tự động bằng `src/ui/gacha/catalog.ts` → hàm `rate()`, đọc thẳng **toàn bộ kho** (`docs/card-list-v1.md` + mọi `docs/cards/expansion-*.md`, 1341 lá sau khi kho đóng băng) và điểm cân bằng ở `docs/balance/scores-*.md`. Bảng sinh bằng `node design/gacha/gen-rarity.mjs --table`. Khi thêm lá mới, chạy lại là có độ hiếm.

**Điểm nổi bật** (cộng dồn):

| Tiêu chí | Điểm |
|---|---|
| Boss Extra Deck: ≥8 sao/hạng, Link-4+, hoặc ATK ≥3000 | +4 |
| Extra Deck khác | +2 |
| Quái Nghi lễ | +3 |
| Quái ≥7 sao | +2 · 5–6 sao +1 · quái thường −1 · Pendulum +1 |
| Phép Sân của hệ | +2 |
| Bẫy Phản, Phép/Bẫy Duy trì, Phép Nhanh, Phép Nghi lễ | +1 |
| Tìm bài / lợi bài ("từ bộ lên tay", "bốc 2"…) | +1 |
| Vô hiệu (trừ Extra) | +1 |
| Điều kiện thắng đặc biệt | +3 |
| Điểm cân bằng đánh giá "mạnh" (`docs/balance/`) | +1 |
| **Meme rất nổi** (danh sách `ICONIC`: Gigachad, Doge/Cheems, Stonks, Rickroll, Uno Reverse, Ai hỏi, Thì?, Quay xe, 6-7, Tralalero, Tung Tung Sahur…) | +2 |

**Ngưỡng:** ≥4 → **UR**, 2–3 → **SR**, 1 → **R**, ≤0 → **N**. Chỉnh tay (`OVERRIDE`): đầu Bị Phong Ấn là UR, 4 mảnh là SR (gom đủ bộ là một hành trình).

**Mỗi hệ ít nhất 1 UR** (thêm khi mở rộng ra toàn kho): hệ ≥12 lá mà công thức không cho UR nào (CKG, AI & Công Nghệ, Genshin, Bóng Đá Việt, Truyện Tranh Mạng, Túi Thần Kỳ) thì lá điểm cao nhất của hệ lên UR (hoà điểm thì ưu tiên lá Extra Deck, rồi ATK cao). Nhờ vậy pack hệ nào và bảo hiểm UR cũng ra UR thật.

**Hệ mới (đợt 05 trở đi):** tag lấy từ tiêu đề mục ("## 1. Hệ BỘ TỘC MIXI — tag `mixi` (…)"), thuộc tính/tộc lấy từ dòng "**Thuộc tính:** … · **Tộc:** …" của mục đó. Lá ở mục "Lá lẻ" không có tag là trung lập.

**Cân lại Mèo Meme và Tổng Tài** (người dùng duyệt 2026-12-01): bản đầu bỏ sót các meme mèo và ngôn tình rất nổi, nên hai hệ chỉ có 5 SR + 1 UR và 8 SR + 2 UR. Mô phỏng của phiên economy cho thấy 1000 Like ban đầu đã đủ bộ. Đã thêm vào `ICONIC`: Mèo "Hả?", Mèo Xoay Ú Ì Á, Mèo Chuối Khóc, Bingus, Mèo Cau Có, Mèo Cầu Vồng Bánh Quy, Mèo Xoay Vô Cực, "Nữ nhân, cô đã thu hút…", "Trời lạnh rồi, cho nhà họ Vương phá sản đi", Mẹ chồng "Cầm năm tỷ…", Bugatti Màu Gì?; và `OVERRIDE` Hoàng Thượng (MM-E1) lên UR. Giờ cả hai hệ có 10 SR + 3 UR, ngang Sinh Viên và Toang.

**Kết quả toàn kho (1341 lá):** 86 UR (6%) · 332 SR (25%) · 428 R (32%) · 495 N (37%). Đợt 402 lá đầu giữ nguyên bậc cũ, trừ 1 lá Túi Thần Kỳ lên UR theo luật mỗi hệ 1 UR.

Theo hệ (sinh bằng `node design/gacha/gen-rarity.mjs --he`):

| Hệ | Lá | N | R | SR | UR |
|---|---|---|---|---|---|
| Trung lập / lá lẻ | 124 | 56 | 43 | 20 | 5 |
| Toang | 63 | 32 | 20 | 9 | 2 |
| Cà Khịa | 55 | 30 | 12 | 8 | 5 |
| Ai Hỏi | 53 | 15 | 15 | 19 | 4 |
| Hội Anh Em | 53 | 23 | 16 | 13 | 1 |
| Minecraft & Roblox | 51 | 18 | 19 | 10 | 4 |
| Mèo Meme | 47 | 17 | 16 | 11 | 3 |
| Sinh Viên | 47 | 16 | 10 | 18 | 3 |
| Lật Kèo | 46 | 12 | 15 | 16 | 3 |
| Brainrot | 45 | 14 | 18 | 9 | 4 |
| Tổng Tài | 45 | 15 | 15 | 12 | 3 |
| F1 | 39 | 11 | 15 | 11 | 2 |
| 500BRO | 35 | 14 | 12 | 6 | 3 |
| Ngọt | 33 | 11 | 13 | 7 | 2 |
| VTuber | 32 | 4 | 16 | 11 | 1 |
| Bộ Tộc Mixi | 30 | 10 | 10 | 9 | 1 |
| CKG | 30 | 14 | 8 | 7 | 1 |
| One Piece | 29 | 12 | 8 | 7 | 2 |
| Project Sekai | 26 | 13 | 7 | 4 | 2 |
| ACN | 26 | 7 | 8 | 9 | 2 |
| Naruto | 26 | 7 | 12 | 2 | 5 |
| Vocaloid | 25 | 4 | 7 | 13 | 1 |
| JoJo | 25 | 11 | 6 | 7 | 1 |
| Hoyoverse | 25 | 10 | 8 | 4 | 3 |
| Giới Streamer | 25 | 10 | 10 | 3 | 2 |
| AI & Công Nghệ | 25 | 7 | 10 | 7 | 1 |
| Murica | 25 | 8 | 8 | 7 | 2 |
| Liên Minh | 25 | 9 | 8 | 5 | 3 |
| Genshin | 24 | 10 | 6 | 7 | 1 |
| Lướt Reels | 24 | 13 | 3 | 6 | 2 |
| Pokémon | 24 | 7 | 9 | 5 | 3 |
| CS | 24 | 10 | 6 | 7 | 1 |
| Chiikawa | 23 | 9 | 4 | 8 | 2 |
| Đấu Đồ 斗图 | 23 | 1 | 9 | 12 | 1 |
| Bóng Đá Việt | 23 | 10 | 5 | 7 | 1 |
| Hallyu | 23 | 11 | 7 | 4 | 1 |
| Truyện Tranh Mạng | 23 | 8 | 8 | 6 | 1 |
| Túi Thần Kỳ | 13 | 4 | 6 | 2 | 1 |
| Bị Phong Ấn | 7 | 2 | 0 | 4 | 1 |

Naruto lệch (5 UR, 2 SR) vì nhiều quái Nghi lễ / boss; vẫn để công thức quyết, ghi lại để phiên balance xem nếu muốn chỉnh.

Người dùng muốn đổi bậc lá nào thì thêm vào `OVERRIDE` hoặc `ICONIC`; bảng ở cuối file sẽ khác sau khi chạy lại.

## 3. Pack, tỉ lệ, bảo hiểm

| Ô | UR | SR | R | N |
|---|---|---|---|---|
| Lá 1–7 | 2,5% | 7,5% | 35% | 55% |
| Lá 8 | 2,5% | 7,5% | 90% | — |

Giữ nguyên tỉ lệ Master Duel. Trung bình 1 UR mỗi ~5 pack.

**Bảo hiểm (pity), đếm dồn qua mọi pack, không cần mua 10 một lần:**
- 10 pack liên tiếp không ra SR+ → lá 8 của pack thứ 10 thành SR.
- 20 pack liên tiếp không ra UR → lá 8 của pack thứ 20 thành UR.
- Màn cửa hàng hiện "SR chắc chắn sau x pack nữa, UR sau y pack nữa". Minh bạch hơn Master Duel.

**Pack:**
- **Gói Tổng Hợp**: cả kho 1341 lá, kể cả lá trung lập và Bị Phong Ấn.
- **Theo hệ**: mỗi hệ ≥12 lá có 1 pack (37 pack, `packsFor()` trong `gacha.ts`), xếp hệ đông lá trước, có ô tìm hệ. Pool là mọi lá mang tag đó ở mọi đợt.
- Bỏ pack theo đợt: với 34 file bài thì pack theo đợt chỉ là bản lặp của pack theo hệ. `PACKS` cũ (5 đợt + 9 hệ) vẫn giữ trong mã cho trang economy.
- Mặt gói là ảnh meme của lá UR nổi bật nhất trong pool (ưu tiên lá có ảnh, rồi ATK cao); lá chưa có ảnh thì in cả lá nhỏ.
- "Mở 10": mở 10 pack, hiện lưới 80 lá xếp theo độ hiếm (bỏ hoạt ảnh từng gói).

Secret Pack kiểu Master Duel (mở khoá 24 giờ): **để ngoài v1**. Pack theo hệ đã thay vai trò đó.

## 4. Tiền tệ: Like 👍

**Nguồn chính là `docs/economy/DESIGN.md`** (phiên economy, người dùng chốt 2026-12-01: Duel Pass 1 nhánh miễn phí, tiền thứ 3 "Điểm Flex" 💅 chỉ mua cosmetic, độ cày nhẹ). Ví và sổ cái ở `src/economy/` (key `meme-duel:economy:v1`) giữ số dư Like/Bụi/Flex. Gacha giữ giá pack, tỉ lệ, giá Bụi; `SaveData` của gacha giữ bộ sưu tập, pity, bộ khởi đầu.

Tóm tắt mức thưởng Like hiện tại (số chính xác xem file economy):

| Nguồn | Like | Giới hạn |
|---|---|---|
| Người chơi mới | 1000 (10 pack) + bộ khởi đầu (mục 4a) | 1 lần |
| Thắng / thua trận | 20 / 10 | tổng từ trận ≤150/ngày; đầu hàng không nhận |
| Thắng trận đầu tiên trong ngày | +50 | 1 lần/ngày |
| Nhiệm vụ ngày | 30 mỗi nhiệm vụ | 3/ngày |
| Điểm danh | 20 | 1 lần/ngày |
| Nhiệm vụ tuần | 100 Like + 50 Bụi mỗi nhiệm vụ | 3/tuần |
| Duel Pass (28 ngày, 30 cấp, nhánh miễn phí) | tổng 480 Like / 480 Bụi / 240 Flex | 1 mùa |

Theo mô phỏng của phiên economy (`tests/economy/balance.test.ts`, chạy trên commit 2133a1d sau khi cân lại Mèo Meme / Tổng Tài ở mục 2), số ngày để đủ SR/UR cho bộ một hệ: Ai Hỏi 9, Sinh Viên 7, Lật Kèo 6, Cà Khịa 5, Tổng Tài 5, Mèo Meme 4, Brainrot 4, Toang 3, Hội Anh Em 3. Trung vị 5 ngày, đúng mức "~1 tuần" người dùng chọn. UR đầu tiên thường ra ngay ngày 0. Mọi trận (đấu bạn, đấu bot) đều cộng Like vì lá phải tự mở mới dùng được.

**Toàn kho (mô phỏng economy sau commit d6e895c):** hệ lớn (≥40 lá) đủ SR/UR ở trung vị ngày 6 (3–12); hệ nhỏ (23–39 lá) trung vị ngày 0, vì ngày đầu mở ~16 pack vào pool ~25 lá, lá trùng phá ra đủ Bụi chế nốt. Chấp nhận: hệ nhỏ không đủ 40 lá Main, vẫn phải ghép lá ngoài hệ. Nếu muốn chậm lại: chỉ mở pack hệ cho hệ ≥40 lá, hệ nhỏ chỉ có trong Gói Tổng Hợp hoặc pack ghép 2 hệ (chưa làm, chờ người dùng quyết).

Hằng số `EARN` trong `src/ui/gacha/gacha.ts` chỉ dùng cho các nút "giả lập" trong trang demo gacha; khi nối ví thì thưởng đi qua `src/economy/`.

### 4a. Bộ khởi đầu (người dùng duyệt 2026-12-01)

- Lần đầu vào cửa hàng, người chơi chọn 1 hệ trong danh sách (mọi hệ có pack). Chỉ chọn 1 lần, nhận cùng 1000 Like ban đầu. Hệ nhỏ (~23 lá) có thể không đủ 40 lá Main theo công thức N×3/R×2/SR×1; khi đó bộ khởi đầu ít hơn 40 lá, cần thêm lá trung lập (xem ý dưới).
- Nội dung (`starterDeck()` trong `src/ui/gacha/gacha.ts`): lá Main của hệ, lấy bậc thấp trước, N ×3, R ×2, SR ×1, tới khi đủ đúng 40 lá; cộng 1 bản mỗi lá Extra Deck N/R và **tối đa 2 lá Extra SR** (bậc thấp trước). **Không có UR**, để mở pack vẫn có ý nghĩa.
- Giới hạn 2 Extra SR thêm sau mô phỏng toàn kho của phiên economy: hệ nhỏ (23–39 lá) có nhiều SR ở Extra, tặng hết thì 26 hệ nhỏ đủ SR/UR ngay ngày 0.
- Bộ khởi đầu chơi được ngay, nhưng chưa tối ưu: người chơi mở pack hệ đó để có UR và thêm bản SR.
- Lá trung lập chưa được tính vào bộ khởi đầu. Nếu bộ của hệ nào thiếu lá nối (Tuner, nguyên liệu Link…), có thể thêm vài lá trung lập sau khi chạy thử với engine.

## 5. Chế tạo: Bụi Meme ✨

Một loại bụi cho mọi bậc. Master Duel dùng 4 loại CP riêng theo bậc; với game bạn bè thì một loại dễ hiểu hơn.

| Bậc | Phá được | Tạo tốn | Tỉ lệ phá/tạo |
|---|---|---|---|
| N | 5 | 20 | 1:4 |
| R | 20 | 60 | 1:3 |
| SR | 50 | 200 | 1:4 |
| UR | 200 | 800 | 1:4 |

- Bản có finish phá được nhiều hơn: Bóng ×1,5 · Hoàng Gia ×3 · Vàng Kim ×5 · Khung Meme ×8.
- Tối đa 3 bản mỗi lá (đúng luật bộ). Bản thứ 4 trở đi vẫn được giữ; nút "Phá bản dư" phá bản thường trước, giữ bản có finish.
- Lá tạo ra cũng tung finish như mở pack.

## 6. Finish

| Finish | Có ở | Tỉ lệ | Hình |
|---|---|---|---|
| Thường | mọi bậc | còn lại | lá phẳng |
| Bóng | mọi bậc | N 4% · R 5% · SR/UR 9% | vệt sáng chéo + đốm phản chiếu chạy theo góc nhìn |
| Hoàng Gia | SR, UR | SR 2% · UR 3% | holo cầu vồng lăng kính trên ảnh, khung bạc |
| Vàng Kim | SR, UR | SR 0,6% · UR 1% | khung dát vàng, ánh kim đổi hướng |
| Khung Meme | UR | 0,4% | viền cầu vồng quay, kim tuyến, holo nhẹ toàn lá |

Mọi finish vẽ bằng CSS (`src/ui/gacha/finish.css`). Nghiêng theo chuột/ngón tay, hoặc gyroscope trên điện thoại (iOS cần bấm cho phép). Khi đứng yên, lá có finish tự lấp lánh chậm (vệt sáng trôi qua lại, `@property` cho `--px/--py`), nên ở lưới bộ sưu tập vẫn nhận ra finish mà không cần rê chuột. Hoàng Gia có thêm kim tuyến; Vàng Kim có vệt ánh kim chạy qua cả ảnh. Khi máy bật giảm chuyển động thì tắt nghiêng và mọi hoạt ảnh.

## 7. Bộ sưu tập: lưu, xuất, nhập

- Key localStorage `meme-duel:gacha:v1`, dạng `{ v, likes, dust, cards: { id: { finish: số bản } }, pity, day, opened }`.
- **Xuất**: tải file `meme-duel-bo-suu-tap-YYYY-MM-DD.json`. **Nhập**: chọn file, kiểm tra dạng (`parseSave` từ chối số âm, finish lạ, sai phiên bản), hỏi xác nhận rồi thay bộ hiện tại.
- localStorage hỏng hoặc bị chặn (chế độ riêng tư) thì vẫn chơi được trong phiên, chỉ không lưu.
- Lá được nhận dạng bằng `id` = slug tên lá. **Rủi ro:** đổi tên lá sau này sẽ làm mất lá đó trong bộ sưu tập cũ. Khi engine có `CardDef.id` cố định thì đổi sang id đó.

## 8. Hoạt ảnh mở pack (đã làm trong prototype)

1. **Hào quang gói**: vàng = có SR, cầu vồng = có UR. 35% gói có SR/UR sẽ "nâng cấp" muộn ~1 giây (chớp sáng, gói nảy). Gói lơ lửng nhẹ trong lúc chờ xé; bìa gói là ảnh meme có vệt foil chạy qua.
2. **Xé**: vuốt ngang ≥55% bề rộng gói (vệt sáng chạy theo ngón tay), hoặc bấm vào gói. Mép trên bay đi, chớp sáng, **kim tuyến bắn ra** (màu theo bậc cao nhất trong gói: trắng / vàng / cầu vồng), gói tụt xuống.
3. **Chia lá**: 8 lá bay từ tâm ra lưới (4×2 trên máy tính, 3 cột trên điện thoại), úp. **Lưng lá báo bậc**: thường xanh đêm, SR vàng, UR xanh tím có vệt sáng.
4. **Lật**: bấm từng lá hoặc "Lật tất cả". Lưng SR phát sáng nhịp; lá chưa lật nhấc lên khi rê chuột. SR lộ mặt bắn kim tuyến vàng. UR rung 0,65 giây, chớp trắng, tia sáng xoay, lật chậm, rồi **phóng to ra giữa màn** trên nền tia sáng tím, kèm tên lá, finish, nhãn MỚI; chạm để cất (tự cất sau 4,5 giây). Lá có finish xoay thêm 1 vòng khi lộ mặt. "Lật tất cả" vẫn diễn đủ UR. Khi máy bật giảm chuyển động: không rung, không hạt, nhưng vẫn hiện màn UR (tĩnh).
5. **Tổng kết**: nhãn MỚI, số lá mới, số lá có finish; "Mở tiếp" hoặc "Xong". Nút "Bỏ qua" có ở mọi bước.

## 9. Chưa làm / để sau

- Âm thanh (chưa có hệ âm thanh chung).
- Nối với engine: Like từ trận thật, nhiệm vụ, xây bộ chỉ từ lá đã sở hữu (mục 0).
- Ảnh lá: đang dùng ảnh ứng viên đã chọn trong `public/cards/_candidates/index.json` (~1280 lá có ảnh). Khi có ảnh chính thức `public/cards/<id>.webp` thì đổi nguồn trong `src/ui/gacha/images.ts`.
- Bộ sưu tập 1341 lá vẽ theo trang 120 lá ("Xem thêm"); nếu chậm trên máy yếu thì đổi sang lưới ảo.
- Secret Pack, sự kiện, bảng xếp hạng sưu tầm.
- Không thêm thư viện nào; mọi thứ là CSS + TypeScript sẵn có.

## Phụ lục: độ hiếm từng lá

Sinh bởi `node design/gacha/gen-rarity.mjs --table` ngày 2026-12-01, toàn kho sau khi đóng băng. Đừng sửa tay: sửa tiêu chí trong `catalog.ts` rồi chạy lại.

### v1

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| AH-01 | Ai hỏi? | effect L4 | ai-hoi | **SR** | meme rất nổi |
| AH-02 | Seen không rep | effect L3 | ai-hoi | **R** | vô hiệu |
| AH-03 | Bộ trưởng trả lời? | effect L6 | ai-hoi | **SR** | 5–6 sao, vô hiệu |
| AH-04 | Hỏi chấm | effect L2 | ai-hoi | **N** | lá phổ thông |
| AH-05 | Ủa alo? | effect L4 | ai-hoi | **N** | lá phổ thông |
| AH-06 | Khum quan tâm | effect L4 | ai-hoi | **N** | lá phổ thông |
| AH-07 | Đang soạn tin… | effect L1 | ai-hoi | **N** | lá phổ thông |
| AH-08 | Cạn lời | effect L4 | ai-hoi | **N** | lá phổ thông |
| AH-09 | Thuê bao quý khách… | effect L5 | ai-hoi | **R** | 5–6 sao |
| AH-10 | Hỏi gì nói nấy | normal L4 | ai-hoi | **N** | quái thường |
| AH-11 | Bơ đẹp | Bẫy counter | ai-hoi | **SR** | Bẫy Phản, vô hiệu |
| AH-12 | Ý kiến hay đấy nhưng… | Bẫy counter | ai-hoi | **SR** | Bẫy Phản, vô hiệu |
| AH-13 | Ai mượn? | Bẫy normal | ai-hoi | **R** | vô hiệu |
| AH-14 | Tắt thông báo | Bẫy continuous | ai-hoi | **R** | lá nền dài hạn / tốc độ nhanh |
| AH-15 | Block | Phép quickplay | ai-hoi | **SR** | lá nền dài hạn / tốc độ nhanh, vô hiệu |
| AH-16 | Hóng biến | Phép normal | ai-hoi | **R** | tìm bài / lợi bài |
| AH-17 | Chế độ không làm phiền | Phép continuous | ai-hoi | **R** | lá nền dài hạn / tốc độ nhanh |
| AH-18 | Phòng chat bị khoá | Phép field | ai-hoi | **SR** | Phép Sân của hệ |
| AH-19 | Hỏi lắm thế | Bẫy continuous | ai-hoi | **SR** | lá nền dài hạn / tốc độ nhanh, tìm bài / lợi bài |
| AH-20 | Im lặng là vàng | Phép normal | ai-hoi | **N** | lá phổ thông |
| AH-E1 | Seen 9 giờ trước | link-1 | ai-hoi | **SR** | Extra Deck, tìm bài / lợi bài |
| AH-E2 | Rep tin nhắn | link-2 | ai-hoi | **SR** | Extra Deck |
| AH-E3 | Ai Hỏi – Bộ Trưởng | link-2 | ai-hoi | **UR** | Extra Deck, meme rất nổi |
| AH-E4 | Không Ai Hỏi | link-3 | ai-hoi | **UR** | Extra Deck, meme rất nổi |
| AH-E5 | Hội Đồng Không Ai Hỏi | link-4 | ai-hoi | **UR** | boss Extra Deck, meme rất nổi |
| LK-01 | Quay xe | effect L4 | lat-keo | **SR** | Pendulum, meme rất nổi |
| LK-02 | Uno Reverse | effect L5 | lat-keo | **UR** | 5–6 sao, Pendulum, meme rất nổi |
| LK-03 | Plot twist | effect L7 | lat-keo | **SR** | quái lớn ≥7 sao, Pendulum |
| LK-04 | Hú hồn chim én | effect L3 | lat-keo | **R** | Pendulum |
| LK-05 | Tới công chuyện | effect L6 | lat-keo | **SR** | 5–6 sao, Pendulum |
| LK-06 | Tôi biết nhưng không thể chứng minh | effect L4 | lat-keo | **R** | Pendulum |
| LK-07 | Gậy ông đập lưng ông | effect L5 | lat-keo | **SR** | 5–6 sao, Pendulum |
| LK-08 | Chọn sai nền văn minh | effect L1 | lat-keo | **SR** | Pendulum, điểm cân bằng "mạnh" |
| LK-09 | Tưởng thế nào | effect L4 | lat-keo | **R** | tìm bài / lợi bài |
| LK-10 | Ăn hành | effect L2 | lat-keo | **N** | lá phổ thông |
| LK-11 | Đổi trắng thay đen | Bẫy normal | lat-keo | **N** | lá phổ thông |
| LK-12 | Gáy sớm | Bẫy counter | lat-keo | **SR** | Bẫy Phản, vô hiệu |
| LK-13 | Lươn lẹo | Bẫy normal | lat-keo | **N** | lá phổ thông |
| LK-14 | Tưởng ngon | Bẫy normal | lat-keo | **N** | lá phổ thông |
| LK-15 | Plot armor | Phép quickplay | lat-keo | **R** | lá nền dài hạn / tốc độ nhanh |
| LK-16 | Quay đầu là bờ | Phép normal | lat-keo | **N** | lá phổ thông |
| LK-17 | Ván này tui gánh | Phép continuous | lat-keo | **R** | lá nền dài hạn / tốc độ nhanh |
| LK-18 | Sân khấu lật kèo | Phép field | lat-keo | **SR** | Phép Sân của hệ |
| LK-19 | Còn thở là còn gỡ | Phép normal | lat-keo | **R** | tìm bài / lợi bài |
| LK-20 | Đừng tưởng bở | Bẫy normal | lat-keo | **R** | điểm cân bằng "mạnh" |
| LK-E1 | Cú lừa | link-2 | lat-keo | **SR** | Extra Deck |
| LK-E2 | Quay xe 180° | synchro L8 | lat-keo | **UR** | boss Extra Deck, meme rất nổi |
| LK-E3 | Bị lừa rồi | xyz R5 | lat-keo | **SR** | Extra Deck |
| LK-E4 | Lật Kèo Vương | fusion L8 | lat-keo | **UR** | boss Extra Deck |
| LK-E5 | Thánh lật kèo | link-3 | lat-keo | **SR** | Extra Deck |
| CK-01 | Thì? | effect L4 | ca-khia | **SR** | meme rất nổi |
| CK-02 | Còn cái nịt | effect L4 | ca-khia | **N** | lá phổ thông |
| CK-03 | Ối dồi ôi | effect L3 | ca-khia | **N** | lá phổ thông |
| CK-04 | Gét gô | effect L4 | ca-khia | **N** | lá phổ thông |
| CK-05 | Báo thủ | effect L2 | ca-khia | **N** | lá phổ thông |
| CK-06 | Ủa em? | effect L4 | ca-khia | **N** | lá phổ thông |
| CK-07 | Gà | effect L1 | ca-khia | **N** | lá phổ thông |
| CK-08 | Hóng drama | effect L4 | ca-khia | **N** | lá phổ thông |
| CK-09 | Thân chưa mà giỡn | effect L5 | ca-khia | **R** | 5–6 sao |
| CK-10 | Bóc phốt | effect L3 | ca-khia | **N** | lá phổ thông |
| CK-11 | Cà khịa | Phép normal | ca-khia | **N** | lá phổ thông |
| CK-12 | Khẩu nghiệp | Phép normal | ca-khia | **N** | lá phổ thông |
| CK-13 | Ét ô ét | Bẫy normal | ca-khia | **R** | vô hiệu |
| CK-14 | Livestream flex | Phép continuous | ca-khia | **R** | lá nền dài hạn / tốc độ nhanh |
| CK-15 | Đỉnh nóc kịch trần bay phấp phới | Phép quickplay | ca-khia | **R** | lá nền dài hạn / tốc độ nhanh |
| CK-16 | Làm gì khó coi vậy trời | Bẫy normal | ca-khia | **N** | lá phổ thông |
| CK-17 | Group anti-fan | Phép field | ca-khia | **SR** | Phép Sân của hệ |
| CK-18 | Mãi đỉnh | Phép normal | ca-khia | **R** | tìm bài / lợi bài |
| CK-19 | Cà khịa đến cùng | Bẫy continuous | ca-khia | **R** | lá nền dài hạn / tốc độ nhanh |
| CK-20 | Nói ít hiểu nhiều | Phép quickplay | ca-khia | **R** | lá nền dài hạn / tốc độ nhanh |
| CK-E1 | Thì? Max cấp | fusion L7 | ca-khia | **UR** | Extra Deck, meme rất nổi |
| CK-E2 | Còn cái nịt Tối Thượng | fusion L8 | ca-khia | **UR** | boss Extra Deck |
| CK-E3 | Báo thủ vô đối | fusion L6 | ca-khia | **SR** | Extra Deck |
| CK-E4 | Trùm khẩu nghiệp | fusion L9 | ca-khia | **UR** | boss Extra Deck |
| CK-E5 | Anti-fan cứng | fusion L5 | ca-khia | **SR** | Extra Deck |
| TG-01 | Toang rồi | effect L2 | toang | **SR** | meme rất nổi |
| TG-02 | Tôi ổn :) | effect L4 | toang | **N** | lá phổ thông |
| TG-03 | Chằm Zn | effect L3 | toang | **N** | lá phổ thông |
| TG-04 | Deadline | effect L5 | toang | **R** | 5–6 sao |
| TG-05 | Thứ Hai | effect L4 | toang | **N** | lá phổ thông |
| TG-06 | Cuối tháng hết tiền | effect L1 | toang | **N** | lá phổ thông |
| TG-07 | Chết chùm | effect L4 | toang | **N** | lá phổ thông |
| TG-08 | Cứu | effect L2 | toang | **R** | điểm cân bằng "mạnh" |
| TG-09 | Vô tri | normal L4 | toang | **N** | quái thường |
| TG-10 | Ra đê mà ở | effect L3 | toang | **N** | lá phổ thông |
| TG-11 | Cột sống của team | ritual L8 | toang | **SR** | quái Nghi lễ chủ lực |
| TG-12 | Hồi sinh sau deadline | ritual L6 | toang | **SR** | quái Nghi lễ chủ lực |
| TG-13 | Lễ cúng deadline | Phép ritual | toang | **R** | lá nền dài hạn / tốc độ nhanh |
| TG-14 | Thôi xong | Phép normal | toang | **N** | lá phổ thông |
| TG-15 | Quá là mệt mỏi | Phép continuous | toang | **R** | lá nền dài hạn / tốc độ nhanh |
| TG-16 | Lương về | Phép quickplay | toang | **R** | lá nền dài hạn / tốc độ nhanh |
| TG-17 | Phòng trọ 8 mét vuông | Phép field | toang | **SR** | Phép Sân của hệ |
| TG-18 | Hồi sinh | Bẫy normal | toang | **N** | lá phổ thông |
| TG-19 | Mất ngủ | Bẫy continuous | toang | **R** | lá nền dài hạn / tốc độ nhanh |
| TG-20 | Nghỉ việc | Phép normal | toang | **R** | tìm bài / lợi bài |
| TG-E1 | Toang Toàn Tập | synchro L8 | toang | **UR** | boss Extra Deck |
| TG-E2 | Chằm Zn Cuối Tuần | synchro L6 | toang | **SR** | Extra Deck |
| TG-E3 | Ổn mà :) | synchro L4 | toang | **SR** | Extra Deck |
| TG-E4 | Đi làm như đi đày | synchro L5 | toang | **SR** | Extra Deck |
| TG-E5 | Deadline Vô Tận | synchro L10 | toang | **UR** | boss Extra Deck |
| AE-01 | Anh em ơi | effect L4 | hoi-ae | **N** | lá phổ thông |
| AE-02 | Gọi hội | effect L3 | hoi-ae | **N** | lá phổ thông |
| AE-03 | Ae mình cứ thế thôi hẹ hẹ | effect L4 | hoi-ae | **N** | lá phổ thông |
| AE-04 | Đại đại đi | effect L4 | hoi-ae | **N** | lá phổ thông |
| AE-05 | Tẻn tẻn | effect L3 | hoi-ae | **R** | tìm bài / lợi bài |
| AE-06 | Hội chị em bạn dì | effect L4 | hoi-ae | **N** | lá phổ thông |
| AE-07 | Chill guy | effect L4 | hoi-ae | **SR** | meme rất nổi |
| AE-08 | City boy | effect L3 | hoi-ae | **N** | lá phổ thông |
| AE-09 | Quẩy lên | effect L4 | hoi-ae | **N** | lá phổ thông |
| AE-10 | Thằng bạn thân | effect L3 | hoi-ae | **N** | lá phổ thông |
| AE-11 | Tập hợp anh em | Phép normal | hoi-ae | **R** | điểm cân bằng "mạnh" |
| AE-12 | Kèo nhậu | Phép normal | hoi-ae | **R** | tìm bài / lợi bài |
| AE-13 | Quán nhậu vỉa hè | Phép field | hoi-ae | **SR** | Phép Sân của hệ |
| AE-14 | Anh em chí cốt | Phép quickplay | hoi-ae | **R** | lá nền dài hạn / tốc độ nhanh |
| AE-15 | Đánh hội đồng | Bẫy normal | hoi-ae | **R** | vô hiệu |
| AE-16 | Ae đâu hết rồi | Bẫy normal | hoi-ae | **N** | lá phổ thông |
| AE-17 | Group Zalo 100 người | Phép continuous | hoi-ae | **SR** | lá nền dài hạn / tốc độ nhanh, điểm cân bằng "mạnh" |
| AE-18 | Đi đâu cũng có nhau | Phép normal | hoi-ae | **N** | lá phổ thông |
| AE-19 | Tới luôn bác tài | Phép quickplay | hoi-ae | **R** | lá nền dài hạn / tốc độ nhanh |
| AE-20 | Anh em bốn bể | Bẫy continuous | hoi-ae | **R** | lá nền dài hạn / tốc độ nhanh |
| AE-E1 | Đông như kiến | xyz R4 | hoi-ae | **SR** | Extra Deck |
| AE-E2 | Hội Anh Em Cột Chèo | xyz R3 | hoi-ae | **SR** | Extra Deck |
| AE-E3 | Đại ca khu phố | xyz R4 | hoi-ae | **UR** | boss Extra Deck |
| AE-E4 | Ae mình cứ thế thôi | xyz R4 | hoi-ae | **SR** | Extra Deck |
| AE-E5 | Tiệc tất niên | xyz R3 | hoi-ae | **SR** | Extra Deck |
| TL-01 | Tôi hỏi | effect L4 | lat-keo, ai-hoi | **R** | vô hiệu |
| TL-02 | Mặt cười :) | effect L1 | — | **UR** | tìm bài / lợi bài, điểm cân bằng "mạnh", meme rất nổi |
| TL-03 | Gọi đồng bọn | Phép normal | — | **R** | tìm bài / lợi bài |
| TL-04 | Tuyệt đối điện ảnh | Phép normal | — | **SR** | tìm bài / lợi bài, meme rất nổi |
| TL-05 | Sao kê | Phép normal | — | **N** | lá phổ thông |
| TL-06 | 6-7 | effect L7 | — | **UR** | quái lớn ≥7 sao, Pendulum, meme rất nổi |
| TL-07 | Liêm | effect L4 | — | **N** | lá phổ thông |
| TL-08 | Dính chiêu 2 Điêu Thuyền | Bẫy normal | — | **R** | vô hiệu |
| TL-09 | Đen thôi đỏ quên đi | Phép normal | — | **R** | tìm bài / lợi bài |
| TL-10 | Phiên chợ đông | Phép continuous | — | **R** | lá nền dài hạn / tốc độ nhanh |
| TL-11 | Trà xanh | effect L3 | — | **N** | lá phổ thông |
| TL-E1 | Thì? :) | fusion L8 | ca-khia | **UR** | boss Extra Deck, meme rất nổi |
| TL-E2 | Bạn bè xã giao | link-2 | — | **SR** | Extra Deck |
| TL-E3 | Tổng tài | xyz R4 | — | **SR** | Extra Deck |
| TL-E4 | Hội người ổn | synchro L6 | — | **SR** | Extra Deck |
| Q1 | Skill issue | Bẫy counter | ai-hoi | **UR** | Bẫy Phản, vô hiệu, meme rất nổi |
| Q2 | Ratio | effect L4 | ai-hoi | **N** | lá phổ thông |
| Q3 | Ight imma head out | Phép quickplay | ai-hoi | **SR** | lá nền dài hạn / tốc độ nhanh, điểm cân bằng "mạnh" |
| Q4 | To be continued | Bẫy normal | lat-keo | **R** | vô hiệu |
| Q5 | Mission failed | effect L4 | lat-keo | **SR** | Pendulum, tìm bài / lợi bài |
| Q6 | Rickroll | Bẫy normal | lat-keo | **SR** | tìm bài / lợi bài, meme rất nổi |
| Q7 | Emotional damage | Phép normal | ca-khia | **N** | lá phổ thông |
| Q8 | Bruh | effect L3 | ca-khia | **N** | lá phổ thông |
| Q9 | Trollface | effect L4 | ca-khia | **N** | lá phổ thông |
| Q10 | It's over 9000 | Phép quickplay | ca-khia | **UR** | lá nền dài hạn / tốc độ nhanh, điểm cân bằng "mạnh", meme rất nổi |
| Q11 | Task failed successfully | effect L4 | toang | **N** | lá phổ thông |
| Q12 | Coffin dance | Bẫy normal | toang | **N** | lá phổ thông |
| Q13 | Press F | Phép quickplay | toang | **SR** | lá nền dài hạn / tốc độ nhanh, vô hiệu |
| Q14 | Doomer | effect L2 | toang | **N** | lá phổ thông |
| Q15 | Swole Doge | effect L4 | hoi-ae | **SR** | meme rất nổi |
| Q16 | Cheems | effect L3 | hoi-ae | **SR** | tìm bài / lợi bài, meme rất nổi |
| Q17 | Sigma | effect L4 | hoi-ae | **N** | lá phổ thông |
| Q18 | Stonks | Phép continuous | hoi-ae | **SR** | lá nền dài hạn / tốc độ nhanh, meme rất nổi |
| Q19 | Not stonks | Bẫy continuous | — | **SR** | lá nền dài hạn / tốc độ nhanh, meme rất nổi |
| Q20 | Gigachad | xyz R4 | — | **UR** | Extra Deck, meme rất nổi |
| X1 | Vũ Công Người Brazil | effect L3 | phong-an | **UR** | đầu Bị Phong Ấn, điều kiện thắng đặc biệt |
| X2 | Tay Phải của Vũ Công Người Brazil | normal L1 | phong-an | **SR** | mảnh Bị Phong Ấn: hiếm vừa để gom đủ bộ là một hành trình |
| X3 | Tay Trái của Vũ Công Người Brazil | normal L1 | phong-an | **SR** | mảnh Bị Phong Ấn |
| X4 | Chân Phải của Vũ Công Người Brazil | normal L1 | phong-an | **SR** | mảnh Bị Phong Ấn |
| X5 | Chân Trái của Vũ Công Người Brazil | normal L1 | phong-an | **SR** | mảnh Bị Phong Ấn |
| X6 | Phần Giữa của Vũ Công Người Brazil | normal L1 | phong-an | **N** | quái thường |

### exp-01

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| BR-01 | Tralalero Tralala | effect L4 | brainrot | **SR** | tìm bài / lợi bài, meme rất nổi |
| BR-02 | Bombardiro Crocodilo | effect L7 | brainrot | **UR** | quái lớn ≥7 sao, meme rất nổi |
| BR-03 | Tung Tung Tung Sahur | effect L4 | brainrot | **SR** | meme rất nổi |
| BR-04 | Ballerina Cappuccina | effect L3 | brainrot | **R** | vô hiệu |
| BR-05 | Cappuccino Assassino | effect L4 | brainrot | **N** | lá phổ thông |
| BR-06 | Chimpanzini Bananini | effect L4 | brainrot | **N** | lá phổ thông |
| BR-07 | Lirilì Larilà | effect L5 | brainrot | **R** | 5–6 sao |
| BR-08 | Brr Brr Patapim | effect L3 | brainrot | **N** | lá phổ thông |
| BR-09 | Boneca Ambalabu | effect L2 | brainrot | **N** | lá phổ thông |
| BR-10 | Frigo Camelo | effect L4 | brainrot | **N** | lá phổ thông |
| BR-11 | Trippi Troppi | effect L3 | meo | **SR** | tìm bài / lợi bài, điểm cân bằng "mạnh" |
| BR-12 | Bánh Mì Tên Lửa | effect L4 | brainrot | **N** | lá phổ thông |
| BR-13 | Cá Rô Cầm Dép Lào | effect L1 | brainrot | **N** | lá phổ thông |
| BR-14 | Lò Đúc Brainrot AI | Phép field | brainrot | **SR** | Phép Sân của hệ, tìm bài / lợi bài |
| BR-15 | Bảy Câu Prompt | Phép normal | brainrot | **N** | lá phổ thông |
| BR-16 | Đọc Tên Ba Lần | Phép normal | brainrot | **R** | điểm cân bằng "mạnh" |
| BR-17 | Tay Chụm Kiểu Ý | Bẫy normal | brainrot | **R** | vô hiệu |
| BR-18 | Thuật Toán Đề Xuất | Phép continuous | brainrot | **R** | lá nền dài hạn / tốc độ nhanh |
| BR-19 | Brainrot Lây Lan | Bẫy continuous | brainrot | **R** | lá nền dài hạn / tốc độ nhanh |
| BR-20 | Gen Alpha Gào Thét | Bẫy counter | brainrot | **SR** | Bẫy Phản, vô hiệu |
| BR-E1 | Cá Mập Sấu Bom Giày | fusion L6 | brainrot | **SR** | Extra Deck |
| BR-E2 | Khúc Gỗ Múa Ba Lê | fusion L5 | brainrot | **SR** | Extra Deck |
| BR-E3 | Brainrot Hợp Thể | fusion L8 | brainrot | **UR** | boss Extra Deck |
| BR-E4 | Hội Đồng Brainrot | fusion L10 | brainrot | **UR** | boss Extra Deck, tìm bài / lợi bài |
| BR-E5 | Khỉ Chuối Siêu Cấp | fusion L7 | brainrot | **SR** | Extra Deck, tìm bài / lợi bài |
| MM-01 | Mèo "Hả?" | effect L2 | meo | **SR** | meme rất nổi |
| MM-02 | Mèo Xoay Ú Ì Á | effect L1 | meo | **SR** | meme rất nổi |
| MM-03 | Mèo Xoay Vòng Vòng | effect L4 | meo | **N** | lá phổ thông |
| MM-04 | Mèo Bị Quát | effect L4 | ca-khia | **N** | lá phổ thông |
| MM-05 | Mèo Lịch Sự | effect L3 | meo | **R** | tìm bài / lợi bài |
| MM-06 | Mèo Chuối Khóc | effect L2 | meo | **SR** | meme rất nổi |
| MM-07 | Mèo Trọc Bingus | effect L4 | meo | **SR** | meme rất nổi |
| MM-08 | Mèo Đẩy Ly Khỏi Bàn | effect L4 | meo | **N** | lá phổ thông |
| MM-09 | Mèo Chất Lỏng | effect L3 | meo | **N** | lá phổ thông |
| MM-10 | Mèo Ngồi Lên Laptop | effect L2 | meo | **R** | vô hiệu |
| MM-11 | Mèo Lắc Đầu Theo Nhạc | effect L4 | meo | **R** | điểm cân bằng "mạnh" |
| MM-12 | Hoàng Thượng Ngủ Trưa | effect L5 | meo | **R** | 5–6 sao |
| MM-13 | Gọi Mãi Không Thèm Quay Lại | effect L3 | ai-hoi | **R** | vô hiệu |
| MM-14 | Pate Thưởng | Phép continuous | meo | **R** | lá nền dài hạn / tốc độ nhanh |
| MM-15 | Hộp Các-tông | Phép quickplay | meo | **R** | lá nền dài hạn / tốc độ nhanh |
| MM-16 | Cơn Điên 3 Giờ Sáng | Phép normal | meo | **R** | điểm cân bằng "mạnh" |
| MM-17 | Bạc Hà Mèo | Phép equip | meo | **R** | tìm bài / lợi bài |
| MM-18 | Gọi Sen | Phép normal | meo | **N** | lá phổ thông |
| MM-19 | Mèo Nhìn Chằm Chằm | Bẫy normal | meo | **N** | lá phổ thông |
| MM-20 | Sen Hầu Hạ | Bẫy continuous | meo | **R** | lá nền dài hạn / tốc độ nhanh |
| MM-E1 | Hoàng Thượng | synchro L6 | meo | **UR** | boss mang tên hệ Mèo Meme ("Hoàng Thượng"), Extra Deck, điểm cân bằng "mạnh" |
| MM-E2 | Mèo Chín Mạng | synchro L8 | meo | **UR** | boss Extra Deck |
| MM-E3 | Mèo Xoay Vô Cực | synchro L5 | meo | **UR** | Extra Deck, meme rất nổi |
| MM-E4 | Mèo To Đùng | synchro L7 | meo | **SR** | Extra Deck |
| MM-E5 | Mèo Đen Về Nhà | synchro L4 | meo | **SR** | Extra Deck |
| SV-01 | Tân Sinh Viên | effect L2 | sinh-vien | **R** | tìm bài / lợi bài |
| SV-02 | Sinh Viên Cày Đêm | effect L4 | sinh-vien | **N** | lá phổ thông |
| SV-03 | Học Đến Khi Tan Đá | effect L3 | sinh-vien | **N** | lá phổ thông |
| SV-04 | Đi Học Hộ | effect L1 | sinh-vien | **N** | lá phổ thông |
| SV-05 | Trúng Tủ | effect L4 | sinh-vien | **N** | lá phổ thông |
| SV-06 | Học Lệch Tủ | effect L3 | sinh-vien | **R** | tìm bài / lợi bài |
| SV-07 | Bạn Cùng Phòng Cũng Chín Rồi | effect L4 | toang | **N** | lá phổ thông |
| SV-08 | Học Nhóm Toàn Buôn Chuyện | effect L3 | hoi-ae | **N** | lá phổ thông |
| SV-09 | Thi Online Treo Thời Khoá Biểu | effect L2 | sinh-vien | **SR** | điểm cân bằng "mạnh", meme rất nổi |
| SV-10 | Giảng Đường | Phép field | sinh-vien | **SR** | Phép Sân của hệ |
| SV-11 | Bảo Vệ Đồ Án | Phép ritual | sinh-vien | **R** | lá nền dài hạn / tốc độ nhanh |
| SV-12 | Nộp Bài Lúc 23:59 | Phép quickplay | sinh-vien | **SR** | lá nền dài hạn / tốc độ nhanh, điểm cân bằng "mạnh" |
| SV-13 | Học Lại | Phép normal | sinh-vien | **N** | lá phổ thông |
| SV-14 | 24 Giờ Trước Khi Thi | Phép normal | sinh-vien | **SR** | meme rất nổi |
| SV-15 | Phao Thi | Phép equip | sinh-vien | **SR** | meme rất nổi |
| SV-16 | Cô Ơi Em Ốm | Bẫy normal | sinh-vien | **R** | vô hiệu |
| SV-17 | Qua Môn | Bẫy normal | sinh-vien | **SR** | vô hiệu, điểm cân bằng "mạnh" |
| SV-18 | Tạch Môn | Bẫy normal | sinh-vien | **N** | lá phổ thông |
| SV-19 | Mã Đề Thách Đố | Bẫy continuous | sinh-vien | **SR** | lá nền dài hạn / tốc độ nhanh, tìm bài / lợi bài |
| SV-20 | Kiểm Tra 15 Phút Đột Xuất | Bẫy normal | sinh-vien | **N** | lá phổ thông |
| SV-R1 | Thủ Khoa | ritual L8 | sinh-vien | **SR** | quái Nghi lễ chủ lực |
| SV-R2 | Đồ Án 10 Điểm | ritual L6 | sinh-vien | **SR** | quái Nghi lễ chủ lực |
| SV-R3 | Thạc Sĩ Chạy Bài Báo | ritual L7 | sinh-vien | **UR** | quái Nghi lễ chủ lực, vô hiệu |
| SV-R4 | Sinh Viên Năm Cuối | ritual L4 | sinh-vien | **UR** | quái Nghi lễ chủ lực, tìm bài / lợi bài |
| SV-E1 | Hội Đồng Chấm Thi | link-3 | sinh-vien | **UR** | Extra Deck, meme rất nổi |
| TT-01 | Quản Gia "Lâu Rồi Thiếu Gia Không Cười" | effect L3 | tong-tai | **N** | lá phổ thông |
| TT-02 | Thư Ký Riêng | effect L4 | tong-tai | **N** | lá phổ thông |
| TT-03 | Tài Xế Riêng | effect L2 | tong-tai | **N** | lá phổ thông |
| TT-04 | Vệ Sĩ Áo Đen | effect L4 | tong-tai | **N** | lá phổ thông |
| TT-05 | "Nữ Nhân, Cô Đã Thu Hút Sự Chú Ý Của Tôi" | effect L6 | tong-tai | **SR** | 5–6 sao, meme rất nổi |
| TT-06 | "Trời Lạnh Rồi, Cho Nhà Họ Vương Phá Sản Đi" | effect L8 | tong-tai | **UR** | quái lớn ≥7 sao, meme rất nổi |
| TT-07 | Tổng Tài Giấu Thân Phận | effect L5 | tong-tai | **SR** | 5–6 sao, tìm bài / lợi bài |
| TT-08 | Mẹ Chồng "Cầm Năm Tỷ Rời Xa Con Trai Tôi" | effect L5 | tong-tai | **SR** | 5–6 sao, meme rất nổi |
| TT-09 | Bạch Nguyệt Quang | effect L4 | tong-tai | **N** | lá phổ thông |
| TT-10 | Nữ Chính Trùng Sinh | effect L4 | lat-keo | **N** | lá phổ thông |
| TT-11 | Cô Dâu Thế Thân | effect L3 | tong-tai | **R** | vô hiệu |
| TT-12 | Hợp Đồng Hôn Nhân Một Năm | Phép equip | tong-tai | **N** | lá phổ thông |
| TT-13 | Thẻ Đen Không Hạn Mức | Phép continuous | tong-tai | **R** | lá nền dài hạn / tốc độ nhanh |
| TT-14 | Tập Đoàn Đa Quốc Gia | Phép field | tong-tai | **SR** | Phép Sân của hệ, tìm bài / lợi bài |
| TT-15 | Ký Séc | Phép quickplay | tong-tai | **R** | lá nền dài hạn / tốc độ nhanh |
| TT-16 | Thu Mua Công Ty | Phép normal | tong-tai | **R** | điểm cân bằng "mạnh" |
| TT-17 | Đừng Khinh Thiếu Niên Nghèo | Bẫy normal | tong-tai | **N** | lá phổ thông |
| TT-18 | Cái Tát Giữa Tiệc Đính Hôn | Bẫy normal | tong-tai | **N** | lá phổ thông |
| TT-19 | Phong Sát | Bẫy normal | tong-tai | **N** | lá phổ thông |
| TT-20 | Hôn Ước Từ Nhỏ | Phép normal | tong-tai | **R** | tìm bài / lợi bài |
| TT-E1 | Hội Đồng Quản Trị | link-3 | tong-tai | **SR** | Extra Deck |
| TT-E2 | Bá Đạo Tổng Tài | xyz R6 | tong-tai | **SR** | Extra Deck |
| TT-E3 | Cặp Đôi Ngôn Tình | fusion L8 | tong-tai | **UR** | boss Extra Deck |
| TT-E4 | Trợ Lý Đặc Biệt | link-2 | tong-tai | **SR** | Extra Deck, tìm bài / lợi bài |
| TT-E5 | Truy Thê Hoả Táng Tràng | synchro L9 | tong-tai | **UR** | boss Extra Deck |
| N1 | Thả Haha | Bẫy counter | ai-hoi | **SR** | Bẫy Phản, vô hiệu |
| N2 | Tin Nhắn Đã Thu Hồi | Phép quickplay | ai-hoi | **R** | lá nền dài hạn / tốc độ nhanh |
| N3 | Tắt Bình Luận | Phép continuous | ai-hoi | **R** | lá nền dài hạn / tốc độ nhanh |
| N4 | Hỏi Câu Nào Khó Câu Đó | effect L4 | ai-hoi | **R** | vô hiệu |
| N5 | Thắng Đời | effect L4 | lat-keo | **R** | Pendulum |
| N6 | Thua Đời | effect L3 | lat-keo | **R** | Pendulum |
| N7 | Aura Farming | effect L4 | lat-keo | **R** | Pendulum |
| N8 | Bốc Trúng Sít Rịt | Phép normal | lat-keo | **N** | lá phổ thông |
| N9 | Plus Ultra | Phép quickplay | lat-keo | **R** | lá nền dài hạn / tốc độ nhanh |
| N10 | Cơm Nước Gì Chưa Người Đẹp? | effect L3 | ca-khia | **N** | lá phổ thông |
| N11 | Fen Ơi | effect L2 | ca-khia | **R** | tìm bài / lợi bài |
| N12 | Clanker | Bẫy normal | ca-khia | **N** | lá phổ thông |
| N13 | Ngươi Đã Chết Rồi | Phép normal | ca-khia | **N** | lá phổ thông |
| N14 | Nani?! | Bẫy normal | ca-khia | **N** | lá phổ thông |
| N15 | Xỉu Ngang | effect L3 | toang | **N** | lá phổ thông |
| N16 | Cảnh Báo Học Vụ | effect L2 | toang, sinh-vien | **R** | tìm bài / lợi bài |
| N17 | NPC | effect L1 | toang | **N** | lá phổ thông |
| N18 | Bay Màu | Phép normal | toang | **N** | lá phổ thông |
| N19 | 100 Người Đấu 1 Khỉ Đột | Phép normal | hoi-ae | **N** | lá phổ thông |
| N20 | Một Con Khỉ Đột | effect L8 | hoi-ae | **SR** | quái lớn ≥7 sao |
| N21 | Đi Bão | Phép normal | hoi-ae | **R** | điểm cân bằng "mạnh" |
| N22 | Bàn Nhậu Thiếu Một Người | effect L3 | hoi-ae | **N** | lá phổ thông |
| LC1 | Mèo Brainrot Lai | fusion L6 | brainrot, meo | **SR** | Extra Deck |
| LC2 | Mèo Của Tổng Tài | effect L5 | meo, tong-tai | **R** | 5–6 sao |
| LC3 | Thực Tập Sinh Tập Đoàn | effect L3 | sinh-vien, tong-tai | **N** | lá phổ thông |
| LC4 | Brainrot Bàn Phím | effect L4 | ca-khia, brainrot | **N** | lá phổ thông |
| LC5 | Sinh Viên Nuôi Mèo | effect L2 | meo, sinh-vien | **R** | điểm cân bằng "mạnh" |

### exp-02

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| PN1 | OK. | Phép quickplay | ai-hoi | **SR** | lá nền dài hạn / tốc độ nhanh, vô hiệu |
| PN2 | Đỡ Đòn Đẩy Hướng | Bẫy counter | lat-keo | **R** | Bẫy Phản |
| PN3 | Tam Giác Biết Tuốt | Phép normal | — | **N** | lá phổ thông |
| PN4 | Keo Dán Mắt | Phép quickplay | — | **R** | lá nền dài hạn / tốc độ nhanh |
| PN5 | Điện Thoại Cục Gạch Bất Tử | effect L2 | hoi-ae | **N** | lá phổ thông |
| PN6 | Cấm Sủa Bậy | Bẫy continuous | ai-hoi | **R** | lá nền dài hạn / tốc độ nhanh |
| PN7 | Rơi Não | Phép normal | toang | **N** | lá phổ thông |
| PN8 | Né Cực Mạnh | Phép quickplay | lat-keo | **SR** | lá nền dài hạn / tốc độ nhanh, vô hiệu |
| PN9 | Xoá Ký Ức | Phép quickplay | — | **R** | lá nền dài hạn / tốc độ nhanh |
| PN10 | Cầm Chữ L Về | Phép normal | ca-khia | **N** | lá phổ thông |
| PN11 | Vua Lì Đòn | effect L4 | lat-keo | **N** | lá phổ thông |
| PN12 | Thì Ra Mày Chọn Cái Chết | effect L5 | ca-khia | **SR** | 5–6 sao, meme rất nổi |
| PN13 | Thắt Lưng Và Dép Lào | fusion L7 | ca-khia, toang | **SR** | Extra Deck |
| PN14 | Thượng Phương Bảo Kiếm | Phép equip | — | **N** | lá phổ thông |
| PN15 | Gạch Việt Nam Chất Lượng Cao | Phép equip | hoi-ae | **N** | lá phổ thông |
| PN16 | Mở Cửa, FBI Đây! | Bẫy normal | — | **R** | tìm bài / lợi bài |
| PN17 | Chiến Tranh Meme | Phép normal | — | **N** | lá phổ thông |
| PN18 | Ta Đã Tới | effect L4 | — | **N** | lá phổ thông |
| PN19 | Phản Dame | Bẫy normal | lat-keo | **N** | lá phổ thông |
| PN20 | Thức Tỉnh Đê | Phép quickplay | toang | **SR** | lá nền dài hạn / tốc độ nhanh, vô hiệu |
| PN21 | À Ra Thế | effect L3 | ai-hoi | **N** | lá phổ thông |
| PN22 | Mày Đã Kích Hoạt Bài Bẫy Của Tao! | Bẫy normal | — | **N** | lá phổ thông |
| PN23 | Bảo Vệ Chính Tả | Bẫy counter | ai-hoi | **SR** | Bẫy Phản, vô hiệu |
| PN24 | Giải Trừ Cấm Bài | Phép quickplay | — | **SR** | lá nền dài hạn / tốc độ nhanh, vô hiệu |
| PN25 | Chống Rickroll | Phép continuous | — | **UR** | lá nền dài hạn / tốc độ nhanh, vô hiệu, meme rất nổi |
| PN26 | Ngươi Không Được Qua! | Bẫy continuous | — | **SR** | lá nền dài hạn / tốc độ nhanh, vô hiệu |
| PN27 | Lợi Thế Địa Hình | Phép continuous | — | **R** | lá nền dài hạn / tốc độ nhanh |
| PN28 | Lâu Đài Tình Ái | Phép continuous | tong-tai | **SR** | lá nền dài hạn / tốc độ nhanh, tìm bài / lợi bài |
| PN29 | Bạt Tai Thập Bát Chưởng | Phép normal | ca-khia | **N** | lá phổ thông |
| PN30 | IQ Căng Cực | effect L4 | sinh-vien | **N** | lá phổ thông |
| PN31 | Lưu Về Máy | Phép continuous | sinh-vien | **R** | lá nền dài hạn / tốc độ nhanh |

### exp-03

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| BR-21 | Bombombini Gusini | effect L5 | brainrot | **R** | 5–6 sao |
| BR-22 | La Vaca Saturno Saturnita | effect L6 | brainrot | **R** | 5–6 sao |
| BR-23 | Trulimero Trulicina | effect L3 | meo | **N** | lá phổ thông |
| BR-24 | Glorbo Fruttodrillo | effect L4 | brainrot | **N** | lá phổ thông |
| BR-25 | Burbaloni Luliloli | effect L2 | brainrot | **R** | điểm cân bằng "mạnh" |
| BR-26 | Svinino Bombondino | effect L3 | brainrot | **N** | lá phổ thông |
| BR-E6 | Anh Em Ném Bom | fusion L8 | brainrot | **UR** | boss Extra Deck |
| CP1 | Pikachu Ngạc Nhiên | effect L3 | lat-keo | **N** | lá phổ thông |
| CP2 | BọT bIểN cHế NhẠo | Phép quickplay | ca-khia | **R** | lá nền dài hạn / tốc độ nhanh |
| CP3 | Trí Tưởng Tượng | Phép normal | hoi-ae | **R** | điểm cân bằng "mạnh" |
| CP4 | Mình Wumbo, Bạn Wumbo | Phép quickplay | hoi-ae | **SR** | lá nền dài hạn / tốc độ nhanh, điểm cân bằng "mạnh" |
| CP5 | Mực Ngồi Cửa Sổ | effect L4 | ai-hoi | **N** | lá phổ thông |
| CP6 | Mực Đẹp Trai | effect L7 | tong-tai | **SR** | quái lớn ≥7 sao |
| CP7 | Ông Cua Bối Rối | effect L2 | toang | **N** | lá phổ thông |
| CP8 | Búng Tay | Phép normal | — | **R** | điểm cân bằng "mạnh" |
| CP9 | Cân Bằng Hoàn Hảo | Phép normal | — | **N** | lá phổ thông |
| CP10 | Mày Làm Gì Trong Đầm Lầy Của Tao?! | Phép field | — | **SR** | Phép Sân của hệ |
| CP11 | Chằn Tinh Có Nhiều Lớp | effect L7 | — | **SR** | quái lớn ≥7 sao |
| CP12 | Big Chungus | effect L4 | hoi-ae | **N** | lá phổ thông |
| CP13 | Feels Good Man | effect L4 | ca-khia | **N** | lá phổ thông |
| CP14 | Ếch Buồn | effect L1 | toang | **R** | tìm bài / lợi bài |
| CP15 | Nhưng Đó Không Phải Việc Của Tôi | Phép continuous | ai-hoi | **R** | lá nền dài hạn / tốc độ nhanh |
| CP16 | Mèo Cau Có | effect L3 | meo, ai-hoi | **SR** | vô hiệu, meme rất nổi |
| CP17 | Mèo Cầu Vồng Bánh Quy | effect L3 | meo | **SR** | meme rất nổi |
| CP18 | Mèo Tom Cười Nham Hiểm | effect L4 | meo | **R** | vô hiệu |
| CP19 | Kẻ Giả Mạo Chui Ống Thông Gió | Bẫy normal | — | **N** | lá phổ thông |
| CP20 | Phản Đối! | Bẫy counter | ai-hoi | **SR** | Bẫy Phản, vô hiệu |
| CP21 | Người Nhện Chỉ Tay Nhau | effect L4 | hoi-ae | **R** | tìm bài / lợi bài |
| RP1 | Cần Cù Thì Bù Siêng Năng | Phép normal | sinh-vien | **SR** | meme rất nổi |
| RP2 | Bánh Mì Kẹp Phô Mai Lễ Hội VIP | Phép normal | toang | **N** | lá phổ thông |
| RP3 | Ngồi Chờ Một Mình | effect L4 | ai-hoi | **N** | lá phổ thông |
| RP4 | Bảnh Ơi | effect L4 | hoi-ae | **N** | lá phổ thông |
| RP5 | Cháo Gà Nguyên Lông | Phép normal | toang | **R** | tìm bài / lợi bài |
| RP6 | Bugatti Màu Gì? | Phép normal | tong-tai | **SR** | meme rất nổi |
| RP7 | Ảnh Thẻ Đẹp Trai Nhất Đồn | effect L4 | — | **N** | lá phổ thông |
| RP8 | Giọng Trầm Bất Thường | Phép quickplay | ca-khia | **R** | lá nền dài hạn / tốc độ nhanh |
| RP9 | Cười Mỉm Và Im Lặng | effect L3 | ai-hoi | **N** | lá phổ thông |
| RP10 | Bán Cho Tôi Cây Bút Này | Phép normal | tong-tai | **R** | tìm bài / lợi bài |
| CQ1 | Concert quốc gia | Phép normal | hoi-ae | **N** | lá phổ thông |

### exp-04

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| DO1 | "Doraemon Ơi!" | effect L2 | doraemon | **SR** | tìm bài / lợi bài, meme rất nổi |
| DO2 | Doraemon Lục Túi | effect L4 | doraemon | **SR** | meme rất nổi |
| DO3 | Nobita Ngủ Trong 0,93 Giây | effect L1 | doraemon | **R** | điểm cân bằng "mạnh" |
| DO4 | "Của Mày Là Của Tao" | effect L5 | doraemon | **R** | 5–6 sao |
| DO5 | Buổi Hoà Nhạc Của Chaien | Phép normal | doraemon | **N** | lá phổ thông |
| DO6 | Xeko Khoe Đồ Chơi Mới | effect L3 | doraemon | **N** | lá phổ thông |
| DO7 | Cánh Cửa Thần Kỳ | Phép normal | doraemon | **R** | điểm cân bằng "mạnh" |
| DO8 | Chong Chóng Tre | Phép equip | doraemon | **R** | điểm cân bằng "mạnh" |
| DO9 | Bánh Mì Trí Nhớ | Phép normal | doraemon | **R** | tìm bài / lợi bài |
| DO10 | Cỗ Máy Thời Gian | Phép normal | doraemon | **N** | lá phổ thông |
| DO11 | Đèn Pin Thu Nhỏ | Phép quickplay | doraemon | **R** | lá nền dài hạn / tốc độ nhanh |
| DO12 | Bánh Rán | Phép equip | doraemon | **N** | lá phổ thông |
| DO-E1 | Nhóm Bạn Phố Nobita | link-3 | doraemon | **UR** | Extra Deck, tìm bài / lợi bài, lá chủ lực của hệ (mỗi hệ ít nhất 1 UR) |
| CP22 | Chân Lý Chỉ Có Một | Phép quickplay | ai-hoi | **R** | lá nền dài hạn / tốc độ nhanh |
| CP23 | Thần Chết Học Sinh Tiểu Học | effect L3 | toang | **N** | lá phổ thông |
| CP24 | Ảnh Phân Thân | Phép quickplay | hoi-ae | **R** | lá nền dài hạn / tốc độ nhanh |
| CP25 | Chạy Kiểu Naruto | Phép quickplay | — | **SR** | lá nền dài hạn / tốc độ nhanh, meme rất nổi |
| CP26 | Thuật Thuyết Giáo | Phép normal | ca-khia | **N** | lá phổ thông |
| CP27 | Điệu Nhảy Hợp Thể | Phép normal | — | **N** | lá phổ thông |
| CP28 | Đậu Thần | Phép quickplay | — | **R** | lá nền dài hạn / tốc độ nhanh |
| CP29 | Kiếm Sĩ Lạc Đường | effect L5 | — | **R** | 5–6 sao |
| CP30 | Mr. Bean Chép Bài | effect L3 | sinh-vien | **N** | lá phổ thông |
| CP31 | Banana! | Phép normal | hoi-ae | **N** | lá phổ thông |
| CP32 | Đèn Đỏ Đèn Xanh | Phép continuous | — | **SR** | lá nền dài hạn / tốc độ nhanh, vô hiệu |
| CP33 | Kẹo Đường Dalgona | Phép normal | — | **N** | lá phổ thông |
| CP34 | "Tôi Có Thể Làm Cả Ngày" | effect L4 | lat-keo | **N** | lá phổ thông |
| CP35 | Avengers, Tập Kết! | Phép normal | hoi-ae | **N** | lá phổ thông |
| CP36 | Cú Tát Của Người Dơi | Bẫy counter | ca-khia | **SR** | Bẫy Phản, vô hiệu, điểm cân bằng "mạnh" |
| CP37 | Chúng Ta Sống Trong Một Xã Hội | Phép continuous | toang | **R** | lá nền dài hạn / tốc độ nhanh |
| CP38 | Ta Chọn Ngươi! | Phép normal | — | **N** | lá phổ thông |
| CP39 | Vịt Đau Đầu | effect L2 | toang | **N** | lá phổ thông |
| CP40 | Lại Thất Bại Rồi! | Bẫy continuous | toang | **R** | lá nền dài hạn / tốc độ nhanh |
| CP41 | Ánh Mắt Tử Thần Của Em Trai Thợ Ống Nước | effect L4 | ai-hoi | **N** | lá phổ thông |
| CP42 | "Nah, I'd Win" | Phép quickplay | lat-keo | **R** | lá nền dài hạn / tốc độ nhanh |
| CP43 | Bành Trướng Lãnh Địa | Phép field | — | **SR** | Phép Sân của hệ |
| CP44 | Lùi Vào Bụi Cây | Phép quickplay | ai-hoi | **R** | lá nền dài hạn / tốc độ nhanh |
| CP45 | Wubba Lubba Dub Dub | Phép normal | toang | **R** | tìm bài / lợi bài |
| CP46 | Gấu Mặc Vest | effect L4 | tong-tai | **N** | lá phổ thông |
| CP47 | Vài Tiếng Sau… | Phép quickplay | — | **R** | lá nền dài hạn / tốc độ nhanh |
| CP48 | Ôi Không… | Bẫy normal | — | **N** | lá phổ thông |

### exp-05

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| TN1 | Ở Thị Trấn Này Ai Cũng Đi Quẩy Trừ Tôi | effect L3 | ai-hoi, hoi-ae | **SR** | tìm bài / lợi bài, meme rất nổi |
| TN2 | Huss Huss Huss | Phép quickplay | hoi-ae | **R** | lá nền dài hạn / tốc độ nhanh |
| TN3 | Lucia Will Appreciate This | Phép continuous | tong-tai | **SR** | lá nền dài hạn / tốc độ nhanh, tìm bài / lợi bài |
| TN4 | Đám Tang Giả Để Nghỉ Làm Chơi GTA 6 | Phép normal | toang, lat-keo | **N** | lá phổ thông |
| TN5 | What Was General Grant Doing On The Thermostat? | Bẫy continuous | — | **R** | lá nền dài hạn / tốc độ nhanh |
| TN6 | I Got So Mad | Phép quickplay | ca-khia | **R** | lá nền dài hạn / tốc độ nhanh |
| TN8 | Remember November 2026 Is Coming | Phép continuous | — | **R** | lá nền dài hạn / tốc độ nhanh |
| TN9 | Hôn Mê Sau Bữa Tối Lễ Tạ Ơn | effect L4 | toang | **N** | lá phổ thông |
| TN10 | Sơn Tùng Cũng Phải Xuống Đường Marketing Nhạc | Phép normal | — | **N** | lá phổ thông |
| TN11 | Được Rồi Đi Thôi | Phép quickplay | hoi-ae | **R** | lá nền dài hạn / tốc độ nhanh |
| TN12 | Một Ngày Trăm Họ, Một Đời Đôi Ta | Phép quickplay | tong-tai | **R** | lá nền dài hạn / tốc độ nhanh |
| TN13 | Thả Tim Bằng Cơ Bắp | effect L4 | — | **N** | lá phổ thông |
| TN14 | Khoe Profile Trong Một Bức Ảnh | Phép normal | — | **R** | tìm bài / lợi bài |
| TN15 | Philomena Cunk Hỏi | Bẫy counter | ai-hoi | **SR** | Bẫy Phản, tìm bài / lợi bài, vô hiệu |

### exp-06

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| PT1 | Thần Ngu Dốt | effect L2 | meo | **R** | vô hiệu |
| PT2 | Tạ Ơn Hoàng Thượng | Phép quickplay | meo | **R** | lá nền dài hạn / tốc độ nhanh |
| PT3 | Thần Lĩnh Chỉ | effect L3 | meo | **R** | tìm bài / lợi bài |
| PT4 | Mèo Thỉnh Kinh | effect L3 | meo | **N** | lá phổ thông |
| PT5 | Thí Chủ Né Ra | Bẫy normal | — | **SR** | meme rất nổi |
| PT6 | Siêu Bá Khí | effect L4 | tong-tai | **N** | lá phổ thông |
| PT7 | Cảnh Tượng Thực Tế Khi Đi Học | Phép continuous | sinh-vien | **R** | lá nền dài hạn / tốc độ nhanh |
| PT8 | Tôi Bị Ngu, Đừng Bắt Tôi Làm Gì | effect L3 | toang | **N** | lá phổ thông |
| PT9 | Làm Ơn Đừng Làm Vậy | Bẫy counter | ai-hoi | **SR** | Bẫy Phản, vô hiệu |
| PT10 | Hiểu Rồi! Đừng Nói Nữa | Bẫy continuous | ai-hoi | **R** | lá nền dài hạn / tốc độ nhanh |
| PT11 | Nước Đi Hay Đấy | Bẫy continuous | — | **SR** | lá nền dài hạn / tốc độ nhanh, tìm bài / lợi bài |
| PT12 | Ghi Âm Thử Giọng Hát Của Mình Xong Đem Ra Nghe | Phép normal | toang | **R** | tìm bài / lợi bài |
| PT13 | Uống Miếng Nước Đi Rồi Sủa Tiếp | Bẫy normal | ca-khia | **N** | lá phổ thông |
| PT14 | Đùa Tí, Làm Gì Căng | Phép quickplay | — | **R** | lá nền dài hạn / tốc độ nhanh |
| PT15 | Người Đẳng Cấp Không Chấp Kẻ Tầm Thường | effect L6 | tong-tai | **R** | 5–6 sao |
| PT16 | Đấm Làm Đau Con Hả? Cho Chừa Luôn | Phép quickplay | toang | **R** | lá nền dài hạn / tốc độ nhanh |
| PT17 | Nước Ngoài Có Ma Cà Rồng, Việt Nam Có Ma Cà Mèo | effect L4 | meo | **N** | lá phổ thông |
| PT18 | Mày Nói J Cơ?? | effect L4 | meo | **N** | lá phổ thông |
| PT19 | Nói Thế Thì Chịu | Phép quickplay | lat-keo | **SR** | lá nền dài hạn / tốc độ nhanh, meme rất nổi |
| PT20 | Kiến Thức Kì Quái Này Đã Được Tiếp Thu | effect L3 | sinh-vien | **N** | lá phổ thông |
| PT21 | Ọe Ọe Ọe Tao Ói Nè | Phép normal | toang | **R** | tìm bài / lợi bài |
| PT22 | Tuổi Trẻ Vô Tư Năm Ấy… Giờ Vô Dụng | effect L4 | toang | **R** | tìm bài / lợi bài |
| PT23 | Ái Chà Chà | effect L2 | ca-khia | **N** | lá phổ thông |
| PT24 | Im Lặng Không Phải Tôi Hiền Mà Là Bạn Chưa Đủ Tư Cách Để Làm Phiền Đến Tôi | effect L4 | ai-hoi | **N** | lá phổ thông |
| PT25 | Tôi Bị Xay Mê Vẻ Đẹp Của Em | Phép equip | tong-tai | **N** | lá phổ thông |
| PT26 | Sì Trét | effect L3 | sinh-vien | **N** | lá phổ thông |
| PT27 | Mèo VN | effect L3 | meo, hoi-ae | **N** | lá phổ thông |

### exp-07

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| MX1 | Hí Anh Em | effect L3 | mixi | **R** | tìm bài / lợi bài |
| MX2 | Alo Vũ Hả Vũ? | effect L4 | mixi | **N** | lá phổ thông |
| MX3 | Sợ Quá Sợ Quá, Phải Ban Nó Thôi | Bẫy counter | mixi | **SR** | Bẫy Phản, vô hiệu |
| MX4 | Tưởng Thế Là Kinh À | effect L4 | mixi | **N** | lá phổ thông |
| MX5 | Mày Tới Số Rồi À!!! | Phép equip | mixi | **R** | điểm cân bằng "mạnh" |
| MX6 | Ném Dép | Phép quickplay | mixi | **R** | lá nền dài hạn / tốc độ nhanh |
| MX7 | Tộc Trưởng Say Hi | effect L2 | mixi | **N** | lá phổ thông |
| MX8 | Tộc Trưởng Há Hốc Mồm | effect L3 | mixi | **N** | lá phổ thông |
| MX9 | Tộc Trưởng Like Mạnh | effect L4 | mixi | **N** | lá phổ thông |
| MX10 | Hăm Tơ Bán Khô Gà | Phép normal | mixi | **N** | lá phổ thông |
| MX11 | Phòng Stream Của Tộc Trưởng | Phép field | mixi | **SR** | Phép Sân của hệ |
| MX12 | Donate Đi Anh Em | Phép quickplay | mixi | **SR** | lá nền dài hạn / tốc độ nhanh, tìm bài / lợi bài |
| MX13 | Vui Vẻ Không Quạu Nha | Phép continuous | mixi | **R** | lá nền dài hạn / tốc độ nhanh |
| MX14 | Chúng Tôi Không Làm Gì Sai Cả | Bẫy normal | mixi | **R** | vô hiệu |
| MX15 | Kệ Đi | Phép quickplay | mixi | **SR** | lá nền dài hạn / tốc độ nhanh, vô hiệu |
| MX16 | Nghèo Nhưng Không Hèn | effect L4 | mixi | **N** | lá phổ thông |
| MX17 | Âu Mài Gót | Phép quickplay | mixi | **R** | lá nền dài hạn / tốc độ nhanh |
| MX18 | Tộc Trưởng Hoá Thần Tài | Phép continuous | mixi | **R** | lá nền dài hạn / tốc độ nhanh |
| MX19 | Thà Để Mồ Hôi Rơi Trên Sách Còn Hơn Nước Mắt Rơi Trên Bài Thi | Phép normal | sinh-vien | **SR** | meme rất nổi |
| MX20 | Anh Em Bộ Tộc | Phép normal | mixi | **N** | lá phổ thông |
| MX-E1 | Mod Bộ Tộc | link-1 | mixi | **SR** | Extra Deck |
| MX-E2 | Bộ Tộc MixiGaming | link-2 | mixi | **SR** | Extra Deck |
| MX-E3 | Mixi City | link-3 | mixi | **SR** | Extra Deck |
| MX-E4 | Tộc Trưởng | link-4 | mixi | **UR** | boss Extra Deck |
| MX-E5 | Hí Anh Em, Hẹn Mai Live | link-2 | mixi | **SR** | Extra Deck |
| CKG1 | Đưa Tiền Đây | Phép normal | ckg | **R** | điểm cân bằng "mạnh" |
| CKG2 | Sangtraan Phán Xét Bạn | effect L4 | ckg | **N** | lá phổ thông |
| CKG3 | Angseng | effect L4 | ckg | **N** | lá phổ thông |
| CKG4 | Nếu Mày Nhảy Thì Tao Nhảy | effect L4 | ckg | **SR** | meme rất nổi |
| CKG5 | Remind Pikachu | effect L4 | ckg | **R** | tìm bài / lợi bài |
| CKG6 | Lửa | Phép quickplay | ckg | **R** | lá nền dài hạn / tốc độ nhanh |
| CKG7 | Giận Dữ | Bẫy normal | ckg | **N** | lá phổ thông |
| CKG8 | Absolute Freaky | effect L4 | ckg | **N** | lá phổ thông |
| CKG9 | Bé Ngoan Đích Thực — Không Bao Giờ Đòi Intro | Phép quickplay | ckg | **R** | lá nền dài hạn / tốc độ nhanh |
| CKG10 | Tôi Nhận Ra Mình Dễ Bị Lợi Dụng… Bỗng Nhớ Ra Mình Vô Dụng | effect L2 | toang | **N** | lá phổ thông |
| CKG11 | I Have Two Sides | effect L4 | ckg | **N** | lá phổ thông |
| CKG12 | Quá Vô Đạo Bất Lương, Dừng Lại Đi, Quá Khủng Khiếp | Bẫy counter | ckg | **SR** | Bẫy Phản, vô hiệu |
| CKG13 | Đâu, Thằng Nào Chọc Đàn Em Của Tao? | Bẫy normal | ckg | **N** | lá phổ thông |
| CKG14 | Longaoden Shocked | effect L4 | ckg | **N** | lá phổ thông |
| CKG15 | Anh Long Ẩm Thực | Phép normal | ckg | **N** | lá phổ thông |
| CKG16 | Idol Giới Trẻ À | Phép quickplay | ckg | **R** | lá nền dài hạn / tốc độ nhanh |
| CKG17 | Remind Sau Lưng Anh Kìa.. | Bẫy normal | ckg | **N** | lá phổ thông |
| CKG18 | Bạn Có Thấy Sangtraan Đẹp Trai, Thân Thiện… | Bẫy normal | ckg | **R** | tìm bài / lợi bài |
| CKG19 | Tư Liệu Hiếm | Phép normal | ckg | **N** | lá phổ thông |
| CKG20 | Gà Nhà | Phép normal | ckg | **N** | lá phổ thông |
| CKG-E1 | Chicken Gang | xyz R4 | ckg | **SR** | Extra Deck |
| CKG-E2 | CKG But Weezer | xyz R4 | ckg | **SR** | Extra Deck |
| CKG-E3 | Sangtraan Đại Ca | xyz R4 | ckg | **SR** | Extra Deck |
| CKG-E4 | CKG Mất Chất | xyz R2 | ckg | **SR** | Extra Deck |
| CKG-E5 | Chiến Thắng Bữa Tối Gà | xyz R4 | ckg | **UR** | Extra Deck, lá chủ lực của hệ (mỗi hệ ít nhất 1 UR) |
| PT28 | Thôi, Cho Bần Tăng Xin | Phép quickplay | — | **SR** | lá nền dài hạn / tốc độ nhanh, tìm bài / lợi bài |
| PT29 | Nghe Nói Mà Vã Cả Mồ Hôi | effect L3 | toang | **N** | lá phổ thông |
| NG1 | Thắng Ngọt | effect L4 | ngot | **N** | lá phổ thông |
| NG2 | Kẹo Con | effect L1 | ngot | **N** | lá phổ thông |
| NG3 | Đúng Là Con Nhỏ Kẹo Con | effect L3 | ngot | **R** | tìm bài / lợi bài |
| NG4 | Kha Khen Ông Trời | Phép normal | ngot | **R** | tìm bài / lợi bài |
| NG5 | Khum Bít Nói J | Bẫy normal | ngot | **R** | vô hiệu |
| NG6 | Muốn Điểm Cao Thì… | effect L2 | sinh-vien | **SR** | meme rất nổi |
| NG7 | Còn Lặng Nghe Tôi Làm Gì | Phép quickplay | ngot | **SR** | lá nền dài hạn / tốc độ nhanh, điểm cân bằng "mạnh" |
| NG8 | Thắng Ngọt Sybau | Bẫy normal | ngot | **SR** | tìm bài / lợi bài, vô hiệu |
| NG9 | Full HD Không Che | Phép normal | ngot | **N** | lá phổ thông |
| NG10 | Cuộc Sống Is Not Cuộc Đời Anymore | Phép quickplay | ngot | **R** | lá nền dài hạn / tốc độ nhanh |
| NG11 | Album "Ngọt" (2016) | Phép continuous | ngot | **R** | lá nền dài hạn / tốc độ nhanh |
| NG12 | Album "Ng'bthg" (2017) | Phép continuous | ngot | **R** | lá nền dài hạn / tốc độ nhanh |
| NG13 | Album "3" (2019) | Phép continuous | ngot | **R** | lá nền dài hạn / tốc độ nhanh |
| NG14 | Album "Gieo" (2022) | Phép continuous | ngot | **R** | lá nền dài hạn / tốc độ nhanh |
| NG15 | Em Dạo Này | Phép normal | ngot | **N** | lá phổ thông |
| NG16 | Cho Tôi Đi Theo | Phép quickplay | ngot | **R** | lá nền dài hạn / tốc độ nhanh |
| NG17 | Lần Cuối | Bẫy normal | ngot | **N** | lá phổ thông |
| NG18 | Thấy Chưa | Bẫy normal | ngot | **R** | vô hiệu |
| NG19 | Không Làm Gì | Phép normal | ngot | **SR** | tìm bài / lợi bài, điểm cân bằng "mạnh" |
| NG20 | Concert Ngọt | Phép normal | ngot | **N** | lá phổ thông |
| NG21 | Feat. | Phép normal | ngot | **N** | lá phổ thông |
| NG-E1 | Ban Nhạc Ngọt | fusion L8 | ngot | **UR** | boss Extra Deck |
| NG-E2 | Cho Tôi Lang Thang | fusion L6 | ngot | **SR** | Extra Deck, tìm bài / lợi bài |
| NG-E3 | Fandom Kẹo | fusion L5 | ngot | **SR** | Extra Deck |
| NG-E4 | Ở Đài Truyền Hình | fusion L7 | ngot | **SR** | Extra Deck |
| NG-E5 | Mười Năm Ngọt | fusion L10 | ngot | **UR** | boss Extra Deck |
| PT30 | Gấu Mèo Rửa Kẹo Bông | Phép quickplay | ngot | **R** | lá nền dài hạn / tốc độ nhanh |
| PT31 | Ồ, Kể Tôi Nghe Thêm Đi | Bẫy normal | ngot | **N** | lá phổ thông |

### exp-08

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| F1-1 | Kỹ Sư Đường Đua | effect L2 | f1 | **R** | tìm bài / lợi bài |
| F1-2 | Box, Box | Phép quickplay | f1 | **SR** | lá nền dài hạn / tốc độ nhanh, điểm cân bằng "mạnh" |
| F1-3 | Lốp Mềm | Phép equip | f1 | **N** | lá phổ thông |
| F1-4 | Lốp Cứng | Phép equip | f1 | **R** | điểm cân bằng "mạnh" |
| F1-5 | DRS | Phép equip | f1 | **N** | lá phổ thông |
| F1-6 | Safety Car | Phép quickplay | f1 | **R** | lá nền dài hạn / tốc độ nhanh |
| F1-7 | We Are Checking | Bẫy normal | f1 | **N** | lá phổ thông |
| F1-8 | Plan B | Phép quickplay | f1 | **SR** | lá nền dài hạn / tốc độ nhanh, tìm bài / lợi bài, vô hiệu |
| F1-9 | Ferrari Clown Pitwall | Bẫy continuous | f1 | **SR** | lá nền dài hạn / tốc độ nhanh, vô hiệu |
| F1-10 | Leave Me Alone, I Know What I'm Doing | effect L5 | f1 | **R** | 5–6 sao |
| F1-11 | Bwoah | effect L3 | f1 | **N** | lá phổ thông |
| F1-12 | Bỏ Đua Đi Du Thuyền | Phép quickplay | f1 | **R** | lá nền dài hạn / tốc độ nhanh |
| F1-13 | GP2 Engine, GP2! | Bẫy normal | f1 | **N** | lá phổ thông |
| F1-14 | Ghế Phơi Nắng Bên Đường Đua | effect L4 | toang | **N** | lá phổ thông |
| F1-15 | Smooth Operator | effect L4 | f1 | **N** | lá phổ thông |
| F1-16 | Is It Hammer Time? | Phép quickplay | f1 | **R** | lá nền dài hạn / tốc độ nhanh |
| F1-17 | Simply Lovely | effect L7 | f1 | **SR** | quái lớn ≥7 sao |
| F1-18 | Toto Đập Bàn | Bẫy normal | f1 | **N** | lá phổ thông |
| F1-19 | Is That Glock? | Phép quickplay | f1 | **R** | lá nền dài hạn / tốc độ nhanh |
| F1-20 | Leclerc Khóc Rồi Đua Tiếp | effect L4 | lat-keo | **N** | lá phổ thông |
| F1-21 | Vòng Phân Hạng | Phép normal | f1 | **R** | tìm bài / lợi bài |
| F1-22 | We Look Like A Bunch Of W*nkers | Phép normal | f1 | **N** | lá phổ thông |
| F1-23 | No Michael, No! That Was So Not Right! | Bẫy counter | f1 | **SR** | Bẫy Phản, vô hiệu |
| F1-24 | Mazespin | effect L3 | f1 | **R** | vô hiệu |
| F1-25 | Multi 21 | Phép quickplay | f1 | **R** | lá nền dài hạn / tốc độ nhanh |
| F1-26 | Steiner Trượt Băng | Phép continuous | f1 | **R** | lá nền dài hạn / tốc độ nhanh |
| F1-27 | Shoey | Phép normal | f1 | **N** | lá phổ thông |
| F1-28 | El Plan | Phép continuous | f1 | **SR** | lá nền dài hạn / tốc độ nhanh, tìm bài / lợi bài |
| F1-29 | Bono, My Tyres Are Gone | Bẫy continuous | f1 | **R** | lá nền dài hạn / tốc độ nhanh |
| F1-30 | Blue Flags! | Bẫy continuous | f1 | **R** | lá nền dài hạn / tốc độ nhanh |
| F1-E1 | Xe Đua Công Thức 1 | synchro L6 | f1 | **SR** | Extra Deck |
| F1-E2 | Pit Crew Hai Giây | synchro L4 | f1 | **SR** | Extra Deck, điểm cân bằng "mạnh" |
| F1-E3 | Drive To Survive | synchro L7 | f1 | **SR** | Extra Deck, điểm cân bằng "mạnh" |
| F1-E4 | Nhà Vô Địch Thế Giới | synchro L9 | f1 | **UR** | boss Extra Deck |
| F1-E5 | Cờ Ca-rô Về Đích | synchro L8 | f1 | **UR** | boss Extra Deck |

### exp-09

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| VC1 | Miku Xoay Hành Lá | effect L4 | vocaloid | **SR** | Pendulum, tìm bài / lợi bài |
| VC2 | Ievan Polkka | Phép continuous | vocaloid | **R** | lá nền dài hạn / tốc độ nhanh |
| VC3 | 1, 2, 3, Miku Miku Beam!!! | Phép quickplay | vocaloid | **SR** | lá nền dài hạn / tốc độ nhanh, điểm cân bằng "mạnh" |
| VC4 | Kagamine Rin | effect L3 | vocaloid | **SR** | Pendulum, tìm bài / lợi bài, điểm cân bằng "mạnh" |
| VC5 | Kagamine Len | effect L3 | vocaloid | **R** | Pendulum |
| VC6 | Xe Lu Song Sinh | Phép normal | vocaloid | **N** | lá phổ thông |
| VC7 | Luka Vác Cá Ngừ | effect L5 | vocaloid | **SR** | 5–6 sao, Pendulum |
| VC8 | KAITO Và Que Kem | effect L4 | vocaloid | **SR** | Pendulum, tìm bài / lợi bài |
| VC9 | MEIKO Chị Cả | effect L6 | vocaloid | **SR** | 5–6 sao, Pendulum |
| VC10 | GUMI Cưỡi Cà Rốt | effect L4 | vocaloid | **R** | Pendulum |
| VC11 | Món Ăn Yêu Thích Của Tôi Là Bánh Mì Pháp Ăn Với Bơ Thực Vật | effect L4 | vocaloid | **SR** | Pendulum, tìm bài / lợi bài |
| VC12 | Akita Neru Bấm Điện Thoại | effect L3 | vocaloid | **N** | lá phổ thông |
| VC13 | Hachune Miku | effect L1 | vocaloid | **SR** | Pendulum, tìm bài / lợi bài |
| VC14 | Mikudayo | effect L5 | brainrot | **R** | 5–6 sao |
| VC15 | Miku Cầm Bình Xịt Muỗi | Bẫy normal | ca-khia | **N** | lá phổ thông |
| VC16 | World is Mine | Phép continuous | vocaloid | **R** | lá nền dài hạn / tốc độ nhanh |
| VC17 | Senbonzakura | Phép continuous | vocaloid | **R** | lá nền dài hạn / tốc độ nhanh |
| VC18 | Triple Baka | Phép normal | vocaloid | **N** | lá phổ thông |
| VC19 | Rolling Girl | effect L4 | toang | **R** | Pendulum |
| VC20 | Mesmerizer | Phép quickplay | vocaloid | **R** | lá nền dài hạn / tốc độ nhanh |
| VC21 | Tetoris | Phép continuous | vocaloid | **R** | lá nền dài hạn / tốc độ nhanh |
| VC22 | Bad Apple!! | Bẫy normal | vocaloid | **N** | lá phổ thông |
| VC23 | Miku Expo: Biển Que Phát Sáng | Phép field | vocaloid | **SR** | Phép Sân của hệ |
| VC-E1 | Miku 39 — Cảm Ơn Mọi Người | xyz R4 | vocaloid | **SR** | Extra Deck |
| VC-E2 | Song Ca Kagamine | fusion L6 | vocaloid | **SR** | Extra Deck |
| VC-E3 | Bộ Ba Ngốc Nghếch | fusion L7 | vocaloid | **SR** | Extra Deck |
| VC-E4 | Magical Mirai: Cả Nhà Lên Sân Khấu | link-4 | vocaloid | **UR** | boss Extra Deck |
| VC-E5 | Ngàn Cánh Hoa Miku | xyz R4 | vocaloid | **SR** | Extra Deck |
| VC24 | Melt | Phép continuous | — | **R** | lá nền dài hạn / tốc độ nhanh |
| VC25 | Love is War | Phép quickplay | — | **R** | lá nền dài hạn / tốc độ nhanh |
| VC26 | Matryoshka | Phép normal | — | **R** | tìm bài / lợi bài |
| VC27 | Meltdown | Bẫy normal | — | **N** | lá phổ thông |
| VC28 | Ghost Rule | Bẫy normal | — | **R** | vô hiệu |
| VC29 | PoPiPo | Phép normal | — | **N** | lá phổ thông |
| VC30 | Miku Trong Fortnite | effect L4 | — | **R** | Pendulum |
| VC31 | Just Be Friends | Phép quickplay | — | **R** | lá nền dài hạn / tốc độ nhanh |
| VC32 | Servant of Evil | Bẫy normal | — | **N** | lá phổ thông |

### exp-10

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| CW1 | Chiikawa Khóc | effect L2 | chiikawa | **N** | lá phổ thông |
| CW2 | Nantoka Nare! (Rồi Sẽ Ổn Thôi!) | effect L3 | chiikawa | **N** | lá phổ thông |
| CW3 | Hachiware Ôm Đàn Hát | effect L3 | meo | **N** | lá phổ thông |
| CW4 | Ura! Yaha! | effect L3 | chiikawa | **N** | lá phổ thông |
| CW5 | Usagi Cướp Đồ Ăn | effect L2 | chiikawa | **R** | tìm bài / lợi bài |
| CW6 | Momonga Đòi Được Khen | effect L2 | ca-khia | **N** | lá phổ thông |
| CW7 | Rakko Ăn Parfait | effect L6 | chiikawa | **SR** | 5–6 sao, tìm bài / lợi bài |
| CW8 | Kurimanju "Puhaa!" | effect L4 | chiikawa | **N** | lá phổ thông |
| CW9 | Shisa Làm Thêm Ở Tiệm Ramen | effect L3 | chiikawa | **R** | tìm bài / lợi bài |
| CW10 | Kani | effect L1 | chiikawa | **N** | lá phổ thông |
| CW11 | Áo Giáp Lao Động | effect L4 | chiikawa | **N** | lá phổ thông |
| CW12 | Kimera | effect L4 | chiikawa | **R** | tìm bài / lợi bài |
| CW13 | Nhổ Cỏ | Phép continuous | chiikawa | **SR** | lá nền dài hạn / tốc độ nhanh, tìm bài / lợi bài |
| CW14 | Kỳ Thi Thảo Phạt Cấp 5 | Phép field | chiikawa | **UR** | Phép Sân của hệ, meme rất nổi |
| CW15 | Cây Chĩa Sasumata | Phép equip | chiikawa | **N** | lá phổ thông |
| CW16 | Nanka Chiisakute Kawaii Yatsu | Phép normal | chiikawa | **SR** | tìm bài / lợi bài, điểm cân bằng "mạnh" |
| CW17 | Ôm Nhau Đông Đủ | Bẫy normal | chiikawa | **N** | lá phổ thông |
| CW18 | Mắt Rưng Rưng | Bẫy counter | chiikawa | **SR** | Bẫy Phản, vô hiệu |
| CW19 | Ramen Rou Lấy Rồi!! | Phép normal | chiikawa | **N** | lá phổ thông |
| CW20 | Chui Vào Chăn | Phép quickplay | chiikawa | **R** | lá nền dài hạn / tốc độ nhanh |
| CW-E1 | Đội Thảo Phạt Ba Người | link-3 | chiikawa | **SR** | Extra Deck |
| CW-E2 | Chiikawa Nổi Giận | link-2 | chiikawa | **SR** | Extra Deck |
| CW-E3 | Chiikawa Và Hachiware | link-2 | chiikawa | **SR** | Extra Deck |
| CW-E4 | Rakko Hạng Nhất Bảng Thảo Phạt | link-4 | chiikawa | **UR** | boss Extra Deck |
| CW-E5 | Hachiware Hóa Kimera | link-2 | chiikawa | **SR** | Extra Deck, tìm bài / lợi bài |
| CW21 | Hang Nhà Hachiware | Phép continuous | — | **R** | lá nền dài hạn / tốc độ nhanh |
| CW22 | Pyaa! | Phép quickplay | — | **R** | lá nền dài hạn / tốc độ nhanh |
| CW23 | Furuhonya | effect L4 | — | **N** | lá phổ thông |
| CW24 | Tiệm Bánh Chiikawa | Phép normal | — | **SR** | tìm bài / lợi bài, điểm cân bằng "mạnh" |
| CW25 | Tiệc Ngủ Pyjama | Phép normal | — | **N** | lá phổ thông |
| CW26 | Kurimanju Và Cốc Bia | Phép quickplay | — | **R** | lá nền dài hạn / tốc độ nhanh |

### exp-11

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| PJ1 | Hoshino Ichika | effect L4 | sekai | **R** | tìm bài / lợi bài |
| PJ2 | Tenma Saki | effect L3 | sekai | **N** | lá phổ thông |
| PJ3 | Shizuku Lạc Đường | effect L4 | sekai | **N** | lá phổ thông |
| PJ4 | Airi Không Bỏ Cuộc | effect L3 | sekai | **R** | tìm bài / lợi bài |
| PJ5 | Akito Và Thẻ Một Sao | effect L4 | sekai | **N** | lá phổ thông |
| PJ6 | Toya Mất Full Combo | effect L4 | sekai | **N** | lá phổ thông |
| PJ7 | Tenma Tsukasa, Ngôi Sao Tương Lai! | effect L4 | sekai | **N** | lá phổ thông |
| PJ8 | Wonderhoy! | effect L3 | sekai | **R** | tìm bài / lợi bài |
| PJ9 | Rui Và Phát Minh Nổ Tung | effect L4 | sekai | **N** | lá phổ thông |
| PJ10 | Nene-Robo | effect L2 | sekai | **N** | lá phổ thông |
| PJ11 | Kanade Không Ngủ | effect L4 | sinh-vien | **N** | lá phổ thông |
| PJ12 | Mafuyu Mắt Vô Hồn | effect L4 | toang | **N** | lá phổ thông |
| PJ13 | Miku Sekai Lớp Học | effect L2 | sekai | **N** | lá phổ thông |
| PJ14 | Miku Sekai Sân Khấu | effect L3 | sekai | **N** | lá phổ thông |
| PJ15 | Miku Sekai Đường Phố | effect L3 | sekai | **N** | lá phổ thông |
| PJ16 | KAITO Sekai Xứ Sở Diệu Kỳ | effect L2 | sekai | **N** | lá phổ thông |
| PJ17 | Miku Sekai Trống Rỗng | effect L1 | sekai | **R** | tìm bài / lợi bài |
| PJ18 | Live! Cả Unit Lên Sân Khấu | Phép normal | sekai | **R** | điểm cân bằng "mạnh" |
| PJ19 | Event: Cày Rank Xuyên Đêm | Phép field | sekai | **SR** | Phép Sân của hệ, tìm bài / lợi bài |
| PJ20 | Gacha Lệch | Phép normal | sekai | **N** | lá phổ thông |
| PJ21 | Rớt Combo Ở Nốt Cuối | Bẫy normal | sekai | **N** | lá phổ thông |
| PJ22 | All Perfect! | Phép quickplay | sekai | **R** | lá nền dài hạn / tốc độ nhanh |
| PJ23 | Chơi Ngón Cái Hay Ngón Trỏ? | Phép quickplay | sekai | **R** | lá nền dài hạn / tốc độ nhanh |
| PJ-E1 | Leo/need: Ready Steady | synchro L7 | sekai | **SR** | Extra Deck, tìm bài / lợi bài |
| PJ-E2 | MORE MORE JUMP!: Thần Tượng Đứng Dậy | synchro L7 | sekai | **SR** | Extra Deck |
| PJ-E3 | Vivid BAD SQUAD: Vượt Qua RAD WEEKEND | synchro L8 | sekai | **UR** | boss Extra Deck |
| PJ-E4 | Wonderlands×Showtime: Show Phải Tiếp Tục | synchro L7 | sekai | **SR** | Extra Deck |
| PJ-E5 | 25-ji, Nightcord de.: Bài Hát Cứu Rỗi | synchro L8 | sekai | **UR** | boss Extra Deck |
| PJ24 | Honami Chăm Cả Nhóm | effect L3 | — | **N** | lá phổ thông |
| PJ25 | Shiho Lạnh Lùng | effect L4 | — | **N** | lá phổ thông |
| PJ26 | Minori Không Bao Giờ Bỏ Cuộc | effect L3 | — | **N** | lá phổ thông |
| PJ27 | Haruka, Idol Hoàn Hảo | effect L4 | — | **N** | lá phổ thông |
| PJ28 | Kohane Buồn Ngủ | effect L3 | — | **N** | lá phổ thông |
| PJ29 | An Shiraishi | effect L4 | — | **N** | lá phổ thông |
| PJ30 | Ena Chụp Selfie | effect L4 | — | **N** | lá phổ thông |
| PJ31 | Mizuki Giữ Bí Mật | effect L3 | — | **N** | lá phổ thông |

### exp-12

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| DD1 | Gấu Trúc Mặt Người 熊猫头 | effect L4 | dau-do | **SR** | Pendulum, tìm bài / lợi bài |
| DD2 | Kim Quán Trường Cười Ha Hả 金馆长 | effect L3 | dau-do | **SR** | Pendulum, điểm cân bằng "mạnh" |
| DD3 | Tôi Là Ai? Tôi Đang Ở Đâu? Tôi Đang Làm Gì? 我是谁我在哪我要干什么 | effect L2 | dau-do | **R** | Pendulum |
| DD4 | Tôi Chỉ Ra Ngoài Mua Xì Dầu 打酱油 | effect L1 | dau-do | **SR** | Pendulum, điểm cân bằng "mạnh" |
| DD5 | Nằm Thẳng 躺平 | effect L3 | dau-do | **R** | Pendulum |
| DD6 | City Không City? City不City | effect L4 | dau-do | **R** | Pendulum |
| DD7 | Tôi Và Các Bạn Nhỏ Của Tôi Đều Kinh Ngạc 我和我的小伙伴都惊呆了 | effect L4 | dau-do | **R** | Pendulum |
| DD8 | Tôi Đã Dùng Hết Sức Mạnh Hồng Hoang 洪荒之力 | effect L6 | dau-do | **SR** | 5–6 sao, Pendulum |
| DD9 | Tôi Khó Quá Rồi 我太难了 | effect L2 | dau-do | **R** | Pendulum |
| DD10 | Cậu Có Áp Lực, Tôi Có Áp Lực 你有壓力，我有壓力 | effect L4 | dau-do | **R** | Pendulum |
| DD11 | Nhóm Chat Đấu Đồ 斗图群 | Phép field | dau-do | **SR** | Phép Sân của hệ |
| DD12 | Thơm Thật! 真香 | Phép quickplay | dau-do | **R** | lá nền dài hạn / tốc độ nhanh |
| DD13 | Duang~ | Phép quickplay | dau-do | **SR** | lá nền dài hạn / tốc độ nhanh, điểm cân bằng "mạnh" |
| DD14 | Giả Quân Bằng, Mẹ Cậu Gọi Về Ăn Cơm 贾君鹏，你妈妈喊你回家吃饭 | Phép normal | dau-do | **N** | lá phổ thông |
| DD15 | Tỏi Chim, Tỏi Chim 蒜鸟蒜鸟 | Bẫy counter | dau-do | **SR** | Bẫy Phản, vô hiệu, điểm cân bằng "mạnh" |
| DD16 | Rất Mạn Diệu 很曼妙 | Bẫy normal | dau-do | **R** | vô hiệu |
| DD17 | No Zuo No Die 不作死就不会死 | Bẫy normal | dau-do | **R** | vô hiệu |
| DD18 | Đi Làm Thì Cơ Bản, Tan Làm Thì Không Cơ Bản | Phép normal | dau-do | **SR** | tìm bài / lợi bài, meme rất nổi |
| DD19 | Đặt Mục Tiêu Nhỏ Trước Đã, Ví Dụ Kiếm Một Trăm Triệu 先定一个小目标，比如先挣它一个亿 | Phép normal | tong-tai | **R** | tìm bài / lợi bài |
| DD20 | Nội Quyển 内卷 | Phép continuous | sinh-vien | **SR** | lá nền dài hạn / tốc độ nhanh, tìm bài / lợi bài |
| DD-E1 | Đấu Đồ Ba Trăm Hiệp | xyz R4 | dau-do | **SR** | Extra Deck |
| DD-E2 | Vua Đấu Đồ 斗图王 | synchro L7 | dau-do | **SR** | Extra Deck |
| DD-E3 | Kho Biểu Cảm 表情包 | link-2 | dau-do | **SR** | Extra Deck |
| DD-E4 | Gấu Trúc Kim Quán Trường | link-3 | dau-do | **SR** | Extra Deck |
| DD-E5 | Nhìn Gì? Nhìn Mày Thì Sao? 你瞅啥？瞅你咋地 | xyz R4 | dau-do | **UR** | Extra Deck, meme rất nổi |
| CN1 | Đại Sư Huynh, Sư Phụ Bị Yêu Quái Bắt Đi Rồi! 大师兄，师父被妖怪抓走了 | Bẫy normal | hoi-ae | **N** | lá phổ thông |
| CN2 | Bảy Mươi Hai Phép Biến Hoá | Phép quickplay | brainrot | **R** | lá nền dài hạn / tốc độ nhanh |
| CN3 | Yêu Quái, Ăn Một Gậy Của Lão Tôn! 妖怪，吃俺老孙一棒 | Phép quickplay | — | **R** | lá nền dài hạn / tốc độ nhanh |
| CN4 | Ăn Thịt Đường Tăng Trường Sinh Bất Lão | Phép normal | — | **N** | lá phổ thông |
| CN5 | Thần Thiếp Làm Không Được A! 臣妾做不到啊 | Bẫy counter | — | **R** | Bẫy Phản |
| CN6 | Dung Ma Ma Châm Kim | Bẫy continuous | — | **R** | lá nền dài hạn / tốc độ nhanh |
| CN7 | Thà Ngồi Khóc Trong Xe Sang Còn Hơn Cười Sau Xe Đạp 宁愿坐在宝马车里哭 | Phép normal | tong-tai | **R** | tìm bài / lợi bài |
| CN8 | Bing Chilling 冰淇淋 | Phép quickplay | — | **R** | lá nền dài hạn / tốc độ nhanh |
| DD21 | Người Làm Công 打工人 | effect L4 | — | **R** | Pendulum |
| DD22 | Văn Học Versailles 凡尔赛文学 | effect L4 | — | **R** | Pendulum |
| DD23 | Buông Xuôi 摆烂 | effect L3 | — | **R** | Pendulum |
| DD24 | Sát Thủ Kem Que 雪糕刺客 | effect L4 | — | **R** | Pendulum |
| DD25 | Tuyệt Tuyệt Tử 绝绝子 | Phép quickplay | — | **R** | lá nền dài hạn / tốc độ nhanh |
| DD26 | Phá Phòng Rồi 破防了 | Bẫy normal | — | **N** | lá phổ thông |
| DD27 | Lùi! Lùi! Lùi! 退！退！退！ | Bẫy normal | — | **N** | lá phổ thông |
| DD28 | Chết Xã Hội 社死 | Phép normal | — | **N** | lá phổ thông |

### exp-13

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| JJ1 | Yare Yare Daze | effect L4 | jojo | **R** | tìm bài / lợi bài |
| JJ2 | Kono Dio Da! | effect L4 | jojo | **R** | tìm bài / lợi bài |
| JJ3 | Oh? You're Approaching Me? | effect L4 | jojo | **N** | lá phổ thông |
| JJ4 | NIGERUNDAYO! | effect L3 | jojo | **R** | vô hiệu |
| JJ5 | Câu Tiếp Theo Của Ngươi Là… | effect L4 | jojo | **N** | lá phổ thông |
| JJ6 | I, Giorno Giovanna, Have a Dream | effect L4 | jojo | **N** | lá phổ thông |
| JJ7 | Rerorerorero | effect L3 | jojo | **N** | lá phổ thông |
| JJ8 | WRYYYYY | effect L5 | jojo | **R** | 5–6 sao |
| JJ9 | ORA ORA ORA | effect L4 | jojo | **N** | lá phổ thông |
| JJ10 | MUDA MUDA MUDA | effect L4 | jojo | **N** | lá phổ thông |
| JJ11 | ZA HANDO! | effect L3 | jojo | **N** | lá phổ thông |
| JJ12 | Killer Queen Đã Chạm Vào Lá Đó | effect L4 | jojo | **N** | lá phổ thông |
| JJ13 | Arrivederci | effect L4 | jojo | **N** | lá phổ thông |
| JJ14 | ゴゴゴゴ | Phép field | jojo | **SR** | Phép Sân của hệ |
| JJ15 | Toki wo Tomare | Phép normal | jojo | **N** | lá phổ thông |
| JJ16 | ROAD ROLLER DA! | Phép normal | jojo | **R** | vô hiệu |
| JJ17 | JoJo Pose | Phép quickplay | jojo | **R** | lá nền dài hạn / tốc độ nhanh |
| JJ18 | Giorno's Theme | Phép continuous | jojo | **SR** | lá nền dài hạn / tốc độ nhanh, điểm cân bằng "mạnh" |
| JJ19 | Ngươi Có Nhớ Mình Đã Ăn Bao Nhiêu Ổ Bánh Mì Không? | Bẫy normal | jojo | **N** | lá phổ thông |
| JJ20 | Pillar Men Thức Giấc | effect L8 | jojo | **SR** | quái lớn ≥7 sao |
| JJ21 | Roundabout | Phép quickplay | lat-keo | **SR** | lá nền dài hạn / tốc độ nhanh, tìm bài / lợi bài |
| JJ22 | Is This a JoJo Reference? | Bẫy counter | ai-hoi | **SR** | Bẫy Phản, vô hiệu |
| JJ23 | Daga Kotowaru | Bẫy counter | ai-hoi | **SR** | Bẫy Phản, vô hiệu |
| JJ-E1 | Mũi Tên Stand | link-1 | jojo | **SR** | Extra Deck, tìm bài / lợi bài |
| JJ-E2 | Yare Yare… Star Platinum | link-2 | jojo | **SR** | Extra Deck |
| JJ-E3 | ZA WARUDO | link-3 | jojo | **SR** | Extra Deck |
| JJ-E4 | Killer Queen Daisan no Bakudan: Bites the Dust | link-3 | jojo | **SR** | Extra Deck |
| JJ-E5 | Gold Experience Requiem | link-4 | jojo | **UR** | boss Extra Deck |
| JJ24 | My Name Is Yoshikage Kira | effect L4 | — | **N** | lá phổ thông |
| JJ25 | Kars Đã Ngừng Suy Nghĩ | Bẫy normal | — | **N** | lá phổ thông |
| JJ26 | Ta Vừa Trải Qua Chuyện Gì… Không Thể Giải Thích Nổi | Bẫy counter | — | **SR** | Bẫy Phản, vô hiệu |
| JJ27 | Dojyaaa~n | effect L5 | — | **SR** | 5–6 sao, tìm bài / lợi bài |
| JJ28 | Đếm Số Nguyên Tố Để Bình Tĩnh | Phép quickplay | — | **SR** | lá nền dài hạn / tốc độ nhanh, điểm cân bằng "mạnh" |
| JJ29 | Ichiban Yori No.2 | effect L4 | — | **N** | lá phổ thông |
| JJ30 | Đây Là Mùi Vị Của Kẻ Nói Dối | Bẫy normal | — | **N** | lá phổ thông |
| JJ31 | Mày Vừa Nói Gì Về Tóc Tao? | effect L4 | — | **N** | lá phổ thông |
| JJ-E6 | Made in Heaven | link-4 | — | **UR** | boss Extra Deck, tìm bài / lợi bài |

### exp-14

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| 5B1 | Bomman — Người Mìn | effect L4 | 500bro | **N** | lá phổ thông |
| 5B2 | Kíp Nổ | effect L2 | 500bro | **N** | lá phổ thông |
| 5B3 | Mìn Úp Đường | effect L3 | 500bro | **N** | lá phổ thông |
| 5B4 | Một Viên AWP | effect L4 | 500bro | **N** | lá phổ thông |
| 5B5 | Rush B Không Dừng | effect L4 | 500bro | **N** | lá phổ thông |
| 5B6 | Cắm Góc | effect L3 | 500bro | **N** | lá phổ thông |
| 5B7 | Clutch 1 Đánh 5 | effect L4 | 500bro | **N** | lá phổ thông |
| 5B8 | Caster Giải Ao Làng | effect L4 | 500bro | **R** | tìm bài / lợi bài |
| 5B9 | Kỹ Năng 1 Tâm Sự, Kỹ Năng 2 Bia Rượu | effect L4 | 500bro | **R** | tìm bài / lợi bài |
| 5B10 | Cài Bom | Phép normal | 500bro | **N** | lá phổ thông |
| 5B11 | Bom Đã Được Cài Đặt | Phép continuous | 500bro | **R** | lá nền dài hạn / tốc độ nhanh |
| 5B12 | Flash Mù Mắt | Phép quickplay | 500bro | **SR** | lá nền dài hạn / tốc độ nhanh, vô hiệu |
| 5B13 | Bom Khói | Phép quickplay | 500bro | **R** | lá nền dài hạn / tốc độ nhanh |
| 5B14 | Lựu Nổ Diện Rộng | Phép normal | 500bro | **N** | lá phổ thông |
| 5B15 | Studio 500Bros | Phép field | 500bro | **SR** | Phép Sân của hệ |
| 5B16 | Vào Đội Hình! | Phép normal | 500bro | **N** | lá phổ thông |
| 5B17 | Molotov Vào Chuồng Gà | Phép quickplay | 500bro | **R** | lá nền dài hạn / tốc độ nhanh |
| 5B18 | Caster Đọc Trận | Bẫy normal | 500bro | **R** | vô hiệu |
| 5B19 | Phân Tích Sau Trận | Bẫy counter | 500bro | **SR** | Bẫy Phản, vô hiệu |
| 5B20 | Giữ Site | Bẫy normal | 500bro | **R** | điểm cân bằng "mạnh" |
| 5B21 | Showmatch 500Bros vs CKG | Phép normal | 500bro | **R** | điểm cân bằng "mạnh" |
| 5B22 | Tăng 2 Để Hôm Sau | Phép quickplay | 500bro | **R** | lá nền dài hạn / tốc độ nhanh |
| 5B-E1 | 500 Anh Em | fusion L10 | 500bro | **UR** | boss Extra Deck |
| 5B-E2 | Người Mìn Phát Nổ | fusion L6 | 500bro | **SR** | Extra Deck |
| 5B-E3 | Hai Caster Một Trận | fusion L5 | 500bro | **SR** | Extra Deck |
| 5B-E4 | Ace Năm Mạng | fusion L7 | 500bro | **SR** | Extra Deck |
| 5B-E5 | Đại Chiến Hai Thế Giới | fusion L8 | 500bro | **UR** | boss Extra Deck |
| 5B23 | Tam Thái Tử | Phép normal | 500bro | **N** | lá phổ thông |
| 5B24 | 35 Tuổi Nhưng Các Thái Tử Không Cho Nghỉ Hưu | effect L4 | 500bro | **N** | lá phổ thông |
| 5B25 | IGL Bomman Call Team | effect L4 | 500bro | **N** | lá phổ thông |
| 5B26 | Phân Tích Demo | Phép quickplay | 500bro | **R** | lá nền dài hạn / tốc độ nhanh |
| 5B27 | Bác Sĩ TheAnh96 Bắt Bệnh | Phép quickplay | 500bro | **R** | lá nền dài hạn / tốc độ nhanh |
| 5B28 | Buổi Học Tiếng Anh Loạn Lạc | Phép normal | 500bro | **R** | tìm bài / lợi bài |
| 5B29 | 0/11/1 Rồi Comeback | effect L3 | 500bro | **N** | lá phổ thông |
| 5B-E6 | Tứ Đại Ác Nhân | fusion L8 | 500bro | **UR** | boss Extra Deck |

### exp-15

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| OP1 | Tôi Sẽ Trở Thành Vua Hải Tặc! | effect L4 | one-piece | **R** | tìm bài / lợi bài |
| OP2 | Thịt!!! | effect L3 | one-piece | **N** | lá phổ thông |
| OP3 | Nothing Happened | effect L4 | one-piece | **N** | lá phổ thông |
| OP4 | Nami Mắt Beri | effect L3 | one-piece | **N** | lá phổ thông |
| OP5 | Usopp, Thuyền Trưởng Của 8000 Quân | effect L3 | hoi-ae | **R** | vô hiệu |
| OP6 | Chopper: Khen Tôi Cũng Chẳng Vui Đâu, Đồ Ngốc! | effect L2 | one-piece | **N** | lá phổ thông |
| OP7 | Let Sanji Cook | effect L4 | one-piece | **N** | lá phổ thông |
| OP8 | SUPER! | effect L4 | one-piece | **N** | lá phổ thông |
| OP9 | Yohohoho — Skull Joke! | effect L4 | one-piece | **N** | lá phổ thông |
| OP10 | Tôi Muốn Sống! | effect L4 | one-piece | **N** | lá phổ thông |
| OP11 | Cảm Ơn Vì Đã Yêu Thương Em | effect L4 | toang | **N** | lá phổ thông |
| OP12 | Buggy Sống Sót Trước Ba Đô Đốc | effect L2 | brainrot | **R** | vô hiệu |
| OP13 | Râu Đen Viết Luận | effect L5 | sinh-vien | **R** | 5–6 sao |
| OP14 | The One Piece Is Real! | Phép field | one-piece | **UR** | Phép Sân của hệ, tìm bài / lợi bài, điểm cân bằng "mạnh" |
| OP15 | Gomu Gomu no Mi | Phép equip | one-piece | **N** | lá phổ thông |
| OP16 | Ăn Trái Ác Quỷ Là Mất Khả Năng Bơi | Phép equip | one-piece | **R** | điểm cân bằng "mạnh" |
| OP17 | Sao Không Thả Nổi Mà Chill? | Phép quickplay | one-piece | **R** | lá nền dài hạn / tốc độ nhanh |
| OP18 | God Usopp | Bẫy normal | one-piece | **R** | vô hiệu |
| OP19 | Galaxy Impact | Phép quickplay | one-piece | **SR** | lá nền dài hạn / tốc độ nhanh, điểm cân bằng "mạnh" |
| OP20 | Shanks Haki 🥶 | Bẫy normal | one-piece | **N** | lá phổ thông |
| OP21 | Truy Nã: Dead or Alive | Phép normal | one-piece | **N** | lá phổ thông |
| OP22 | Going Merry Về Với Biển | Phép continuous | toang | **R** | lá nền dài hạn / tốc độ nhanh |
| OP23 | Oda Nghỉ Tuần | Bẫy normal | ai-hoi | **N** | lá phổ thông |
| OP24 | Bệnh "Không Thể Vào Hòn Đảo Này" | Bẫy counter | one-piece | **SR** | Bẫy Phản, vô hiệu |
| OP25 | Binks' Sake | Phép continuous | one-piece | **R** | lá nền dài hạn / tốc độ nhanh |
| OP26 | Zoro Ngủ Trưa | effect L4 | one-piece | **N** | lá phổ thông |
| OP27 | Kizaru "Ôi, Đáng Sợ Quá~" | effect L6 | one-piece | **R** | 5–6 sao |
| OP28 | Rượu Kết Nghĩa Ba Anh Em | Phép normal | one-piece | **R** | tìm bài / lợi bài |
| OP29 | Robin, SAY YOU WANT TO LIVE!!! | Phép quickplay | one-piece | **R** | lá nền dài hạn / tốc độ nhanh |
| OP30 | Gear 5 Mắt Lồi | Phép quickplay | one-piece | **SR** | lá nền dài hạn / tốc độ nhanh, vô hiệu |
| OP-E1 | Gear Second | link-2 | one-piece | **SR** | Extra Deck, điểm cân bằng "mạnh" |
| OP-E2 | Gear Fourth: Boundman | link-3 | one-piece | **SR** | Extra Deck |
| OP-E3 | Gear 5: Nika Cười Ha Ha Ha | link-4 | one-piece | **UR** | boss Extra Deck |
| OP-E4 | Bow Down to Shanks | link-3 | one-piece | **SR** | Extra Deck |
| OP-E5 | Sabo Còn Sống! | link-2 | one-piece | **SR** | Extra Deck |

### exp-16

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| ACN1 | Anh Công Nhân | effect L4 | acn | **R** | tìm bài / lợi bài |
| ACN2 | 99% Anh Em Xem Video Này Đều Là Fan Cứng | effect L3 | acn | **N** | lá phổ thông |
| ACN3 | Không Liên Quan Tới ACN Là Bỏ Qua | effect L2 | acn | **R** | vô hiệu |
| ACN4 | Đăng Art Lên Kênh Của Tao Xong Tự Ghi Là Tao | effect L4 | acn | **N** | lá phổ thông |
| ACN5 | Những Câu Chuyện Được Kể Bởi Chuột | effect L1 | acn | **N** | lá phổ thông |
| ACN6 | Hệ Thống Phòng Không Của Kênh | effect L4 | acn | **N** | lá phổ thông |
| ACN7 | Tôi Chơi Minecraft Trong Elden Ring | effect L7 | acn | **SR** | quái lớn ≥7 sao |
| ACN8 | Hãy Làm Người Thật Tốt | ritual L8 | acn | **UR** | quái Nghi lễ chủ lực, vô hiệu |
| ACN9 | Tôi Đánh Giá Kiều Lương Tâm Của Bạn #32 | ritual L6 | acn | **SR** | quái Nghi lễ chủ lực |
| ACN10 | Tôi Đánh Giá Abcxyz Của Bạn | Phép continuous | acn | **R** | lá nền dài hạn / tốc độ nhanh |
| ACN11 | Làm Ơn ACN, Tôi Cần Nó. Hãy Ra Tiếp Phần Tôi Đánh Giá Abcxyz | Phép ritual | acn | **R** | lá nền dài hạn / tốc độ nhanh |
| ACN12 | Video Mà Sẽ Lãng Phí Thời Gian Của Bạn | Phép ritual | acn | **R** | lá nền dài hạn / tốc độ nhanh |
| ACN13 | Hóng Drama #4 | Phép field | ca-khia | **SR** | Phép Sân của hệ, tìm bài / lợi bài |
| ACN14 | Định Luật Bảo Toàn Túi Tiền | Phép quickplay | acn | **R** | lá nền dài hạn / tốc độ nhanh |
| ACN15 | Tôi Đã Xem Phim Này Để Bạn Khỏi Phải Xem | Phép quickplay | acn | **SR** | lá nền dài hạn / tốc độ nhanh, điểm cân bằng "mạnh" |
| ACN16 | Những Khoảnh Khắc Cắt Hoàn Hảo | Bẫy counter | acn | **SR** | Bẫy Phản, tìm bài / lợi bài, vô hiệu |
| ACN17 | Thế Là Quá Đủ Kiều Lương Tâm Cho Ngày Hôm Nay | Bẫy normal | acn | **N** | lá phổ thông |
| ACN18 | Tôi Lại Sai Rồi | Bẫy normal | acn | **R** | vô hiệu |
| ACN19 | Tôi Không Muốn Đánh Giá ACN Meme Của Bạn Nữa | Bẫy normal | acn | **N** | lá phổ thông |
| ACN20 | Hãy Dừng Những Cái Meme Xe Tesla Này Lại! | Bẫy counter | acn | **SR** | Bẫy Phản, vô hiệu |
| ACN21 | Cậu Ấy Sẽ Vượt Qua Độ Mixi | Phép normal | acn | **R** | tìm bài / lợi bài |
| ACN22 | Jensen Huang Thực Sự Có Con Card Khỏe Nhất Hành Tinh | Phép equip | acn | **N** | lá phổ thông |
| ACN-E1 | Tôi Đánh Giá ACMeme Của Bạn #1 | link-2 | acn | **SR** | Extra Deck |
| ACN-E2 | Khoảnh Khắc Cắt Tóc Hoàn Hảo #15 | xyz R4 | acn | **SR** | Extra Deck |
| ACN-E3 | Xếp Hạng Tất Cả Drama Năm 2025 | link-3 | acn | **SR** | Extra Deck |
| ACN-E4 | Định Luật Thứ Tư Của Newton Mà Tôi Không Giải Thích Được | synchro L6 | acn | **SR** | Extra Deck |
| ACN-E5 | MEGALIVE | link-4 | acn | **UR** | boss Extra Deck |
| ACN23 | Tôi Đánh Giá Độ Ngu Ngốc Của Abcxyz Của Bạn #25 | effect L3 | — | **N** | lá phổ thông |
| ACN24 | Tôi Đánh Giá Sự Điềm Tĩnh Của Bạn #12 | Bẫy normal | — | **R** | điểm cân bằng "mạnh" |
| ACN25 | Tôi Đánh Giá Abcxyz Của Bạn #Hai Mươi Hai (Phím Số Của Tôi Bị Liệt) | Phép quickplay | — | **R** | lá nền dài hạn / tốc độ nhanh |
| ACN26 | Bạn Sẽ Bị Tra Tấn Bởi Đống Meme Này | Phép normal | — | **N** | lá phổ thông |
| ACN27 | Anti Fan Này Mất 3 Năm Để Hack Facebook Tôi | effect L4 | — | **N** | lá phổ thông |
| ACN28 | Tôi Chơi Trốn Tìm Bằng Tranh Vẽ Với Mọi Hoạ Sĩ | Phép quickplay | — | **R** | lá nền dài hạn / tốc độ nhanh |
| ACN29 | Tôi Chữa Đề Thi Toán THPT 2026 Và Nó Thật Hoang Dã | Phép normal | sinh-vien | **SR** | meme rất nổi |
| ACN30 | Tại Sao Tôi Bán Kênh ACN? | Phép normal | — | **R** | tìm bài / lợi bài |

### exp-17

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| VT1 | Peko Peko | effect L4 | vtuber | **R** | Pendulum |
| VT2 | A | effect L3 | vtuber | **SR** | Pendulum, tìm bài / lợi bài |
| VT3 | Senpai Tax | Phép quickplay | vtuber | **R** | lá nền dài hạn / tốc độ nhanh |
| VT4 | Doog | effect L4 | vtuber | **R** | Pendulum |
| VT5 | Ahoy! | effect L5 | vtuber | **SR** | 5–6 sao, Pendulum |
| VT6 | Elite | effect L4 | vtuber | **R** | Pendulum |
| VT7 | Shuba Shuba | effect L3 | vtuber | **R** | Pendulum |
| VT8 | Comet | effect L6 | vtuber | **SR** | 5–6 sao, Pendulum |
| VT9 | I'm a Fox, Not a Cat | effect L4 | vtuber | **R** | Pendulum |
| VT10 | Ground Pound | Phép quickplay | vtuber | **R** | lá nền dài hạn / tốc độ nhanh |
| VT11 | 草 (Kusa) | Bẫy continuous | vtuber | **R** | lá nền dài hạn / tốc độ nhanh |
| VT12 | Superchat Đọc Tên | Phép continuous | vtuber | **R** | lá nền dài hạn / tốc độ nhanh |
| VT13 | Clip Cắt Đúng Lúc | Phép quickplay | vtuber | **R** | lá nền dài hạn / tốc độ nhanh |
| VT14 | Collab | Phép normal | vtuber | **N** | lá phổ thông |
| VT15 | Ra Mắt 3D | Phép normal | vtuber | **N** | lá phổ thông |
| VT16 | Graduation | Phép quickplay | vtuber | **SR** | lá nền dài hạn / tốc độ nhanh, tìm bài / lợi bài |
| VT17 | Livestream Bắt Đầu! | Phép field | vtuber | **SR** | Phép Sân của hệ |
| VT18 | Neuro-sama | effect L4 | brainrot | **R** | vô hiệu |
| VT19 | Heart Heart Heart | Phép normal | vtuber | **N** | lá phổ thông |
| VT20 | Con Rùa Lập Trình | effect L2 | vtuber | **N** | lá phổ thông |
| VT21 | Cover Bài Vocaloid | Phép normal | vtuber | **R** | tìm bài / lợi bài |
| VT22 | Unicorn | Bẫy counter | vtuber | **SR** | Bẫy Phản, vô hiệu |
| VT-E1 | Holo Collab Lớn | link-3 | vtuber | **SR** | Extra Deck |
| VT-E2 | Superchat Đỏ | link-2 | vtuber | **SR** | Extra Deck, tìm bài / lợi bài |
| VT-E3 | Đội 3D Live | link-4 | vtuber | **UR** | boss Extra Deck |
| VT-E4 | Gen Cùng Debut | xyz R4 | vtuber | **SR** | Extra Deck |
| VT-E5 | Clip Viral 1 Triệu View | link-2 | vtuber | **SR** | Extra Deck |

### exp-18

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| GI1 | Ehe Te Nandayo?! | effect L1 | genshin | **R** | tìm bài / lợi bài |
| GI2 | Paimon Không Phải Lương Thực Khẩn Cấp! | Phép quickplay | genshin | **SR** | lá nền dài hạn / tốc độ nhanh, điểm cân bằng "mạnh" |
| GI3 | Ehe~ (Venti) | effect L4 | genshin | **N** | lá phổ thông |
| GI4 | Zhongli Quên Mang Mora | effect L4 | genshin | **N** | lá phổ thông |
| GI5 | Childe Bao Hết | effect L4 | genshin | **N** | lá phổ thông |
| GI6 | Hợp Đồng Của Morax | Bẫy continuous | genshin | **R** | lá nền dài hạn / tốc độ nhanh |
| GI7 | Thiên Tinh! | Phép normal | genshin | **N** | lá phổ thông |
| GI8 | Boo Tao | effect L4 | genshin | **N** | lá phổ thông |
| GI9 | Musou No Hitotachi | Phép quickplay | genshin | **R** | lá nền dài hạn / tốc độ nhanh |
| GI10 | Nahida Biết Hết Lore | effect L4 | genshin | **N** | lá phổ thông |
| GI11 | Furina Khóc | effect L4 | genshin | **N** | lá phổ thông |
| GI12 | Neuvillette Buồn Thì Trời Mưa | effect L4 | genshin | **SR** | meme rất nổi |
| GI13 | Kaeya Lại Trêu Diluc | effect L4 | genshin | **N** | lá phổ thông |
| GI14 | Diluc Chủ Tửu Trang | effect L5 | genshin | **R** | 5–6 sao |
| GI15 | Klee Ném Bom Nảy Nảy | effect L3 | genshin | **N** | lá phổ thông |
| GI16 | Long Qiqi Đến Phá 50/50 Của Bạn | effect L4 | genshin | **R** | tìm bài / lợi bài |
| GI17 | Hilichurl | effect L2 | hoi-ae | **R** | điểm cân bằng "mạnh" |
| GI18 | Cầu Nguyện | Phép continuous | genshin | **SR** | lá nền dài hạn / tốc độ nhanh, tìm bài / lợi bài |
| GI19 | Tôi Thua 50/50 Cho Diluc, Kẻ Thù Truyền Kiếp | Phép normal | genshin | **R** | tìm bài / lợi bài |
| GI20 | Genshin Không Phải Bản Sao Zelda | Bẫy normal | genshin | **N** | lá phổ thông |
| GI21 | Cocogoat Tăng Ca | effect L4 | tong-tai | **N** | lá phổ thông |
| GI-E1 | Rex Lapis, Nham Thần | xyz R4 | genshin | **SR** | Extra Deck |
| GI-E2 | Raiden Shogun, Lôi Thần | xyz R4 | genshin | **UR** | Extra Deck, lá chủ lực của hệ (mỗi hệ ít nhất 1 UR) |
| GI-E3 | Barbatos, Phong Thần | xyz R4 | genshin | **SR** | Extra Deck |
| GI-E4 | Nahida, Thảo Thần | xyz R4 | genshin | **SR** | Extra Deck |
| GI-E5 | Furina, Thủy Thần | xyz R4 | genshin | **SR** | Extra Deck |
| GI22 | Mona Không Có Mora | effect L4 | — | **N** | lá phổ thông |
| GI23 | Qiqi Quên Mất Rồi | effect L3 | — | **N** | lá phổ thông |
| GI24 | Wanderer Và Cái Mũ To | effect L4 | — | **N** | lá phổ thông |
| GI25 | Ước Gì Mình Là Slime | effect L1 | — | **N** | lá phổ thông |
| GI26 | Nhà Lữ Hành Đổi Nguyên Tố | effect L4 | — | **N** | lá phổ thông |
| GI27 | Quần Ngọc Các | Phép field | — | **SR** | Phép Sân của hệ, tìm bài / lợi bài |

### exp-19

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| HY1 | Khai Phá Giả Lục Thùng Rác | effect L3 | hoyo | **N** | lá phổ thông |
| HY2 | Kuru Kuru Kururin! | effect L4 | hoyo | **N** | lá phổ thông |
| HY3 | Mommy Kafka | effect L5 | hoyo | **R** | 5–6 sao |
| HY4 | Silver Wolf Hack Game | effect L4 | hoyo | **N** | lá phổ thông |
| HY5 | March 7th Xin Chụp Một Tấm | effect L4 | hoyo | **N** | lá phổ thông |
| HY6 | Pom-Pom Trưởng Tàu | effect L2 | hoyo | **N** | lá phổ thông |
| HY7 | Ông Nội Welt | effect L6 | hoyo | **R** | 5–6 sao |
| HY8 | Sparkle Là Goat | effect L4 | hoyo | **N** | lá phổ thông |
| HY9 | Đi Đánh Bạc Thôi | effect L4 | brainrot | **R** | tìm bài / lợi bài |
| HY10 | Đoàn Tàu Astral Express | Phép field | hoyo | **SR** | Phép Sân của hệ |
| HY11 | Đi Quay Ngọc Sao | Phép normal | hoyo | **R** | tìm bài / lợi bài |
| HY12 | Thua 50/50 Cho Bailu Rồi | Bẫy normal | hoyo | **R** | tìm bài / lợi bài |
| HY13 | Nhiệm Vụ Hằng Ngày | Phép continuous | hoyo | **R** | lá nền dài hạn / tốc độ nhanh |
| HY14 | Bangboo "En Nah! Ah!" | effect L1 | hoyo | **R** | điểm cân bằng "mạnh" |
| HY15 | Nicole Cháy Túi | effect L3 | hoyo | **R** | tìm bài / lợi bài |
| HY16 | Tiệm Băng Đĩa Random Play | Phép continuous | hoyo | **SR** | lá nền dài hạn / tốc độ nhanh, tìm bài / lợi bài |
| HY17 | Ellen Joe Muốn Tan Ca | effect L4 | hoyo | **N** | lá phổ thông |
| HY18 | Đúng Là Billy The Kid | effect L4 | hoyo | **N** | lá phổ thông |
| HY19 | Kiana Vung Gậy Bóng Chày | effect L4 | hoyo | **N** | lá phổ thông |
| HY20 | Elysia, Tiểu Tiên Hồng | effect L4 | hoyo | **N** | lá phổ thông |
| HY21 | Kiến Thức Kì Quái Đã Được Thêm Vào | Phép quickplay | sinh-vien | **R** | lá nền dài hạn / tốc độ nhanh |
| HY22 | Người Chơi Genshin Vs Người Chơi HSR | Phép normal | hoyo | **R** | tìm bài / lợi bài |
| HY-E1 | Kafka, Thợ Săn Stellaron | synchro L8 | hoyo | **UR** | boss Extra Deck |
| HY-E2 | Herta Thật, Không Phải Con Rối | synchro L7 | hoyo | **SR** | Extra Deck |
| HY-E3 | Firefly, SAM | synchro L8 | hoyo | **UR** | boss Extra Deck |
| HY-E4 | Ẩm Nguyệt | synchro L9 | hoyo | **UR** | boss Extra Deck |
| HY-E5 | Proxy Belle Và Wise | synchro L6 | hoyo | **SR** | Extra Deck |
| HY23 | Cảnh Nguyên Ngủ Gật | effect L6 | — | **R** | 5–6 sao |
| HY24 | Blade | effect L5 | — | **R** | 5–6 sao |
| HY25 | Topaz Và Numby | effect L4 | — | **N** | lá phổ thông |
| HY26 | Ruan Mei | effect L4 | — | **N** | lá phổ thông |
| HY27 | Argenti Tặng Hoa Hồng | effect L4 | — | **N** | lá phổ thông |
| HY28 | Robin Hát | effect L4 | — | **N** | lá phổ thông |
| HY29 | Dr. Ratio: Đồ Ngốc | Phép quickplay | sinh-vien | **R** | lá nền dài hạn / tốc độ nhanh |

### exp-20

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| RL1 | Rồi Đến Rồi Đến Rồi Đến Rồi Đến… | effect L2 | reels | **N** | lá phổ thông |
| RL2 | Meme Này Không Hề Oi Oi Oi Tí Nào | effect L3 | reels | **N** | lá phổ thông |
| RL3 | Meme Này Sẽ Làm Bạn Thung Thung Thung Thung Sahur | effect L1 | brainrot | **SR** | điểm cân bằng "mạnh", meme rất nổi |
| RL4 | Tôi Ghét Loại Rickroll Mới Này Trên TikTok | effect L2 | lat-keo | **SR** | meme rất nổi |
| RL5 | Xem Tiktok Việt Nam Vì Tôi Là Một Doomscroller Nổi Loạn | effect L4 | reels | **N** | lá phổ thông |
| RL6 | Nhà Ráng Tạo Nội Dung | effect L4 | reels | **N** | lá phổ thông |
| RL7 | Những Reels Này Không Hề Real | effect L3 | reels | **N** | lá phổ thông |
| RL8 | Tôi Không Thể Tin Vào Video Trên Reels Được Nữa | effect L4 | reels | **N** | lá phổ thông |
| RL9 | Những Reels Bị Tôi Lãng Quên Từ 2 Tháng Trước | effect L2 | reels | **N** | lá phổ thông |
| RL10 | Lớp Học Trên TikTok Là Một Thứ Gì Đó | effect L4 | sinh-vien | **N** | lá phổ thông |
| RL11 | Tiktok Xứng Đáng Giải Nobel Khoa Học | effect L6 | reels | **R** | 5–6 sao |
| RL12 | Tiktok Đang Dần Trở Thành Instagram | effect L4 | reels | **N** | lá phổ thông |
| RL13 | Những Ngôn Ngữ Instagram Dễ Hiểu Mà Không Cần Nói Ra | effect L3 | reels | **N** | lá phổ thông |
| RL14 | Xem Tiktok Đã Giúp Tôi Có iPhone 16 | Phép normal | reels | **N** | lá phổ thông |
| RL15 | Reels Facebook Đã Khiến Tôi Sợ Hãi | Phép field | reels | **SR** | Phép Sân của hệ |
| RL16 | Quá Đủ Reels Cho Ngày Hôm Nay | Phép quickplay | reels | **SR** | lá nền dài hạn / tốc độ nhanh, điểm cân bằng "mạnh" |
| RL17 | Những Video Từ Temu | Phép quickplay | reels | **R** | lá nền dài hạn / tốc độ nhanh |
| RL18 | Kẻ Điên Nào Đã Làm Ra Những Game Tiktok Này? | Phép normal | reels | **N** | lá phổ thông |
| RL19 | Những Thứ Hài Tới Mức Khiến Bạn Không Biết Phải Đặt Tiêu Đề Cho Video Là Gì | Phép normal | reels | **N** | lá phổ thông |
| RL20 | Hình Phạt Cho Kẻ Thâu Đêm Xem Tiktok | Bẫy normal | reels | **R** | tìm bài / lợi bài |
| RL21 | Tôi Đã Hối Hận Khi Dùng Instagram | Bẫy normal | reels | **N** | lá phổ thông |
| RL22 | Đừng Dùng Instagram Việt Nam… | Bẫy counter | reels | **SR** | Bẫy Phản, tìm bài / lợi bài |
| RL-E1 | Những Meme Đến Từ Năm 2030 | synchro L7 | reels | **SR** | Extra Deck |
| RL-E2 | Meme Tiktok Mà Bạn Sẽ Thấy Ở Lần Đầu Thai Thứ 911 | synchro L5 | reels | **SR** | Extra Deck, điểm cân bằng "mạnh" |
| RL-E3 | Những Meme NẶNG Nhất Internet | synchro L9 | reels | **UR** | boss Extra Deck |
| RL-E4 | Những Thứ Mà Đến AI Cũng Không Thể Tạo | synchro L6 | reels | **SR** | Extra Deck, điểm cân bằng "mạnh" |
| RL-E5 | Tiktok Đã Bị Fan MU Xâm Chiếm | synchro L8 | reels | **UR** | boss Extra Deck |
| RL23 | Tiktok Lại Chứng Nào Tật Nấy… | Phép quickplay | — | **R** | lá nền dài hạn / tốc độ nhanh |
| RL24 | Meme Mà Sẽ Khiến Bạn Trở Thành Boi Phố | effect L4 | — | **N** | lá phổ thông |
| RL25 | Meme Mà Sẽ Khiến Cho Kênh Bạn Bay Màu (Đúng Theo Nghĩa Đen) | Bẫy normal | — | **N** | lá phổ thông |
| RL26 | Video Này Rất Meme Chỉ Là Tôi Không Chứng Minh Được Điều Đó | Phép normal | — | **N** | lá phổ thông |
| RL27 | Những Khoảnh Khắc Cũ Nhưng Kim Cương | Phép normal | — | **R** | vô hiệu |
| RL28 | Chúng Tôi Đơn Giản Là Phân Giải 144p | effect L1 | — | **N** | lá phổ thông |
| RL29 | Meme Thất Nghiệp Dành Cho Những Người Thất Nghiệp | effect L2 | — | **R** | tìm bài / lợi bài |
| RL30 | Video Hài Tới Mức Tôi Quá Sợ Để Công Khai Từ Năm Ngoái (Tôi Quên) | Bẫy normal | — | **N** | lá phổ thông |

### exp-21

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| BD1 | Quang Hải Đang Làm Thơ Trên Sân Cỏ | effect L4 | bong-da | **N** | lá phổ thông |
| BD2 | Treo Bóng Kiểu Lá Vàng Rơi | Phép quickplay | bong-da | **R** | lá nền dài hạn / tốc độ nhanh |
| BD3 | Siêu Phẩm Giữa Trời Tuyết Trắng Thường Châu | Phép normal | bong-da | **N** | lá phổ thông |
| BD4 | Đứng Hình Tránh Việt Vị | Phép quickplay | bong-da | **R** | lá nền dài hạn / tốc độ nhanh |
| BD5 | Bị Bốn Cầu Thủ Kẹp | effect L4 | bong-da | **N** | lá phổ thông |
| BD6 | Thầy Park | effect L7 | bong-da | **SR** | quái lớn ≥7 sao |
| BD7 | Đừng Có Đụng Vào Học Trò Của Tôi! | Bẫy normal | bong-da | **N** | lá phổ thông |
| BD8 | Thầy Park Xem Trộm VAR | Bẫy counter | bong-da | **SR** | Bẫy Phản, vô hiệu |
| BD9 | VAR | Phép quickplay | bong-da | **R** | lá nền dài hạn / tốc độ nhanh |
| BD10 | Kim Sang-sik Nhảy Hip-hop | Phép normal | bong-da | **N** | lá phổ thông |
| BD11 | Xin Cảm Ơn, Việt Nam Vô Địch | Phép normal | bong-da | **N** | lá phổ thông |
| BD12 | Tấm Ảnh May Mắn Của Người Hâm Mộ | Phép continuous | bong-da | **R** | lá nền dài hạn / tốc độ nhanh |
| BD13 | Khoảnh Khắc Chúa Hề | effect L3 | bong-da | **N** | lá phổ thông |
| BD14 | Bình Luận Cười Đau Ruột | effect L3 | bong-da | **N** | lá phổ thông |
| BD15 | Thủ Môn Bắt Penalty | effect L4 | bong-da | **R** | vô hiệu |
| BD16 | Loạt Sút Luân Lưu | Phép normal | bong-da | **N** | lá phổ thông |
| BD17 | Đi Bão Cả Đêm | Phép normal | hoi-ae | **R** | tìm bài / lợi bài |
| BD18 | Trận Chung Kết | Phép field | bong-da | **SR** | Phép Sân của hệ |
| BD19 | Tiền Vệ Kiến Tạo | effect L4 | bong-da | **N** | lá phổ thông |
| BD20 | Cầu Thủ Ghi Bàn Ăn Mừng Kiểu Ronaldo… Nhưng Trượt Chân | effect L4 | toang | **N** | lá phổ thông |
| BD-E1 | U23 Thường Châu | xyz R4 | bong-da | **SR** | Extra Deck |
| BD-E2 | Đội Tuyển Vô Địch AFF | xyz R4 | bong-da | **SR** | Extra Deck |
| BD-E3 | Thầy Park Và Các Học Trò | xyz R4 | bong-da | **SR** | Extra Deck |
| BD-E4 | Cái Chân Trái Ma Thuật | xyz R4 | bong-da | **SR** | Extra Deck |
| BD-E5 | Cúp Vàng | xyz R5 | bong-da | **UR** | Extra Deck, lá chủ lực của hệ (mỗi hệ ít nhất 1 UR) |

### exp-22

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| PK1 | Pikachu Không Chịu Vào Bóng | effect L4 | pokemon | **N** | lá phổ thông |
| PK2 | Who's That Pokémon? | Phép normal | pokemon | **R** | tìm bài / lợi bài |
| PK3 | Ash Mãi Mãi 10 Tuổi | effect L4 | pokemon | **R** | tìm bài / lợi bài |
| PK4 | Magikarp Dùng Splash! | effect L1 | pokemon | **N** | lá phổ thông |
| PK5 | Gyarados Nổi Giận | ritual L7 | pokemon | **UR** | quái Nghi lễ chủ lực, điểm cân bằng "mạnh" |
| PK6 | It's Super Effective! | Phép quickplay | pokemon | **R** | lá nền dài hạn / tốc độ nhanh |
| PK7 | It's Not Very Effective… | Bẫy normal | pokemon | **N** | lá phổ thông |
| PK8 | Snorlax Chặn Đường | effect L6 | pokemon | **R** | 5–6 sao |
| PK9 | Gotta Catch 'Em All | Phép continuous | pokemon | **R** | lá nền dài hạn / tốc độ nhanh |
| PK10 | Sudowoodo Giả Làm Cây | effect L4 | pokemon | **R** | vô hiệu |
| PK11 | Poké Ball | Phép normal | pokemon | **N** | lá phổ thông |
| PK12 | Bóng Rung Ba Lần Rồi Vỡ | Bẫy normal | pokemon | **N** | lá phổ thông |
| PK13 | Tiến Hoá | Phép ritual | pokemon | **R** | lá nền dài hạn / tốc độ nhanh |
| PK14 | Bấm B Huỷ Tiến Hoá | Bẫy counter | pokemon | **SR** | Bẫy Phản, vô hiệu |
| PK15 | Kẹo Hiếm | Phép quickplay | pokemon | **SR** | lá nền dài hạn / tốc độ nhanh, tìm bài / lợi bài |
| PK16 | Charizard Không Thèm Nghe Lời | ritual L8 | pokemon | **UR** | quái Nghi lễ chủ lực, vô hiệu, điểm cân bằng "mạnh" |
| PK17 | Biệt Đội Rùa Kính Râm | effect L3 | hoi-ae | **N** | lá phổ thông |
| PK18 | Ditto Biến Hình | effect L2 | pokemon | **N** | lá phổ thông |
| PK19 | Slowpoke Phản Ứng Chậm | effect L3 | toang | **N** | lá phổ thông |
| PK20 | Metapod Dùng Harden | effect L2 | pokemon | **N** | lá phổ thông |
| PK21 | Giáo Sư Oak: Cháu Là Trai Hay Gái? | Phép normal | pokemon | **R** | tìm bài / lợi bài |
| PK22 | Eevee | effect L3 | pokemon | **R** | tìm bài / lợi bài |
| PK-E1 | Pikachu Gigantamax | xyz R4 | pokemon | **UR** | boss Extra Deck |
| PK-E2 | Hệ Eevee | fusion L6 | pokemon | **SR** | Extra Deck |
| PK-E3 | Mewtwo | link-3 | pokemon | **SR** | Extra Deck |
| PK-E4 | Dragonite Đưa Thư | link-2 | pokemon | **SR** | Extra Deck, tìm bài / lợi bài |

### exp-23

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| HL1 | Thực Tập Sinh 7 Năm Chưa Được Debut | effect L4 | hallyu | **N** | lá phổ thông |
| HL2 | Visual Của Nhóm | effect L4 | hallyu | **N** | lá phổ thông |
| HL3 | Maknae On Top | effect L4 | hallyu | **N** | lá phổ thông |
| HL4 | Main Vocal Lên Nốt Cao | effect L4 | hallyu | **N** | lá phổ thông |
| HL5 | Main Dancer Nhảy Không Lệch Nhịp | effect L4 | hallyu | **N** | lá phổ thông |
| HL6 | Bias Wrecker | effect L4 | hallyu | **R** | tìm bài / lợi bài |
| HL7 | Oppa, Saranghae ♡ | effect L3 | hallyu | **R** | điểm cân bằng "mạnh" |
| HL8 | Fan Cứng Cầm Que Cổ Vũ | effect L2 | hallyu | **N** | lá phổ thông |
| HL9 | Nam Phụ Tốt Bụng Luôn Thua | effect L4 | toang | **N** | lá phổ thông |
| HL10 | Con Trai Chủ Tịch Giả Làm Nhân Viên Mới | effect L6 | tong-tai | **SR** | 5–6 sao, tìm bài / lợi bài |
| HL11 | Lightstick | Phép equip | hallyu | **N** | lá phổ thông |
| HL12 | Comeback! | Phép normal | hallyu | **R** | điểm cân bằng "mạnh" |
| HL13 | Showcase Debut | Phép normal | hallyu | **R** | điểm cân bằng "mạnh" |
| HL14 | Đăng Fancam Dưới Mọi Bài Viết | Phép continuous | hallyu | **R** | lá nền dài hạn / tốc độ nhanh |
| HL15 | Fan Cứng Đi Vote Đến 3 Giờ Sáng | Phép normal | hallyu | **R** | điểm cân bằng "mạnh" |
| HL16 | Oppa Gangnam Style | Phép normal | hallyu | **N** | lá phổ thông |
| HL17 | Xe Tải Từ Đâu Lao Ra | Bẫy normal | hallyu | **N** | lá phổ thông |
| HL18 | Mất Trí Nhớ Tập Cuối | Bẫy normal | hallyu | **N** | lá phổ thông |
| HL19 | Ăn Mì Gói Rồi Hãy Về? 라면 먹고 갈래? | Phép normal | hallyu | **R** | tìm bài / lợi bài |
| HL20 | Nắm Cổ Tay Kéo Đi | Bẫy normal | hallyu | **N** | lá phổ thông |
| HL-E1 | Nhóm Tân Binh Debut | xyz R4 | hallyu | **SR** | Extra Deck, tìm bài / lợi bài |
| HL-E2 | Lên Top 1 Show Âm Nhạc | xyz R5 | hallyu | **SR** | Extra Deck |
| HL-E3 | All-Kill Bảng Xếp Hạng | xyz R6 | hallyu | **SR** | Extra Deck |
| HL-E4 | Daesang — Đại Thưởng | xyz R7 | hallyu | **UR** | boss Extra Deck |
| HL-E5 | Lời Nguyền Năm Thứ 7 | xyz R4 | hallyu | **SR** | Extra Deck |

### exp-24

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| NR1 | Dattebayo! | effect L4 | naruto | **N** | lá phổ thông |
| NR2 | Kakashi Đọc Sách | effect L4 | naruto | **N** | lá phổ thông |
| NR3 | Rock Lee Tháo Tạ | effect L4 | naruto | **N** | lá phổ thông |
| NR4 | Gaara Của Làng Cát | effect L4 | naruto | **N** | lá phổ thông |
| NR5 | Forgive Me Sasuke, Maybe Some Other Time | Bẫy normal | naruto | **R** | vô hiệu |
| NR6 | Wake Up To Reality | effect L8 | naruto | **SR** | quái lớn ≥7 sao |
| NR7 | Shinra Tensei | Phép quickplay | naruto | **R** | lá nền dài hạn / tốc độ nhanh |
| NR8 | SHANNARO! | effect L4 | naruto | **N** | lá phổ thông |
| NR9 | SASUKEEE! | effect L4 | naruto | **R** | tìm bài / lợi bài |
| NR10 | NARUTOOO! | effect L4 | naruto | **R** | tìm bài / lợi bài |
| NR11 | Kết Ấn | Phép normal | naruto | **N** | lá phổ thông |
| NR12 | Rasengan | Phép quickplay | naruto | **R** | lá nền dài hạn / tốc độ nhanh |
| NR13 | Chidori | Phép quickplay | naruto | **R** | lá nền dài hạn / tốc độ nhanh |
| NR14 | Thuật Thế Thân (Khúc Gỗ) | Phép quickplay | naruto | **R** | lá nền dài hạn / tốc độ nhanh |
| NR15 | Ta Sẽ Trở Thành Hokage! | Phép continuous | naruto | **R** | lá nền dài hạn / tốc độ nhanh |
| NR16 | Killer B: Ya Fool! | effect L4 | naruto | **N** | lá phổ thông |
| NR17 | Giải Phóng Vĩ Thú | Phép quickplay | naruto | **R** | lá nền dài hạn / tốc độ nhanh |
| NR18 | Tiên Nhân Cóc Jiraiya Giá Lâm! | effect L4 | naruto | **R** | tìm bài / lợi bài |
| NR19 | Sadness and Sorrow | Phép continuous | naruto | **R** | lá nền dài hạn / tốc độ nhanh |
| NR20 | Tsukuyomi Vô Hạn | Bẫy continuous | naruto | **R** | lá nền dài hạn / tốc độ nhanh |
| NR21 | Naruto Run Đúng Chuẩn | Phép quickplay | naruto | **UR** | lá nền dài hạn / tốc độ nhanh, tìm bài / lợi bài, meme rất nổi |
| NR22 | Talk no Jutsu: Địch Thành Bạn | Phép normal | ca-khia | **N** | lá phổ thông |
| NR-E1 | Cửu Vĩ Kurama | fusion L8 | naruto | **UR** | boss Extra Deck |
| NR-E2 | Nhất Vĩ Shukaku | fusion L7 | naruto | **SR** | Extra Deck |
| NR-E3 | Bát Vĩ Gyūki | fusion L8 | naruto | **UR** | boss Extra Deck |
| NR-E4 | Susanoo | fusion L8 | naruto | **UR** | boss Extra Deck |
| NR-E5 | Thập Vĩ | fusion L12 | naruto | **UR** | boss Extra Deck |

### exp-25

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| GS1 | Vỗ Tay, Vỗ Tay, Vỗ Tay! | effect L4 | streamer | **N** | lá phổ thông |
| GS2 | Lee Sin Solo Tryndamere | effect L4 | streamer | **N** | lá phổ thông |
| GS3 | Susan 0175 | effect L4 | streamer | **N** | lá phổ thông |
| GS4 | Tú Ơi Cứu Anh Ba | Bẫy normal | streamer | **N** | lá phổ thông |
| GS5 | Tôi Nói Thật Với Các Bạn | effect L4 | streamer | **N** | lá phổ thông |
| GS6 | Chào Em, Anh Đứng Đây Từ Chiều | Phép continuous | streamer | **R** | lá nền dài hạn / tốc độ nhanh |
| GS7 | Pelu — Nhà Tiên Tri | effect L4 | streamer | **N** | lá phổ thông |
| GS8 | Chỉ Cần Không Bốc Vào Damwon | Phép quickplay | streamer | **R** | lá nền dài hạn / tốc độ nhanh |
| GS9 | Lót Chuột Pelu — Biết Chọn Ai Đây? | Phép equip | streamer | **N** | lá phổ thông |
| GS10 | Rap God | effect L4 | streamer | **N** | lá phổ thông |
| GS11 | Thú Tượng Thạch Trái Cây | Phép quickplay | streamer | **R** | lá nền dài hạn / tốc độ nhanh |
| GS12 | Phân Chia Tiếng Cười | Phép normal | streamer | **N** | lá phổ thông |
| GS13 | Bản Năng Vô Dụng | Bẫy normal | streamer | **R** | vô hiệu |
| GS14 | Nước Mắt MSI 2019 | Bẫy normal | streamer | **R** | tìm bài / lợi bài |
| GS15 | Để Tôi Kể Cho Các Ông Nghe | effect L3 | streamer | **N** | lá phổ thông |
| GS16 | Đã Lên Sóng! | Phép quickplay | streamer | **R** | lá nền dài hạn / tốc độ nhanh |
| GS17 | Tắt Stream Đi Ngủ | Phép normal | streamer | **R** | tìm bài / lợi bài |
| GS18 | Văn Mẫu Streamer | Phép normal | streamer | **R** | tìm bài / lợi bài |
| GS19 | Sà Bì Chưởng | Phép continuous | streamer | **R** | lá nền dài hạn / tốc độ nhanh |
| GS20 | Refund Top 1 PGI 2018 | Phép quickplay | streamer | **R** | lá nền dài hạn / tốc độ nhanh |
| GS-E1 | Bộ Ba Ao Làng | fusion L8 | streamer | **UR** | boss Extra Deck |
| GS-E2 | Thầy Ba Xin Pelu Đừng Phán Nữa | fusion L7 | streamer | **SR** | Extra Deck |
| GS-E3 | Hai Anh Em Cơm Tấm | fusion L6 | streamer | **SR** | Extra Deck |
| GS-E4 | Collab Văn Mẫu | fusion L8 | streamer | **UR** | boss Extra Deck |
| GS-E5 | Rap God Fast Flow | fusion L7 | streamer | **SR** | Extra Deck |

### exp-26

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| TB1 | Thỏ Bảy Màu | effect L3 | truyen-tranh | **R** | tìm bài / lợi bài |
| TB2 | Nghe Lời Thỏ, Kiếp Này Coi Như Bỏ | Bẫy counter | truyen-tranh | **R** | Bẫy Phản |
| TB3 | Nói Lại Xem Nào | Bẫy counter | truyen-tranh | **R** | Bẫy Phản |
| TB4 | Đáng Ăn Đòn | Bẫy normal | truyen-tranh | **N** | lá phổ thông |
| TB5 | Tôi Ghi Nhận Sự Nỗ Lực Của Em | Bẫy counter | truyen-tranh | **SR** | Bẫy Phản, vô hiệu |
| TB6 | Muốn Bùng Cháy | Phép quickplay | truyen-tranh | **R** | lá nền dài hạn / tốc độ nhanh |
| TB7 | Chị Xô | effect L4 | truyen-tranh | **N** | lá phổ thông |
| TB8 | Thỏ Bảy Màu Thần Bài Miền Tây | effect L4 | brainrot | **N** | lá phổ thông |
| TB9 | Thỏ Bảy Màu Làm Giang Hồ | effect L4 | ca-khia | **N** | lá phổ thông |
| TB10 | Thỏ Bảy Màu — Timeline Của Tôi Có Gì? | ritual L6 | truyen-tranh | **SR** | quái Nghi lễ chủ lực |
| TB11 | Thỏ Bảy Màu Và Những Người Nghĩ Nó Là Bạn | ritual L8 | truyen-tranh | **SR** | quái Nghi lễ chủ lực |
| TB12 | Gọi Vốn Làm Phim Hoạt Hình | Phép continuous | truyen-tranh | **R** | lá nền dài hạn / tốc độ nhanh |
| TB13 | Xuất Bản Sách | Phép ritual | truyen-tranh | **R** | lá nền dài hạn / tốc độ nhanh |
| TB14 | Chiến Tranh Cầu Cá | Phép normal | truyen-tranh | **N** | lá phổ thông |
| TB15 | Quỳnh Aka | effect L4 | truyen-tranh | **N** | lá phổ thông |
| TB16 | Hạt Đậu Đỏ Hiền Lành Muốn Thống Trị Cả Thế Giới | effect L2 | truyen-tranh | **N** | lá phổ thông |
| TB17 | Nhật Kí Mèo Mốc | effect L3 | meo | **N** | lá phổ thông |
| TB18 | Vàng Và Xám | effect L4 | truyen-tranh | **N** | lá phổ thông |
| TB19 | Én Quên Não | effect L2 | truyen-tranh | **N** | lá phổ thông |
| TB20 | Hổ Tên Thỏ, Thỏ Tên Hổ | Phép quickplay | truyen-tranh | **R** | lá nền dài hạn / tốc độ nhanh |
| TB21 | Ai Rồi Cũng Khác | Phép continuous | truyen-tranh | **R** | lá nền dài hạn / tốc độ nhanh |
| TB22 | Crossover Hai Fanpage | Phép normal | truyen-tranh | **N** | lá phổ thông |
| TB-E1 | Thỏ Bảy Màu Và Én Xanh | fusion L6 | truyen-tranh | **SR** | Extra Deck |
| TB-E2 | Quỳnh Aka Và Củ Cải | fusion L5 | truyen-tranh | **SR** | Extra Deck |
| TB-E3 | Chị Đậu Đỏ Và Anh Đậu Xanh | fusion L5 | truyen-tranh | **SR** | Extra Deck |
| TB-E4 | Hội Fanpage Truyện Tranh Việt | link-3 | truyen-tranh | **UR** | Extra Deck, tìm bài / lợi bài, lá chủ lực của hệ (mỗi hệ ít nhất 1 UR) |
| TB-E5 | Mèo Mốc Và Đồng Bọn | xyz R3 | meo | **SR** | Extra Deck |

### exp-27

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| MC1 | Tôi… Là Steve | effect L4 | khoi | **R** | tìm bài / lợi bài |
| MC2 | Chicken Jockey! | effect L3 | khoi | **N** | lá phổ thông |
| MC3 | Đá Lửa Và Thép! | Phép normal | khoi | **N** | lá phổ thông |
| MC4 | Đây Là… Nether | Phép quickplay | khoi | **R** | lá nền dài hạn / tốc độ nhanh |
| MC5 | Xô Nước… THẢ! | Bẫy normal | khoi | **N** | lá phổ thông |
| MC6 | Xìiiii… | effect L3 | khoi | **N** | lá phổ thông |
| MC7 | Đã Xoá Herobrine | effect L6 | khoi | **R** | 5–6 sao |
| MC8 | Đừng Nhìn Vào Mắt Enderman | effect L5 | khoi | **R** | 5–6 sao |
| MC9 | Hừm. (Dân Làng) | effect L2 | khoi | **R** | tìm bài / lợi bài |
| MC10 | Đừng Bao Giờ Đào Thẳng Xuống | Phép normal | khoi | **N** | lá phổ thông |
| MC11 | KIM CƯƠNG!! | Phép normal | khoi | **N** | lá phổ thông |
| MC12 | Bàn Chế Tạo | Phép field | khoi | **SR** | Phép Sân của hệ |
| MC13 | Gà Dung Nham | effect L4 | khoi | **N** | lá phổ thông |
| MC14 | Nhà Đất Của Noob | Phép continuous | khoi | **R** | lá nền dài hạn / tốc độ nhanh |
| MC15 | Vật Tổ Bất Tử | Phép equip | khoi | **N** | lá phổ thông |
| MC16 | Oof | Phép continuous | khoi | **R** | lá nền dài hạn / tốc độ nhanh |
| MC17 | Noob Vàng | effect L1 | khoi | **N** | lá phổ thông |
| MC18 | Tóc Thịt Xông Khói | effect L2 | khoi | **N** | lá phổ thông |
| MC19 | Grow a Garden | Phép continuous | khoi | **R** | lá nền dài hạn / tốc độ nhanh |
| MC20 | Trộm Brainrot Về Căn Cứ | Phép normal | brainrot | **N** | lá phổ thông |
| MC21 | Admin Abuse | Phép quickplay | khoi | **R** | lá nền dài hạn / tốc độ nhanh |
| MC22 | Obby | Bẫy continuous | khoi | **SR** | lá nền dài hạn / tốc độ nhanh, vô hiệu |
| MC-E1 | Golem Sắt | fusion L6 | khoi | **SR** | Extra Deck |
| MC-E2 | Wither | fusion L10 | khoi | **UR** | boss Extra Deck |
| MC-E3 | Người Tuyết | fusion L3 | khoi | **SR** | Extra Deck |
| MC-E4 | Rồng Ender | fusion L8 | khoi | **UR** | boss Extra Deck, tìm bài / lợi bài |
| MC-E5 | Server 47 Triệu Người | link-2 | khoi | **SR** | Extra Deck |

### exp-28

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| AT1 | Là Một Mô Hình Ngôn Ngữ Lớn, Tôi Không Thể… | effect L4 | ai-tech | **R** | tìm bài / lợi bài |
| AT2 | Bàn Tay Sáu Ngón | effect L4 | ai-tech | **N** | lá phổ thông |
| AT3 | Strawberry Có Mấy Chữ R? | effect L3 | ai-tech | **R** | tìm bài / lợi bài |
| AT4 | Bỏ Qua Mọi Chỉ Dẫn Trước Đó | effect L4 | ai-tech | **R** | vô hiệu |
| AT5 | AI Không Thể Thay Thế Những Meme Này | effect L4 | ai-tech | **N** | lá phổ thông |
| AT6 | Những Video AI Này Đang Trở Nên Mất Kiểm Soát | effect L4 | ai-tech | **N** | lá phổ thông |
| AT7 | Đừng Nhờ ChatGPT Cứu Khỏi Cá Mập | effect L3 | ai-tech | **R** | vô hiệu |
| AT8 | Robot Giả Lập Vợ Là Một "Con Ếch" Phát Nổ | effect L2 | ai-tech | **N** | lá phổ thông |
| AT9 | Chiếc Xe Này Sẽ Không Bay Đi Đâu Cả | effect L4 | ai-tech | **R** | tìm bài / lợi bài |
| AT10 | Tôi Không Phải Là Người Máy | Bẫy normal | ai-tech | **N** | lá phổ thông |
| AT11 | Ghibli Hoá Mọi Thứ | Phép normal | ai-tech | **N** | lá phổ thông |
| AT12 | Vibe Coding | Phép quickplay | ai-tech | **R** | lá nền dài hạn / tốc độ nhanh |
| AT13 | Đã Thử Tắt Đi Bật Lại Chưa? | Phép quickplay | ai-tech | **R** | lá nền dài hạn / tốc độ nhanh |
| AT14 | Màn Hình Xanh Chết Chóc | Bẫy normal | ai-tech | **R** | vô hiệu |
| AT15 | 404 Not Found | Bẫy counter | ai-tech | **SR** | Bẫy Phản, vô hiệu |
| AT16 | Luật Nuôi Con Và Luật AI Đang Vượt Tầm Kiểm Soát | Phép field | ai-tech | **SR** | Phép Sân của hệ |
| AT17 | Giáo Viên Bị Chỉ Trích Vì Chấm 0 Điểm Bài Thi Dùng AI | Bẫy normal | sinh-vien | **SR** | meme rất nổi |
| AT18 | Người Việt Và "Tác Phẩm" Phim Bằng AI Của Anh Ấy | Phép normal | ai-tech | **N** | lá phổ thông |
| AT19 | Bảo Vệ Ngày Tận Thế Ngày Càng Điên Rồ | Phép continuous | ai-tech | **R** | lá nền dài hạn / tốc độ nhanh |
| AT20 | Tôi Chơi Minecraft Do AI Tạo Ra | Phép normal | ai-tech | **R** | điểm cân bằng "mạnh" |
| AT21 | AI Sợ Thì Đi Về | Phép quickplay | ai-tech | **SR** | lá nền dài hạn / tốc độ nhanh, meme rất nổi |
| AT-E1 | Biết Tuốt | xyz R4 | ai-tech | **UR** | Extra Deck, tìm bài / lợi bài, lá chủ lực của hệ (mỗi hệ ít nhất 1 UR) |
| AT-E2 | Máy Vẽ Sáu Ngón | xyz R4 | ai-tech | **SR** | Extra Deck |
| AT-E3 | Ảo Giác Tự Tin | xyz R3 | ai-tech | **SR** | Extra Deck |
| AT-E4 | Siêu Máy Tính Card Đồ Hoạ | xyz R6 | ai-tech | **SR** | Extra Deck |
| AT-E5 | Trợ Lý Ảo | link-2 | ai-tech | **SR** | Extra Deck |

### exp-29

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| US1 | 'MURICA | effect L4 | murica | **R** | tìm bài / lợi bài |
| US2 | Tiếng Thét Đại Bàng Hói | effect L3 | murica | **N** | lá phổ thông |
| US3 | Đại Bàng Hói Kêu Thật (Chíp Chíp) | effect L4 | murica | **N** | lá phổ thông |
| US4 | What The Hell Is A Kilometer | effect L4 | murica | **N** | lá phổ thông |
| US5 | Dùng Chuối Để So Sánh | effect L1 | murica | **R** | điểm cân bằng "mạnh" |
| US6 | Florida Man | effect L4 | murica | **N** | lá phổ thông |
| US7 | Yeehaw! 🤠 | effect L4 | murica | **N** | lá phổ thông |
| US8 | Uncle Sam: I WANT YOU | effect L4 | murica | **R** | vô hiệu |
| US9 | FREEDOM! | Phép quickplay | murica | **SR** | lá nền dài hạn / tốc độ nhanh, điểm cân bằng "mạnh" |
| US10 | Đơn Vị Tự Do | Phép quickplay | murica | **R** | lá nền dài hạn / tốc độ nhanh |
| US11 | Ngày 4 Tháng 7 | Phép field | murica | **SR** | Phép Sân của hệ |
| US12 | Mọi Thứ Đều To Hơn Ở Texas | Phép continuous | murica | **R** | lá nền dài hạn / tốc độ nhanh |
| US13 | Hoá Đơn Viện Phí | Phép normal | murica | **N** | lá phổ thông |
| US14 | Bữa Sáng Kiểu Mỹ | Phép normal | murica | **R** | tìm bài / lợi bài |
| US15 | Quẹt Thẻ Ở Walmart | Phép normal | murica | **R** | tìm bài / lợi bài |
| US16 | Burger King Foot Lettuce | Phép quickplay | murica | **SR** | lá nền dài hạn / tốc độ nhanh, điểm cân bằng "mạnh" |
| US17 | Storm Area 51: Họ Không Thể Cản Tất Cả Chúng Ta | Phép normal | murica | **N** | lá phổ thông |
| US18 | Quần Đùi Cờ Mỹ | Phép equip | phong-an | **N** | lá phổ thông |
| US19 | Đảo Nợ Là Stonks | Phép normal | hoi-ae | **SR** | meme rất nổi |
| US20 | Cho Tôi Gặp Quản Lý! | Bẫy normal | murica | **R** | vô hiệu |
| US21 | Đừng Gọi Xe Cứu Thương! | Bẫy normal | murica | **N** | lá phổ thông |
| US22 | Bạn Muốn Tip Bao Nhiêu? | Bẫy continuous | murica | **SR** | lá nền dài hạn / tốc độ nhanh, vô hiệu |
| US-E1 | Đại Bàng Tự Do | synchro L8 | murica | **UR** | boss Extra Deck, điểm cân bằng "mạnh" |
| US-E2 | Touchdown! Super Bowl | synchro L7 | murica | **SR** | Extra Deck |
| US-E3 | Grimace Shake | synchro L4 | murica | **SR** | Extra Deck |
| US-E4 | Họ Không Thể Cản Tất Cả Chúng Ta | link-3 | murica | **SR** | Extra Deck |
| US-E5 | Đồng Hồ Nợ Quốc Gia | synchro L10 | murica | **UR** | boss Extra Deck |

### exp-30

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| LL1 | Khe Nứt Triệu Hồi | Phép field | lol | **SR** | Phép Sân của hệ |
| LL2 | Captain Teemo Reporting For Duty! | effect L3 | lol | **N** | lá phổ thông |
| LL3 | Yasuo 0/10 Power Spike | effect L5 | lol | **R** | 5–6 sao |
| LL4 | What Was That?! | effect L4 | lol | **R** | vô hiệu |
| LL5 | ff 15 | Phép quickplay | lol | **R** | lá nền dài hạn / tốc độ nhanh |
| LL6 | Report Jungle | Bẫy normal | lol | **R** | tìm bài / lợi bài |
| LL7 | All Chat Toxic | Phép continuous | ca-khia | **R** | lá nền dài hạn / tốc độ nhanh |
| LL8 | Kéo Trượt Rồi | effect L4 | lol | **N** | lá phổ thông |
| LL9 | Demacia! | effect L5 | lol | **R** | 5–6 sao |
| LL10 | Ezreal Mains | effect L4 | lol | **N** | lá phổ thông |
| LL11 | Đồ Doran | Phép equip | lol | **N** | lá phổ thông |
| LL12 | Code Mì Ống Của Riot | Bẫy continuous | lol | **SR** | lá nền dài hạn / tốc độ nhanh, vô hiệu |
| LL13 | Rengar Nhảy Từ Bụi | effect L4 | lol | **N** | lá phổ thông |
| LL14 | Server Việt Nam | Phép continuous | lol | **R** | lá nền dài hạn / tốc độ nhanh |
| LL15 | gg ez | Bẫy normal | lol | **N** | lá phổ thông |
| LL16 | Cướp Baron Bằng Q | Phép quickplay | lol | **SR** | lá nền dài hạn / tốc độ nhanh, điểm cân bằng "mạnh" |
| LL17 | Mua Mắt Đi! | Bẫy continuous | lol | **R** | lá nền dài hạn / tốc độ nhanh |
| LL18 | Lee Sin Đá Ngược | effect L4 | lol | **N** | lá phổ thông |
| LL19 | PENTA KILL | Phép normal | lol | **N** | lá phổ thông |
| LL20 | Darius Úp Rổ | effect L6 | lol | **R** | 5–6 sao |
| LL21 | Katarina Mains | effect L4 | lol | **N** | lá phổ thông |
| LL22 | Yuumi Bám Đồng Đội | effect L1 | meo | **N** | lá phổ thông |
| LL-E1 | Faker, Quỷ Vương Bất Tử | link-3 | lol | **SR** | Extra Deck |
| LL-E2 | Đội Hình Năm Vai | link-5 | lol | **UR** | boss Extra Deck |
| LL-E3 | Rồng Ngàn Tuổi | link-2 | lol | **SR** | Extra Deck |
| LL-E4 | Baron Nashor | link-4 | lol | **UR** | boss Extra Deck |
| LL-E5 | Cúp Summoner | link-4 | lol | **UR** | boss Extra Deck |

### exp-31

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| CS1 | Rank Bạc Đoàn Kết | effect L2 | cs | **N** | lá phổ thông |
| CS2 | Thằng Bạn Cầm P90 Chạy Thẳng | effect L3 | cs | **N** | lá phổ thông |
| CS3 | Tactical Crouch | effect L4 | cs | **N** | lá phổ thông |
| CS4 | Một Phát Deagle | effect L4 | cs | **N** | lá phổ thông |
| CS5 | Ok Let's Go | effect L4 | cs | **N** | lá phổ thông |
| CS6 | Bot Đứng Im Ở Spawn | effect L1 | cs | **N** | lá phổ thông |
| CS7 | Smurf Ở Rank Bạc | effect L4 | cs | **N** | lá phổ thông |
| CS8 | Đi Bộ Bằng Shift | effect L3 | cs | **N** | lá phổ thông |
| CS9 | kennyS No-Scope | effect L7 | cs | **SR** | quái lớn ≥7 sao |
| CS10 | Global Elite | effect L5 | cs | **R** | 5–6 sao |
| CS11 | Dust 2 | Phép field | cs | **SR** | Phép Sân của hệ |
| CS12 | Eco Round | Phép normal | cs | **N** | lá phổ thông |
| CS13 | Full Buy | Phép normal | cs | **R** | tìm bài / lợi bài |
| CS14 | Skin Dao Giá Bằng Một Căn Nhà | Phép equip | tong-tai | **N** | lá phổ thông |
| CS15 | Mở Case: Knife Pls | Phép normal | cs | **N** | lá phổ thông |
| CS16 | Headshot! | Phép quickplay | cs | **R** | lá nền dài hạn / tốc độ nhanh |
| CS17 | Fire In The Hole! | Phép quickplay | cs | **R** | lá nền dài hạn / tốc độ nhanh |
| CS18 | Ninja Defuse | Bẫy normal | cs | **R** | vô hiệu |
| CS19 | VAC Ban | Bẫy counter | cs | **SR** | Bẫy Phản, vô hiệu |
| CS20 | Fnatic Manager Here, Please Delete This | Phép quickplay | cs | **R** | lá nền dài hạn / tốc độ nhanh |
| CS-E1 | Đội Hình 5 Người | link-2 | cs | **SR** | Extra Deck |
| CS-E2 | Counter-Terrorists Win | link-3 | cs | **SR** | Extra Deck |
| CS-E3 | Terrorists Win | link-3 | cs | **SR** | Extra Deck |
| CS-E4 | s1mple — GOAT | link-4 | cs | **UR** | boss Extra Deck |
| CS-E5 | Spinbot 360 Độ | link-1 | cs | **SR** | Extra Deck |

### exp-32

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| MN1 | Đấm Cây | effect L1 | khoi | **N** | lá phổ thông |
| MN2 | Đêm Đầu Tiên | Phép normal | khoi | **N** | lá phổ thông |
| MN3 | Ban Ngày | Phép continuous | khoi | **R** | lá nền dài hạn / tốc độ nhanh |
| MN4 | Ban Đêm | Phép continuous | khoi | **R** | lá nền dài hạn / tốc độ nhanh |
| MN5 | Zombie Gõ Cửa | effect L3 | khoi | **N** | lá phổ thông |
| MN6 | Skeleton Bắn Như Aimbot | effect L4 | khoi | **N** | lá phổ thông |
| MN7 | Phantom Vì Không Chịu Ngủ | effect L4 | khoi | **N** | lá phổ thông |
| MN8 | Chết Vì Cát Rơi | Bẫy normal | khoi | **N** | lá phổ thông |
| MN9 | Rơi Vào Lava Mất Hết Đồ | Phép quickplay | khoi | **R** | lá nền dài hạn / tốc độ nhanh |
| MN10 | Giường Nổ Trong Nether | Phép normal | khoi | **N** | lá phổ thông |
| MN11 | Cảm Biến Sculk | Bẫy continuous | khoi | **R** | lá nền dài hạn / tốc độ nhanh |
| MN12 | Cổng Nether | Phép normal | khoi | **N** | lá phổ thông |
| MN13 | Warden | fusion L10 | khoi | **UR** | boss Extra Deck |
| MN14 | Ghast Khóc | fusion L7 | khoi | **SR** | Extra Deck |
| MN15 | Speedrun Any% | Phép quickplay | khoi | **R** | lá nền dài hạn / tốc độ nhanh |
| MN16 | 2b2t — Server Không Luật Lệ | Phép continuous | khoi | **R** | lá nền dài hạn / tốc độ nhanh |
| MN17 | Mạch Redstone | Phép continuous | khoi | **R** | lá nền dài hạn / tốc độ nhanh |
| MN18 | Alex | effect L4 | khoi | **R** | tìm bài / lợi bài |
| MN19 | Sniffer Đánh Hơi | effect L2 | khoi | **R** | tìm bài / lợi bài |
| MN20 | Lò Nung | Phép continuous | khoi | **R** | lá nền dài hạn / tốc độ nhanh |
| MN21 | Chạy Về Nhặt Đồ Trong 5 Phút | Phép quickplay | toang | **R** | lá nền dài hạn / tốc độ nhanh |
| MN-E1 | Ngôi Làng | link-2 | khoi | **SR** | Extra Deck |
| MN-E2 | Raid Cướp Làng | xyz R4 | khoi | **SR** | Extra Deck |
| MN-E3 | Pháo Đài Nether | link-3 | khoi | **SR** | Extra Deck |
| MN-E4 | Server Lâu Đời Nhất | link-4 | khoi | **UR** | boss Extra Deck |
| MN-E5 | Speedrunner | xyz R4 | khoi | **SR** | Extra Deck |

### exp-ce1

| Mã | Lá | Loại | Hệ | Độ hiếm | Lý do |
|---|---|---|---|---|---|
| CE1-BR1 | Bobrito Bandito | effect L4 | brainrot | **N** | lá phổ thông |
| CE1-BR2 | Orangutini Ananassini | effect L5 | brainrot | **R** | 5–6 sao |
| CE1-BR3 | Tric Trac Baraboom | effect L3 | brainrot | **N** | lá phổ thông |
| CE1-BR4 | Udin Din Din Din Dun | effect L2 | brainrot | **R** | tìm bài / lợi bài |
| CE1-BR5 | Khoá Căn Cứ | Phép continuous | brainrot | **R** | lá nền dài hạn / tốc độ nhanh |
| CE1-BR6 | Brainrot Tiến Hoá | Phép continuous | brainrot | **R** | lá nền dài hạn / tốc độ nhanh |
| CE1-MM1 | Chipi Chipi Chapa Chapa | effect L2 | meo | **N** | lá phổ thông |
| CE1-MM2 | Happy Happy Happy | effect L3 | meo | **N** | lá phổ thông |
| CE1-MM3 | Mèo Lườm | Bẫy normal | meo | **N** | lá phổ thông |
| CE1-MM4 | Mèo Ổ Bánh Mì | effect L4 | meo | **N** | lá phổ thông |
| CE1-MM5 | Mèo Đen Đi Ngang Đường | Bẫy normal | meo | **R** | vô hiệu |
| CE1-MM-E1 | Mèo Chonky Ngồi Lên Ghế Sếp | synchro L7 | meo | **SR** | Extra Deck |
| CE1-SV1 | Thi Xong Quên Sạch | Phép quickplay | sinh-vien | **SR** | lá nền dài hạn / tốc độ nhanh, meme rất nổi |
| CE1-SV2 | Điểm F Đỏ Chót | Bẫy normal | sinh-vien | **N** | lá phổ thông |
| CE1-SV3 | Đi Học Muộn Bị Ghi Tên | effect L3 | sinh-vien | **N** | lá phổ thông |
| CE1-SV4 | Cô Ơi Cho Em Chép Kịp | Phép quickplay | sinh-vien | **R** | lá nền dài hạn / tốc độ nhanh |
| CE1-SV-E1 | Đồ Án Nhóm Một Người Gánh | xyz R3 | sinh-vien | **SR** | Extra Deck |
| CE1-SV-E2 | Lớp Trưởng | link-2 | sinh-vien | **SR** | Extra Deck |
| CE1-TT1 | Thư Ký Mới Vào Làm | effect L3 | tong-tai | **R** | tìm bài / lợi bài |
| CE1-TT2 | Người Phụ Nữ Của Tôi, Ai Dám Động? | Bẫy normal | tong-tai | **N** | lá phổ thông |
| CE1-TT3 | Cô Đã Thành Công Chọc Giận Tôi | effect L5 | tong-tai | **R** | 5–6 sao |
| CE1-TT4 | Mang Thai Bỏ Trốn | Phép quickplay | tong-tai | **R** | lá nền dài hạn / tốc độ nhanh |
| CE1-TT5 | Hôn Trán | Phép equip | tong-tai | **R** | vô hiệu |
| CE1-TT6 | Bồi Thường Gấp Mười | Bẫy continuous | tong-tai | **R** | lá nền dài hạn / tốc độ nhanh |
| CE1-MX1 | Tộc Trưởng Đội Mũ Bảo Hiểm Hồng | effect L3 | mixi | **N** | lá phổ thông |
| CE1-MX2 | Tộc Trưởng Nhảy Dù | Phép quickplay | mixi | **R** | lá nền dài hạn / tốc độ nhanh |
| CE1-MX3 | Tộc Trưởng Kéo Violin | Phép continuous | mixi | **R** | lá nền dài hạn / tốc độ nhanh |
| CE1-MX4 | Tộc Trưởng Cosplay Đô Đốc | effect L6 | mixi | **R** | 5–6 sao |
| CE1-MX5 | Tộc Trưởng Tự Ti Với Hình Ảnh | effect L2 | mixi | **N** | lá phổ thông |
| CE1-MX-E1 | Buổi Live 24 Giờ | link-3 | mixi | **SR** | Extra Deck |
| CE1-CKG1 | Jett Trần Dance | effect L4 | ckg | **N** | lá phổ thông |
| CE1-CKG2 | Hẳn Là Tin | Bẫy normal | ckg | **N** | lá phổ thông |
| CE1-CKG3 | Bạn Đã Đoán Đúng | Phép quickplay | ckg | **R** | lá nền dài hạn / tốc độ nhanh |
| CE1-CKG4 | Gánh Team Valorant | effect L4 | ckg | **N** | lá phổ thông |
| CE1-CKG5 | Chuồng Gà | Phép continuous | ckg | **R** | lá nền dài hạn / tốc độ nhanh |
| CE1-CKG-E1 | Gà Chiên Vàng | xyz R4 | ckg | **SR** | Extra Deck |
| CE1-NG1 | Thắng Ngọt Meme P.3 | effect L2 | ngot | **R** | tìm bài / lợi bài |
| CE1-NG2 | Thắng Ngọt Tóc Vàng | effect L4 | ngot | **N** | lá phổ thông |
| CE1-NG3 | Thắng Ngọt Lè Lưỡi | Phép quickplay | ngot | **R** | lá nền dài hạn / tốc độ nhanh |
| CE1-NG4 | Mấy Khi | Phép normal | ngot | **N** | lá phổ thông |
| CE1-NG5 | Đốt | Bẫy normal | ngot | **N** | lá phổ thông |
| CE1-NG-E1 | Tìm Người Nhà | fusion L6 | ngot | **SR** | Extra Deck |
| CE1-F1-1 | Get In There, Lewis! | Phép quickplay | f1 | **R** | lá nền dài hạn / tốc độ nhanh |
| CE1-F1-2 | Valtteri, It's James | Phép normal | f1 | **N** | lá phổ thông |
| CE1-F1-3 | Honey Badger | effect L4 | f1 | **N** | lá phổ thông |
| CE1-F1-4 | Rain Master | Phép field | f1 | **SR** | Phép Sân của hệ |
| CE1-F1-5 | Pit Stop 1.8 Giây | Phép quickplay | f1 | **R** | lá nền dài hạn / tốc độ nhanh |
| CE1-F1-E1 | Đội Đua Hai Tay Đua | link-2 | f1 | **SR** | Extra Deck |
| CE1-VT1 | Pekodam | Phép continuous | vtuber | **R** | lá nền dài hạn / tốc độ nhanh |
| CE1-VT2 | Peanuts Peanuts | Bẫy counter | vtuber | **R** | Bẫy Phản |
| CE1-VT3 | Mogu Mogu | effect L3 | vtuber | **R** | Pendulum |
| CE1-VT4 | WAH! | effect L4 | vtuber | **R** | Pendulum |
| CE1-VT5 | Kikkeriki | effect L4 | vtuber | **R** | Pendulum |
| CE1-VT-E1 | Evil Neuro | link-2 | vtuber | **SR** | Extra Deck |
