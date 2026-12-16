# Bốn chủ đề sân và trang trí 3D có thể bấm trong Meme Duel

## Ba vấn đề khi thêm sân và làm nổi vật trang trí

| Vấn đề có thể gặp | Dấu hiệu phân biệt trên bản thử 09 |
| --- | --- |
| Hình khối, **Mesh** | Nhìn xiên vẫn thấy hình lớn đi theo mặt sàn. Vật dựng nổi lại quá nhỏ ở góc đấu. |
| Mã chủ đề, **Enum** | Chọn sân mới nhưng tải lại bị đổi sân hoặc bị từ chối khi vào phòng LAN. Đây là rủi ro của bản chỉ nhận hai mã. |
| Phản hồi khi bấm, **Pointer Click** | Nhìn một lúc rồi bấm thử vẫn chỉ thấy cùng một nhịp đung đưa. |

**Ưu tiên để người chơi nhận ra từng sân từ góc đấu, rồi bấm được vật đặc trưng ngay tại đó.** Trong ảnh `field-01.png` kích thước 1366 × 768 của bản thử 09, mắt nhận ra mái phố phía trên và hình ma màu xanh phía dưới trước khi thấy bốn món nhỏ gắn trên viền. Nếu chỉ thêm chuyển động vào bốn món nhỏ thì mảng trang trí lớn vẫn nằm phẳng.

## Bốn lớp cần xử lý riêng

Đây là đối chiếu với bản thử 09 trước đợt chỉnh sửa. Các mục bên dưới là tiêu chí kiểm tra khi đổi hình khối, chuyển động hoặc vị trí đặt.

| Lớp | Đã có ở bản thử 09 | Điều cần nhìn thấy khi thử lại |
| --- | --- | --- |
| Mặt sân | [DuelStage](../../unity/MemeDuel/Assets/Scripts/Studio/DuelStage.cs) đặt ảnh của hai nửa lên hai mặt phẳng. Hình in ở hai mép nằm chung với nền. | Nền vẫn giữ họa tiết nhận diện. Tại chỗ dựng vật nổi, bỏ hình in trùng để dưới chân không còn bản sao. |
| Vật gắn trên viền | [Nguồn Blender](../../arena/blender/stage/build_scenery.py) và [StudioModel](../../unity/MemeDuel/Assets/Scripts/Studio/StudioModel.cs) đã cho phép dùng chung hình khối và tách phần chuyển động. [FieldSurrounds](../../unity/MemeDuel/Assets/Scripts/Studio/FieldSurrounds.cs) đặt hai vật cho mỗi nửa. | Nhìn được mặt trên, mặt bên, chân đế và bóng sát chân từ góc chơi. Thử ở góc xiên để kiểm tra độ dày và các chỗ che nhau. |
| Hậu cảnh | [Cove.shader](../../unity/MemeDuel/Assets/Resources/Studio/Cove.shader) vẽ cảnh xa bên dưới bàn, có đường chân trời hoặc dải đèn theo chủ đề. | Giữ cảnh xa dịu hơn vật ở gần. Vật nhô khỏi mép bàn có hình khối riêng, tách khỏi cảnh xa khi đổi góc nhìn. |
| Thao tác | [FieldPreview](../../unity/MemeDuel/Assets/Scripts/Client/FieldPreview.cs) cho thử hai nửa và chỉ lưu phía mình. [CardDrag](../../unity/MemeDuel/Assets/Scripts/Client/CardDrag.cs) đã xử lý kéo thả lá. Chuyển động ở viền chạy theo thời gian. | Bấm trúng mới có phản ứng riêng. Thử được lúc chọn sân và trong trận. Mọi thao tác với lá, ô bài và hộp hỏi đáp trả đều được ưu tiên. |

## Học gì từ Master Duel

Tài liệu *Yu-Gi-Oh! Master Duel tìm hiểu từ A đến Z*, mục **Duel Field** từ dòng 1499, gợi ý quan sát chi tiết bấm được của từng sân. Có hai loại bằng chứng.

