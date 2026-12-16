# Cú đáp phải đúng meme và có trọng lượng

## Chọn đúng việc để sửa

| Khi xem lại | Khái niệm cần thử | Phép thử nhanh |
|---|---|---|
| Thấy một người đang nhảy nhưng không nhận ra sáu lá mình vừa gom | Visual continuity | Dừng ngay trước và sau khi đổi hình. Người xem có chỉ ra cùng một nhân vật trong hai khung hình không? |
| Biết ai đánh, vẫn có cảm giác không chạm đích | Impact timing | Tắt tiếng. Chỉ ra khung đầu tiên có phản ứng trên đích rồi so với thời điểm bàn rung. |
| Đòn đã chạm mạnh nhưng khó hiểu ai mất điểm | Visual hierarchy | Che hai con số. Người xem có xác định được phía trúng đòn và loại kết quả không? |

**Ưu tiên tính liên tục của nhân vật.** “Vũ Công Người Brazil” là tên gọi trên sáu mảnh cũ. Đổi sang một người khác dù đúng quốc tịch vẫn mất câu đùa. Đối chiếu [Arisu và Flex Air ở các mốc đã xem](REFERENCES.md), tìm **Ricardo Milos** trong kho, rồi kiểm X1–X6. Phải nhận ra mặt bài trước khi mở đoạn phim do chủ máy chọn. Thiếu đoạn phim thì để chính sáu lá làm phần kết.

## Mười thuật ngữ để giao từng việc có thể xem lại

