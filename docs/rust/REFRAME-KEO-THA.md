# Meme Duel · Kéo một lá, thả đúng ô

## Cùng một nước đi, nhiều cách nhập

[Hướng dẫn Master Duel của Gamers.wiki](https://gamers.wiki/en/games/yu-gi-oh-master-duel/wiki) mô tả kéo lá ra sân rồi xác định cách chơi lá đó. [KONAMI](https://ja-support1.konami.com/hc/ja/articles/4415130517401) cũng chỉ cách tìm điều khiển trong game. Hai điểm áp dụng ở Meme Duel là hiển thị lệnh cạnh bàn và cho phép chuyển giữa bấm và kéo ngay trong một lượt.

Trong bản Windows, bấm chọn lá để xem cách ra bài. Bấm lệnh vàng để dùng ô đang đề xuất, hoặc kéo chính nút lệnh đến ô khác. Kéo từ lá thì đổi cách bằng con lăn, R hoặc Tab trước khi thả. Cả ba đường đều kiểm tra lại ô và chi phí theo danh sách nước đi của máy luật. Lúc hủy, phiên bản trận đấu giữ nguyên.

## Ba dấu hiệu giúp tách yêu cầu

- **Drag and drop**. Người chơi giữ chuột trên lá, di chuyển và mong thấy lá đi theo tay cho tới lúc thả.
- **Target size**. Lá đã đi theo, nhưng thả ở mép ô sáng lại chọn ô bên cạnh hoặc bấm nhầm nút.
- **Gutters**. Ngay cả khi chuột đứng yên, bài trên tay, khung chọn và chữ đã đè lên nhau.

Ưu tiên **drag and drop** vì điều người chơi cần tự điều khiển là cả đường đi. Trong `Client/CardDrag.cs`, lá được giữ cùng danh sách lệnh của bàn lúc nhấn. Vùng thả và cách bố trí phải cho người chơi thấy chính xác lệnh nào sẽ chạy khi buông tay.

## Chín thuật ngữ để giao việc, theo thứ tự ưu tiên

| Thuật ngữ và hệ thống tham khảo | Ý nghĩa trong trận | Câu giao việc |
| --- | --- | --- |
| [Drag and drop](https://learn.microsoft.com/en-us/windows/apps/design/input/drag-and-drop) · Windows | Giữ, kéo và thả một đối tượng vào nơi nhận. | Cho kéo lá từ tay hoặc Bộ phụ vào sân, kéo từ quái đang ở sân để chọn đích đánh. |
| [Drop target](https://learn.microsoft.com/en-us/windows/apps/design/input/drag-and-drop) · Windows | Vùng nhận của mỗi nước đi hợp lệ. | Dùng cùng một vùng để báo sáng và nhận thả. Khi hai ô sát nhau, chỉ một ô được báo đang chọn. |
| [Pointer cancellation](https://www.w3.org/WAI/WCAG22/Understanding/pointer-cancellation.html) · W3C | Người chơi có thể hủy trước lúc hành động có hiệu lực. | Thả ra ngoài, nhấn Esc hoặc chuột phải thì trả lá về chỗ cũ. Kiểm tra cả số lá và lượt gọi còn lại. |
| [Drag threshold](https://docs.unity3d.com/Packages/com.unity.ugui@2.0/api/UnityEngine.EventSystems.EventSystem.html#UnityEngine_EventSystems_EventSystem_pixelDragThreshold) · Unity | Quãng di chuyển đủ để phân biệt kéo với nhấp hơi run tay. | Thử xê dịch 8 và 10 đơn vị quanh ngưỡng 9 trên mặt phẳng 1600 × 900 của game. |
| [Pointer capture](https://developer.mozilla.org/en-US/docs/Web/API/Pointer_events) · Web | Lá đã nhận cú nhấn tiếp tục nhận chuyển động dù con trỏ đi qua nút khác. | Kéo ngang nút Kết thúc lượt rồi nhả bên ngoài. Kiểm tra nút có giữ nguyên lượt và lá có hết bám chuột khi đổi cửa sổ. |
| [Drag UI](https://learn.microsoft.com/en-us/windows/apps/design/input/drag-and-drop) · Windows | Phản hồi nhìn thấy trong lúc kéo cho biết thao tác sắp xảy ra. | Cho thấy mặt úp khi đặt thủ, mũi tên khi tấn công và vị trí sắp nhận lá. Chừa số ô đích dễ đọc. |
| [Aspect ratio](https://developer.mozilla.org/en-US/docs/Web/CSS/Reference/Properties/aspect-ratio) · CSS | Tỉ lệ rộng trên cao giữ hình meme đúng dáng khi thu nhỏ. | Lấy tỉ lệ bản in 660 × 1062 trong `FramingStore.cs` để tính chiều còn lại cho lá 2D, kể cả lúc kéo. |
| [Gutters](https://developer.mozilla.org/en-US/docs/Glossary/Gutters) · CSS Grid | Khoảng trống giữa hàng và cột tách rõ các nhóm thao tác. | Dành dải riêng cho tay bài, tính cả nhãn và lúc nhấc lá. Vẽ số công, thủ trên nền riêng để viền chọn tránh dòng số. |
| [Target size](https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum.html) · W3C | Diện tích bấm được quyết định khả năng chọn chính xác. | Thử nhấp sát mép hai nút cạnh nhau và lá giữa một tay đông. Chừa khoảng trống quanh nút nhỏ. |

## Hai lĩnh vực có thể học theo

- **Thiết kế ứng dụng máy tính**. Học cách Windows cho xem trước đích và thao tác bằng *drag UI*. Bàn bài còn phải theo luật. Thả quái Đồng bộ vào ô chung chỉ được chuyển sang bước chọn nguyên liệu khi vẫn còn chi phí cần xác nhận.
- **Thiết kế web dễ tiếp cận**. Áp dụng *gutters*, *target size* và [cách thay thao tác kéo bằng nhấp](https://www.w3.org/WAI/WCAG22/Understanding/dragging-movements.html). Đơn vị CSS và tọa độ Unity có tỉ lệ khác nhau. Thử trực tiếp trên cửa sổ game có viền đen.

## Điều dễ sót khi duyệt

Ảnh kiểm thử `zip18` cho thấy ba chỗ cần thử lại. Trong bài 2 và 10 của Hướng dẫn chơi, viền nguyên liệu ngang qua chỉ số quái thủ. Khi chọn Mèo “Hả?” ở trận thường, bảng lệnh cắt dòng đầu và cuối. Khi quay lại Sửa bộ bài sau căn ảnh, thông báo che một phần Hoàn tác. Kéo còn cần thử lúc mất kết nối LAN giữa chừng. Nếu trạng thái đã đổi, bỏ lựa chọn cũ trước khi nhận lệnh tiếp theo.

## Yêu cầu viết lại

Cho tôi nhấc và kéo bài theo con trỏ, thấy rõ ô sẽ nhận và cách ra bài trước khi thả. Giữ cách nhấp lá rồi nhấp đích cho người thích chơi từng bước. Một lần thả hợp lệ chỉ gửi một lệnh sau khi xác nhận đủ chi phí. Hủy phải giữ nguyên thế trận. Căn đều các lá cùng hàng, giữ tỉ lệ hình, chừa chỗ cho nhãn, lời nhắc và vùng bấm. Thử ở 1280 × 720, 1600 × 900 và cửa sổ 4∶3 với cả quái nằm ngang, tay bài đông, Bộ phụ và lúc tái kết nối.
