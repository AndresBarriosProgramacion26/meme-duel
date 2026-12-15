# Meme Duel · Nhìn ra trò chơi, đọc được nước đi

| Nếu gặp tình huống này… | Phần cần xem lại |
|---|---|
| Che tên game đi thì khó nhận ra lưng bài và linh thú thuộc cùng một trò. | **Visual identity** · Bộ nhận diện gắn logo, màu, chữ và nhân vật với Meme Duel. |
| Biết mình cần đánh lá nào nhưng tay bài, bảng lệnh hoặc linh thú che ô đích. | **Board layout** · Bố trí lại bàn, góc nhìn và khoảng trống quanh vùng đánh. |
| Đóng chi tiết một lá rồi mất dấu bộ đang xem. | **Navigation** · Thiết kế đường đi giữa các màn hình. |

**Ưu tiên xây hệ giao diện dùng chung.** Trong ba ảnh cắt, nhãn bộ bài và hình thoi trang trí dễ bị hiểu thành chỉ số. Cần thống nhất cách phân biệt thông tin sưu tầm với luật chơi.

## Hai thanh cạnh Stonks dùng làm gì?

- **Cả hai là viền trang trí.** Thanh trái mang nhãn **SR** cho biết độ hiếm của Stonks. Thanh phải có [hình thoi hai mắt](../../arena/brand/mark.svg) của Meme Duel và ba hình thoi nhỏ làm họa tiết. Chúng không đếm lượt, năng lượng hay số lần dùng phép.
- **MÈO MEME** trong ảnh riêng là tên bộ. Lá mèo ở mẫu mới có tên **Mèo “Hả?”**. Đưa tên bộ vào bộ lọc và độ hiếm vào phần chi tiết sưu tầm.
- [Mẫu lá bài hiện tại](../../arena/print/card.js) đã bỏ hai viền dọc. Góc trên dùng sao kèm cấp cho Quái, tia chớp cho Phép và dấu cảnh báo cho Bẫy. Dòng dưới tranh ghi rõ loại. Chân bài ghi ATK và DEF, riêng Link thay DEF bằng mũi tên. Phép và Bẫy ghi tốc độ.

## Mười thuật ngữ theo mức ảnh hưởng đến bản dựng

