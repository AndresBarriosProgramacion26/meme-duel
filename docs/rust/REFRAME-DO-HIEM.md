# Meme Duel · Nhìn khung nhận ra lá hiếm

> Ghi chú thiết kế ban đầu. [Thiết kế hiện tại](REFRAME-SOI-BAI.md) bổ sung nhũ trên tranh và thao tác nghiêng thẻ.

## “Bậc cao” có thể chỉ ba thứ

- **Card rarity** gắn với mã lá. Cùng là quái cấp 1, X2 bậc SR còn X6 bậc N.
- **Finish** gắn với từng bản sưu tầm. Hai bản cùng mã có thể khác độ bóng trong mục quay thẻ trên web.
- **Level** ảnh hưởng luật triệu hồi. Phép It’s over 9000 (Q10) và bẫy Skill issue (Q1) đều là UR dù không có cấp quái.

**Ưu tiên độ hiếm** để nhận ra thẻ bậc cao ngay trên sân. `arena/data/source.json` có N (Normal), R (Rare), SR (Super Rare) và UR (Ultra Rare). Ở bản demo, `Print.shader` quét vệt chéo qua cả ảnh khi lá có thể dùng. Bỏ vệt ấy vẫn có thể giữ đèn báo ở ô bài.

Trong Master Duel, [hướng dẫn mở gói](https://outof.games/realms/yugioh/guides/139-wip-which-packs-are-worth-your-gems-in-yu-gi-oh-master-duel/) cho biết chỉ SR và UR có thể có lớp phủ Royal. [Người chơi trên Steam](https://steamcommunity.com/sharedfiles/filedetails/?id=2727580785) mô tả bản Glossy có viền bạc, bản Royal óng nhiều màu. Đây là gợi ý về chất liệu. Chưa có căn cứ thêm bậc trên UR.

## Tám thuật ngữ theo thứ tự ưu tiên

| Thuật ngữ và nguồn | Nghĩa | Việc đề nghị thử |
| --- | --- | --- |
| [Layer mask](https://helpx.adobe.com/photoshop/desktop/create-masks/layer-masks/add-layer-masks.html) · Photoshop | Mặt nạ giới hạn vùng hiện hiệu ứng. | Chỉ trang trí viền ngoài, chừa ảnh, chữ và mũi tên Link. |
| [Card rarity](https://outof.games/realms/yugioh/guides/137-wip-how-to-craft-cards-in-yu-gi-oh-master-duel/) · Master Duel | Bậc hiếm của lá. | Đặt cạnh nhau MM-03 (N), MM-05 (R), MM-01 (SR) và MM-E1 (UR). |
| [Finish](https://www.konami.com/games/us/en/topics/3287/) · Konami | Kiểu hoàn thiện bề mặt. | Giữ nguyên bậc UR khi thử các kiểu ánh trên khung. |
| [Level](https://img.yugioh-card.com/en/downloads/rulebook/SD_RuleBook_EN_10.pdf) · Luật thẻ bài | Cấp quái thể hiện bằng sao. | Giữ nguyên cấp, hạng Xyz và chỉ số Link. |
| [Embossed foil](https://www.yugioh-card.com/en/about/new-to-ygo/) · Thẻ giấy Konami | Nhũ dập nổi tạo gờ bắt sáng. | Thử một nét nổi ở góc SR và hai nét ở UR. |
| [Iridescence](https://github.com/KhronosGroup/glTF/blob/main/extensions/2.0/Khronos/KHR_materials_iridescence/README.md) · Khronos | Sắc óng thay đổi theo góc nhìn và ánh sáng. | Thử viền UR đổi sắc nhẹ khi nghiêng lá. |
| [Use of Color](https://www.w3.org/WAI/WCAG22/Understanding/use-of-color.html) · W3C | Có thêm dấu hiệu ngoài màu sắc. | Xem ảnh xám, thử phân biệt SR và UR lúc thu nhỏ. |
| [Reduced motion](https://www.w3.org/WAI/WCAG22/Techniques/css/C39) · W3C | Cho phép giảm chuyển động trang trí. | Bật Giảm chuyển động và kiểm dấu góc khi khung đứng yên. |

**Từ nghề in**, mượn nét dập nổi. Trên màn hình phẳng, nét ấy cần đủ rõ khi thu nhỏ. **Từ thiết kế web dễ tiếp cận**, mượn cách dùng cả hình và màu. Trên sân còn cần tách dấu hiếm khỏi tín hiệu được phép ra bài.

**Dễ sót nhất là lá úp.** Dấu hiếm ở cạnh hay bóng đổ có thể tiết lộ bài kín.

## Giao việc

> Bỏ vệt quét qua mặt bài cả khi chọn và khi lá di chuyển. Thử khung riêng cho SR và UR, giữ N và R làm mốc. So lúc cầm trên tay, đặt trên sân và phóng to. Giữ trọn câu đùa, sáu ảnh X1–X6, màu loại bài và tín hiệu chọn ô. Kiểm từ phía đối thủ để mọi lá úp có cùng mặt lưng.

## Kết quả kiểm tra ngày 16/12

- Bỏ lớp quét chéo trên mặt bài. N và R giữ bản in. SR có viền bạc lam khắc nét, UR có hai đường vàng và dải màu ở giữa. Hiệu ứng lúc ra bài nằm ngoài góc. Bật Giảm chuyển động để giữ viền tĩnh.
- Bản Windows dùng chung shader cho mặt 3D và hai khung 2D. `check-player.ps1 -Scenario impact` kiểm riêng phần trong suốt giữa khung, vùng viền, mặt úp, lúc lật, chồng mộ và hai ảnh cận cảnh MM-01, MM-E1. Ảnh căn riêng và ảnh so gốc vẫn là hai lớp dữ liệu tách biệt.
- Bản web nhận danh sách bậc từ `node scripts/arena/export.mjs`. So theo mã lá cố định. Kiểm lại các bộ lọc bằng `node scripts/arena/check-held-web.mjs dist-pages` sau khi dựng Pages. `node design/gacha/check-opening.mjs` kiểm trường hợp lật nhanh hai UR, bỏ qua khi đang xem và thao tác bàn phím.
- Độ hiếm chỉ ảnh hưởng cách trình bày. Cấp, hạng, điều kiện triệu hồi và sức mạnh của lá giữ nguyên.
