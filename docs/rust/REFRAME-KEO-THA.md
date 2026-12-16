# Meme Duel · Kéo một lá, thả đúng ô

## Cùng một nước đi, nhiều cách nhập

[Hướng dẫn Master Duel của Gamers.wiki](https://gamers.wiki/en/games/yu-gi-oh-master-duel/wiki) mô tả kéo lá ra sân rồi xác nhận cách dùng. [Ghi chú cập nhật của YGOrganization](https://ygorganization.com/weegeeboard) mô tả thêm khả năng kéo chính lệnh kích hoạt hoặc triệu hồi. Xem [các mốc gameplay đã khảo sát](KE-HOACH-CAI-TO-MASTER-DUEL.md) và [hướng dẫn chơi bản thử](HUONG-DAN-CHOI.md).

| Người chơi đã quyết định gì? | Thao tác trên bản thử Windows | Game còn cần hỏi gì? |
| --- | --- | --- |
| Biết muốn đặt ở ô nào | Kéo lá tới ô sáng rồi thả. | Giữ ô đó, mở **Chọn cách ra bài**. Chỉ hiện lệnh hợp lệ ở ô vừa thả. Ví dụ, gọi thường ngửa công hoặc úp thủ. |
| Biết cách ra bài, muốn game chọn ô | Bấm lá rồi bấm lệnh cạnh lá. | Tự xếp nếu các ô tương đương. Hỏi vị trí khi nó ảnh hưởng đến nước đi, chẳng hạn đặt thang Con lắc. |
| Biết cả cách dùng và ô | Bấm lá rồi kéo **nút lệnh** tới ô sáng. | Giữ lệnh và ô đã chọn. Bỏ qua câu hỏi về cách ra bài. |

Cả ba cách dùng chung danh sách nước đi từ Rust. Vẫn cần chọn mục tiêu hoặc xác nhận nhóm nguyên liệu nếu lá yêu cầu. **Esc**, chuột phải hoặc nút **×** trên bảng chọn cho phép hủy trước khi xác nhận. Khi đang kéo, thả ra ngoài vùng hợp lệ cũng trả lá về. Lúc hủy, số lá, LP, lượt gọi và trạng thái trận giữ nguyên.

## Ba dấu hiệu giúp tách yêu cầu

- **Drag and drop**. Người chơi giữ chuột trên lá, di chuyển và mong thấy lá đi theo tay cho tới lúc thả.
- **Target size**. Lá đã đi theo, nhưng thả ở mép ô sáng lại chọn ô bên cạnh hoặc bấm nhầm nút.
- **Gutters**. Ngay cả khi chuột đứng yên, bài trên tay, khung chọn và chữ đã đè lên nhau.

Ưu tiên **drag and drop** vì người chơi cần biết ô nào sẽ nhận lá. Trong `Client/CardDrag.cs`, lá được giữ cùng danh sách lệnh của bàn lúc nhấn. Khi thả lá để đặt, `Client/DropChoices.cs` giữ ô, hiện lệnh và cho xem trước tư thế. Bấm lệnh trực tiếp dùng `Client/PlayCommands.cs` để xét có cần hỏi vị trí hay không.

## Chín thuật ngữ để giao việc, theo thứ tự ưu tiên

| Thuật ngữ và hệ thống tham khảo | Ý nghĩa trong trận | Câu giao việc |
| --- | --- | --- |
| [Drag and drop](https://learn.microsoft.com/en-us/windows/apps/develop/data/drag-and-drop) · Windows | Giữ, kéo và thả một đối tượng vào nơi nhận. | Cho kéo lá từ tay hoặc Bộ phụ vào sân, kéo từ quái đang ở sân để chọn đích đánh. |
| [Drop target](https://learn.microsoft.com/en-us/windows/apps/develop/data/drag-and-drop) · Windows | Vùng nhận của mỗi nước đi hợp lệ. | Dùng cùng một vùng để báo sáng và nhận thả. Khi hai ô sát nhau, chỉ một ô được báo đang chọn. |
| [Pointer cancellation](https://www.w3.org/WAI/WCAG22/Understanding/pointer-cancellation.html) · W3C | Người chơi có thể hủy trước lúc hành động có hiệu lực. | Thả ra ngoài, nhấn Esc hoặc chuột phải thì trả lá về chỗ cũ. Kiểm tra cả số lá và lượt gọi còn lại. |
| [Drag threshold](https://docs.unity3d.com/Packages/com.unity.ugui@2.0/api/UnityEngine.EventSystems.EventSystem.html#UnityEngine_EventSystems_EventSystem_pixelDragThreshold) · Unity | Quãng di chuyển đủ để phân biệt kéo với nhấp hơi run tay. | Thử xê dịch 8 và 10 đơn vị quanh ngưỡng 9 trên mặt phẳng 1600 × 900 của game. |
| [Pointer capture](https://developer.mozilla.org/en-US/docs/Web/API/Pointer_events) · Web | Lá đã nhận cú nhấn tiếp tục nhận chuyển động dù con trỏ đi qua nút khác. | Kéo ngang nút Kết thúc lượt rồi nhả bên ngoài. Kiểm tra nút có giữ nguyên lượt và lá có hết bám chuột khi đổi cửa sổ. |
| [Drag UI](https://learn.microsoft.com/en-us/windows/apps/develop/data/drag-and-drop) · Windows | Phản hồi nhìn thấy khi kéo cho biết thao tác sắp xảy ra. | Đánh dấu ô sẽ nhận lá khi kéo. Sau khi thả, xem trước mặt ngửa hoặc mặt úp theo từng lựa chọn. Khi tấn công, dùng mũi tên chỉ đích. |
| [Aspect ratio](https://developer.mozilla.org/en-US/docs/Web/CSS/Reference/Properties/aspect-ratio) · CSS | Tỉ lệ rộng trên cao giữ hình meme đúng dáng khi thu nhỏ. | Lấy tỉ lệ bản in 660 × 1062 trong `FramingStore.cs` để tính chiều còn lại cho lá 2D, kể cả lúc kéo. |
| [Gutters](https://developer.mozilla.org/en-US/docs/Glossary/Gutters) · CSS Grid | Khoảng trống giữa hàng và cột tách rõ các nhóm thao tác. | Dành dải riêng cho tay bài, tính cả nhãn và lúc nhấc lá. Vẽ số công, thủ trên nền riêng để viền chọn tránh dòng số. |
| [Target size](https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum.html) · W3C | Diện tích bấm được quyết định khả năng chọn chính xác. | Thử nhấp sát mép hai nút cạnh nhau và lá giữa một tay đông. Chừa khoảng trống quanh nút nhỏ. |

## Hai lĩnh vực có thể học theo

- **Thiết kế ứng dụng máy tính**. Học cách Windows cho xem trước đích và thao tác bằng *drag UI*. Bàn bài còn phải theo luật. Thả quái Đồng bộ vào ô chung chỉ được chuyển sang bước chọn nguyên liệu khi vẫn còn chi phí cần xác nhận.
- **Thiết kế web dễ tiếp cận**. Áp dụng *gutters*, *target size* và [cách thay thao tác kéo bằng nhấp](https://www.w3.org/WAI/WCAG22/Understanding/dragging-movements.html). Đơn vị CSS và tọa độ Unity có tỉ lệ khác nhau. Thử trực tiếp trên cửa sổ game có viền đen.

## Điều dễ sót khi duyệt

1. **Cùng một ô, hai tư thế.** Kéo quái thường vào ô số 2. Thả, trỏ lần lượt vào ngửa công và úp thủ. Hình xem trước và lá sau khi hạ đều phải ở giữa ô 2, không lấn ô 1 hay 3. Thử thêm ở hai mép bàn và hai ô chung khi được phép.
2. **Hủy trước khi trả phí.** Thử hủy tại bảng chọn, rồi thử hủy khi đang chọn nguyên liệu. Kiểm tra tay, sân, mộ, LP và lượt gọi. Nếu thả phép vào hàng sau rồi chọn kích hoạt, kiểm tra game hỏi đúng mục tiêu của phép.
3. **Đọc và bấm.** Thử lại các trường hợp từng gặp ở bản `zip18`. Bài 2 và 10 phải đọc được chỉ số quái thủ khi chọn nguyên liệu. Mèo “Hả?” phải thấy đủ lệnh đầu, cuối. Về Sửa bộ bài sau căn ảnh vẫn phải bấm được Hoàn tác.
4. **Nối lại LAN.** Thử mất kết nối cả lúc đang kéo và khi bảng chọn đang mở. Nếu bàn đã đổi, bỏ lựa chọn cũ trước khi nhận lệnh tiếp theo.

## Yêu cầu viết lại

Cho tôi kéo lá vào ô mình muốn, thả tay rồi mới chọn cách đặt. Nếu tôi bấm lệnh, tự xếp ô thông thường. Nếu tôi kéo chính lệnh vào ô, giữ cả hai lựa chọn. Chỉ gửi một nước khi đã đủ mục tiêu và chi phí. Hủy phải giữ nguyên thế trận. Căn đều các lá cùng hàng, giữ tỉ lệ hình, chừa chỗ cho nhãn, lời nhắc và vùng bấm. Thử ở 1280 × 720, 1600 × 900 và cửa sổ 4∶3 với cả quái nằm ngang, tay bài đông, Bộ phụ và lúc tái kết nối.
