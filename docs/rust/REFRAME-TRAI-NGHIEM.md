# Meme Duel · Người chơi cần quyết định gì ở lượt này?

## Ba cách hiểu câu “gần như không biết phải làm gì”

| Vướng ở đâu | Dấu hiệu phân biệt khi xem người mới chơi |
| --- | --- |
| **UI context** | Đọc được chữ “Triệu hồi thường” nhưng đoán sai nút nào sẽ đánh lá ngay. |
| **Visual hierarchy** | Biết mình muốn đáp trả nhưng tìm mãi mới thấy lá nào dùng được. |
| **Reflow** | Đã tìm đúng lá, đọc tới “nhưng cùng…” thì mất phần quyết định có nên dùng lá. |

**Ưu tiên UI context.** Trong ảnh `tap-vi.jpg`, hai nút cùng tên làm hai việc khác nhau. Bên phải đổi cách ra bài, bên trái thực hiện nước đi. Chỉ cần thử hỏi “Bấm nút này xong lá đã ra sân chưa?” là phân biệt được lỗi hiểu thao tác với lỗi tìm nút. Sau đó mới đo tốc độ.

## Tám phản hồi đối chiếu với bản demo

Mốc mã nguồn `32790af`. Các tệp C# dưới đây nằm trong `unity/MemeDuel/Assets/Scripts/Client`. Ảnh tiếng Việt 1366 × 768 nằm trong `arena/out/qa/lang42-languages`. Đây là chẩn đoán bản cũ và đề xuất kiểm thử. Ảnh tĩnh chưa cho biết người mới có tự chơi được hay không.

