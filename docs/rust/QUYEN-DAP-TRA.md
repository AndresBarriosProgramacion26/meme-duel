# Có thể chọn dùng hiệu ứng trong lượt đối thủ không?

**Có, trong ván thường.** Khi bảng bên phải ghi **Bạn có thể đáp trả**, bạn có hai lựa chọn. Nếu chưa muốn dùng lá, bấm **Không đáp trả**. Nếu muốn dùng, chọn lá trong **ĐÁP TRẢ NGAY** rồi bấm **Đáp trả từ sân** hoặc **Đáp trả từ tay** tùy nguồn lá.

## Thử nhìn đúng một đòn đánh

Ở lượt 2, đối thủ dùng **Counter-Terrorists Win** có 3.000 công để đánh **Cứu** có 1.100 công ở ô quái 3 của bạn. Bên phải hiện **Nghỉ việc**, một phép nhanh đã úp ở ô hỗ trợ 1. Lúc này cả hai bên có 8.000 LP. Việc bấm tên lá chỉ mở lệnh. Bạn vẫn có thể đổi ý.

- **Chọn Nghỉ việc → Đáp trả từ sân.** Ở tình huống này bạn đưa **Cứu** về tay, rút **Toang rồi** và đưa **Nghỉ việc** xuống mộ. Đòn đánh mất mục tiêu. Bạn vẫn còn **8.000 LP**.
- **Chọn Không đáp trả.** Bạn giữ **Nghỉ việc** úp trên sân. **Cứu** bị phá và bạn mất 1.900 LP, còn **6.100 LP**. Bạn chỉ từ chối cơ hội này. Ở cả hai nhánh, đối thủ đã dùng đòn và tiếp tục lượt.

`InteractionAudit.cs` dòng 267–282 kiểm tra đúng lúc `Board.active == 1`, `Board.actor == 0`, chuỗi mở và có lệnh `pass`. Ca này kiểm tra mở trạng thái sân rồi trở lại và thực hiện nhánh dùng lá. Trong `MovieAudit.cs`, `ResponseMovie` kiểm cả hai lệnh từ cùng 14 nước đầu của Toang gặp CS, hạt giống 35, máy cấp 1. Dùng `scripts/arena/movie.ps1 -Take response` trên bản dựng có bài thử này. `ActionRail.cs` dòng 120–154, 185–228 vẽ bảng chọn. `Decisions.cs` dòng 284–287 đặt tên lệnh. Nghỉ việc là phép nhanh TG-20, hiệu ứng `Wind` ở `skills.rs` dòng 142.

## Ba điều dễ nhầm

**Lượt và quyền đáp trả** có thể thuộc hai người khác nhau. Theo `choices.rs` dòng 197–272, lá úp phải qua lượt đặt và đáp ứng điều kiện. Một số lá cho dùng từ tay trong lượt đối thủ khi bạn không có quái. Chỉ khi có ít nhất một phản ứng hợp lệ mới có thêm lựa chọn bỏ qua.

**Chọn dùng hay bỏ qua** diễn ra ngay trên bàn. Người chơi không cần bật cài đặt nào. `resolve.rs` dòng 157–192 và 356–360 xử lý chuỗi ngay khi một bên chọn bỏ qua hoặc hết phản ứng hợp lệ. Các chế độ hỏi của Master Duel chỉ là tham khảo.

**Hiệu ứng tự áp dụng** không chờ lựa chọn. Chẳng hạn, Lấy đà của Swole Doge tự tăng 250 công đầu mỗi lượt của bạn, tối đa 1.000 công cộng dồn. Xem `skills.rs` dòng 98 và `resolve.rs` dòng 804.

Trong `arena/data/academy.json`, **bài 4** tập dùng Uno Reverse từ tay khi đối thủ đánh thẳng. **Bài 12** tập nối mắt xích thứ ba bằng Tay Chụm Kiểu Ý khi bạn đang gọi quái. Bài hướng dẫn yêu cầu làm đúng nước mẫu. Trong ván thường, bạn có quyền bỏ qua. Muốn so sánh hai kết quả có sẵn, bấm **Thử đáp trả** ở bài 12. Bài thử riêng đưa bạn vào lượt đối thủ, cho nối thêm Phản Đối! ở #4 hoặc dừng ở #3. Bấm **Thử cách khác** để so sánh.

## Tám thuật ngữ theo mức ưu tiên

| Thuật ngữ và nguồn | Nghĩa và việc cần kiểm |
| --- | --- |
| 1 · [Turn player · KONAMI](https://www.yugioh-card.com/en/play/fast-effect-timing/) | Chủ lượt vẫn là đối thủ. Giữ tên họ khi bạn được hỏi. |
| 2 · [Fast Effect Timing · KONAMI](https://www.yugioh-card.com/en/play/fast-effect-timing/) | Thời điểm được phản ứng phụ thuộc tình huống. Chỉ hiện lá Rust cho dùng. |
| 3 · [Activation Confirmation · Master Duel](https://outof.games/realms/yugioh/guides/225-activation-confirmation-toggle-function-how-to-make-the-most-of-master-duels-prompts/) | Trò chơi hỏi người chơi có dùng hiệu ứng hay không. Đặt hai lựa chọn cạnh nhau. |
| 4 · [Chain Link · KONAMI](https://img.yugioh-card.com/en/downloads/rulebook/SD_RuleBook_EN_10.pdf) | Một mắt xích là một lần nối vào chuỗi. Chỉ thêm sau khi chốt lệnh. |
| 5 · [Targeting · KONAMI](https://www.yugioh-card.com/en/play/psct/psct-4/) | Chọn đúng đối tượng chịu tác dụng. Chỉ rõ Cứu đang bị đánh. |
| 6 · [Resolution · KONAMI](https://www.yugioh-card.com/en/play/psct/psct-3/) | Lúc xử lý mới biết kết quả. Chờ giải xong để biết quái có về tay hay không. |
| 7 · [UI context · Xbox](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/114) | Người chơi biết bấm sẽ mở lệnh hay chốt nước. Phân biệt hai bước này. |
| 8 · [Guided practice · Giáo dục New South Wales](https://education.nsw.gov.au/teaching-and-learning/curriculum/explicit-teaching/explicit-teaching-strategies/gradual-release-of-responsibility) | Tập với trợ giúp rồi tự làm. Sau bài mẫu, thử một ván được quyền bỏ qua. |

**Hai lĩnh vực gần.** Thiết kế giao diện dùng *UI context* để báo ai cần hành động, nhưng quyền chơi vẫn do luật quyết định. Sư phạm dùng *Guided practice* để tập một nước, trong khi người chơi thật có thể chủ động giữ lá cho lần sau.

**Yêu cầu viết lại.** Trong lượt đối thủ, cho tôi thấy khi nào mình được đáp trả, lá nào dùng được và chuyện gì sẽ xảy ra nếu tôi giữ lá. Cho đọc trước khi chốt và phân biệt rõ hiệu ứng tự áp dụng.
