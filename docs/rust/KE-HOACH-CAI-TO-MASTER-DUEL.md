# Meme Duel · Kế hoạch cải tổ trải nghiệm chơi

**Bản khảo sát ngày 16/12/2026 · Windows · trước khi triển khai đợt sửa tiếp theo**

**Mục tiêu của bản thử** là một người lần đầu mở game có thể đánh hết ván. Mỗi lần họ phải quyết định, bàn chơi cần trả lời được ba câu. Đang là lượt ai? Bây giờ mình được làm gì? Bấm xong thì lá nào, tài nguyên nào sẽ thay đổi?

Sau khi có tài liệu A đến Z, xem thêm [39 màn hình và 20 câu hỏi còn mở](DOI-CHIEU-39-MAN-HINH.md).

## Kết luận dùng để thiết kế

1. **Cho hai cách ra bài cùng dùng một danh sách lệnh.** Bấm lá để chọn lệnh cạnh lá. Kéo lá để chọn ô trước. Thả xong mới hỏi cách dùng tại ô đó. Giữ nguyên vị trí đã thả. Chỉ một lượt xác nhận và một nước được gửi xuống Rust.
2. **Giữ mắt người chơi ở nơi họ vừa thao tác.** Bảng trái giữ lá vừa xem, bên phải ưu tiên cơ hội đáp trả, giữa bàn giữ nguồn và đích. Khi chọn một mục tiêu thì những nút không liên quan nhường chỗ.
3. **Để học xong là chơi được.** Một mục tiêu, một nước, một kết quả thấy ngay. Cuối bài dẫn sang ván khác dùng đúng bộ vừa học. Sau trận cho xem lại và vào ván tiếp.
4. **Hai nửa sân có cá tính riêng, thông tin chiến thuật luôn nhất quán.** Đổi cả khung, bệ, khu mộ, ánh nền và vật trang trí của người chọn. Dùng cùng một khuôn cho ô hợp lệ, lá xem trước và lá đã hạ.

## Đã xem gì và xem đến đâu

Đã phát video trên trình duyệt, lấy mẫu khung hình theo mốc và xem dày hơn ở đoạn chọn lệnh, đặt quái, giao tranh và đáp trả. Đây là khảo sát hành trình chơi trên video của nhiều phiên bản. Chưa đăng nhập một tài khoản Master Duel để tự chơi, chưa kiểm từng khung hình của mọi video, thiết bị hay sự kiện. Quan sát giao diện trong video phát lại chỉ dùng đánh giá cách trình bày. Tài liệu quy tắc giúp diễn giải quyết định. Rust của Meme Duel vẫn là nơi xác định nước hợp lệ.

