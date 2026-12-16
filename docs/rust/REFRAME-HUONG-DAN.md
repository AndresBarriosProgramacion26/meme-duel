# Meme Duel · Từ nước đầu tiên đến tự đánh một ván

## Người mới đang vướng ở đâu?

Khi thử mục **Hướng dẫn chơi** với người mới, hãy phân biệt ba nhu cầu.

| Dấu hiệu | Nhu cầu |
| --- | --- |
| Tìm chỗ tập trong **Đấu tự do** nhưng chỉ thấy **Đổi hai bên**. | **Gameplay tutorials** · Tìm bài học |
| Đọc **Cách chơi** rồi vẫn chưa biết bấm lá nào hay vì sao chưa được đánh. | **Guided practice** · Tập có hướng dẫn |
| Làm được khi bấm H rồi Enter, đổi tay bài là lúng túng. | **Transfer of learning** · Tự đánh ván khác |

Ưu tiên **Guided practice**. Người chưa từng chơi cần trả lời được ba câu ngay trên bàn. Chọn lá nào? Bấm vào đâu? Nhìn đâu để biết nước đó vừa làm gì?

### Điểm xuất phát ở bản `25f24dc`

- `Client/Lobby.cs` và `Client/Dialogs.cs` có **Cách chơi** gồm tám mục tra nhanh. Hồ sơ mới vào **Đấu tự do** ở **4 bộ đủ ảnh**. Muốn tập theo bộ, người chơi chuyển sang **35 bộ mẫu**, chọn **Bộ của bạn**, chọn một bộ mẫu rồi bấm **Học cách đánh**.
- `Client/PracticeRoom.cs` lưu ván tập riêng từng bộ. Trong `arena/data/practice.json`, 35 bài dài 2–7 nước, đều cho người học đi trước. `Client/Decisions.cs` đối chiếu lịch sử nước đi với bản mẫu. Đổi ô cũng có thể làm H chuyển sang gợi ý theo thế trận. Dấu **Đã tập** ghi nhận việc hoàn thành đúng chuỗi mẫu.
- Lấy [luật Meme Duel v2](LUAT.md) và các nước hợp lệ do `arena/core/src/choices.rs` trả về làm căn cứ. Dùng chỉ số trong danh mục Rust. Chẳng hạn, Hoàng Thượng có 2.300 công trong `arena/data/rules.tsv`, còn dữ liệu web cũ ghi 2.400.

## Mười thuật ngữ theo mức ảnh hưởng đến thiết kế

