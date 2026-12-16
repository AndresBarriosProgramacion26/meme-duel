# Bệ theo sân, linh thú chọn tự do

## Thử trong bản 11

Mở **Linh thú → Bộ sân → Luna → Dùng trọn bộ**. Chọn **Mực → CHỌN MỰC** rồi vào **Xem thử sân**. Bạn sẽ thấy Mực đứng trên bệ quỹ đạo ở nửa gần. Đặt **Sân đối thủ** thành **Vịnh san hô** để so với Mực trên vỏ sò ở nửa xa. Nút **Dùng sân này** chỉ lưu sân của bạn. Linh thú bên kia trong màn thử được chọn theo bộ của sân đó. Trong LAN, mỗi người tự chọn cả sân lẫn linh thú.

[Xem cách đổi và dựng lại các mẫu](LINH-THU.md). [Mỗi bệ](../../unity/MemeDuel/Assets/Scripts/Studio/Podiums.cs) có thân, vòng xoay và phần nhún riêng. Nút **Thử bệ** trong **Xem gần** cho phép xem và nghe từng bệ. Trong cài đặt giảm chuyển động, đèn vẫn phản hồi khi chạm.

### Kết quả thử ngày 16/12/2026

* **Phối bộ.** [Phép thử trên bản Windows](../../unity/MemeDuel/Assets/Scripts/Client/CompanionAudit.cs) đã duyệt 32 cách phối, kiểm tra lưu cả bộ, giữ sân khi đổi linh thú, chạm thử và mở lại bản ghi. Làm lại ở 960 × 540, 1280 × 960, 1920 × 1080 và 1920 × 810. Kích thước cuối dùng Direct3D 12.
* **Tư thế.** [Phép đo khoảng hở](../../scripts/arena/familiars/probes/DuelFamiliar.GroundAudit.cs) đã kiểm tra 405.104 tư thế ở 7 góc từ 7° đến 78°. Khoảng hở nhỏ nhất trong mẫu là 0,70 mm ở xúc tu sau của Mực. Trong bốn cảnh ghép Blender đã mở lại, 294 khung hình mỗi cảnh đều giữ khoảng hở dương.
* **Đỡ đòn.** Đã chụp riêng pha ngắm, chạm và bật lại của 8 linh thú ở cả hai phía. Nút chạm bệ và linh thú hoạt động cục bộ, không gửi lệnh thay đổi trạng thái đấu.
* **LAN.** [Hai máy khách trên cùng một máy Windows](../../unity/MemeDuel/Assets/Scripts/Network/LanAudit.cs) phối Mực với Trạm quỹ đạo, Luna với Vịnh san hô. Hai phía khớp 115 trạng thái công khai, giữ được lựa chọn khi kết nối lại và khi vào trận tái đấu. Vẫn cần xác nhận kết nối giữa hai máy vật lý trên mạng của người chơi.

## Ba dấu hiệu ở bản thử 10

| Vấn đề | Dấu hiệu để nhận ra |
| --- | --- |
| Hình khối của bệ, **Mesh** | Trong `map-23.png`, bệ xanh ngọc ở Vịnh san hô và bệ tím ở Trạm quỹ đạo có cùng hình đĩa chia vạch. Che màu đi sẽ khó biết bệ thuộc sân nào. |
| Bố cục, **Staging** | Trong `in-match.png` và `choices.png`, tai Mướp và vương miện Bit ở sát bảng LP. Khi làm linh thú cao hơn, cần kiểm tra cả tư thế vươn lên. |
| Ghép bộ, **Enum** | Màn thử sân có bốn lựa chọn cho mỗi nửa. [FieldPreview](../../unity/MemeDuel/Assets/Scripts/Client/FieldPreview.cs) chỉ lưu sân gần và dùng phép chia dư cho 4 để chọn linh thú phía xa. Chưa có cách thử đủ tám con ở đó. |

**Ưu tiên thay dáng bệ theo từng nửa sân.** [Nguồn Blender](../../arena/blender/stage/build_stage.py) của bản 10 dựng một mẫu `Dock`. [DuelStage](../../unity/MemeDuel/Assets/Scripts/Studio/DuelStage.cs) gắn mẫu ấy dưới cả hai linh thú, còn [FieldSurrounds](../../unity/MemeDuel/Assets/Scripts/Studio/FieldSurrounds.cs) đổi màu theo sân. Ở bản 11, hình dáng bốn bệ giúp nhận ra chủ đề ngay cả khi hai người cùng chọn Mướp.