| Hạng | Thuật ngữ và nghĩa | Việc giao cho nhóm |
|---|---|---|
| 1 | [Design system · NN/g](https://www.nngroup.com/articles/design-systems-101/) là bộ quy tắc và thành phần có thể dùng lại trên nhiều màn hình. | Cho kho bài, màn chọn linh thú và bàn đấu dùng chung trạng thái nút, kiểu chữ và cách báo lựa chọn. |
| 2 | [Visual hierarchy · NN/g](https://www.nngroup.com/articles/principles-visual-design/) là thứ tự mắt nhận thông tin theo mức quan trọng. | Lúc chọn mục tiêu, làm nổi lá nguồn, ô hợp lệ và lệnh xác nhận. Giảm độ nổi của linh thú và logo. |
| 3 | [Grid · IBM Carbon](https://carbondesignsystem.com/elements/2x-grid/overview/) là lưới dùng để căn vùng nội dung và khoảng cách. | Trong [DuelStage](../../unity/MemeDuel/Assets/Scripts/Studio/DuelStage.cs), giữ hai hàng năm ô mỗi bên và hai ô chung ở giữa. Kiểm vùng bấm sau khi chiếu bàn 3D lên màn hình, kể cả lúc lá xoay ngang. |
| 4 | [Navigation · NN/g](https://www.nngroup.com/articles/ia-vs-navigation/) gồm các thành phần giúp người chơi tìm đến thông tin và chức năng cần dùng. | Dùng `Tab` và `Page` của [DuelGui](../../unity/MemeDuel/Assets/Scripts/Client/DuelGui.cs). Khi đóng chi tiết, trả về đúng bộ lọc, trang và lá vừa chọn. |
| 5 | [Progressive disclosure · NN/g](https://www.nngroup.com/articles/progressive-disclosure/) đưa thông tin ít dùng vào lớp chi tiết mở theo yêu cầu. | Đặt SR ở phần chi tiết. Hiện ngay chi phí, nguyên liệu và mục tiêu trước khi người chơi xác nhận triệu hồi. |
| 6 | [Color tokens · IBM Carbon](https://carbondesignsystem.com/elements/color/overview/) là tên màu theo vai trò, dùng chung khi đổi giao diện. | Tách màu phe của `Swatch.Team` khỏi màu loại lá. Dùng bạc hà cho mình, hồng cho đối thủ, vàng cho lệnh chính. |
| 7 | [Use of Color · W3C](https://www.w3.org/WAI/WCAG22/Understanding/use-of-color.html) yêu cầu có dấu hiệu khác ngoài màu để truyền đạt thông tin. | Gắn nhãn “Bạn” và “Đối thủ”. Ô hợp lệ có viền, ô đã chọn có thêm dấu góc. Thử với Stonks nằm bên đối thủ. |
| 8 | [Type scale · IBM](https://www.ibm.com/design/language/typography/type-scale/) là dãy cỡ chữ và chiều cao dòng có quan hệ nhất quán. | Dùng Be Vietnam Pro đứng cho hiệu ứng, ExtraBold cho nút, Black Italic cho tựa. Dành Barlow Condensed cho số ngắn. Kiểm dấu ở “Hoàng Thượng”. |
| 9 | [Contrast (Minimum) · W3C](https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum.html) quy định độ tương phản tối thiểu giữa chữ và nền. | Lấy 4,5:1 cho chữ thường và 3:1 cho chữ lớn làm mốc tham khảo. Kiểm cả lúc cổng phát sáng dưới bảng lệnh. |
| 10 | [Animation from Interactions · W3C](https://www.w3.org/WAI/WCAG22/Understanding/animation-from-interactions.html) cho phép tắt chuyển động do thao tác kích hoạt nếu chuyển động đó không thiết yếu. | Với chế độ giảm chuyển động, giữ tên lá, ô đáp và tín hiệu trả quyền chơi dù bỏ cảnh xoay cổng. |

## Hai lĩnh vực gần

- **Dàn trang tạp chí** dùng *Grid* và *Type scale* để người đọc nhận ra các mục quen thuộc. Trên bàn 3D, lá bài thu nhỏ theo phối cảnh. Cần mở được bản dễ đọc và giữ trọn chữ nằm trong tranh meme, nhất là chữ cuối trong Stonks.
- **Đồ họa truyền hình thể thao** dùng *Visual hierarchy* và *Color tokens* để theo dõi hai phe khi hình nền thay đổi. Người chơi còn phải bấm vào sân. Bảng điểm và phản ứng của Mướp cần tránh cả vùng bấm.

## Ba việc dễ bỏ sót

1. **Thu nhỏ logo.** [Bộ nhận diện](../../arena/brand/identity.html) quy định [bản ngang](../../arena/brand/meme-duel.svg) cho thanh điều hướng, [bản hai dòng](../../arena/brand/meme-duel-stack.svg) cho màn mở đầu. Chừa ít nhất nửa chiều cao chữ E. Dưới 100 px dùng [biểu tượng hai lá lệch](../../arena/brand/duo.svg), dưới 32 px giữ hình thoi hai mắt.
2. **Đo đúng nền.** Với màu đặc, chữ Đêm `#070F2B` trên Vàng `#FFE339` đạt khoảng **14,65:1**. Chữ Kem `#FFF9EA` trên cùng nền chỉ khoảng **1,23:1**. Dùng chữ Đêm cho nút vàng. Cần đo lại trên ảnh game sau khi ghép hiệu ứng.
3. **Đồng bộ bản xem trước.** So chỉ số trên ảnh mẫu với dữ liệu Rust vừa xuất. Với Hoàng Thượng, lấy `c.atk` thay cho chỉ số cũ trong `c.original.atk`.

**Cách kiểm trong trận.** Cho đối thủ kích hoạt Stonks khi mình có thể đáp trả. Xem ảnh màn hình ở thang xám, kiểm xem còn nhận ra chủ lá, loại lá và lệnh đang chọn không. Lặp lại trên cả hai nền bàn, lần lượt với Mướp, Bit, Yuzu và Quạc. Với lá Quái, thử cả tư thế công và thủ để kiểm tra vùng bấm.

Các mốc W3C chỉ dùng để tham khảo thiết kế. Đây là đề xuất kiểm tra trong Unity.

## Bản giao việc

**Tiếng Việt** — Làm lại giao diện Meme Duel theo một hệ thống thống nhất từ kho bài đến bàn 3D. Giữ chất meme toàn cầu bằng tranh rõ ý, chữ dễ đọc và phản ứng ngắn của linh thú. Bỏ hai viền trang trí, giữ độ hiếm ở phần sưu tầm. Cho người chơi nhận ra lượt, chọn lá, thấy mục tiêu và kiểm chi phí trước khi ra lệnh. Triệu hồi 2D theo ba nhịp báo hiệu, lộ diện, trả lượt. Giữ bàn cũ làm nền tùy chọn với cùng vùng bấm và điều hướng.

**English brief** — Build one design system for Meme Duel’s collection and 3D arena. Preserve the visual joke in each meme. Remove decorative side rails and keep rarity in collection details. Make turn ownership, legal targets and costs clear before confirmation. Stage 2D summons in three beats with a cue, a reveal and a return to play. Keep both board skins consistent in navigation and hit areas. Offer reduced motion with the same gameplay cues.