* **Thao tác.** [Ghi chép của cộng đồng Nhật về Duel Field](https://wikiwiki.jp/yugioh-md-d/デュエルフィールド) mô tả chạm cây làm cả cụm cây lay, chạm ao làm cá chép nhảy, chạm đá tròn làm dung nham phun. Người viết cũng ghi cách chọn phía mình hoặc phía đối thủ đã thử trên Switch. Điểm đáng học là người chơi có thể đoán hành vi qua hình dáng vật.
* **Bố cục và nhịp.** Trong video *All Duel Fields* của Game Nubbin, [đoạn từ 0 phút 23 giây](https://www.youtube.com/watch?v=_mX7xvFWsqE&t=23s) cho thấy điểm nhấn ở hai góc chéo, [từ 2 phút 44 giây](https://www.youtube.com/watch?v=_mX7xvFWsqE&t=164s) thấy mái và ao nằm ngoài lưới bài của Foreign Capital. [Từ 3 phút 04 giây](https://www.youtube.com/watch?v=_mX7xvFWsqE&t=184s), hai cụm đá ở mép sân Volcano sáng lên, phụt thành luồng rồi dịu xuống sau vài giây. Đây là cảnh xem trước trong cửa hàng. Video chưa cho biết lúc nào người xem bấm chuột hay đối thủ có thấy cùng hiệu ứng qua mạng hay không.

Áp dụng cho bốn chủ đề của Meme Duel bằng đạo cụ riêng. Dùng khoảng trống ngoài lưới bài, cho vật phản ứng ngắn tại chỗ rồi trở về trạng thái nghỉ. Giữ phần nổi bật nhất ở giữa sân cho lá bài và chuỗi hiệu ứng.

## Thêm hai sân và giữ lựa chọn của từng người

Mỗi nửa có một công trình góc, hai vật nhỏ, hai món gắn bệ và một cụm cảnh ghép thành 15 đoạn quanh viền. Hai nửa có thể trùng chủ đề. Mã 0 và 1 giữ nguyên để đọc hồ sơ cũ.

| Mã và tên sân | Mặt sân và cảnh quanh viền | Phản ứng khi bấm riêng từng món |
| --- | --- | --- |
| 0 · Toàn cầu | Phố điện tử, máy gắp thú và trò chơi thùng. | Càng hạ xuống, khép lại, nâng mèo rồi thả. Cửa sổ trên dãy phố sáng lần lượt từ đoạn vừa bấm. |
| 1 · Phố đèn lồng | Mái ngói hai tầng, dãy nhà ven kênh, lầu trăng và hồ cá chép. | Ba đèn dưới hiên đung đưa cách nhau 0,12 giây. Bấm lầu trăng để mái nhấc lên hoặc bấm hồ để cá nhảy. |
| 2 · Vịnh san hô | Mặt sân xanh ngọc có vệt sáng nước, rạn san hô nổi ở mép. | Guồng nước quay, rương báu hé nắp, cua vẫy càng và ngọc trai nảy lên. |
| 3 · Trạm quỹ đạo | Bản đồ sao tím, trạm nổi bên rìa và hành tinh có vành. | Hai vòng cổng sao xoay ngược chiều nhau. Tên lửa rời bệ rồi hạ xuống, đĩa bay nghiêng và ăng-ten xoay. |

Trong **Linh thú → Xem thử sân**, hàng trên chọn **Sân đối thủ** để xem thử, hàng dưới chọn **Sân của bạn**. Bấm **Dùng sân này** để lưu hàng dưới. [Hồ sơ](../../unity/MemeDuel/Assets/Scripts/Client/PlayerSettings.cs), [bàn đấu](../../unity/MemeDuel/Assets/Scripts/Client/DuelClient.cs), [kết nối Unity](../../unity/MemeDuel/Assets/Scripts/Network/LanMatch.cs) và [kiểm tra dữ liệu phòng Rust](../../arena/lan/src/protocol.rs) dùng các mã 0–3. Cả hai máy cần bản hỗ trợ bốn sân nếu một người chọn mã 2 hoặc 3.

## Kiểm tra từ góc mái người chơi đã chỉ ra

1. Chọn **Phố đèn lồng** ở hàng trên để đặt mái hiên đúng góc trên trái. Bấm vào mái rồi bấm **Xem gần**. Kéo ngang để nhìn cột, phía sau và phần mái chìa ra trên đèn. Nhấn **Phát lại** hoặc phím cách khi đang nhìn ngang. Có thể thử cả 12 món hiện diện bằng hai phím mũi tên.
2. Về lại màn chọn sân và chọn **Góc thấp**. Kiểm tra bóng của mái và vị trí tương đối giữa các vật ở xa và gần. Có thể kéo xoay cả bàn. **Home** đặt lại góc máy.
3. Trong trận, bấm ngay vào vật hoặc chọn **Góc toàn sân** ở góc dưới trái để thu bảng phụ. **Trở về sân** hiện lại các bảng. Đang kéo lá, chọn mục tiêu, xem lại hoặc đáp trả thì thao tác với bài được ưu tiên.

[FieldScenery](../../unity/MemeDuel/Assets/Scripts/Studio/FieldScenery.cs) đặt từng vật và ghép dãy nhà. [FieldInput](../../unity/MemeDuel/Assets/Scripts/Client/FieldInput.cs) xác nhận lần nhấn và thả trên cùng một món, cùng đoạn viền. [PropMotion](../../unity/MemeDuel/Assets/Scripts/Studio/PropMotion.cs) điều khiển từng khớp. [Hướng dẫn Blender](BLENDER-SAN-DAU.md) chỉ cách sửa và kiểm tra 24 mô hình.

## Mười hai thuật ngữ theo mức ảnh hưởng đến bản dựng

| Từ và nguồn sử dụng | Nghĩa | Mục tiêu thiết kế | Yêu cầu cụ thể để giao việc |
| --- | --- | --- | --- |
| 1. [Mesh · Unity](https://docs.unity3d.com/6000.3/Documentation/Manual/AnatomyofaMesh.html) | Các đỉnh nối thành mặt tạo nên hình khối của vật. | “Làm thành 3D” | Dựng mái, thân và đế có độ dày, kiểm tra cả mặt bên ở góc xiên. |
| 2. [Enum · C#](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/enum) | Mỗi lựa chọn có tên và một mã số gắn cố định. | “Thêm skin bàn chơi” | Chốt bốn mã từ 0 đến 3, giữ mã khi đổi tên hiển thị hoặc sắp lại danh sách. |
| 3. [Serialization · Serde](https://serde.rs/) | Dữ liệu trong chương trình được chuyển sang dạng có thể lưu hoặc gửi đi. | Mỗi người có một nửa sân | Gửi mã sân trong dữ liệu vào phòng, kiểm tra khi nhận, giữ hoạt ảnh bấm ở máy người bấm. |
| 4. [Screen Space · Unity](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Camera.WorldToScreenPoint.html) | Đây là hệ tọa độ đo bằng điểm ảnh sau khi vật được chiếu lên màn hình. | “Nhìn 2D nó bị sượng” | Đo kích thước nhìn thấy ở cả hai phía, đặc biệt là vật ở xa, ngay trong góc chơi. |
| 5. [Object Origin · Blender](https://docs.blender.org/manual/en/5.0/scene_layout/object/origin.html) | Điểm gốc của từng bộ phận quyết định tâm xoay khi dùng chính điểm đó làm trục. | Cử động có trọng lượng | Đặt gốc tua đèn ở nút buộc, gốc cần gạt ở khớp dưới, giữ đế đứng yên. |
| 6. [Pointer Click · Unity uGUI](https://docs.unity3d.com/Packages/com.unity.ugui@2.0/manual/SupportedEvents.html) | Một lần bấm hoàn tất khi nhấn và thả trên cùng một đối tượng. | “Tương tác được” | Kiểm tra cả khi nhấn lẫn khi thả, hủy nếu người chơi đã chuyển sang thao tác khác. |
| 7. [Drag Threshold · Unity](https://docs.unity3d.com/2018.4/Documentation/ScriptReference/EventSystems.EventSystem-pixelDragThreshold.html) | Đây là khoảng dịch chuyển cho phép trước khi nhận thao tác kéo. | Bấm đồ cạnh nơi kéo bài | Dùng cùng ngưỡng với kéo bài, thử cả trường hợp đi xa rồi quay về điểm bấm. |
| 8. [Target Size · W3C](https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum.html) | Vùng nhận bấm cần đủ rộng và có khoảng cách an toàn với mục tiêu bên cạnh. | Dễ chạm đúng món | Cho bấm cả thân đèn, chừa khoảng trống với nút và bộ bài. |
| 9. [Contact Shadows · Unity HDRP](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.0/manual/Override-Contact-Shadows.html) | Bóng ở sát nơi hai bề mặt tiếp cận nhau làm rõ chỗ tiếp xúc. | Cảm giác đồ vật đặt trên bàn | Thử bóng mềm nhỏ dưới đế và kiểm tra chân vật khi đèn đung đưa. |
| 10. [MaterialPropertyBlock · Unity](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/MaterialPropertyBlock.html) | Mỗi vật có thể nhận màu riêng dù cùng dùng một vật liệu. | Hai sân có thể dùng cùng chủ đề | Bấm một vật chỉ làm vật đó sáng, tránh tạo thêm vật liệu cho mỗi lần bấm. |
| 11. [AudioSource.panStereo · Unity](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/AudioSource-panStereo.html) | Tham số này điều chỉnh độ lệch của tiếng phát giữa tai trái và phải. | Nghe phản hồi từ đúng phía | Cho tiếng cần gạt hoặc chuông lệch nhẹ theo vị trí nhìn thấy và theo mức âm hiệu ứng. |
| 12. [Animation from Interactions · W3C](https://www.w3.org/WAI/WCAG22/Understanding/animation-from-interactions.html) | Người dùng có thể tắt chuyển động phụ do thao tác của mình kích hoạt. | Trang trí sinh động trong lúc đấu | Khi giảm chuyển động, dùng đổi màu nhẹ tại chỗ thay cho nhún, xoay hoặc rung. |

## Hai ngành có thể mượn cách làm

* **Sân khấu múa rối.** Mượn cách cố định chân và chỉ giật một khớp để khán giả nhìn ra bộ phận đang chuyển động. Trong game, người xem còn phải đọc chữ nhỏ ở góc máy cố định nên cần kiểm tra lại **Object Origin** và **Screen Space** ở cả góc đấu lẫn chế độ xem gần.
* **Thiết kế giao diện web dễ tiếp cận.** Thử bấm sát mép ở cả bốn chủ đề, kiểm tra khoảng cách tới mục tiêu bên cạnh và tùy chọn giảm chuyển động qua **Target Size** và **Animation from Interactions**. Kích thước theo điểm ảnh CSS của web không thể áp thẳng vào khung hình Unity có phối cảnh.

Các tài liệu uGUI và HDRP là ví dụ về hành vi và hình ảnh cần đạt. Game giữ cơ chế nhận chuột riêng. [PropShadows](../../unity/MemeDuel/Assets/Scripts/Studio/PropShadows.cs) tạo một bản đồ độ sâu 512 × 512 hoặc 1024 × 1024 cho các vật thật. Mức tiết kiệm tắt bản đồ này.

## Đề bài dựng lại

> Cho người chơi phối hai nửa sân từ bốn chủ đề. Thêm Vịnh san hô và Trạm quỹ đạo với **Mesh** riêng, xem gần và bấm thử từng món trước khi lưu nửa của mình. Dùng mã cố định như **Enum** và kiểm tra **Serialization** để hai máy LAN cùng thấy đúng lựa chọn của mỗi người. Trong trận, phân biệt **Pointer Click** với kéo lá bằng **Drag Threshold**. Phản ứng của đồ trang trí chỉ chạy tại máy vừa bấm, đủ rõ ở góc đấu, giữ nguyên luật, linh thú và triệu hồi 2D.

## Các ca dễ sót khi thử bản mới

Sau khi dựng game trên Windows, chạy các lệnh dưới đây tại gốc repo. Mỗi lần chạy tự tạo một thư mục mới trong `arena/out/qa`. Hai tiến trình LAN dùng địa chỉ nội bộ 127.0.0.1. Cần thử riêng đường truyền giữa hai máy thật.

```powershell
node scripts/arena/check-scenery.mjs
./scripts/arena/check-player.ps1 -Scenario ornaments -Width 1920 -Height 1080
./scripts/arena/check-player.ps1 -Scenario languages
./scripts/arena/check-player.ps1 -Scenario drag
./scripts/arena/check-player.ps1 -Scenario lan -FullArt -Rounds 2
```

Khi thử ranh giới giữa bấm và kéo, [DuelGui](../../unity/MemeDuel/Assets/Scripts/Client/DuelGui.cs) dùng khung tọa độ 1600 × 900. `CardDrag` và `FieldInput` cùng bắt đầu kéo khi bình phương quãng dịch chuyển đạt 81. Thử nhấn trên cùng một món, dịch ngang lần lượt 8, 9 và 10 đơn vị trong khung đó rồi thả. Chỉ lần đầu được tính là bấm.

| Thao tác thử | Kết quả cần quan sát |
| --- | --- |
| Phối đủ 16 cặp sân, xem gần từng bên rồi trở về góc đấu. | Đúng nền, viền, cảnh xa và đồ vật cho mỗi nửa. Vùng bấm đi theo vị trí mới. |
| Lần lượt lưu bốn mã rồi mở lại game. Đổi nửa xa, thử hủy và thử lưu. | Hồ sơ chỉ ghi nửa của mình khi chọn lưu. Cả hai mã cũ vẫn đọc đúng. |
| Chủ phòng chọn 2, khách chọn 3, sau đó đổi vai và thử cả mã ngoài phạm vi 4. | Mỗi máy thấy sân của mình ở gần và sân bạn ở xa. Lựa chọn 2 và 3 hợp lệ, mã 4 bị từ chối khi vào phòng. |
| Mở màn chọn sân, sau đó vào ván ở 960 × 540, 1366 × 768 và một cửa sổ tỷ lệ 4∶3. | Điểm bấm đúng vị trí thấy trên màn hình cả khi có dải đen. Không lấn nút, bảng điểm, bộ bài, tay bài hoặc linh thú. |
| Bấm từng món ở cả hai phía khi chờ đối thủ và khi đến lượt mình. | Công trình góc có thể làm sáng cả viền cùng phía. Nửa sân bên kia giữ nguyên. Thử hai bên cùng chủ đề để bắt lỗi dùng chung màu hay trạng thái. |
| Nhấn trên vật rồi thả ra ngoài, kéo lá ngang qua vật, hoặc bấm khi đang chọn đáp trả. | Không phát hiệu ứng trang trí ngoài ý muốn. Hành động đặt lá hoặc chọn đáp trả vẫn đến đúng nơi. |
| Bấm nhanh liên tục, giữa chừng đổi sân hoặc thoát màn hình. | Không cộng dồn góc quay, tiếng hoặc vật mới. Khi quay lại, mọi bộ phận nằm đúng chỗ. |
| Tắt âm hiệu ứng rồi bật giảm chuyển động. | Dấu hiệu nhẹ tại vật vẫn cho biết đã bấm trúng, không rung toàn bàn và không phát âm ngoài cài đặt. |
| So sánh trạng thái trận và lưu lượng gửi lệnh trước, sau khi bấm ở một máy trong ván LAN. | Bấm đồ không gửi lệnh đấu, đổi lượt hay làm gián đoạn chuỗi. Kiểm tra riêng việc chọn sân và đồng bộ chủ đề. |