| Ưu tiên | Thuật ngữ và nguồn | Tác dụng khi chơi | Yêu cầu cho người thực hiện |
|---|---|---|---|
| 1 | [Key poses](https://www.adobe.com/creativecloud/animation/discover/animation-key-poses.html) | Đọc được khuôn mặt và tư thế trước lúc tấn công | “Chọn khung nhận diện, khung lấy đà và khung chạm từ đúng tư liệu. Đặt ba khung cạnh X1. Nêu điểm trùng và điểm khác.” |
| 2 | [Staging](https://www.adobe.com/creativecloud/animation/discover/principles-of-animation.html) | Mắt theo được lá từ tay tới ô | “Xem thử ở 1.280 × 720. Đánh dấu nơi mắt nhìn khi mặt bài rời màn hình và nơi lá thực sự đáp.” |
| 3 | [Anticipation](https://www.adobe.com/creativecloud/animation/discover/principles-of-animation.html) | Lá lùi về phía đối diện rồi tăng tốc | “Tách phần thu lực và phần bay. Dừng ở cuối thu lực, kiểm xem đoán được mục tiêu chưa.” |
| 4 | [Hitstop](https://glossary.infil.net/?t=Hitstop) | Một nhịp dừng ở tiếp xúc giúp cảm được lực | “Chỉ giữ nhịp trình diễn. Chạy cùng ván ở 30 và 60 khung/giây, đối chiếu nhịp lóe, âm chạm và thời điểm hiện kết quả.” |
| 5 | [Impulse response](https://docs.unity3d.com/Packages/com.unity.cinemachine@3.1/manual/CinemachineImpulseListener.html) | Bàn, linh thú và lá bên cạnh phản ứng theo khoảng cách | “Đặt một lá gần, một lá xa. Đo độ lệch cực đại và lúc trở về. Chuyển sang giảm chuyển động rồi đo lại.” |
| 6 | [Radial cracks](https://www.sidefx.com/docs/houdini/destruction/glass.html) | Phân biệt nứt tức thời ở điểm đánh với hao mòn theo điểm còn | “So 8.000, 4.000 và 800 điểm ở mỗi phía. Đổi riêng một skin và xác minh đường nứt không tràn sang nửa sân còn lại.” |
| 7 | [Secondary action](https://www.adobe.com/creativecloud/animation/discover/principles-of-animation.html) | Linh thú phản ứng theo tính cách, bảng điểm vẫn đọc được | “Quay từng linh thú bị trừ điểm, bị chặn và bị kết liễu. Chỉ ra khác biệt ở mắt, thân và tư thế hồi lại.” |
| 8 | [Animation events](https://docs.unity3d.com/6000.0/Documentation/Manual/AnimationEventsOnImportedClips.html) | Tiếng lao, chạm, vỡ và tụt điểm có thứ tự | “Đánh dấu một mốc cho mỗi tiếng. Làm chậm rồi bỏ qua cảnh ở giữa. Không được nghe hai lần âm va chạm hoặc sót tiếng đếm.” |
| 9 | [Presentation timestamp](https://learn.microsoft.com/en-us/windows/win32/api/mfreadwrite/nf-mfreadwrite-imfsourcereader-readsample) | Clip có tốc độ khung hình thay đổi vẫn chạm đúng lúc | “Đánh dấu một khung bằng mắt rồi phát từ đầu. Kiểm lại khi tua lùi, đổi tốc độ và dùng phim có khoảng cách khung hình không đều.” |
| 10 | [Reduced motion](https://www.w3.org/WAI/WCAG22/Understanding/animation-from-interactions.html) | Có thể đọc kết quả khi người chơi nhạy với chuyển động | “Tắt chuyển động mạnh, xem lại cùng băng. Kiểm chủ đòn, đích, số điểm, trạng thái lá và người thắng.” |

Liên kết mô tả nguyên lý. Đọc [mã nhịp diễn](../../unity/MemeDuel/Assets/Scripts/Studio/Choreography.cs) để biết game thực hiện ra sao. Bảng trên cũng chứa các phép kiểm thủ công dành cho lần chỉnh tiếp theo.

## Ba nghề giải cùng một bài toán

- **Dựng hài.** Một khung nhìn sang người chứng kiến có thể làm câu đùa rõ hơn. Thử bỏ tiếng, xem nụ cười trong nguồn hiện đủ lâu chưa. Không tự dựng người đóng thay.
- **Dàn dựng đấu đối kháng.** Người chơi dựa vào lấy đà, tiếp xúc và phản ứng để biết có trúng hay bị chặn. Điểm chạm phải trùng vị trí linh thú khi mất điểm trực tiếp. Đánh quái giữ đích tại lá.
- **Dựng âm theo hình.** Nghe bằng loa nhỏ để kiểm tiếng chạm có còn nghe được khi phần trầm yếu. Chuyển giữa nhạc nhỏ và nhạc thường. Giữ riêng tiếng điểm đang chạy và tiếng số dừng.

## Ràng buộc dễ sót

1. Đếm đủ sáu mã khác nhau trên tay và ngửa trên sân cộng lại. Lá úp và mã trùng không được cộng thêm. Chỉ mở cảnh sau khi Rust chốt. Tua, dừng, xem nhanh hoặc thiếu tệp gốc đều giữ nguyên kết quả. Khi chơi với bạn, chỉ lộ đúng sáu mã vào lúc thắng.
2. [Tua đến vị trí](https://learn.microsoft.com/en-us/windows/win32/api/mfreadwrite/nf-mfreadwrite-imfsourcereader-setcurrentposition) có thể trả mẫu trước thời điểm chọn. Dùng dấu thời gian của mẫu thực. Ghi mốc kèm SHA-256 để đổi tệp không áp nhầm mốc cũ.
3. Tư liệu gốc ở máy người chơi. Kiểm quyền và bản phù hợp trước khi chia sẻ. Đọc [giới hạn của clip](CLIP-X1.md). Thử lại khi không có clip, không có tiếng ở thiết bị và khi đối thủ có clip khác.
4. Chấn động ảnh hưởng phần nhìn. Không làm thay đổi va chạm luật, vị trí logic, thứ tự bài hay bộ đếm kết nối lại. Đặt lại mọi tư thế và vết nứt khi tái đấu.

## Yêu cầu viết lại

### Tiếng Việt

Giữ đúng meme của sáu lá Kẻ Nhảy Múa và chỉ đổi tên hiển thị thành Vũ Công Người Brazil. Khi thắng, cho thấy đủ sáu mặt thật. Nếu người chơi chọn một đoạn phim gốc phù hợp, phát nó với khung ra đòn đã đánh dấu. Cho lá cấp cao đáp có lực, nứt từ điểm chạm và làm lá gần nảy nhẹ rồi nằm lại đúng chỗ. Đánh trực tiếp trúng linh thú dưới bảng điểm của phía bị đánh. Cho linh thú phản ứng, viền đỏ, âm va chạm và tiếng tụt điểm theo cùng nhịp. Hai nửa sân có skin và mức hao mòn riêng. Giữ lựa chọn xem nhanh và giảm chuyển động.

### English

Keep the existing six-piece dancing meme and change its display name to Vũ Công Người Brazil. Reveal the six actual prints on victory. If the player selects suitable original footage, align its marked hit frame with the finishing beat. Give high-level arrivals a distinct wind-up, a local fracture and a short rebound for nearby cards. Direct attacks should land on the defending companion below the life display. Coordinate its reaction with edge feedback, impact sound and the life counter. Keep separate skins and wear on each half of the board. Preserve quick playback and reduced motion.
