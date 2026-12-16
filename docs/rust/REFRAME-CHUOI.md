# Meme Duel · Vì sao quái vẫn vào sân dù đối thủ vừa chặn?

## Ba cách hiểu câu “chain đang hơi một chiều”

| Điều người chơi gặp | Dấu hiệu khi xem một ván |
| --- | --- |
| **Chain Link** | Không kịp nhận ra ai vừa thêm mắt xích thứ ba vào chuỗi. |
| **Resolution** | Thấy đủ ba lá, nhưng tưởng hiệu ứng của lá 1 đã xảy ra trước khi lá 3 xuất hiện. |
| **Negate** | Biết lá 2 bị gạch chéo, nhưng không biết lá nào đã chặn nó hay vì sao 600 LP vẫn mất. |

**Ưu tiên làm rõ thời điểm bắt đầu xử lý.** Khi còn nối chuỗi, người chơi cần biết ai được đáp trả và chuyện gì *có thể* xảy ra. Khi chuỗi khép lại, giữ nguyên vị trí và số của từng lá. Đổi tiêu đề, đảo chiều chỉ dẫn rồi giải thích từng kết quả. Người xem có thể lần ngược từ kết quả cuối về lá đã gây ra nó.

## Tự thử trong game

Vào **Xem triệu hồi → Giao tranh và đáp trả → Thử đáp trả** hoặc vào **bài 12 · Mắt xích thứ ba** trong mục Nâng cao. Đây là một tình huống tập có hai lựa chọn. Mỗi nhánh dùng cùng tám nước đầu rồi thay đúng nước thứ chín trong bản phát lại. Mở bài tập và thử lại không thay thế ván đang lưu.

### Khi lập chuỗi · 1 → 2 → 3

| Mắt xích | Điều bạn nhìn thấy | Điều đã được quyết định |
| --- | --- | --- |
| **#1 · Đối thủ** | Đối thủ định gọi **Swole Doge**. | Lần gọi đã dùng. Quái chưa có mặt trên sân. |
| **#2 · Bạn** | Bạn bật **Y U NO** để chặn lần gọi. | Bạn đã trả 600 LP. Điểm gốc còn 7.400. |
| **#3 · Đối thủ** | Đối thủ dùng **Phản Đối!** để vô hiệu #2. | Bạn vẫn có thể nối thêm lá. Hiệu ứng #2 chưa bị kết luận. |

### Khi chốt chuỗi và giải quyết

| Bạn chọn | Thứ tự đi qua từng lá | Kết quả |
| --- | --- | --- |
| **Dừng ở #3** | #3 có hiệu lực → #2 bị #3 vô hiệu → #1 được áp dụng. | Swole Doge vào sân. Bạn còn 7.400 LP. |
| **Nối #4** | Chính bạn dùng **Phản Đối!**. #4 có hiệu lực → #3 bị #4 vô hiệu → #2 có hiệu lực → #1 bị #2 chặn. | Swole Doge xuống mộ. Bạn vẫn còn 7.400 LP. |

Bấm **Xem chuỗi** để mở bảng kết quả. Bấm lá ở cột **Nguyên nhân** để đọc tác dụng của đúng lá đã làm thay đổi kết quả. Bấm **Thử cách khác** để quay lại trước lựa chọn. #3 và #4 là hai bản của cùng lá, thuộc hai phía khác nhau. Số thứ tự tách chúng ra trong cả hình, tiếng và nhật ký.

### Đối chiếu hình ảnh

