# Soi bài trong Meme Duel

## Cùng là “lấp lánh”, có ba vấn đề khác nhau

- **Rarity** quyết định nơi đặt nhũ. Dấu hiệu cần sửa là bỏ nhãn N, R, SR, UR đi thì khó đoán lá nào hiếm hơn.
- **Finish** là cách bề mặt đáp lại ánh sáng. Dấu hiệu cần sửa là tên, sao, tranh và khung luôn sáng cùng lúc, hoặc vệt sáng quét qua chữ.
- **Perspective projection** quyết định độ sâu khi cầm lá. Dấu hiệu cần sửa là hai cạnh xa và gần luôn dài bằng nhau, dù người chơi kéo ngang gần hết tấm thẻ.

Ưu tiên đọc được bậc hiếm ở tư thế nhìn thẳng. Khi kéo nghiêng, lớp nhũ làm lộ thêm chi tiết. Mọi lá đều dùng chung cách cầm và thả, kể cả N.

## Bốn bậc từ thấp đến cao

[PSA minh họa cách phân bậc trên thẻ giấy](https://www.psacard.com/info/tcg/yu-gi-oh-basics-guide) bằng giấy thường, chữ bạc, tranh nhũ rồi tranh nhũ kèm chữ vàng. Meme Duel lấy cách chia vị trí bắt sáng làm cơ sở. Dải ngọc trai, các đường khắc lam và hiệu ứng huy hiệu sao thuộc thiết kế riêng của trò chơi.

| Bậc | Khi nhìn thẳng | Khi đổi góc | Vùng giữ yên |
| --- | --- | --- | --- |
| N | Giấy lì và màu loại bài | Chỉ đổi ánh sáng môi trường trên tấm giấy | Toàn bộ hình in |
| R | Tên ép bạc, gờ ngọc trai mảnh có nét cắt ở góc | Tên đổi từ bạc xanh sang trắng | Tranh, huy hiệu, luật |
| SR | Viền lam bạc và vân khắc cong ở nền tranh | Vân bạc, đốm nhỏ bắt ánh ở nền, chủ thể giữ sắc gốc | Huy hiệu, luật |
| UR | Viền cầu vồng liền mạch phủ hạt kim tuyến, tên vàng, huy hiệu kim loại | Quái có lớp bóng nhẹ và gờ sáng theo đường cắt. Mảng nền khúc xạ nhiều màu riêng | Luật, điều kiện, ATK/DEF |

Không đặt thêm sao cho phép, bẫy, Xyz hay Link. Ký hiệu và con số luôn lấy từ bản in. Bảng so trên một ảnh lấy MM-E1 làm mẫu và không đổi bậc thật của lá trong kho.

## Mười thuật ngữ để giao việc

| Từ và ví dụ | Ý người chơi và nghĩa dễ hiểu | Yêu cầu có thể kiểm tra |
| --- | --- | --- |
| 1. [Foil treatment · PSA](https://www.psacard.com/info/tcg/yu-gi-oh-basics-guide) | “Đúng thứ tự” là phân biệt lá bằng chỗ nào được ép nhũ. | Che nhãn, dùng cùng tranh và thử xếp từ N đến UR. |
| 2. [Perspective projection · Three.js](https://threejs.org/docs/pages/PerspectiveCamera.html) | “Xoay nhìn lai 2D” được sửa bằng phép chiếu khiến cạnh gần trông lớn hơn cạnh xa. | Chụp hai hướng kéo ngược nhau và đo cạnh trái, cạnh phải. |
| 3. [Alpha matte · BiRefNet lite](https://huggingface.co/clevr-tools/birefnet-lite-web) | “Quái và background” cần một bản đồ cho biết mỗi điểm thuộc nhân vật bao nhiêu phần. | Đổi ánh nền, kiểm rìa tai, tóc, phần hở giữa tay và thân. |
| 4. [Extrusion · Three.js](https://threejs.org/docs/pages/ExtrudeGeometry.html) | “Cầm như lá thật” cần đùn đường bao thành khối có bề dày. | Kéo ngang để thấy cạnh cắt chạy liên tục từ trên xuống. |
| 5. [Bevel · Three.js](https://threejs.org/docs/pages/ExtrudeGeometry.html) | Mép vát nối mặt in với lõi giấy bằng một đường phản sáng mảnh. | Mở lớn và xem mép cong có liền qua bốn góc. |
| 6. [Glints · Holographic Material Lab](https://farl.github.io/en/docs/holographic-material-demo) | “Kim tuyến ở trên” là các điểm phản sáng rời nhau trên bề mặt. | Giữ vị trí từng hạt trên giấy và chỉ thay độ sáng theo hướng nhìn. |
| 7. [Iridescence · Three.js](https://threejs.org/docs/pages/MeshPhysicalMaterial.html) | Nền UR óng nhiều màu vì sắc phản chiếu đổi theo góc nhìn và nguồn sáng. | Kéo hai góc khác nhau mà không làm toàn bộ mặt quái đổi màu. |
| 8. [Clearcoat · Three.js](https://threejs.org/docs/pages/MeshPhysicalMaterial.html) | Trên chủ thể có một lớp bóng trong suốt tách khỏi màu ảnh gốc. | Hạ độ bóng ở tâm mặt, nâng một chút ở đường bao và kiểm lại bằng mắt. |
| 9. [Pointer capture · MDN](https://developer.mozilla.org/en-US/docs/Web/API/Element/setPointerCapture) | “Có thể kéo nghiêng” cần lá đang giữ tiếp tục nhận cử chỉ khi tay ra ngoài. | Kéo qua mép rồi thả, kiểm lá về giữa và cửa sổ vẫn mở. |
| 10. [Reduced motion · W3C](https://www.w3.org/WAI/WCAG22/Techniques/css/C39) | “Tự lấp lánh nhẹ” cần cho phép dừng ánh sáng tự động. | Giữ chất liệu tĩnh, vẫn cho phép người chơi tự đổi góc. |

## Học từ ba nghề

**In thẻ** gợi ý chia khuôn ép cho từng chi tiết. Vàng thật có thể lóa dưới đèn trần, còn màn hình cần giữ tương phản chữ và số. Mượn foil treatment.

**Tách lớp hậu kỳ** cho phép dùng một ảnh duy nhất với hai kiểu bắt sáng nhờ alpha matte. Ảnh đơn thiếu phần cảnh nằm khuất sau quái. Giữ hai lớp ở đúng tọa độ của bản in để tránh lộ lỗ hổng.

**Chụp sản phẩm** dùng phối cảnh, mép vát và phản sáng để người xem cảm nhận chất liệu. Trong game, phải giữ nguyên vùng nhấn và chừa chỗ cho nút bên dưới dù lá đang nghiêng.

## Điều dễ bỏ sót

Mặt úp cần giấu toàn bộ bậc hiếm. Khi người chơi đổi ảnh, mặt nạ theo ảnh cũ hết hiệu lực. Lá đang chờ ảnh chỉ dùng phần khung phù hợp. Chữ trên mặt bài, nội dung đa ngữ và họa tiết phải nghiêng cùng một khối. Bấm ngắn lật lá trong kho, kéo qua ngưỡng rồi thả chỉ kết thúc soi. Trên tay và trên sân, kéo lá vẫn là thao tác đánh bài.

## Brief dùng lại

> Thiết kế N, R, SR và UR theo thứ tự giấy lì, tên bạc, tranh nhũ lam và tranh đa sắc viền cầu vồng. Chỉ UR có lớp nền viền cầu vồng phủ kim tuyến, tên vàng và huy hiệu đặc biệt. Dùng alpha matte giữ ánh trên quái tách khỏi nền, bảo toàn meme gốc. Khi xem lớn, cho nhũ đổi nhẹ theo thời gian và theo hướng kéo trên khối thẻ có độ dày, mép vát, phối cảnh và bóng tiếp xúc. Thử cùng một hình qua đủ bốn bậc, rồi xem bốn lá thật khi cầm, thả, lật, bật giảm chuyển động và đổi ngôn ngữ.