# Meme Duel • Bản giao việc xây lại trò chơi

Ngày 15/12/2026 · Mốc đối chiếu `db527c1` · Nhánh phát triển `rust/arena`

## Phân biệt ba việc dễ gọi chung là “làm lại”

| Phạm vi | Dấu hiệu nhận biết trong dự án |
|---|---|
| **Reskin** · Đổi diện mạo | Người chơi vẫn chọn đúng những nước cũ. Chỉ bàn đấu, khung và chuyển động thay đổi. |
| **Port** · Chuyển nền tảng | Với cùng luật và bộ bài, chạy một ván trên Rust cho kết quả như TypeScript. |
| **Reimplementation** · Viết lại | Có thể thay cả cách ra quyết định, cách diễn đạt hiệu ứng và cách tổ chức phần mềm, với tiêu chí rõ để giữ lại dữ liệu cũ. |

Chọn **Reimplementation**. Dự án chuyển sang Rust, xây lại phần luật và đánh giá xem một câu đùa nên là quái, phép hay bẫy. Có hai phần cần giữ nguyên từ đầu là **danh tính của từng lá** và **quyền truy cập bản cũ**. Chênh lệch có chủ đích giữa hai bộ luật phải có tên, luật và kết quả kiểm riêng.

## Bản yêu cầu có thể giao thẳng cho đội phát triển

> Kiểm tra repo Meme Duel và lấy một phiên bản xác định làm mốc. Xây lại Meme Duel bằng Rust. Đây là game về văn hoá meme đại chúng xuyên quốc gia, có giao diện tiếng Việt. Thiết kế để người chơi nhìn thấy một cuộc đấu trên mạng toàn cầu ngay từ sảnh. Cho người chơi chọn bộ, đọc lá, bày thế, đáp trả, lật kèo, biết vì sao thắng thua và chơi lại. Bàn đấu phải cho thấy đến lượt ai, lá nào tác động đến đâu, khi nào mình còn quyền can thiệp và điểm thay đổi bao nhiêu.
>
> Tham khảo cách kể một nước bài trong loạt Vua Trò Chơi Arisu của Game Thâu Đêm. Tham khảo bố cục bàn của Yu-Gi-Oh! Master Duel. Ưu tiên bản đồ thế giới cách điệu, cảm xúc, nhãn dán, luồng tín hiệu và đồ họa phát sóng hiện đại. Bàn đèn lồng là skin tùy chọn. Tạo nhận diện, khung bài và hiệu ứng riêng. Xét từng meme theo vai trò trong câu đùa. Người hoặc thứ đứng lại trên bàn có thể là quái. Hành động do mình chủ động thực hiện có thể là phép. Câu đáp đợi đối thủ mở lời có thể là bẫy. Ngoại lệ cần có lý do chơi được. Phần chữ, loại, mục tiêu và kết quả phải nhất quán. Giữ nguyên tên meme dài.
>
> **Chỉ chỉnh kho hiện có.** Mọi lá và hệ mới dừng ở tài liệu đề xuất. Bảo toàn ID, ảnh, bộ mẫu, dữ liệu sưu tập cũ và quyết định ẩn bài. Unity dựng bàn và bốn linh thú ngoài sân ở dạng 3D. Mọi màn triệu hồi đều dùng mặt bài hoặc tranh 2D của chính lá được gọi. Cú đáp có lực lan tới những lá lân cận rồi trả chúng về đúng vị trí. Rust quản lý luật, Unity nhận trạng thái để vẽ và gửi thao tác trở lại. Mỗi linh thú có trạng thái chờ và phản ứng với sự kiện. Mỗi lượt triệu hồi phải có điểm xuất phát, cao trào, hồi phục và thao tác bỏ qua. Giảm chuyển động hoặc đổi skin vẫn trả cùng kết quả ván.
>
> Chia lộ trình thành các mốc có bản chạy được. Mỗi mốc ghi rõ thứ đã kiểm, điểm còn lệch và điều kiện để thay bản đang dùng. Giữ nguyên bản web và dữ liệu người chơi trong lúc chuyển đổi.

## Mười hai thuật ngữ theo mức ảnh hưởng tới cách làm