Trong [đoạn phát lại có 10 mắt xích của KeyYGO](https://www.youtube.com/watch?v=k0frak2rViY&t=39s), mốc 00:40 cho thấy #10 ghép với #9, 00:42 chuyển sang Resolve, 00:43 trở lại #10, khoảng 00:51 đến #8 và 00:54 đến #7. [Trailer của KONAMI ở 00:47](https://www.youtube.com/watch?v=8bOSnRHrT04&t=47s) cho thấy số trên từng lá khi ghép chuỗi. Những mốc này là mẫu quan sát của video cụ thể. Thời lượng trong Meme Duel được chọn để đọc được kết quả trên màn hình nhỏ.

Ở Meme Duel, thanh số giữ thứ tự gốc. Mũi tên đổi chiều ở **GIẢI QUYẾT**. Đường chỉ ngược cho biết thứ tự đọc. Chỉ khi có số nguồn và nhãn tương ứng mới kết luận lá nào bị chặn. Ví dụ **Tắt thông báo** nhắm vào một bẫy đang úp. Bẫy được bật, rời ô và xử lý bình thường. Phép vừa mất mục tiêu, dù không bị vô hiệu.

## Vì sao bản cũ khó theo dõi

Mốc đọc mã `32790af`. Các đường dẫn Unity bên dưới tính từ `unity/MemeDuel/Assets/Scripts`. Hai đoạn tham khảo trong *Yu-Gi-Oh! Master Duel tìm hiểu từ A đến Z* có vai trò khác nhau. Dòng 1079–1148 mô tả thứ tự và cơ hội phản ứng. Dòng 1396–1455 nói về hoạt ảnh, trong đó 1452–1453 còn để ngỏ cách xếp nhiều lá và thời lượng. Ví dụ phía trên dùng dữ liệu của bài tập trong Meme Duel.

- **Luật đã chạy ngược.** `arena/core/src/resolve.rs`, hàm `resolve_chain`, duyệt phản ứng bằng `rev()` rồi mới xét nước mở đầu. `refresh_target` kiểm tra lại đúng bản lá đã chọn. Cả “Bị chặn” lẫn “Mất mục tiêu” cùng được phát với mã `cancel`.
- **Hình có thể mất nguyên nhân.** `Studio/BoardBeats.cs` dòng 108–136 và 163–176 ghép phản ứng cuối nếu nó vừa xuất hiện vừa khép chuỗi trong một lần cập nhật. Mã cũ dò bên và mã lá để đưa các mục `cancel` vào `stopped`. `Studio/Resolution.cs` dòng 19–72 đã chạy lùi, nhưng chỉ dành 0,39 giây mỗi mắt xích và cùng hiện “BỊ CHẶN”. Con số này thuộc bản cũ của Meme Duel.
- **Lúc chờ có thể đọc, sau đó cần tra lại.** `Client/ResponseRoom.cs`, hàm `ChainSheet`, đọc danh sách `Board.chain` đang mở. Sau khi xử lý, danh sách ấy trống. Nhật ký cần giữ kết quả công khai của từng số để người chơi có thể xem lại.

## Ba kết quả cần nói khác nhau

| Kết quả | Câu hiện lên | Căn cứ trong dự án |
| --- | --- | --- |
| **Bị vô hiệu** | “Bẫy 2 bị lá 3 vô hiệu.” | Ở nhánh ba lá trên, hiệu ứng của 3 chặn trực tiếp 2. Chi phí đã trả vẫn giữ nguyên. |
| **Mất mục tiêu** | “Lá đã chọn rời mộ trước khi phép 1 xử lý.” | Trong `reclaimed_grave_target_does_not_redirect_to_next_card`, phản ứng đưa đúng lá về tay trước. Phép gốc không chuyển sang lá kế bên. Nếu chỉ đổi số thứ tự mà lá vẫn còn trong mộ, `moving_an_earlier_grave_card_keeps_the_original_target` vẫn dùng đúng lá. |
| **Ván đã kết thúc** | “Ván kết thúc vì cạn bộ khi phải rút. Chưa xử lý mắt xích 2 và 1.” | Trong `exhaustion_during_a_chain_closes_it_without_resolving_earlier_links`, lần rút ở phản ứng cuối kết thúc trận. Các lá còn lại vẫn được đưa về đúng khu vực. Không gắn kết quả thành công hay vô hiệu cho các bước chưa tới. |

Với một phản ứng như **Thả cảm xúc**, bên chơi hồi LP và rút bài mà nước trước vẫn có thể tiếp tục. Chỉ nối mũi tên “vô hiệu” khi luật xác nhận đúng quan hệ ấy. Khi dữ liệu công khai thiếu nguyên nhân, chỉ hiện phần đã biết.

## Giữ ranh giới giữa luật giấy, Master Duel và Meme Duel

- [Sách luật KONAMI, mục Chains và Actions which cannot be Chained to](https://img.yugioh-card.com/en/downloads/rulebook/SD_RuleBook_EN_10.pdf) mô tả các kích hoạt nối tiếp tới khi cả hai bên đều không muốn thêm. Bản thân việc triệu hồi thông thường hay trả chi phí không phải một lần kích hoạt hiệu ứng. Một hiệu ứng có thể được kích hoạt để phản ứng với sự kiện theo đúng thời điểm luật cho phép.
- [Hướng dẫn Master Duel về Activation Confirmation](https://outof.games/realms/yugioh/guides/225-activation-confirmation-toggle-function-how-to-make-the-most-of-master-duels-prompts/) cho thấy cài đặt ảnh hưởng thời điểm hỏi người chơi. Đây là nguồn cộng đồng về lời mời phản ứng. Chưa có căn cứ ở đây để ấn định thời lượng, bố cục hoặc thiết lập mặc định của phiên bản hiện hành.
- **Meme Duel giữ nguyên cách xử lý `Pass`.** Trong `arena/core/src/view.rs`, nước mở đầu được đưa vào danh sách trước các phản ứng. Vì vậy lượt gọi trong ví dụ mang số 1 của giao diện trò chơi này. `choices.rs` lấy phản ứng hợp lệ từ phía đối diện với người vừa hành động. Ở `resolve.rs`, một `Pass` gọi thẳng `resolve_chain`, còn `continue_chain` tự xử lý khi không còn nước đáp. Không chờ thêm một lần bỏ qua, không tự chèn quyền nối tiếp cho cùng bên và không mở lời mời ở giữa hoạt ảnh xử lý.

## Mười thuật ngữ theo mức ảnh hưởng đến bản sửa

| Ưu tiên và ví dụ thực tế | Nhu cầu của người chơi | Việc có thể giao |
| --- | --- | --- |
| 1 · [Chain Link · sơ đồ KONAMI](https://img.yugioh-card.com/en/downloads/rulebook/SD_RuleBook_EN_10.pdf) | Mỗi mắt xích mang một số theo thứ tự được thêm vào chuỗi. | Hiện đủ 1, 2, 3 lúc nối xong. Giữ số trên mỗi lá đến khi xử lý hết. |
| 2 · [Resolution · KONAMI, ví dụ ba lá](https://www.yugioh-card.com/en/play/psct/psct-3/) | Đây là lúc xét tác dụng đã chờ, bắt đầu từ mắt xích được thêm sau cùng. | Trước khi xử lý 3, cho thấy chuỗi đã khép. Đến lượt 1 mới hiện kết quả của 1 nếu nó còn hiệu lực. |
| 3 · [Negate · ví dụ bẫy phản công của KONAMI](https://www.yugioh-card.com/en/play/psct/psct-3/) | Vô hiệu là khi một tác dụng cụ thể ngăn kích hoạt hoặc hiệu ứng khác có hiệu lực. | Ghi rõ “2 bị 3 vô hiệu”. Chỉ phân biệt vô hiệu kích hoạt với vô hiệu hiệu ứng nếu luật trò chơi có dữ liệu cho điều đó. |
| 4 · [Targeting · KONAMI, ví dụ gọi lại quái từ mộ](https://www.yugioh-card.com/en/play/psct/psct-4/) | Một số hiệu ứng cần kiểm tra lại đúng mục tiêu đã chọn khi tới lúc xử lý. | Nếu lá rời mộ, nêu lý do. Nếu chỉ thay đổi vị trí trong mộ, tiếp tục theo đúng lá. |
| 5 · [Pay a Cost · bảng thuật ngữ KONAMI](https://img.yugioh-card.com/en/downloads/rulebook/SD_RuleBook_EN_10.pdf) | Khoản đã trả để thực hiện nước đi vẫn mất khi nước đó bị vô hiệu. | Cho thấy 600 LP bị trừ ở lượt nối 2. Tránh trừ lần nữa lúc xử lý hoặc cộng trả khi 3 chặn 2. |
| 6 · [Fast Effect Timing · sơ đồ quyền hành động của KONAMI](https://www.yugioh-card.com/en/play/fast-effect-timing/) | Cơ hội phản ứng có thể chuyển sang đối thủ ngay trong lượt của mình. | Giữ tên người có lượt và hiện riêng ai được đáp trả. Chỉ hỏi khi Rust trao quyền chọn. |
| 7 · [Activation Confirmation · Master Duel qua Out of Games](https://outof.games/realms/yugioh/guides/225-activation-confirmation-toggle-function-how-to-make-the-most-of-master-duels-prompts/) | Đây là cơ chế trò chơi hỏi người chơi có muốn kích hoạt hiệu ứng hợp lệ hay không. | Phân biệt “Không đáp trả” khi còn chọn với “Bỏ qua hoạt ảnh” khi đã xử lý xong trong Rust. |
| 8 · [Span Links · OpenTelemetry](https://opentelemetry.io/docs/concepts/signals/traces/) | Liên kết giữa các thao tác có thể ghi lại quan hệ nguyên nhân và kết quả. | Để kết quả của 2 dẫn về đúng lần 3 đã chặn nó, kể cả khi đang có hai bản của cùng lá. |
| 9 · [Use of Color · W3C](https://www.w3.org/WAI/WCAG22/Understanding/use-of-color.html) | Màu cần đi cùng dấu hiệu khác để người xem phân biệt các trạng thái. | Giữ số, chiều mũi tên và dòng lý do khi xem ảnh thang xám. |
| 10 · [Animation from Interactions · W3C](https://www.w3.org/WAI/WCAG22/Understanding/animation-from-interactions.html) | Người dùng có thể giảm chuyển động phụ do thao tác của họ gây ra. | Ở chế độ giảm chuyển động, dùng thứ tự đánh số và câu kết quả tĩnh để vẫn giải thích được chuỗi. |

## Hai lĩnh vực có thể học hỏi

- **Theo dõi hệ thống phân tán** dùng *Span Links* để tìm thao tác gây ra một kết quả. Mượn cách nối nguyên nhân với đúng lần thực hiện. Một đường nối thể hiện ai đáp lại ai chưa đủ chứng minh bên sau vô hiệu bên trước. Kết luận phải đến từ Rust.
- **Thiết kế web dễ tiếp cận** dùng *Use of Color* và *Animation from Interactions* để giữ nghĩa khi mất màu hoặc giảm chuyển động. Trên bàn đấu, thời gian cho một quyết định do luật và chế độ chơi quy định. Đọc lại thông báo không được mở lại nước đã chốt.

## Các tình huống dễ bỏ sót khi thử

1. **Mắt xích cuối tới cùng kết quả.** Khi phản ứng 3 đóng chuỗi ngay trong một lần cập nhật, phải nhìn thấy 3 ở lượt nối trước khi nó được xử lý. Trường hợp chỉ có nước mở đầu và đối phương bỏ qua thì không thêm lá giả.
2. **Hai lá trùng tên hoặc chuỗi dài.** Kiểm cả hai góc nhìn LAN. Giữ số thứ tự xuyên trang, kể cả khi bảng xem chuỗi chỉ hiện năm lá một lúc. Chỉ công khai thông tin đã lộ theo luật.
3. **Tắt hiệu ứng, tua lại hoặc nối lại phòng.** Đọc được lý do trong nhật ký nếu ván có lưu sự kiện đó. Chuyển cảnh không được gửi lại nước đi, trừ phí lần hai hay làm lộ tay đối thủ. Nếu thiếu lịch sử, không suy diễn từ bàn cuối.
4. **Kiểm bằng người mới.** Cho xem lần lượt nhánh ba và bốn lá, rồi hỏi “Lá nào đã chặn lá nào?”, “Vì sao quái vào sân ở ván đầu?” và “600 LP mất lúc nào?”. Các ca Rust ở trên là căn cứ thiết kế, chưa phải kết quả thử giao diện hoặc đánh giá của người chơi.

## Yêu cầu viết lại

> Cho tôi thấy chuỗi lớn dần **1 → 2 → 3**. Giữ từng *Chain Link* tại chỗ, cho biết ai đang được đáp trả và chi phí nào đã trả. Khi chuỗi khép lại mới chuyển sang *Resolution* theo chiều **3 → 2 → 1**. Đến lá nào thì cho thấy tác dụng của lá đó và chỉ thẳng lá bị ảnh hưởng. Nếu một lá không làm được gì, giải thích nó bị lá nào vô hiệu, mất đích hay chưa kịp xử lý vì ván đã hết. Cho tôi đọc lại lý do sau hoạt ảnh. Giữ nguyên cách Rust xử lý `Pass`.
