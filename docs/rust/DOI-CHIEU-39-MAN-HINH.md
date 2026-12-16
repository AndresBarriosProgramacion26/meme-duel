# Meme Duel · Đối chiếu 39 màn hình với bản A đến Z

**Bản bổ sung cho kế hoạch ngày 16/12/2026** · Tài liệu đầu vào là *Yu-Gi-Oh! Master Duel tìm hiểu từ A đến Z*, 1.787 dòng. Số màn và số dòng để bạn tra ngược bản gốc. Đây là bảng quyết định thiết kế. Cột thử nghiệm mô tả việc cần chứng minh. Kết quả chạy thật ghi riêng trong báo cáo của bản chơi.

**Điểm thay đổi quan trọng nhất** nằm ở các màn 14–18. Người chơi cần biết việc mình có thể làm, điều đang tác động lên sân và chuyện vừa xảy ra. Ba câu trả lời có thời điểm và dữ liệu khác nhau. Nếu một lá có ba tác dụng nhưng chỉ một tác dụng kích hoạt được, bảng lệnh chỉ nên mời dùng đúng tác dụng đó. Nếu lá được cộng 500 công, bấm xem trạng thái phải tìm được nguyên nhân. Khi quái đã rời sân, nhật ký vẫn phải trả lời được câu hỏi về nguyên liệu.

## Cách đọc bản đối chiếu

- **16 mục ưu tiên** phục vụ trọn vòng mở game, học, đánh, biết vì sao điểm thay đổi và xem lại. Mỗi mục có thể có phần đã làm và phần đang kiểm.
- **11 mục điều chỉnh** giữ nhu cầu thực tế của người chơi và chọn giải pháp phù hợp một trò chơi cộng đồng trên máy tính và LAN.
- **12 mục để sau** chủ yếu liên quan tới dịch vụ trực tuyến, mua đồ, xếp hạng và sự kiện. Mỗi mục có tiêu chí để xem xét khi nhu cầu xuất hiện.

**Ba nguyên nhân dễ nhầm.** Khi biết muốn làm gì nhưng tìm không ra lá, kiểm khả năng nhìn thấy trạng thái (*visibility*). Khi thấy lá nhưng chưa rõ bấm sẽ chọn hay đã trả phí, kiểm ngữ cảnh thao tác (*UI context*). Khi đã đánh mà không hiểu vì sao kết quả thay đổi, kiểm lịch sử sự kiện (*Duel Log*). Đợt này ưu tiên ngữ cảnh thao tác vì nếu xác nhận quá sớm, người chơi có thể mất LP hoặc nguyên liệu dù giao diện vẫn đọc được.

## Từ video sang phép thử

Tài liệu ghi rõ sáu hướng dẫn chưa xem ở dòng 1693–1698. Đã mở lại từng video, xem mẫu khung hình ở các mốc dưới đây. Các mốc là giây của video, không dùng để ấn định thời lượng hiệu ứng. Đây là bằng chứng từ video công khai, chưa xác minh lại trong ứng dụng Master Duel hiện hành.