| Hạng | Thuật ngữ và ý nghĩa | Yêu cầu nào | Giao việc cụ thể | Nguồn đã đối chiếu |
|---|---|---|---|---|
| 1 | **Strangler Fig** · Chuyển dần trách nhiệm sang hệ mới trong khi hệ cũ vẫn phục vụ người chơi. | Xây lại gần như từ đầu | Giữ web chạy độc lập, so ID và bộ mẫu theo phiên bản rồi mới thay từng phần. | [Martin Fowler, Strangler Fig](https://martinfowler.com/bliki/StranglerFigApplication.html) |
| 2 | **Vertical Slice** · Hoàn thiện một phần chơi xuyên suốt tới chất lượng dự kiến của sản phẩm. | Làm kỹ, lộ trình rõ | Bàn giao một ván thật từ chọn bài đến kết quả, dùng lõi và dữ liệu sẽ tiếp tục phát triển. | [Human Head Studios, phần phân tích mốc này trong Lost Within](https://www.gamedeveloper.com/business/into-the-asylum-a-postmortem-of-human-head-studios-i-lost-within-i-) |
| 3 | **Data-Driven Gameplay** · Diễn tả luật của từng lá bằng dữ liệu có cấu trúc để chỉnh bộ bài mà vẫn dùng chung bộ xử lý. | Chỉnh loại và hiệu ứng | Mỗi ID có vai trò, thời điểm, mục tiêu và kết quả. Tạo lời giải thích từ cùng dữ liệu. | [Epic, Data Driven Gameplay Elements](https://dev.epicgames.com/documentation/unreal-engine/data-driven-gameplay-elements-in-unreal-engine?lang=en-US) |
| 4 | **State Machine** · Mỗi trạng thái quy định những thao tác và bước chuyển hợp lệ. | Nhịp chơi | Cấm đánh khi đang hỏi phản ứng. Chỉ mở nút hành động hợp lệ cho người có quyền. | [XState, State machines](https://stately.ai/docs/machines) |
| 5 | **Stack** · Hiệu ứng thêm vào sau được xử lý trước trong chuỗi phản ứng. | Cú lật kèo | Hiện lá gốc và lá đáp trả, giải quyết đúng thứ tự, ghi hậu quả. Chốt giới hạn riêng của chế độ Rust. | [Wizards, The Stack and Its Tricks](https://magic.wizards.com/en/news/feature/stack-and-its-tricks-2017-11-30) |
| 6 | **Determinism** · Cùng trạng thái ban đầu và chuỗi thao tác sẽ cho cùng kết quả. | Viết bằng Rust, kiểm luật | Lưu hạt giống, phiên bản luật và lệnh để phát lại ván lỗi độc lập tốc độ khung hình. | [Glenn Fiedler, Deterministic Lockstep](https://gafferongames.com/post/deterministic_lockstep/) |
| 7 | **Command** · Mỗi yêu cầu hành động là một đối tượng độc lập có đủ thông tin để thực thi. | Dùng chung luật | Người, bot và phát lại gửi cùng loại lệnh cho Rust kiểm tra. | [Refactoring Guru, ví dụ trình soạn thảo](https://refactoring.guru/design-patterns/command) |
| 8 | **Visual Hierarchy** · Cỡ chữ, tương phản và cách nhóm thông tin dẫn mắt theo thứ tự quan trọng. | Bàn đấu và mẫu bài | Ở xa đọc phe, loại và chỉ số. Khi chọn mới hiện đủ tên, thời điểm, mục tiêu và kết quả. | [Nielsen Norman Group, Visual Hierarchy](https://www.nngroup.com/articles/visual-hierarchy-ux-definition/) |
| 9 | **Property-Based Testing** · Sinh nhiều đầu vào để kiểm các tính chất luôn phải đúng. | Làm kỹ | Kiểm bảo toàn số bài, không lộ tay đối thủ, lệnh sai không đổi trạng thái, ván luôn kết thúc. | [Rust Proptest, property_test](https://docs.rs/proptest/latest/proptest/) |
| 10 | **Native Plug-in** · Thư viện mã máy cung cấp hàm để phần C# của Unity gọi. | Kết nối Unity 3D với Rust | Giao tiếp qua giao diện C có phiên bản. Rust kiểm tra lệnh và trả trạng thái theo góc nhìn người chơi. | [Unity, Native plug-ins](https://docs.unity3d.com/6000.0/Documentation/Manual/NativePlugins.html) |
| 11 | **Game Clarity** · Nhìn đúng điều đang diễn ra ngay cả lúc đổi trang phục hoặc chơi hiệu ứng lớn. | Skin và linh thú | Giới hạn linh thú ở bục riêng, để con trỏ luôn chọn đúng ô. Hiện thay đổi chỉ số sau hiệu ứng và cho phép giảm chuyển động. | [Riot, Clarity in League](https://www.leagueoflegends.com/en-us/news/dev/clarity-in-league/) |
| 12 | **Internationalization** · Tổ chức nội dung để nhiều ngôn ngữ và bối cảnh văn hoá cùng tồn tại mà không đổi logic. | Meme toàn cầu | Tách mã lá, tên meme gốc, chữ hướng dẫn và phong cách sân. Thử tên dài, chữ có dấu, tên quốc tế lẫn ký tự CJK. | [W3C, Localization vs. Internationalization](https://www.w3.org/International/questions/qa-i18n) |

## Áp dụng kinh nghiệm từ ba lĩnh vực khác

- **Dàn dựng phim hài.** Tách nhịp đặt tình huống, ngừng để đối phương phản ứng và trả câu chốt. Trong trận, người chơi được quyết định lúc ngừng và có thể bỏ qua diễn hoạt. Dùng Visual Hierarchy và State Machine để làm rõ ba nhịp.
- **Kế toán giao dịch.** Cùng một lá có thể đổi tên, đổi hình, chuyển vùng nhiều lần. Giữ mã gốc và nhật ký thao tác để lần ngược. Khác sổ kế toán, một phần thông tin của ván phải được che theo người xem. Dùng Command và Determinism.
- **Xuất bản và chế bản.** Dùng chung mẫu in, dành chỗ cho tên dài, xem bản thu nhỏ trước khi duyệt. Lá kỹ thuật số còn có chỉ số tức thời và nhiều thời điểm kích hoạt. Kết hợp Data-Driven Gameplay với Visual Hierarchy để không in một đằng, chạy một nẻo.

## Bố cục và nhịp tham chiếu

Đã xem các đoạn tiêu biểu của năm tập trên kênh [Game Thâu Đêm](https://www.youtube.com/@gamethaudem). Đây là tài liệu đạo diễn nhịp chơi. Không nhập video, âm thanh hay ảnh chụp của loạt phim vào game.

| Đoạn | Quan sát | Áp dụng riêng cho Meme Duel |
|---|---|---|
| [Tập đầu, 1 phút 12](https://www.youtube.com/watch?v=zIGbnt-3HIg&t=72s) | Bẫy được hé đúng lúc một đòn tưởng đã chắc thắng. | Giữ lại lệnh tấn công, cho người có bẫy chọn trả lời rồi mới trừ điểm. |
| [Tập 2, 1 phút 48](https://www.youtube.com/watch?v=1_NxA1SDZKQ&t=108s) | Một lá được đưa lên rõ ràng giữa sân đông. | Hình lá, động từ và vị trí đích được ưu tiên hơn hạt trang trí. |
| [Tập 3, 1 phút 34](https://www.youtube.com/watch?v=yX_Bw44mxc0&t=94s) | Cắt từ nhóm bài sang đơn vị nhận tác động và con số. | Đường nối bám theo ô bài tới mục tiêu. Nhật ký ghi lại kết quả. |
| [Tập 4, 3 phút 52](https://www.youtube.com/watch?v=SNDCryVa9P0&t=232s) | Nhận diện phép bằng cú hé sắc màu trước khi diễn biến tiếp. | Phân biệt phép, bẫy, quái bằng cả chữ lẫn đường viền. |
| [Tập 5, 8 phút 35](https://www.youtube.com/watch?v=cW_0Aoyvy1k&t=515s) | Chuyển nhịp qua phản ứng của nhiều nhân vật. | Linh thú là khán giả có phản ứng ngắn, không chi phối sát thương. |

[Ảnh tham chiếu chính thức của Master Duel](https://shared.fastly.steamstatic.com/store_item_assets/steam/apps/1449850/ss_f4e2257edc1cb8093f1f0b40d7daf96211405f90.jpg) cho thấy hai phía sân, tay bài phía dưới, điểm ở góc đối diện, vùng đọc bên trái và linh thú ở biên. Áp dụng quan hệ vị trí và cách đọc. Mặt bàn, biểu trưng, linh thú, hình lưng bài và màu sắc thuộc bộ thiết kế riêng. Đổi trang trí phải giữ nguyên quyền tác động, theo cách phân định của [Riot về skin](https://www.leagueoflegends.com/en-us/news/dev/ask-riot-let-s-talk-clarity/).

## Bằng chứng từ chính game

- Bản gốc có 35 bộ mẫu. Đo trực tiếp từ `src/game/decks.ts`, `design/data/catalog-md.ts` và `src/ui/gacha/catalog.ts` cho 933 ID chơi được, 932 ID hiện ở kho, 929 ID ở danh sách gacha. Đếm tổng bằng nhau cũng chưa chứng minh được hai tập ID giống nhau.
- BR-03 và RL3 cùng mang tên **Tung Tung Tung Sahur** nhưng một lá có 1.700 công, lá kia có 300 công. Dùng tên làm khóa có thể ghi đè lá. Cần kiểm cả ID trước và sau lần đổi tên, cả file lưu có hai phiên bản.
- Ghi chú kiểm cân bằng cũ dùng 40 hệ. Sau khi ẩn nhóm bài, cần mô phỏng lại 35 bộ đang hiện. Các kết quả của luật web và luật Rust phải tách riêng.
- PK13 **Tiến Hoá** vẫn được giữ để bảo toàn hai lá Nghi lễ phụ thuộc. Giữ lá thiếu ảnh ở trạng thái chờ và loại khỏi danh sách rút thưởng. Không tự khôi phục hệ ẩn.

## Những việc dễ bị bỏ quên

Xác định cách nhập dữ liệu cũ, kiểm tra trùng tên và ảnh sai, chi phí của phản ứng, thời điểm lật bài, độ tương phản khi giảm chuyển động, thời lượng một ván và tỉ lệ thắng theo bên đi trước. Một bot thắng nhiều có thể do đoán được tay người chơi. Chỉ truyền những gì nó được phép thấy. Mỗi lần chỉnh số cần thử hai bên đổi chỗ, dùng lại cùng nhóm hạt giống và giữ báo cáo cả những cặp lệch nhất.

**Giới hạn thay bản.** Hoàn thành một chế độ Rust chơi độc lập không có nghĩa là đã chuyển hết luật cổ điển, đấu mạng, ví và sưu tập. Chỉ thay từng phần khi có thử nghiệm tương đương và đường quay lại bản trước.