| Phản hồi | Bằng chứng ở bản cũ | Thay đổi cần kiểm tra |
| --- | --- | --- |
| 1. Chọn ô thừa | Trong `tap-vi.jpg`, cả năm ô đều có số, bảng trái ghi “3/5 Ô quái 3”. `Decisions.cs` dòng 180–199 đã chọn sẵn một đích. Nút vàng có thể dùng ngay đích đó. | Với quái thường trên sân trống, chọn lá rồi chọn công hoặc úp thủ là đủ. Cho đổi ô chủ động. Nếu vị trí đổi lợi thế, nêu rõ lợi thế ngay trên sân. |
| 2. Khó đọc hiệu ứng quái | `TacticalUI.cs` dòng 191–201 dành khung 251 × 52 đơn vị cho chữ cỡ 13 khi không có chi phí. `DuelGui.cs` dòng 108–127 rút ngắn bằng dấu ba chấm. Cửa sổ lớn trong `reader-vi.jpg` che phần lớn bàn. | Giữ nguyên văn hiệu ứng trong khung có thể cuộn cạnh bàn. Tách điều kiện, chi phí, mục tiêu và kết quả khi lá thực sự có các phần đó. |
| 3. Đặt bài bằng nút bất tiện | `TacticalUI.cs` dòng 58–74 gọi `SetMethod`, dòng 212–214 gọi `Do`. `Table.cs` dòng 223–226 đã nhận cả kéo lẫn bấm. | Gộp các lệnh vào một nơi gần lá. Bấm và kéo đến cùng quyết định phải gửi đúng một nước giống nhau. |
| 4. Không nhận ra hiệu ứng dùng được | `Decisions.cs` dòng 63–68 gom mọi nước hợp lệ của lá vào `Usable`. Đổi tư thế cũng có thể làm lá sáng. `Table.cs` dòng 53–56 ưu tiên xem lá và bảng lệnh trước `ResponseInfo`. | Ghi riêng “Kích hoạt”, “Đáp trả”, “Đổi thế” khi có lệnh tương ứng. Giữ tên lá đang chờ xử lý và lựa chọn “Không đáp trả” khi rê qua lá khác. |
| 5. Khó tìm cài đặt | `options-vi.jpg` và `Dialogs.cs` dòng 78–94, 116–162 đã có âm nhạc, âm hiệu, tắt tiếng, rung, chuyển động và toàn màn hình. Màn này chưa có mức chất lượng đồ họa. | Dùng cùng tên **Cài đặt** ở sảnh và khi tạm dừng. Nhóm âm thanh, đồ họa, điều khiển và hỗ trợ đọc. Kiểm tra thay đổi có tác dụng và còn sau khi mở lại. |
| 6. Học xong vẫn lúng túng | `lesson-vi.jpg` yêu cầu ô thứ hai. `StudyBoard.cs` dòng 15–48 so đúng số ô. Trong `arena/data/academy.json`, điều cần học là gọi Swole Doge rồi vẫn gọi đặc biệt được Cheems. | Dạy một mục tiêu mỗi lần, chỉ ngay lá cần dùng và cho xem kết quả. Sau đó đổi tay bài, rút gợi ý và thử lại. |
| 7. Khó thấy điều cần thiết | Ở `tap-vi.jpg`, cả “Kết thúc lượt” lẫn “Triệu hồi thường” đều vàng. Lựa chọn nằm ở hai mép và giữa sân. | Khi chọn lá, ưu tiên lệnh của lá. Khi chờ đáp trả, ưu tiên mối đe dọa và hai hướng xử lý. Giữ nút kết lượt dễ tìm nhưng giảm độ nổi khi đang nhắm đích. |
| 8. Học từ cả ván Master Duel | Hai ảnh cũ chỉ cho thấy lúc chọn lá và vào bài học. [Hướng dẫn cộng đồng Master Duel của mamotin](https://note.com/mamotin/n/n46fc0810fcb8?hl=en) ghi nhận cách đặt bài, xác nhận kích hoạt và tự hiện mô tả lá đối thủ. | Xem liên tục từ tay đầu qua ra bài, chọn mục tiêu, đổi lượt, đáp trả, xử lý chuỗi, giao tranh đến kết quả. Ghi mốc video, ai có quyền làm gì, dấu hiệu nào xuất hiện và phản hồi sau thao tác. Ghi riêng đoạn video không có tình huống cần xét. |

### Một phép thử bằng chính lá bị cắt chữ

Swole Doge (`Q15`) có 1.900 công và 1.000 thủ. Trong ảnh chọn lá, phần bị khuất làm người chơi mất cả điều kiện lẫn mức thưởng thứ hai. Có thể trình bày ngay cạnh bàn như sau.

> **Lấy đà** · Đầu mỗi lượt của bạn, lá này tăng 250 công. Cộng dồn tối đa 1.000 công.
>
> **Khách mời** · Khi có đồng đội ngửa cùng chủ đề nhưng khác hệ, lá này được thêm 500 công và 500 thủ.

Đối chiếu `arena/data/rules.tsv` dòng 329, `arena/core/src/skills.rs` dòng 98, `traits.rs` dòng 25, `resolve.rs` dòng 731–733 và `lib.rs` dòng 510–559. Cả hai hiệu ứng tự áp dụng. Nếu chỉ có thưởng Khách mời, người chơi cần giải thích được vì sao con số lên **2.400 / 1.500** mà không cần tìm nút kích hoạt.

## Mười hai thuật ngữ xếp theo mức ảnh hưởng tới bản sửa

| Ưu tiên và nguồn | Nghĩa và phản hồi liên quan | Việc giao cho người làm game |
| --- | --- | --- |
| 1 · [UI context · Xbox, ví dụ Minecraft](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/114) | Ngữ cảnh cho biết bạn đang ở bước nào và điều gì xảy ra khi bấm, nhất là ở mục 3 và 4. | Trước khi người chơi trả phí, chỉ ra lá sẽ mất, mục tiêu và phần còn được quyền hủy. |
| 2 · [Card Placement · Master Duel](https://note.com/mamotin/n/n46fc0810fcb8?hl=en) | Cách đặt bài quy định lúc nào trò chơi chọn vị trí và lúc nào người chơi tự chọn, đúng với mục 1. | Cho phép tự đặt hoặc chọn tay. Giữ ô người chơi đã chỉ đích danh nếu vẫn hợp lệ. |
| 3 · [Direct manipulation · nghiên cứu về Macintosh Finder](https://www.nngroup.com/articles/direct-manipulation-analysis/) | Thao tác trực tiếp lên vật đang nhìn và nhận phản hồi ngay trong lúc di chuyển giúp xử lý mục 3. | Khi kéo, hiện tư thế và đích sắp nhận lá. Nhả ngoài vùng hợp lệ thì trả lá về tay. |
| 4 · [Context menu · Windows](https://learn.microsoft.com/en-us/windows/apps/develop/ui/controls/menus-and-context-menus) | Danh sách lệnh gắn với đúng vật vừa chọn giúp bớt tìm nút ở mục 3 và 4. | Khi chọn lá, chỉ đưa ra lệnh hợp lệ của nó và tách rõ lệnh cần chọn thêm đích. |
| 5 · [Problem-Solving Card Text · KONAMI](https://www.yugioh-card.com/en/play/psct/psct-3/) | Cách viết luật tách lúc được dùng, việc phải làm khi kích hoạt và điều xảy ra khi xử lý, phục vụ mục 2 và 4. | Tách phần tự áp dụng của Q15 khỏi lệnh ra bài. Với phép có phí, nói rõ trả gì trước khi đối thủ kịp đáp trả. |
| 6 · [Reflow · W3C](https://www.w3.org/WAI/WCAG22/Understanding/reflow.html) | Chữ tự xuống dòng theo bề rộng còn lại để người đọc có thể tăng cỡ chữ mà vẫn đọc hết nội dung ở mục 2. | Khung đọc chỉ cần cuộn dọc. Thử cả tên dài, dấu tiếng Việt, điều kiện triệu hồi và câu cuối. |
| 7 · [Visual hierarchy · Nielsen Norman Group](https://www.nngroup.com/articles/principles-visual-design/) | Thứ bậc thị giác dẫn mắt đến thông tin quan trọng trước, đúng với mục 7. | Trong cửa sổ đáp trả, ưu tiên lá đang gây tác động, phản ứng hợp lệ và quyền bỏ qua. |
| 8 · [Additional channels for visual and audio cues · Forza Horizon 4](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/103) | Truyền cùng thông tin bằng nhiều dấu hiệu giúp nhận ra trạng thái ở mục 4 và 7 ngay khi khó phân biệt màu hoặc âm thanh. | Dùng hình và chữ phân biệt nguồn, nguyên liệu, đích. Thử tắt tiếng và xem ảnh thang xám. |
| 9 · [Guided practice · Bộ Giáo dục New South Wales](https://education.nsw.gov.au/teaching-and-learning/curriculum/explicit-teaching/explicit-teaching-strategies/gradual-release-of-responsibility) | Người học tự thao tác với mức trợ giúp tăng giảm theo nhu cầu, giải quyết mục 6. | Làm mẫu một lần, để người học chọn nước tiếp theo và cho mở lại gợi ý nếu mắc kẹt. |
| 10 · [Settings access before gameplay · Microsoft Game Publishing Guide](https://learn.microsoft.com/en-us/gaming/game-publishing/concepts/metadata-accessibility) | Quyền chỉnh thiết lập trước lúc phải chơi giúp người dùng xử lý ngay khó khăn ở mục 5. | Từ sảnh, cho tìm và thử âm lượng, chất lượng đồ họa, chế độ cửa sổ và cỡ chữ trước bài đầu. |
| 11 · [Turn player · KONAMI](https://www.yugioh-card.com/en/play/fast-effect-timing/) | Người sở hữu lượt vẫn là người ấy khi đối thủ được quyền phản ứng. Đây là chỗ gây nhầm khi ai đó nói “lượt của ai”. | Đọc chủ lượt từ Board.active. Kiểm riêng người đang được hành động từ Board.actor và cơ hội phản ứng. |
| 12 · [Viewport space · Unity](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Camera.WorldToViewportPoint.html) | Hệ tọa độ của khung nhìn sau khi chiếu qua camera giúp căn viền và lá ở ô sát mép, đúng lỗi trong ảnh lá úp nằm ngang. | Dùng cả bốn góc để căn tâm và kích thước. So các ô cùng hàng, thử lá đứng, ngang, xem trước và sau khi hạ. |

## Ba lĩnh vực đáng mượn cách làm

- **Trình quản lý tệp** dùng *Direct manipulation* và *Context menu* để giữ lệnh cạnh vật được chọn. Với lá bài, một điểm thả có thể ứng với nhiều tư thế hoặc phí khác nhau. Phải làm rõ lựa chọn trước khi gửi nước.
- **Thiết kế web dễ tiếp cận** dùng *Reflow* cho phần chữ và cho phép [hoàn thành thao tác kéo bằng các lần bấm riêng](https://www.w3.org/WAI/WCAG22/Understanding/dragging-movements.html). Vị trí tương đối trên sân mang ý nghĩa chiến thuật nên giữ bố cục hai chiều của sân khi chữ đổi cỡ.
- **Sư phạm** dùng *Guided practice* để chuyển dần từ làm mẫu sang tự làm. Một thế bài có thể có nhiều nước tốt. Chỉ bắt khớp vị trí mẫu khi bài đang dạy chính vị trí ấy.

## Điểm dễ bỏ sót khi sửa và khi chơi thử

1. **Ô hợp lệ chưa chắc có giá trị ngang nhau.** Với bên mình ở dưới, CW-E2 tại ô chung trái có thể cộng 300 công cho đồng đội ngửa ở ô 2 và 3. Hai mép hàng sau dành được cho thang con lắc. Kiểm tra cả trường hợp Link bị dùng làm nguyên liệu. Xem `arena/core/src/tests.rs` dòng 1088–1145 và `materials.rs` dòng 55–69.
2. **Bài tập có thể âm thầm đổi ô.** `Academy.cs` dòng 115–149 dò đúng nước mẫu rồi phát lại lịch sử có sẵn. Nếu cho người học tự chỉ ô, phải giữ đúng ô ấy ở bước sau. Nếu bài tự đặt theo kịch bản, bỏ yêu cầu chỉ ô khỏi lời hướng dẫn.
3. **Ai đang được hành động có thể khác người sở hữu lượt.** Thử lúc đối thủ đi, người chơi có hai lá đáp trả. Rê sang lá khác rồi trở lại, thử lần lượt đáp trả và bỏ qua. Không lộ lá úp của đối thủ, không tự bỏ qua quyết định. Chỉ cho dùng nước có trong `Game::actions()` ở `arena/core/src/choices.rs`.
4. **Thấy rõ chưa đủ để kết luận dễ chơi.** Ở 1366 × 768 và 1920 × 1080, ghi lại lần bấm đầu, số lần phải quay lại, câu cuối người chơi đọc được và việc họ có tự gọi Cheems sau Swole Doge hay không. Tách kết quả kiểm tra kỹ thuật với quan sát người chơi mới.

## Yêu cầu viết lại

> Làm lại cả hành trình từ sảnh, học, chọn bộ, thử tay, vào trận, ra bài, phản ứng, giao tranh đến kết quả và xem lại. Áp dụng *Context menu* cạnh lá cho người bấm. Dùng *Direct manipulation* để người kéo tự chọn ô, nhả lá rồi chọn cách ra bài hợp lệ. Hủy trước khi chốt không được mất gì. Chỉ hỏi vị trí khi người chơi chưa chỉ ô và lựa chọn có ý nghĩa. Dùng *Viewport space* giữ lá xem trước và lá thật cùng tâm, cùng tỷ lệ trong ô. Hiện *Turn player* riêng với quyền đáp trả. Dùng *Reflow* để luôn đọc hết hiệu ứng, phí và đích. Dùng *Guided practice* để người mới tự làm rồi đấu với bộ vừa học. Cho chỉnh âm, hình, chữ và hai nửa sân riêng tới tận bệ linh thú, khung và cảnh xung quanh. Kiểm tra theo [bảng đối chiếu Master Duel](KE-HOACH-CAI-TO-MASTER-DUEL.md) trước từng lần bàn giao.