| Nguồn đã xem | Quan sát | Kiểm trong Meme Duel |
| --- | --- | --- |
| [Bài 1 · 00:35–01:15](https://www.youtube.com/watch?v=UOzieQAZFUA&t=35s) | Lệnh hướng dẫn đi từ gọi quái sang chiến đấu, kết quả và chuyển lượt. | Chỉ một việc ngay lúc cần làm. Sau đó trả quyền cho người học. |
| [Bài 2 · 01:06–01:20](https://www.youtube.com/watch?v=JBovNyqXU_Y&t=66s) | Đòn đánh hướng về quái, cửa sổ hiện đúng lá bẫy có thể đáp trả. | Giữ chữ lượt đối thủ khi mình được quyết định, giữ đường đánh và cho bỏ qua. |
| [Bài 3 · 01:17–01:40](https://www.youtube.com/watch?v=6ZqY2Pg0lys&t=77s) | Từ hai quái trên bàn sang bộ phụ rồi đánh dấu nguyên liệu. | Mở được bộ phụ, biết những gì sắp phải dùng và tra lại sau khi gọi. |
| [Bài 4 · 01:10–01:27](https://www.youtube.com/watch?v=7S4XeA5fX8Y&t=70s) | Chọn nguyên liệu, hiện cảnh quái, sau đó trở lại sân. | Tách nguyên liệu nằm dưới Xyz, trạng thái đã dùng hiệu ứng và số lần còn đánh được. |
| [Bài 5 · 00:47–01:30](https://www.youtube.com/watch?v=o68pU0pDwiI&t=47s) | Hai thang ở hai mép, sau đó chọn nhiều quái. | Chỉ ô hai mép. Luật Meme Duel cho gọi lần lượt và có thể dừng đợt. |
| [Bài 6 · 01:14–01:30](https://www.youtube.com/watch?v=P6LGua63PbM&t=74s) | Đánh dấu nguyên liệu trước, vị trí hợp lệ sáng lên sau. | Không tự đặt khi vị trí có ý nghĩa cho Link. Không hiện thế thủ cho Link. |
| [Sảnh và bài tập · 00:30–00:58](https://www.youtube.com/watch?v=Xnhjo3rQSM8&t=30s) | Từ sảnh vào danh sách Solo, có chỗ xem lần gần nhất và các nút tập riêng. | Giảm số bước để quay lại bài đang học. Chưa xác định phiên bản quay. |
| [Cài đặt trong trận · 02:06](https://www.youtube.com/watch?v=rzIWBBSq_y8&t=126s) | Hỏi dùng hiệu ứng, đặt vị trí và thứ tự kích hoạt là ba mục độc lập. | Tách quyền đáp trả khỏi thao tác bấm hay kéo. |
| [Trailer · 00:39–01:06](https://www.youtube.com/watch?v=8bOSnRHrT04&t=39s) và [02:06–02:16](https://www.youtube.com/watch?v=8bOSnRHrT04&t=126s) | Các mắt xích có số thứ tự. Đến phần hướng dẫn, có bảng đọc và chỉ lệnh tại bàn. | Tách chuỗi, lịch sử và chỉ dẫn. Đây là bản trước phát hành, không dùng làm mẫu kích thước PC mới nhất. |

Xem thêm [cách đọc chuỗi từ lúc kích hoạt tới lúc xử lý](REFRAME-CHUOI.md). Đoạn [00:39–00:54 có 10 mắt xích](https://www.youtube.com/watch?v=k0frak2rViY&t=39s) cho thấy lượt nối cuối, mốc đổi hướng và lần lượt quay về các lá trước.

### Chỗ tài liệu còn để ngỏ

- **Dòng 820–842** nêu 15 nhóm còn thiếu hình ảnh. Đã thu hẹp một phần bằng các mốc [chọn ô khi gọi thường](https://www.youtube.com/watch?v=vptWtXcR6BA&t=685s), [chọn sau khi gọi từ bộ](https://www.youtube.com/watch?v=vptWtXcR6BA&t=1183s), [lượt đối thủ và bẫy](https://www.youtube.com/watch?v=vptWtXcR6BA&t=787s) và [kết quả trận xếp hạng](https://www.youtube.com/watch?v=Kd1jHhrBjPE&t=1701s). Một tình huống đã thấy ở bản cũ chưa xác nhận toàn bộ luồng ở bản mới.
- **Dòng 935 và 1152–1162** cần đọc cùng [sách luật, trang 24–25 và 42–43](https://img.yugioh-card.com/en/downloads/rulebook/SD_RuleBook_EN_10.pdf). Triệu hồi lật là trường hợp riêng. Khi công bằng thủ, thông thường hai quái cùng còn và hai bên không mất LP. Đây là một ca cần tách khỏi trường hợp khiên bị phá.
- **Dòng 1578–1610** trong tệp Markdown có tám chú thích khung hình. Ba sơ đồ ở dòng 48, 420 và 875 cũng ở dạng chữ. Các chú thích giúp tìm mốc và không thay thế bằng chứng đã xem trực tiếp.
- **Dòng 1721–1748** giữ là danh sách chưa xác minh, gồm thiết lập mặc định, hành vi của phiên bản mới, thời gian nối lại, khả dụng theo vùng và thông tin dịch vụ. Không dùng số liệu chưa xác minh làm luật hoặc mặc định của Meme Duel.

## Bản đồ 39 màn hình

| Màn và dòng gốc | Phạm vi | Quyết định cho Meme Duel | Cách kiểm và vị trí mã |
| --- | --- | --- | --- |
| 1 · Mở trò chơi (dòng 428) | Điều chỉnh | Vào thẳng sảnh Windows, giữ ngôn ngữ và cài đặt đã lưu. | Mở hồ sơ trống, khởi động lại và kiểm đường vào học. **DuelClient · Lobby** |
| 2 · Dữ liệu trước đăng nhập (dòng 437) | Điều chỉnh | Dùng hồ sơ cục bộ và bản dự phòng. Chưa có tài khoản hay chuyển thiết bị. | Tệp hỏng phải được giữ lại khi đọc bản dự phòng. **Journal · RecoveryAudit** |
| 3 · Chờ tải dữ liệu (dòng 446) | Để sau | Bản chơi đã có tài nguyên ngoại tuyến, chưa có bước tải dài để đặt câu đố. | Đo thời gian vào sảnh trước khi thiết kế màn chờ. **PerformanceAudit** |
| 4 · Lần chơi đầu (dòng 455) | Ưu tiên | Chỉ đúng lá, cho thử bấm hoặc kéo, báo kết quả và sang bàn luyện với bộ tương ứng. | Tự gọi Swole Doge rồi Cheems. Đóng giữa bài, tiếp tục, thử lại với tay bài khác. **StudyBoard · StudyCoach · PracticeRoom** |
| 5 · Sảnh (dòng 464) | Ưu tiên | Tách việc học, chơi với máy, LAN, kho và xem lại ván khỏi mục xem hiệu ứng. | Hồ sơ mới tìm được bài học. Hồ sơ đã đánh tìm được ván cũ. **Lobby · Recordings** |
| 6 · Thông báo (dòng 474) | Để sau | Giữ thông báo liên quan đến bản lưu và tình trạng trận. Chưa dựng bảng tin dịch vụ. | Thông báo tạm thời phải nhường chỗ cho bước chọn đích và trả phí. **DuelClient** |
| 7 · Trợ giúp và tùy chọn (dòng 482) | Điều chỉnh | Mở từ sảnh, khi tạm dừng và dùng F1 ở màn hỗ trợ. | Quay lại đúng màn trước đó và không đánh bài ngoài ý. **DuelClient · Dialogs** |
| 8 · Cài đặt (dòng 490) | Ưu tiên | Âm thanh, hiển thị, trận đấu và cỡ chữ dùng chung. Chưa bật tự bỏ qua cơ hội đáp trả. | Lưu và khởi động lại. Kiểm tra khi tắt rung, tắt tiếng, cỡ 24. **PlayerSettings · SettingsAudit** |
| 9 · Chọn chế độ (dòng 503) | Điều chỉnh | Chơi máy và phòng LAN là hai lối vào hiện có. Chọn bộ trước khi giao đấu. | Kiểm tra luồng trở lại sau khi chọn bộ, thoát phòng, chơi lại. **Lobby · LanLobby** |
| 10 · Xếp hạng (dòng 512) | Để sau | Chỉ học cách trình bày bộ đã chọn và lịch sử. Hạng trực tuyến cần dịch vụ thi đấu riêng. | Chưa hiển thị bậc, điểm hay phần thưởng giả. **DeckSelection** |
| 11 · Phòng bạn bè (dòng 521) | Ưu tiên | Hai ghế, chọn bộ, mời, sẵn sàng, báo mất kết nối và nối lại. Mỗi bên nhìn đúng nửa sân của mình. | Hai tiến trình đổi ghế, hai kiểu sân, bỏ kết nối lúc chọn, kiểm bài kín. Còn cần thử hai máy vật lý. **LanMatch · LanAudit** |
| 12 · Giới thiệu và thứ tự lượt (dòng 530) | Điều chỉnh | Hiện hai bên, nhận diện lượt mở màn theo luật từng chế độ. Chưa bổ sung màn tung xu. | Chủ lượt và người được đáp trả phải tách biệt, kể cả ở ghế khách. **Opening · TurnIndicator** |
| 13 · Sảnh sự kiện (dòng 539) | Để sau | Lưu ý mô hình thử bộ và luật riêng. Các mùa giải chưa nằm trong phạm vi bản LAN. | Nếu thử thể thức mới, ràng buộc danh sách bài và phiên bản luật ngay từ đầu ván. **catalog.rs** |
| 14 · Thông tin trên bàn (dòng 552) | Ưu tiên | Bảng trái đọc lá, giữa bàn chỉ chủ lượt và mục tiêu, cột phải chứa quyết định đang chờ. | Đến lượt đối thủ vẫn thấy cơ hội của mình. Không dựa duy nhất vào màu. **Table · TurnIndicator · ActionRail** |
| 15 · Các ô trên sân (dòng 574) | Ưu tiên | Dùng bốn góc theo camera, khung chứa được lá xoay ngang. Bấm chọn lệnh tự đặt ô tương đương. Kéo giữ ô đã thả. | Thử năm ô, hai phía, cả ô chung và tư thế hợp lệ. Không tự chọn thang hay mục tiêu có ý nghĩa. **SlotLayout · CardDragView · PlayCommands** |
| 16 · Bảng đọc, nhật ký, chuỗi (dòng 592) | Ưu tiên | Giữ trang khi đọc, cho xem phép và phí trước lúc chọn, gắn các nguyên liệu công khai vào lần gọi đã thành công. | Đọc giữa lúc chờ xác nhận rồi quay lại. Mở nhật ký sau khi gọi từ bộ phụ. Thử hủy trước lúc trả phí. Lập chuỗi 1 → 2 → 3, chốt rồi xử lý ngược. Đối chiếu việc dừng ở #3 với nối #4 và mở đúng nguồn vô hiệu. **EffectReader · ChainPlayback · ChainHistory · ChainStudy** |
| 17 · Kiểm bộ giữa trận (dòng 603) | Ưu tiên | Cho đọc danh sách bộ của mình khi vào trận, kèm số bản từng lá. Giữ kín thứ tự rút và bộ của đối thủ. | Đối chiếu với bộ gốc cả sau khi bốc hoặc bỏ bài, không đổi lượt hay nội dung tay. **DeckSelection · Dialogs** |
| 18 · Trạng thái sân (dòng 612) | Ưu tiên | Liệt kê nguồn tăng giảm chỉ số, trạng thái đang áp dụng, khiên, chặn bẫy và lượt tấn công. Chỉ lấy dữ liệu người chơi được phép xem. | Cộng chỉ số gốc và từng nguồn phải ra số đang đánh. Phân biệt đã dùng hiệu ứng Xyz với hết lần đánh. **view.rs · FieldStatus** |
| 19 · Kết quả (dòng 620) | Ưu tiên | Phân biệt thắng, thua và hòa ở thông báo, linh thú và âm báo. Cho mở lại ván máy. | Hòa công thủ khác với vỡ khiên và với hòa cả ván. Kiểm cả ba tình huống. **Combat · MatchFlow · Recordings** |
| 20 · Tủ bộ bài (dòng 632) | Ưu tiên | Tách bộ hợp lệ và bản nháp cần sửa theo kết quả Rust. Đếm đủ 40 chưa bảo đảm bộ được phép chơi. | Kiểm thử bộ có lá tạm rút, vượt giới hạn, thiếu quái hay bộ phụ quá 15. **CollectionRoom · AlbumAudit** |
| 21 · Xem trước bộ cộng đồng (dòng 641) | Điều chỉnh | Xem bộ mẫu, xem từng lá và chép sang bản nháp. Mã chia sẻ và đăng bộ công khai để sau. | Giữ nguyên bản gốc khi sửa bản sao, không chuyển bộ nháp sang ván LAN. **CollectionRoom · DeckSelection** |
| 22 · Sửa bộ (dòng 650) | Ưu tiên | Tìm bằng nội dung hiệu ứng, lọc, ghim, hoàn tác và rút thử năm lá riêng với ván đang lưu. | Tìm bằng 11 tiếng, rút lại nhiều lần, mở lá thứ năm, kiểm bộ và ván vẫn nguyên. **CollectionRoom · SampleHand** |
| 23 · Đọc lá và số bản (dòng 667) | Ưu tiên | Dùng cỡ chữ của người chơi trong kho, bộ và tay mẫu. Chỉ thêm bớt bản hợp lệ vào bộ. | Kiểm chữ dài, chuyển trang, xem điều kiện và trở lại đúng bộ. Giữ bốn mã tạm rút trong Studio. **EffectReader · CollectionRoom** |
| 24 · Tạo nhiều bản (dòng 676) | Để sau | Áp dụng ý tưởng xem trước thay đổi và xác nhận vào chỉnh bộ. Kho mở chưa dùng điểm chế tạo. | Khi sửa hàng loạt phải hiển thị chênh lệch trước khi lưu. **CollectionRoom** |
| 25 · Tự dựng bộ (dòng 685) | Để sau | Ưu tiên bộ mẫu có đường chơi rõ và ván luyện. Chưa tự ghép bộ ngoài ý người chơi. | Bất kỳ bộ gợi ý nào cũng phải qua bộ kiểm luật và có cách trở lại nháp. **catalog.rs · DeckSelection** |
| 26 · Trang trí (dòng 693) | Ưu tiên | Ghép hai nửa sân ngay trong mục Linh thú. Khung, nền, bệ và mô hình theo chủ sân. Đang lưu chung theo hồ sơ. | Đổi từng bên, xem bốn tổ hợp, thoát hủy và chỉ lưu phần của mình. Kiểm lúc giảm chuyển động. **FieldPreview · FieldSurrounds** |
| 27 · Sảnh chơi đơn (dòng 706) | Ưu tiên | Tách học thao tác, luyện với máy và chơi cốt truyện. Cho biết phần đang dở. | Có thể từ bài học qua đúng bộ tập mà không xóa ván tự do. **StudyMenu · PracticeRoom** |
| 28 · Danh sách chương (dòng 714) | Điều chỉnh | Giữ lối xem mục tiêu, bộ và tiến độ của tám chương riêng. | Thoát và quay lại đúng chương đã mở, không tự mở khóa chương sau. **StoryRoom · Progress** |
| 29 · Đường đi trong từng chương (dòng 723) | Điều chỉnh | Nối tình huống, nước làm mẫu, ván thực hành và kết quả. Không bắt ô cố định nếu ý nghĩa nước đi giống nhau. | Chơi từ đầu đến kết quả. Kiểm lại màn hướng dẫn với người mới chưa quen game thẻ bài. **StudyBoard · AcademyAudit** |
| 30 · Cửa hàng (dòng 732) | Để sau | Học cách xem trước vật phẩm. Kho mở và tùy biến tại chỗ là lựa chọn hiện tại. | Không đặt giá, đồng tiền hay liên kết thanh toán trong bản thử. **FieldPreview** |
| 31 · Mở gói (dòng 741) | Để sau | Chỉ tham khảo nhịp hé lộ, tín hiệu độ hiếm và cách bỏ qua. Không lập xác suất sở hữu bài. | So bốn độ hiếm, UR vẫn có viền cầu vồng. Giữ hình meme và phần chữ dễ đọc. **CardFinish · CardSurface** |
| 32 · Nhiệm vụ (dòng 749) | Để sau | Gợi ý mục tiêu kỹ năng có tiến độ thay cho danh sách đăng nhập hằng ngày. | Tiến độ phải gắn với sự kiện luật đã xảy ra. Chỉ mở lá xem không được tính là thực hiện nước đi. **Progress** |
| 33 · Thưởng theo mùa (dòng 758) | Để sau | Có thể học cách xem trước phần thưởng. Không đưa nhánh trả tiền vào bản thử. | Kiểm quyền truy cập lá giống nhau dù hồ sơ mới hay cũ. **Progress** |
| 34 · Hộp quà và lịch sử (dòng 770) | Để sau | Tách lịch sử vật phẩm và nhật ký nước đấu nếu về sau có quà. | Không yêu cầu mạng hoặc nhận quà mới được học. **Souvenirs** |
| 35 · Hồ sơ (dòng 778) | Điều chỉnh | Giữ lựa chọn cá nhân về ngôn ngữ, linh thú, sân, âm thanh, hình ảnh và tiến độ. | Kiểm mở lại hồ sơ cũ từ trước lúc thêm cỡ chữ. **PlayerSettings · Journal** |
| 36 · Bạn bè (dòng 787) | Điều chỉnh | Mời qua mạng nội bộ. Danh sách bạn, chặn và theo dõi trực tuyến cần thiết kế quyền riêng tư riêng. | Giữ mã mời kín khi chụp ảnh. Kiểm mã lỗi và nối lại phòng. **LanLobby · LanMatch** |
| 37 · Xem trận người khác (dòng 795) | Để sau | Tách phát lại cục bộ với xem trực tiếp. Chưa mở quyền khán giả hoặc tải ván lên mạng. | Nếu phát triển, ghế xem chỉ nhận trạng thái công khai, không được gửi lệnh chơi. **view.rs · LanMatch** |
| 38 · Danh sách xem lại (dòng 804) | Ưu tiên | Đưa Ván đã chơi ra sảnh, giữ lịch sử ván ngoại tuyến và điều khiển xem lại. LAN chưa có phát lại. | Hồ sơ trống, xem một ván đã xong, tua, đổi tốc độ và quay lại đúng nơi. **Recordings · TacticalUI** |
| 39 · Thử trình độ và bộ sưu tập (dòng 813) | Điều chỉnh | Dùng 15 bài có thực hành, các ví dụ trong kho và cảnh 2D của chính lá làm cơ sở. | Qua được bài có gợi ý và bài tự đánh là hai mức khác nhau. Đo mức thứ hai cùng người mới. **StudyCoach · AlbumExamples** |

## Đọc tiếp 20 câu hỏi còn mở

Mỗi dòng dưới đây trả lời hai việc. Quan sát nào đủ căn cứ để thiết kế hôm nay? Cần kiểm tra gì trước khi kết luận về phiên bản Master Duel đang phát hành? Dòng 1727–1746 trong bản A đến Z được giữ nguyên để đối chiếu. Không cần xác nhận hết 20 mục mới thử được vòng chơi ngoại tuyến.

| Dòng và câu hỏi | Bằng chứng hoặc giới hạn | Quyết định cho Meme Duel |
| --- | --- | --- |
| 1727 · Khả dụng theo vùng | Tình trạng của cửa hàng, đường mạng và giới hạn theo khu vực của trò chơi là ba câu hỏi khác nhau. Chưa có đủ dữ liệu để khẳng định nguyên nhân. | Giữ chế độ chơi với máy và hướng dẫn mở trực tiếp từ máy, không cần tài khoản. |
| 1728 · Nội dung hộp thoại | [Chọn ô ở 11:28](https://www.youtube.com/watch?v=vptWtXcR6BA&t=688s) và [chọn đích ở 02:17](https://www.youtube.com/watch?v=rzIWBBSq_y8&t=137s) mới xác nhận hai tình huống cụ thể. | Viết câu theo hành động đang chờ, cho biết lá nào, ở đâu và trả gì. Chưa kết luận nguyên văn cho các tình huống còn lại. |
| 1729 · Bỏ qua pha | [KONAMI về quyền dùng hiệu ứng nhanh](https://www.yugioh-card.com/en/play/fast-effect-timing/) giải thích quy tắc bài giấy. [Video lúc 14:35](https://www.youtube.com/watch?v=vptWtXcR6BA&t=875s) cho thấy chọn pha. Chưa xác minh mọi điều kiện bỏ qua. | Chỉ cho chuyển theo lệnh mà Rust trả về. Trước khi thêm tự bỏ qua phải thử khi có và khi không có cơ hội đáp trả. |
| 1730 · Hỏi kích hoạt | [02:06](https://www.youtube.com/watch?v=rzIWBBSq_y8&t=126s) đọc được **Switch + Hold** ở mục xác nhận, **Manual** ở vị trí, **Off** ở thứ tự xử lý. [02:36–02:43](https://www.youtube.com/watch?v=rzIWBBSq_y8&t=156s) người dùng chọn riêng mục vị trí rồi chuyển sang **Auto**. [Bản cập nhật 1.7.1](https://ygorganization.com/master-duel-new-version-updates) có đặt lại cuối lượt. Chưa xác minh mặc định mới. | Tách chế độ hỏi hiệu ứng khỏi chọn vị trí. Bản thử vẫn cho người mới thấy cơ hội đáp trả. Không tự bỏ qua hộ họ. |
| 1731 · Đầu hàng, kết nối lại, giới hạn lượt | [02:06](https://www.youtube.com/watch?v=rzIWBBSq_y8&t=126s) có nút đầu hàng ở màn cài đặt có nút chơi lại. Chưa đủ căn cứ về xác nhận, thời hạn PvP hoặc giới hạn lượt. | Phân biệt xin thua, rời phòng và đứt kết nối. Giữ giới hạn 60 lượt riêng. Đảm bảo nối lại không gửi lặp nước. |
| 1732 · Đồng hồ | Chưa kiểm bản hiện hành. Đồng hồ ra quyết định khác thời gian giữ chỗ khi mất kết nối. | Khi xác định nhịp đấu LAN, ghi riêng thời gian đọc, hoạt ảnh, chờ xác nhận và ngắt mạng. |
| 1733 · Xếp hạng, đấu ba ván và thay bài | [Sảnh đấu ở 00:41](https://www.youtube.com/watch?v=Xnhjo3rQSM8&t=41s) không đủ xác nhận cấu trúc cả giải. | Mỗi ván kết thúc độc lập. Hai người có thể chọn bộ cho ván kế tiếp. Hoãn xếp hạng và bộ dự bị giữa các ván. |
| 1734 · Vị trí quái bộ phụ | [Hướng dẫn Link](https://www.youtube.com/watch?v=P6LGua63PbM&t=74s) thể hiện ô và nguyên liệu. Chưa thể suy rộng ra luật mọi loại quái. | Thử ô thường, hai ô chung và tình huống Link riêng. Khi phép Dung hợp có nhiều kết quả, cho xem từng quái với cả hai tư thế hợp lệ cạnh nhau. |
| 1735 · Sảnh và màn ngoài ván | [00:30](https://www.youtube.com/watch?v=Xnhjo3rQSM8&t=30s) có các lối chính, [00:36](https://www.youtube.com/watch?v=Xnhjo3rQSM8&t=36s) có lần chơi gần nhất, truyện và thử thách. Tác giả cho biết tiêu đề cũ ghi 2025. Không suy ra bản client từ năm trên tiêu đề. | Đưa người mới đến bài học, người quay lại đến ván dở và lịch sử. |
| 1736 · Biểu cảm | Chưa có bằng chứng giao diện. | Tạm hoãn giao tiếp mới. Tách phản ứng của linh thú khỏi quyền thao tác. |
| 1737 · Điều khiển xem lại | [KONAMI](https://us-support.konami.com/hc/en-us/articles/4813416796951-Is-there-a-function-to-save-and-replay-Duels) xác nhận đường lưu và xem lại. [Ghi chú bản 1.2.0](https://steamdb.info/patchnotes/9196953/) có chọn góc nhìn trong phòng. [Ván mẫu](https://www.youtube.com/watch?v=olbCBWD73bQ&t=367s) cho thấy trình phát. Chưa bao quát hết thiết bị. | Trước mắt đặt lối vào ván ngoại tuyến tại sảnh. Kiểm lại tạm dừng và chuyển nước. Chưa đưa lịch sử LAN thành bản phát công khai. |
| 1738 · Dung lượng cài đặt | Yêu cầu bộ nhớ trống chưa cho biết tổng dung lượng cài thật. | Báo riêng dung lượng ZIP, dung lượng giải nén và tệp bắt buộc đo trên bản Windows. |
| 1739 · Solo ngoại tuyến | [KONAMI cho người mới](https://us-support.konami.com/hc/en-us/articles/4812893829399-I-m-new-to-Yu-Gi-Oh-MASTER-DUEL-How-should-we-start-the-game) gợi ý học trong Solo, không xác nhận khả năng ngắt mạng. | Với Meme Duel, hướng dẫn, kho bài và chơi máy dùng tài nguyên cục bộ. |
| 1740 · Giá tiền ảo | Chưa kiểm giá, vùng hay nền tảng. | Không đưa giao dịch vào bản đang thử. |
| 1741 · Tỉ số giải | Chưa xác nhận đủ hai năm. | Chỉ liên quan tư liệu giải, không dùng để cân bằng lá. |
| 1742 · Số đội tuyển | Tài liệu ghi hai con số khác nhau. Cần xác định vòng đấu tương ứng. | Để sau khi có thiết kế thi đấu đội. |
| 1743 · Ngày mở tính năng xem trực tiếp | Chưa tìm được mốc đầu tiên đủ chắc. | Khán giả cần quyền xem riêng và bộ lọc bài kín trước khi làm. |
| 1744 · Kho video | Đã xem mẫu sáu hướng dẫn ở 1693–1698, sảnh và luyện tập ở 1713, cài đặt ở 1716. Mốc trực tiếp nằm trong hai bảng của tài liệu này. | Chỉ dùng chi tiết thực sự nhìn thấy, không coi đây là đánh giá toàn bộ kho video. |
| 1745 · Năm của danh sách cấm | Năm đăng tin và ngày có hiệu lực phải kiểm tra riêng. | Giữ quy trình duyệt và dữ liệu của Meme Duel. Ghi rõ ngày hiệu lực nếu có thay đổi. |
| 1746 · Lịch sử một lá ngoài dự án | Hai mốc đầu cuối chưa đủ dựng lại toàn bộ khoảng giữa. | Không nội suy và không áp trạng thái đó vào kho meme. |

**Mốc nên dùng khi xem thử với một người mới.** Để họ tự chọn lá sau bài đầu. Lúc xuất hiện đáp trả, ghi họ nghĩ lượt thuộc ai, họ được làm gì và họ có tìm được nút bỏ qua không. Khi Hoàng Thượng có 2.600 công, để họ tự tìm nguồn của 300 công cộng thêm rồi tìm hai nguyên liệu. Đo thời gian đến câu trả lời đầu tiên và số lần bấm nhầm. Chưa có kết quả người thật cho phép thử này.

## Mười thuật ngữ dùng khi giao việc

| Thứ tự và nguồn | Nghĩa trong phản hồi của bạn | Việc yêu cầu khi sửa |
| --- | --- | --- |
| 1 · [UI context](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/114) | Ngữ cảnh cho biết thao tác sắp chọn hay đã chốt. | Thả lá rồi chọn tư thế. Đọc, đổi ô hoặc hủy phải giữ nguyên ván. |
| 2 · [Turn player](https://www.yugioh-card.com/en/play/fast-effect-timing) | Người giữ lượt có thể khác bên đang được quyền phản ứng. | Giữ tên chủ lượt trên bàn dù đối thủ đang đáp trả. |
| 3 · [Activation Confirmation](https://outof.games/realms/yugioh/guides/225-activation-confirmation-toggle-function-how-to-make-the-most-of-master-duels-prompts/) | Cách trò chơi hỏi có muốn dùng một hiệu ứng hợp lệ hay không. | Giữ cơ hội tùy chọn rõ ràng, cho bỏ qua có chủ ý. Chưa tự bỏ qua hộ người mới. |
| 4 · [Impact List](https://ygorganization.com/master-duel-new-version-and-the-next-selection-pack/) | Danh sách hạn chế và tác động đang còn hiệu lực, trả lời vì sao mình bị chặn. | Giải thích khiên, hiệu ứng bị khóa và từng nguồn làm đổi chỉ số. |
| 5 · [Duel Log](https://gameplay.tips/guides/yu-gi-oh-master-duel-duel-screen-info-guide-duel-field-menu-and-icons.html) | Nhật ký những gì đã xảy ra trong một ván. | Cho tra lượt, phía, lá và nguyên liệu công khai của lần gọi vừa rồi. |
| 6 · [Problem-Solving Card Text](https://www.yugioh-card.com/en/play/psct/psct-3/) | Tách điều kiện, việc làm khi kích hoạt và kết quả lúc xử lý. | Nêu phí trước khi xác nhận. Phân biệt tác dụng tự áp dụng và lệnh phải bấm. |
| 7 · [Damage Step](https://www.yugioh-card.com/eu/play/damage-step-rules/) | Khoảng xử lý đòn đánh, lật mục tiêu, so chỉ số và xử lý hậu quả. | Để chữ, chuyển động và âm thanh kể đúng kết quả mà Rust đã tính. |
| 8 · [Reflow](https://www.w3.org/WAI/WCAG22/Understanding/reflow.html) | Chữ dàn lại theo khung và cỡ đọc mà vẫn giữ nguyên nội dung. | Đổi cỡ vẫn thấy đoạn đang đọc, không cắt câu cuối hay mất điều kiện. |
| 9 · [Guided practice](https://education.nsw.gov.au/teaching-and-learning/curriculum/explicit-teaching/explicit-teaching-strategies/gradual-release-of-responsibility) | Người học tự làm một nước với mức giúp đỡ giảm dần. | Từ bài chỉ từng thao tác sang ván khác cho người học tự chọn. |
| 10 · [Undo](https://ygorganization.com/master-duel-new-version-and-the-next-selection-pack/) | Quay lại thao tác sửa bộ gần nhất khi đang thử. | Tách lịch sử sửa bản nháp khỏi nước hợp lệ đã gửi trong trận LAN. |

**Ba lĩnh vực có thể mượn cách làm.** Các nguyên tắc trợ năng của hệ máy chơi game giúp giữ ngữ cảnh khi mở chi tiết. Giới hạn là ván LAN vẫn có thể cập nhật trong khi người chơi đọc. Dàn trang tài liệu giúp giữ nội dung khi đổi cỡ, còn vùng thả lá phải nằm yên. Sư phạm giúp giảm dần gợi ý, nhưng ván thật có nhiều nước đúng nên không được khóa người học vào một ô mẫu.

## Các khác biệt cần giữ và kiểm lại

- **Dữ liệu và luật riêng.** Tổng kho 933 mã gồm 929 mã chơi và bốn mã giữ riêng chờ duyệt. Bộ chính có đúng 40 lá. Hai bên nhận năm lá, người đi đầu vẫn rút và chưa được tấn công ở lượt mở màn. Sáu mã X1–X6 tính trên tay cùng phần ngửa trên sân. Xem [luật dự án](LUAT.md).
- **Chuỗi và thời điểm.** Meme Duel dùng các pha đang triển khai trong Rust. Một bên bỏ qua có thể khởi động xử lý chuỗi ngay. Chưa có mọi cửa sổ đổi pha, tự nối, đổi mục tiêu khi mất đích hoặc thứ tự hiệu ứng đồng thời như mục mô tả bài giấy. Phải thiết kế cả luật, bot, phát lại, tương thích bản lưu và LAN trước khi mở thêm cài đặt này.
- **Tương tác và hình ảnh.** Đòn thẳng hướng vào linh thú theo lựa chọn của bạn. Nhân vật triệu hồi dùng phần hình 2D của lá. Hai bên giữ skin riêng. Độ hiếm và lớp phủ là hai khái niệm có thể tách dần, vẫn giữ nhận diện cầu vồng cho UR của Meme Duel.
- **Nhạc và hoạt ảnh.** Các mốc nhạc thường, quái chủ lực và cao trào trong tài liệu là giả thuyết cần thử bằng nhạc riêng. Chưa biết ngưỡng LP hay độ dài chuẩn. Kiểm âm của từng sự kiện, thu âm, mức âm và chế độ giảm chuyển động trước khi phối thêm.
- **Thông tin kín.** Không để số thẻ, tên hay chỉ số của lá úp đối thủ xuất hiện qua các bảng mới. Không dùng thứ tự rút để dựng danh sách bộ. Không suy đoán nguyên liệu nếu ván nối lại bị thiếu lịch sử.
- **Đánh giá.** Cần quan sát một người mới tự chơi mà không nhắc. Đo lúc họ nhận ra quyền đáp trả, giải thích được chênh lệch chỉ số và tìm thấy nguyên liệu vừa mất. Tách kết quả này khỏi việc mã chạy qua kiểm thử tự động.

## Brief đã viết lại

Hãy tổ chức Meme Duel quanh từng quyết định của người chơi, từ lần mở đầu tới lúc xem lại trận. Trước thao tác, cho biết ai giữ lượt và mình có quyền gì. Trong thao tác, cho thấy đối tượng, vị trí, tư thế, giá và nút quay lại. Sau xác nhận, dùng một kết quả luật cho cả hình, tiếng và nhật ký. Khi người chơi thắc mắc, cho tra nguồn thay đổi trên sân hoặc lịch sử nước đã đi. Dạy bằng một lần làm có hướng dẫn rồi để họ tự chơi. Giữ bản sắc meme, bộ bài hiện có, trải nghiệm ngoại tuyến và hai nửa sân độc lập.

Xem [kế hoạch sáu đợt và các mốc ván mẫu](KE-HOACH-CAI-TO-MASTER-DUEL.md).