| Ưu tiên và nguồn | Nghĩa trong yêu cầu | Việc có thể giao |
| --- | --- | --- |
| 1 · [Guided practice](https://education.nsw.gov.au/teaching-and-learning/curriculum/explicit-teaching/explicit-teaching-strategies/gradual-release-of-responsibility) · Giáo dục bang New South Wales | Người học tự làm từng bước với trợ giúp tăng giảm theo nhu cầu. | Chỉ tên lá, ô và nút ở nước đầu. Đến nước sau chỉ nêu mục tiêu, cho phép gọi lại gợi ý. |
| 2 · [Prior knowledge](https://www.cmu.edu/teaching/designteach/teach/priorknowledge.html) · Carnegie Mellon | Kiến thức sẵn có quyết định nên bắt đầu từ đâu. | Cho người mới tìm tay bài và điểm gốc (LP) của mình. Ai đã biết có thể đi thẳng đến giao tranh. |
| 3 · [Gameplay tutorials](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/109) · Xbox | Bài hướng dẫn cho thấy thao tác và cơ chế chơi, có thể mở lại khi cần. | Đặt **Hướng dẫn chơi** ở sảnh. Giữ **Cách chơi** để tra nhanh trong ván. |
| 4 · [Worked example](https://www.edresearch.edu.au/guides-resources/practice-guides/explicit-instruction-practice-guide-full-publication) · AERO | Một ví dụ làm mẫu giải thích đủ các bước để đạt mục tiêu. | Cho xem một lần từ lúc chọn Mèo “Hả?” tới khi hai mèo biến thành Hoàng Thượng, rồi trả quyền chọn cho người học. |
| 5 · [Misconceptions](https://www.nationalacademies.org/read/5287/chapter/5) · National Research Council | Người học có thể tin vào một quy tắc sai dù đã thao tác đúng. | Hỏi “Phá được quái thủ thì đối thủ mất bao nhiêu LP?” rồi cho so hai đòn có và không có xuyên thủ. |
| 6 · [Targeted feedback](https://www.cmu.edu/teaching/principles/learning.html) · Carnegie Mellon | Phản hồi chỉ ra kết quả so với mục tiêu và cách tiến thêm một bước. | Khi đủ tổng cấp nhưng thiếu Tuner, nói rõ điều kiện còn thiếu. Nếu đi cách khác vẫn đạt mục tiêu, công nhận kết quả ấy trong bài học. |
| 7 · [Transfer of learning](https://www.nationalacademies.org/read/9853/chapter/6) · National Research Council | Người học vận dụng cùng một nguyên tắc vào tình huống mới. | Đổi từ Mèo Meme sang Triều Đình rồi yêu cầu tự tìm cặp nguyên liệu khác để gọi cùng một quái. |
| 8 · [Additional channels for visual and audio cues](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/103) · Xbox | Một dấu hiệu quan trọng cần thêm cách nhận biết ngoài màu hoặc tiếng. | Ghi “Ô quái số 3 · ở giữa” cạnh dấu chỉ ô. Cho đọc lại kết quả khi chọn **Tắt tiếng** và **Chuyển động → Giảm**. |
| 9 · [Retrieval practice](https://www.edresearch.edu.au/guides-resources/practice-guides/spacing-and-retrieval-practice-guide-full-publication) · AERO | Người chơi tập nhớ lại quy tắc trước khi xem đáp án. | Hỏi “Lượt mở màn được rút bài không? Được đánh không?” trước khi hiện lời nhắc. |
| 10 · [Spaced practice](https://www.cmu.edu/teaching/resources/instructionalstrategies/activelearningstrategies/spacedopractice/index.html) · Carnegie Mellon | Cùng một kỹ năng được ôn lại sau một khoảng nghỉ. | Khi người chơi quay lại hôm khác, mời thử một đòn vào quái thủ với chỉ số mới. Cho phép bỏ qua. |

## Đường học đề xuất

1. **Đọc bàn.** Mỗi bên có 8.000 LP. Đưa LP đối thủ về 0 là cách thắng đầu tiên cần biết. Chỉ vị trí tay bài, hàng quái, hàng hỗ trợ và số lượt. Mỗi bên nhận 5 lá rồi rút 1 khi đến lượt mình. Người đi trước vẫn rút ở lượt 1.
2. **Chơi một lượt.** Trong bài Mèo Meme, chọn Mèo “Hả?” (MM-01), chọn **Triệu hồi thường** rồi chọn ô quái giữa. Vì sao một lần gọi lại có hai quái? Hiệu ứng Song hành kéo đồng đội hợp lệ đầu tiên từ tay, ở đây là Mèo Xoay Vòng Vòng (MM-03). Nó vào thủ và bỏ qua lần tung xúc xắc. Lượt 1 chưa có **Vào giao tranh**. Khi kết lượt, nếu còn hơn 6 lá trên tay, chọn lá bỏ xuống mộ đến khi còn 6.
3. **Tính một đòn.** Từ lượt 2, thử hai tình huống riêng. Cho quái 1.800 công đánh quái 1.500 công, rồi so với đánh quái 1.500 thủ. Khi không có hiệu ứng khác, cả hai đòn đều phá quái, chỉ đòn đầu làm đối thủ mất 300 LP. Nếu đối thủ hết quái, tìm **Đánh trực tiếp**. Cho thử **Sang Chính 2** và **Kết thúc lượt**.
4. **Đọc tình huống đáp trả.** Úp bẫy và chờ qua lượt. Khi có lựa chọn, cho so **Đáp trả từ sân** với **Không đáp trả**. Mở **Nhật ký** để xem mắt xích cuối được xử lý trước. Với hiệu ứng Bất ngờ, bẫy phù hợp có thể dùng từ tay trong lượt đối thủ khi mình hết quái, kể cả khi còn lá ở hàng sau.
5. **Ghép quái rồi đổi bộ.** Mở **Bộ phụ**, đọc **Điều kiện**. Đồng bộ cần đúng một quái mang dấu Tuner và ít nhất một quái khác có cấp. Các nguyên liệu phải ngửa và tổng cấp phải khớp. Cho thử ba tình huống dưới đây.
6. **Tự chọn bài nâng cao.** Trong bài Brainrot, dùng phép Dung hợp để ghép cả quái từ tay. Thử ô chung và mũi tên Link ở bài CS. Ở bài Lật Kèo, hai thang 2 và 7 cho gọi quái cấp 3–6. Trong bài Pokémon, phép Nghi lễ PK13 cần đúng PK4 khi gọi PK5. Với Phong Ấn, đếm sáu mã X1–X6 khác nhau trên tay và ngửa trên sân mình. Lá trùng và lá úp không bổ sung mã còn thiếu.

| Bài có sẵn | Điều người học cần tự nhận ra |
| --- | --- |
| Mèo Meme | MM-01 là Tuner cấp 2. Ghép với MM-03 cấp 4 để gọi Hoàng Thượng (MM-E1) cấp 6. |
| Triều Đình | Mèo Thỉnh Kinh (PT4) là Tuner cấp 3. Ghép với Usagi (CW4) cấp 3 cũng gọi được MM-E1. |
| Hội Anh Em | AE-10 và AE-05 đều cấp 3. Để gọi AE-E2 bằng Xyz, chồng hai quái cùng cấp thành quái hạng 3. |

**Thử sang ván thật.** Trong bài Mèo Meme, MM-01 là lá thứ ba trên tay. Ở [chương 1](GOI-Y-CHUONG.md), đó là lá thứ sáu. Hãy để người chơi tự tìm theo tên. Sau khi gọi MM-E1, bài tập dùng Mèo Chất Lỏng, còn chương 1 dùng Hộp Các-tông cấp khiên. Mời họ giải thích lựa chọn tiếp theo bằng những lá đang có rồi thử đấu tự do với máy **Tập sự**.

## Hai lĩnh vực có thể học theo

- **Dạy toán** dùng *Worked example* và *Targeted feedback* để làm rõ từng phép tính. Có thể dùng cùng cách cho chênh lệch công và thủ. Trên bàn đấu, một lá úp có thể đổi kết quả. Chỉ nêu dự đoán với điều kiện công khai và giải thích lại sau khi chuỗi kết thúc.
- **Thiết kế trò chơi dễ tiếp cận** dùng *Gameplay tutorials* và *Additional channels for visual and audio cues* để người học có thể quay lại, nhìn hoặc đọc theo. Hướng dẫn trong ván hai người cần giữ kín bài đối thủ. Đặt tình huống thử lại trong bài tập riêng để tránh làm gián đoạn đối thủ.

## Những điểm dễ sót khi nghiệm thu

- **Đừng để bài học ghi đè ván đang chơi.** Thử mở, thoát bằng Esc, quay lại và tập lại khi đã có bản lưu cốt truyện, đấu tự do và ván tập dở. Hỏi trước khi thay ván tập. Giữ bộ tự chọn.
- **Kiểm riêng thời điểm trả giá.** Khi gọi trực tiếp từ bộ phụ, nguyên liệu đã dùng vẫn mất nếu bị chặn. Với phép Nghi lễ và phép Dung hợp, chỉ lấy nguyên liệu khi phép thành công. Có thể đối chiếu trong `arena/core/src/resolve.rs` ở `commit` và `resolve_chain`.
- **Phân biệt đi theo mẫu với tự chơi.** Giữ nghĩa của dấu **Đã tập**. Khi thử với người chưa từng chơi, quan sát xem họ có tự tìm được một nước hợp lệ, dự đoán đúng thay đổi LP và giải thích vì sao mình kết lượt. Ghi lại chỗ họ phải xin gợi ý để sửa bài.

## Viết lại yêu cầu

> Thêm mục **Hướng dẫn chơi** riêng ở sảnh Meme Duel. Cho người chưa từng chơi tự đánh từ nước đầu trên bàn thật theo luật Rust v2. Mỗi bài có một mục tiêu, một ví dụ, một lần tự thử và lời giải thích sau nước đi. Giảm dần gợi ý, cho gọi lại bất cứ lúc nào. Đổi tay bài và bộ để người học tự nhận ra quy tắc rồi bước vào một ván đấu máy. Cho phép tra cứu, bỏ qua và ôn lại từng bài. Giữ nguyên bài kín, bộ đang chọn và các ván đã lưu.