## Bốn bộ sân

| Mã sân | Bệ dựng trong Blender | Linh thú 3D đi kèm | Phản ứng gợi ý khi chạm |
| --- | --- | --- | --- |
| 0 · Toàn cầu | [Tay cầm máy game và mâm xoay](../../arena/blender/stage/build_arcade_dock.py) có nút nổi | 4 · Turbo, chó Shiba | Dựng tai, giơ chân, đuôi vẫy theo sau |
| 1 · Phố đèn lồng | [Trống hội](../../arena/blender/stage/build_silk_dock.py) sơn đỏ, viền vàng và đèn nhỏ | 5 · Lân, lân sư | Cúi chào, chớp mắt rồi ngẩng đầu theo nhịp trống |
| 2 · Vịnh san hô | [Vỏ sò xòe](../../arena/blender/stage/build_coral_dock.py) có gân nổi và ngọc trai | 6 · Mực, bạch tuộc | Nhấc một xúc tu chào, các xúc tu dưới giữ thân ổn định |
| 3 · Trạm quỹ đạo | [Bệ đáp](../../arena/blender/stage/build_orbit_dock.py) có vành quỹ đạo và đèn dẫn hướng | 7 · Luna, thỏ không gian | Nhún nhẹ, tai gập rồi bật trở lại |

Giữ mã và nét riêng của [bốn linh thú cũ](LINH-THU.md). Chỉnh Mướp để bàn chân vẫy không che mắt, làm rõ nét mặt trên màn hình của Bit, giữ kính Yuzu tách khỏi miệng cốc và cho cánh Quạc khép gọn khi nghỉ. Duyệt các điểm này ở cả góc đấu và góc xem gần.

## Mười thuật ngữ theo mức ảnh hưởng đến bản dựng