| Mạch quan sát | Mốc mở thẳng trong video | Điều thấy được |
| --- | --- | --- |
| Ba trận nhập môn | [0:30–2:10](https://www.youtube.com/watch?v=HGdcexBndhM&t=30s) · [2:30–4:36](https://www.youtube.com/watch?v=HGdcexBndhM&t=150s) · [4:52–7:16](https://www.youtube.com/watch?v=HGdcexBndhM&t=292s) | Lệnh trên lá, giao tranh, bẫy, đọc mộ rồi tự quyết định. Trợ giúp giảm dần. |
| Một ván Casual PC, từ chọn bộ tới kết quả | [10:04](https://www.youtube.com/watch?v=vptWtXcR6BA&t=604s) → [11:25](https://www.youtube.com/watch?v=vptWtXcR6BA&t=685s) → [13:07](https://www.youtube.com/watch?v=vptWtXcR6BA&t=787s) → [14:35](https://www.youtube.com/watch?v=vptWtXcR6BA&t=875s) → [17:11](https://www.youtube.com/watch?v=vptWtXcR6BA&t=1031s) → [18:09](https://www.youtube.com/watch?v=vptWtXcR6BA&t=1089s) | Chọn bộ, thứ tự, xem tay, úp, đổi lượt, được phản ứng, chiến đấu, trừ LP, thắng. Lấy mẫu các đoạn kế tiếp, xem lại đoạn 11:25 ở khoảng 0,68 giây mỗi hình. |
| Tình huống triệu hồi từ bộ | [19:42–19:54](https://www.youtube.com/watch?v=vptWtXcR6BA&t=1182s) | Chọn quái từ danh sách, xem hai tư thế, chỉ đích rồi hiện lá nằm ngang và chỉ số. Một hành động có nhiều quyết định liên tiếp. |
| Ván xếp hạng ngắn | [27:33–28:40](https://www.youtube.com/watch?v=Kd1jHhrBjPE&t=1653s) | Chọn thứ tự, hai nửa sân khác biệt, chọn mục tiêu, chuỗi, chiến thắng, nhật ký và màn kết quả. |
| Hai ván xem lại | [6:07–7:21](https://www.youtube.com/watch?v=olbCBWD73bQ&t=367s) · [7:24–12:11](https://www.youtube.com/watch?v=olbCBWD73bQ&t=444s) | Tập hợp nguyên liệu, minh họa quái, trở về sân, chuyển lượt, đòn cuối và phản hồi sát thương. Đây là góc xem lại có điều khiển phát. |
| Kiểm tra tình huống ngoài ván | [Sảnh và hồ sơ](https://www.youtube.com/watch?v=FoMNfD6cZG0&t=87s) · [bộ bài](https://www.youtube.com/watch?v=FoMNfD6cZG0&t=607s) · [Solo](https://www.youtube.com/watch?v=FoMNfD6cZG0&t=1152s) · [sự kiện](https://www.youtube.com/watch?v=FoMNfD6cZG0&t=1318s) · [cửa hàng](https://www.youtube.com/watch?v=FoMNfD6cZG0&t=1400s) | Tách mục tiêu chính, xem bộ và lá cùng lúc, chọn bài học, biết điều kiện tham gia trước khi vào. |
| Tùy biến và tương tác | [Cài đặt](https://www.youtube.com/watch?v=1XQ7rn7XInk&t=100s) · [mời đáp trả](https://www.youtube.com/watch?v=rzIWBBSq_y8&t=93s) · [đổi mặt sân và bệ](https://www.youtube.com/watch?v=tbCQM73-O2Y&t=6s) · [tạo phòng](https://www.youtube.com/watch?v=AHAu51swt1s&t=131s) · [lưu và xem lại](https://www.youtube.com/watch?v=TypugZMacCI&t=14s) | Đường vào cài đặt, chọn giữa nhiều phản ứng, xem trước phụ kiện, thiết lập phòng rồi vào danh sách bàn, lịch sử và quyền công khai tách riêng. |

## Những giây dễ hiểu nhầm

- [11:25–11:31](https://www.youtube.com/watch?v=vptWtXcR6BA&t=685s) hiện hai lệnh trên quái rồi **có hỏi ô ở 11:28**. Nếu lấy mẫu cách nhau ba giây sẽ dễ kết luận nhầm rằng game tự hạ. Với Meme Duel, chủ động rút bước này khi bấm lệnh và ô tương đương. Người kéo lá luôn có quyền chỉ ô.
- [13:07–13:17](https://www.youtube.com/watch?v=vptWtXcR6BA&t=787s) vẫn hiện biểu tượng pha đỏ cùng đường đánh khi bên bị tấn công có lựa chọn dùng bẫy. Cần hiện người giữ lượt lẫn người đang chờ trả lời.
- [14:35–14:46](https://www.youtube.com/watch?v=vptWtXcR6BA&t=875s) chọn pha, chọn đích, hiện đường đánh, con số sát thương rồi LP thay đổi. [17:11–17:15](https://www.youtube.com/watch?v=vptWtXcR6BA&t=1031s) đòn trực tiếp lao về phía người bị đánh rồi LP chạy số. Trong Meme Duel, đòn trực tiếp đánh vào linh thú bên phòng thủ.
- [19:43–19:50](https://www.youtube.com/watch?v=vptWtXcR6BA&t=1183s) chọn quái, tư thế và ô là ba quyết định riêng. Trong luồng kéo của Meme Duel, ô đã biết. Tránh hỏi lại và chỉ liệt kê các tư thế luật cho phép.

## Đối chiếu toàn bộ hành trình

Các dòng có mốc thời gian dẫn tới video. Những dòng dẫn tới hướng dẫn hoặc thông báo là đối chiếu tài liệu. Cột cuối là quyết định thiết kế của dự án.

| Phần | Bằng chứng tham khảo | Áp dụng vào Meme Duel |
| --- | --- | --- |
| 01 · Mở game | [PC 0:22](https://www.youtube.com/watch?v=vptWtXcR6BA&t=22s) và [KONAMI hướng dẫn người mới](https://us-support.konami.com/hc/en-us/articles/4812893829399-I-m-new-to-Yu-Gi-Oh-MASTER-DUEL-How-should-we-start-the-game) dẫn người mới đi tập. | Hồ sơ mới thấy lối vào hướng dẫn rõ nhất. Vẫn cho đi thẳng vào trận. Hồ sơ đang chơi dở thấy đường tiếp tục. |
| 02 · Sảnh, hồ sơ | [1:28–2:24](https://www.youtube.com/watch?v=FoMNfD6cZG0&t=88s) tách đấu, bộ, Solo, hồ sơ. | Sảnh giữ học, đấu máy, đấu bạn, truyện, kho, linh thú, xem lại. Cài đặt và ngôn ngữ luôn dễ thấy. |
| 03 · Bài đầu | [0:54–1:06](https://www.youtube.com/watch?v=HGdcexBndhM&t=54s) đánh dấu lá, lệnh rồi pha. | Chỉ một việc mỗi bước. Nhìn ra Swole Doge, tự gọi rồi hiểu vì sao Cheems vẫn có thể đi tiếp. |
| 04 · Dạy phản ứng | [3:16](https://www.youtube.com/watch?v=HGdcexBndhM&t=196s) và [5:40](https://www.youtube.com/watch?v=HGdcexBndhM&t=340s) chuyển từ chỉ dẫn sang tự phản ứng. | Hạ dần trợ giúp, cho hiện lại bằng H. Bấm nhầm giữ nguyên bàn và chỉ rõ phải làm gì. |
| 05 · Solo và truyện | [19:12–19:50](https://www.youtube.com/watch?v=FoMNfD6cZG0&t=1152s) và [giới thiệu bộ mượn](https://www.konami.com/yugioh/masterduel/us/en/). | 15 bài tập có mã bộ tương ứng. Khi sang tập tự do, lấy đúng bộ bài vừa học. Tám tập truyện giữ tiến độ riêng. |
| 06 · Kho và bộ | [10:08](https://www.youtube.com/watch?v=FoMNfD6cZG0&t=608s) hiện chi tiết, bộ chính, bộ phụ và tìm kiếm cùng lúc. | Tìm theo văn bản hiệu ứng đang đọc. Giữ mã, nguồn meme, lá phối hợp, giới hạn bộ và bản nháp. |
| 07 · Thử bộ | [KONAMI mô tả rút thử](https://www.konami.com/games/corporate/ja/news/topics/20220119/) và [hướng dẫn trình sửa bộ PC](https://outof.games/realms/yugioh/guides/138-how-to-use-yu-gi-oh-master-duels-deckbuilder-to-create-decks/). | Mở năm lá bằng chính bộ luật hiện tại. Rút lại độc lập với ván đang lưu. Bộ sai giới hạn phải nêu lỗi. |
| 08 · Nhập và chia sẻ | [KONAMI về nhập danh sách](https://us-support.konami.com/hc/en-us/articles/4813772381975-Is-it-possible-to-import-Deck-Lists-from-Official-Yu-Gi-Oh-TCG-Card-Database-to-Yu-Gi-Oh-MASTER-DUEL). | Đợt sau có thể trao đổi mã bộ, báo mã thiếu và bị rút. Studio vẫn là nơi đề xuất thay đổi để nhà phát triển duyệt. |
| 09 · Skin | [0:06–0:13](https://www.youtube.com/watch?v=tbCQM73-O2Y&t=6s) đổi phụ kiện. [Danh mục sân và bệ](https://www.masterduelmeta.com/articles/quick-news/2025/december-9/shop-updates). | Giữ mỗi người một nửa. Phong cách phòng máy và đèn lồng phải khác tới bệ, viền, khu mộ, ánh sáng và vật trang trí. |
| 10 · Âm thanh, đồ họa, thao tác | [1:40](https://www.youtube.com/watch?v=1XQ7rn7XInk&t=100s) và [0:21–0:43](https://www.youtube.com/watch?v=rzIWBBSq_y8&t=21s) có chỉnh ngoài và trong trận. | Gom Âm thanh, Đồ họa, Trận đấu. Điều chỉnh chữ, chuyển động, tốc độ khung hình, âm lượng riêng. Hoàn nguyên nếu chọn nhầm màn hình. |
| 11 · Đấu tự do và xếp hạng | [KONAMI về Casual](https://www.konami.com/games/us/en/topics/2008/) và [chế độ đấu 0:58](https://www.youtube.com/watch?v=bAhW6VDE3pk&t=58s). | Tách luyện, đấu máy và LAN. Chỉ hiển thị chế độ chơi được. Xếp hạng trực tuyến cần có dịch vụ xử lý trận và chống gian lận trước. |
| 12 · Tạo phòng | [2:11–2:45](https://www.youtube.com/watch?v=AHAu51swt1s&t=131s) thiết lập phòng rồi hiện bàn và thành viên. | Giữ thao tác chủ tạo, khách dán lời mời. Hiện bộ, người đi trước và tình trạng kết nối. Với hai người không cần thêm bước chọn bàn. |
| 13 · Bắt đầu ván | [10:04–10:50](https://www.youtube.com/watch?v=vptWtXcR6BA&t=604s) có xem bộ, sẵn sàng và xác định đi trước. | Cả hai ghế cùng biết ai đi trước. Không đổi luật rút, tung đồng xu hay công khai tay đối thủ chỉ vì video dùng quy tắc khác. |
| 14 · Xem lá | [Cập nhật ghim thông tin](https://www.masterduelmeta.com/articles/news/july-30-2025/master-duel-update) và [văn bản hiệu ứng](https://www.yugioh-card.com/en/play/psct/psct-3/). | Giữ bảng đọc khi trỏ sang trái. Nội dung có cỡ chữ và phân trang. Phân biệt điều kiện, phí, đích, kết quả, hiệu ứng tự động. |
| 15 · Bấm và kéo | [Lệnh kéo được](https://ygorganization.com/weegeeboard) và [hướng dẫn chọn vị trí](https://note.com/mamotin/n/n46fc0810fcb8?hl=en). | Bấm lệnh cạnh lá. Kéo lá, thả rồi chọn. Kéo trực tiếp nút lệnh thì đã biết ý định. Hỏi ô nếu vị trí thực sự thay đổi chiến thuật. |
| 16 · Công, thủ và úp | [11:28](https://www.youtube.com/watch?v=vptWtXcR6BA&t=688s) và [19:46](https://www.youtube.com/watch?v=vptWtXcR6BA&t=1186s). | Hiện đúng tổ hợp hợp lệ. Quái thường có thể ngửa công hoặc úp thủ. Quái đặc biệt có thể có ngửa thủ. Phép có thể kích hoạt hoặc úp. Không tự tạo bốn tổ hợp cho mọi lá. |
| 17 · Lượt, pha và cơ hội | [KONAMI về quyền hành động](https://www.yugioh-card.com/en/play/fast-effect-timing/) và [dấu trạng thái](https://ygorganization.com/master-duel-february-6th-update). | Chủ lượt dùng chữ, hướng chỉ và màu. Bên có quyền đáp trả dùng thông báo độc lập. Nút kết lượt nhường sự chú ý cho quyết định đang mở. |
| 18 · Chuỗi và chi phí | [1:33–1:54](https://www.youtube.com/watch?v=rzIWBBSq_y8&t=93s) có hai lá và thứ tự chuỗi. | Hiện nguồn, mục tiêu, LP, lá phải bỏ hoặc nguyên liệu sẽ mất. Đáp trả và bỏ qua là hai lựa chọn có chủ ý. Hủy trước lúc gửi giữ nguyên trạng thái. Kiểm hai kết quả từ cùng một tiền tố, xem [bài tập nối và giải chuỗi](REFRAME-CHUOI.md). |
| 19 · Giao tranh | [14:41](https://www.youtube.com/watch?v=vptWtXcR6BA&t=881s) chỉ đích trên quái. [17:11](https://www.youtube.com/watch?v=vptWtXcR6BA&t=1031s) cho thấy đòn trực tiếp. | Giữ đường đánh đúng đích, phân biệt đánh quái và đánh vào linh thú. Kiểm tra phản ứng, số LP và nhịp âm khi trúng đòn. |
| 20 · Triệu hồi | [6:57](https://www.youtube.com/watch?v=olbCBWD73bQ&t=417s) và [9:08](https://www.youtube.com/watch?v=olbCBWD73bQ&t=548s) có giai đoạn gom nguyên liệu rồi hiện quái. | Giữ hình lá và nhân vật 2D của chính lá. Kiểm tra vị trí rơi, chuyển tư thế và giảm chuyển động. Giữ sáu lá gốc X1–X6. |
| 21 · Kết quả, nhật ký | [28:21](https://www.youtube.com/watch?v=Kd1jHhrBjPE&t=1701s) kết quả và nhật ký cùng còn trên màn. | Cho xem lý do thắng thua và xem lại ngay. Nút Ván đã chơi ở sảnh dẫn thẳng tới 12 ván ngoại tuyến gần đây. |
| 22 · Phát lại và khán giả | [0:14–0:38](https://www.youtube.com/watch?v=TypugZMacCI&t=14s), [KONAMI về phát lại](https://us-support.konami.com/hc/en-us/articles/4813416796951-Is-there-a-function-to-save-and-replay-Duels) và [xem trận](https://us-support.konami.com/hc/en-us/articles/4813232087831-Is-it-possible-to-watch-other-players-Duels). | Giữ bản xem lại cục bộ. Tách quyền xem với quyền chơi nếu sau này có khán giả. Cần che tay, thứ tự rút và mã mời. |
| 23 · Nhiệm vụ, sự kiện | [22:06](https://www.youtube.com/watch?v=FoMNfD6cZG0&t=1326s), [nhiệm vụ](https://yugipedia.com/wiki/Mission_%28Master_Duel%29) và [thể thức thi đấu 2026](https://www.konami.com/yugioh/masterduel/eu/en/news/wcs2026). | Sau khi trận cơ bản ổn định mới thử mục tiêu kỹ năng và thử thách giới hạn bộ trên kho hiện có. |
| 24 · Cửa hàng và chế tạo | [12:55](https://www.youtube.com/watch?v=FoMNfD6cZG0&t=775s), [23:21](https://www.youtube.com/watch?v=FoMNfD6cZG0&t=1401s) và [xem lá sau khi mở gói](https://www.youtube.com/watch?v=olbCBWD73bQ&t=55s). | Học cách xem trước, so độ hiếm, phân nhóm, xác nhận. Kho cộng đồng giữ quyền truy cập mở. Loại cơ chế mua tiền và quay gói khỏi phạm vi bản thử. |
| 25 · Tiếp tục trên máy khác | [KONAMI về chuyển dữ liệu](https://us-support.konami.com/hc/en-us/articles/4813085461655-Can-I-transfer-my-data-to-other-platforms). | Ưu tiên lưu, khôi phục hồ sơ cục bộ, kiểm tra gói Windows đã giải nén. Tài khoản và đồng bộ đám mây cần quyết định riêng. |

## Thứ tự triển khai và điều kiện qua từng bước

**Mốc đối chiếu** là commit `32790af` và bản thử trên nhánh `rust/arena` tại thời điểm khảo sát. Danh sách dưới đây mô tả kế hoạch và cách kiểm tra cả phần đang làm dở lẫn phần bổ sung. Xem kết quả từng phiên bản trong ghi chú phát hành.

| Đợt | Việc giao và vị trí mã | Bằng chứng phải có |
| --- | --- | --- |
| 1 · Thao tác đặt bài | CardDrag, PlayCommands, Decisions, StudyBoard. Thả xong lưu ô và các lệnh hợp lệ của lá trên trạng thái bàn hiện tại. Hiển thị cách đặt cạnh ô. Một lựa chọn đã xác định từ nút có thể đi thẳng tới chọn đích hoặc trả phí. | Chưa xác nhận thì bài, lượt, LP, nguyên liệu giữ nguyên. Bấm ngoài, Esc, chuột phải hoặc mất kết nối bỏ lựa chọn. Thử cả hai tư thế, phép, bẫy, nhiều nguyên liệu, thả nhanh và hủy. |
| 2 · Hình học và giao diện sân | DuelStage, CardDragView, StudyBoard. Dùng các góc đã chiếu qua camera cho đánh dấu, vùng nhận, lá mẫu và lá thật. Cân nhắc mở rộng ô quái để xoay lá mà giữ tỷ lệ. | Ảnh ô 1, 2, 3, 4, 5 và ô chung. Cùng một hàng không lệch sang trái hay phải. Lá ngang nằm trong ô, chữ và điểm không tràn. Đối chiếu khi kéo, sau khi thả và khi hạ. |
| 3 · Đọc và quyết định | Table, EffectReader, ActionRail, TurnIndicator, ResponseRoom. Ghim nội dung, tách lệnh dùng được khỏi hiệu ứng bị động. Hiện người giữ lượt, cơ hội, giá và đích trước khi chốt. | Q15 đọc hết cả hai tác dụng. N18, Q10, GS8 và Xyz hiện đúng phí. Thử cả bỏ qua và đáp trả trên lượt đối thủ. Rê sang bảng không làm mất thông tin hoặc lộ bài úp đối thủ. |
| 4 · Học, sảnh, kho và xem lại | Lobby, StudyMenu, PracticeRoom, CollectionRoom, Recordings, PlayerSettings. Đưa đúng bộ từ bài học sang ván tập. Thêm tìm bằng lời hiệu ứng, rút thử, mở ván cũ và chỉnh cỡ chữ. | Kiểm 15 bài, 39 nước, quay lại bài dở. Rút năm lá không thay ván hoặc bộ. Kiểm cả hồ sơ mới, đã lưu, và mục xem lại trống. |
| 5 · Môi trường hai phía | DuelStage, vật liệu và chi tiết Blender. Hai nửa có màu, khung, bệ, vật trang trí, ánh nền riêng. Dấu chiến thuật ưu tiên hơn ánh trang trí. | Cùng skin, khác skin, đổi vai. Không che LP, lá, tay, lệnh hay linh thú. Tắt chuyển động phụ được. So độ rõ của bàn lúc chờ với lúc nhắm. |
| 6 · Thử trọn vòng | Bộ kiểm thử Rust, Unity Windows và gói chơi cục bộ. Vào học → tập → đấu máy → kết quả → xem lại. Thử LAN với hai tiến trình, đổi lượt và phản ứng. | Ảnh trước và sau, clip thao tác kèm tiếng, báo cáo lỗi còn lại. Giải nén nơi mới rồi chạy bản đó, có UnityPlayer.dll. Giữ bản ổn định hiện tại để đối chiếu. |

### Quy tắc để không lặp lại lỗi cũ

- **Mọi thay đổi giao diện** phải chỉ ra nhu cầu, mốc tham khảo, điểm điều chỉnh riêng và tình huống kiểm chứng. Màn hình nhìn được ở 1920 × 1080 vẫn phải thử lại ở 1366 × 768 và 1280 × 720.
- **Luật và dữ liệu** tiếp tục do Rust quyết định. Đối chiếu chữ của 933 mã lưu trong dữ liệu ở 11 ngôn ngữ. 929 mã thuộc kho chơi, bốn mã BR-12, BR-13, N4, N22 tiếp tục để duyệt ở Studio. Giữ tài sản gốc của dự án, không trích hình, mã hay âm thanh từ game tham khảo.
- **Dùng được và dễ hiểu là hai việc phải đo riêng.** Kiểm thử tự động chứng minh hành vi và giới hạn hình học. Cần thử với người mới để biết họ có tự đi nước tiếp và hiểu vì sao mất LP. Hai tiến trình trên cùng máy chỉ kiểm tra được logic mạng. Hai máy Windows riêng mới xác nhận được trải nghiệm Wi-Fi thực.
- **Trước khi phát hành**, giải nén gói Windows vào thư mục mới và chạy kiểm thử từ đó. Đối chiếu hình ảnh, âm thanh và kết quả ván đấu với bản đã kiểm tra. Ghi rõ trong ghi chú phát hành những trường hợp đã thử và các giới hạn còn lại.

Xem thêm [12 thuật ngữ và tám lỗi người chơi gặp](REFRAME-TRAI-NGHIEM.md).