| Từ và nguồn | Nghĩa | Mục tiêu thiết kế | Giao việc cụ thể |
| --- | --- | --- | --- |
| 1. [Mesh · Unity](https://docs.unity3d.com/6000.3/Documentation/Manual/AnatomyofaMesh.html) | Các đỉnh nối thành mặt tạo ra hình dáng của vật. | Bệ đồng bộ với sân | Nhìn đường bao phải phân biệt được trống, sò, tay cầm và bệ đáp. |
| 2. [Parent and child relationship · Unity](https://docs.unity3d.com/6000.3/Documentation/Manual/class-Transform.html) | Vật con thừa hưởng vị trí, góc và tỷ lệ của vật cha. | Bệ theo từng nửa | Đặt bệ và linh thú dưới cùng một điểm gốc của mỗi bên, để vòng đèn xoay độc lập. |
| 3. [Enum · C#](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/enum) | Mỗi lựa chọn có tên và mã số cố định. | Thêm linh thú theo bộ | Giữ hai danh sách mã riêng cho sân và linh thú, ghi rõ bốn cặp gợi ý. |
| 4. [Animation Rig · Unity](https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.2/manual/RiggingWorkflow.html) | Hệ khớp và bộ điều khiển giúp tạo dáng từng phần của nhân vật. | Làm lại linh thú | Điều khiển riêng tai, cánh, đuôi hoặc xúc tu bằng mã của từng mẫu. |
| 5. [Staging · Adobe](https://www.adobe.com/uk/creativecloud/animation/discover/principles-of-animation.html) | Góc nhìn và bố cục dẫn mắt đến hành động chính. | Nhìn rõ linh thú | Giữ mắt, miệng và dấu hiệu nhận diện rõ dưới bảng LP ở cả hai phía. |
| 6. [Local Position · Unity](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Transform-localPosition.html) | Vị trí của một vật được đo từ vật cha. | Đứng đúng trên bệ | Dùng chung mốc mặt bệ, chỉnh tư thế từng con để chân không xuyên sàn. |
| 7. [Secondary Action · Adobe](https://www.adobe.com/uk/creativecloud/animation/discover/principles-of-animation.html) | Cử động phụ làm rõ hành động chính mà vẫn giữ người xem tập trung vào nó. | Sinh động hơn | Cho Turbo chào bằng chân, đuôi vẫy nhẹ sau đó. |
| 8. [Animation State Machine · Unity](https://docs.unity3d.com/6000.3/Documentation/Manual/AnimationStateMachines.html) | Các trạng thái và quy tắc chuyển giữa chúng quyết định động tác đang diễn ra. | Phản ứng trong trận | Khi bị đánh, ngắt động tác chào, phản ứng đúng nhịp rồi về nghỉ hoặc chuyển sang thua. |
| 9. [Serialization · Serde](https://serde.rs/) | Dữ liệu được chuyển thành dạng có thể lưu hoặc gửi giữa hai máy. | Dùng bộ trong LAN | Gửi mã sân và linh thú của từng người, mỗi máy tự dựng bệ theo mã sân. |
| 10. [Animation from Interactions · W3C](https://www.w3.org/WAI/WCAG22/Understanding/animation-from-interactions.html) | Người dùng có thể tắt chuyển động phụ do thao tác của mình kích hoạt. | Chơi thoải mái | Khi giảm chuyển động, giữ phản hồi bằng nét mặt, bỏ nhún và quay. |

## Học từ hai nghề

* **Thiết kế mô hình trưng bày.** Chọn dáng đế và chất liệu theo bối cảnh, giữ mặt đặt chân ở cùng độ cao để thay nhân vật. Trong game, nhân vật còn nhún và đỡ đòn nên phải kiểm tra **Mesh** và **Local Position** khi chuyển động hết biên độ.
* **Đạo diễn hoạt hình.** Dùng **Staging** và **Secondary Action** để đọc được nét mặt trước khi thấy chi tiết phụ. Người chơi còn phải đọc lá bài và theo dõi lượt, nên dành chuyển động lớn cho lúc trúng đòn hoặc kết thúc ván.

## Đề bài sau khi làm rõ

> Cho mỗi nửa sân một bệ 3D đúng chủ đề. Dùng **Mesh** riêng cho bốn bệ và **Animation Rig** cho từng linh thú. Chỉnh bốn con cũ, thêm Turbo, Lân, Mực và Luna. Cho áp dụng cả bộ trong một lần hoặc tự ghép bất kỳ linh thú nào với bất kỳ sân nào. Ví dụ, chọn bộ Trạm quỹ đạo rồi đổi Luna sang Mực thì Mực đứng trên bệ đáp. Khi chỉ đổi sân sang Phố đèn lồng, Mực đứng trên trống đỏ.

## Các ca cần chạy lại khi sửa mẫu

Thử từng thay đổi ở góc xem gần và trong một ván đấu.

* **Bệ.** Trong bốn nguồn Blender, `Body` giữ thân bệ đứng yên, `Meter` xoay quanh tâm và `Pulse` nâng chi tiết nhỏ tối đa 4 cm. Thử ở biên độ lớn nhất để tránh xuyên chân, kéo cả con xoay theo hoặc che bảng LP.
* **Lựa chọn.** Thử đủ 4 × 8 = 32 cách phối mỗi người ở [phòng linh thú](../../unity/MemeDuel/Assets/Scripts/Client/CompanionRoom.cs) và trên bàn. Kiểm tra chọn cả bộ, đổi riêng sân, đổi riêng linh thú, hủy xem thử và mở lại game. Hồ sơ cũ giữ nguyên lựa chọn. Thử nửa xa không ghi đè hồ sơ đối thủ.
* **Trong trận.** Dùng [các tư thế hiện có](../../unity/MemeDuel/Assets/Scripts/Familiars/DuelFamiliar.Rig.cs) để thử chạm, đỡ đòn, hồi LP, thắng và thua, cả khi bật giảm chuyển động. Kiểm tra [điểm trúng đòn](../../unity/MemeDuel/Assets/Scripts/Studio/DefendedSeat.cs) ở thân từng con, nhất là Mực thấp và Luna tai dài. [Triệu hồi 2D](../../unity/MemeDuel/Assets/Scripts/Studio/ScreenSummons.cs) vẫn dùng lá bài hoặc quái của lá đó.
* **LAN.** Bản 10 giới hạn cả hai mã ở 0–3. Kiểm tra [Unity](../../unity/MemeDuel/Assets/Scripts/Network/LanMatch.cs) và [Rust](../../arena/lan/src/protocol.rs) cùng nhận sân 0–3, linh thú 0–7 và từ chối mã ngoài khoảng. Thử hai máy chọn cùng con trên hai sân khác nhau rồi kết nối lại. Bệ phải đúng phía, luật và kết quả trận giữ nguyên.
