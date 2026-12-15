# Làm lại kho bài Meme Duel

Bổ sung cho [bản giao việc tổng thể](REFRAME.md) · 15/12/2026

## Ba việc dễ bị gộp làm một

| Công việc | Dấu hiệu phân biệt |
|---|---|
| **Card classification** · Phân loại | Tra được đây là bẫy phản công hay phép nhanh, nhưng vẫn chơi đúng các nước cũ. |
| **Card balancing** · Cân bằng | Chỉnh mức công, điều kiện, giới hạn số bản hoặc cái giá phải trả làm thay đổi xác suất thắng. |
| **Set design** · Thiết kế cả kho bài | Xác định mỗi bộ cần làm gì, nó phối hợp với bộ nào, đi tiếp ra sao sau khi bị chặn và đối thủ có cửa nào đáp trả. |

Chọn **Set design** vì mục tiêu bao gồm “phân loại hợp lý hơn”, “hiệu ứng ổn hơn” và “khả năng phối hợp và đa dạng tốt hơn”. Chỉ đổi số sẽ để nguyên những lá không có đường lên sân. Chỉ đổi nhãn sẽ để nguyên các bộ chơi giống nhau.

## Những ràng buộc tìm được từ bản đang chơi

- [Bộ mẫu](../../src/game/decks.ts) phân biệt kho phục vụ kiểm thử với kho cho người chơi. Lúc lập kế hoạch có 933 mã đang mở, trong đó có 96 quái bộ phụ và 35 bộ mẫu. Các quyết định ở [danh sách ẩn](../../src/cards/hidden.ts) vẫn có hiệu lực.
- [Luật cũ](../../src/engine/legal.ts) đã phân biệt triệu hồi thường, úp quái, hiến tế, Nghi lễ, Link, Xyz, Đồng bộ, Dung hợp và Pendulum. [Trạng thái gốc](../../src/engine/types.ts) còn phân biệt sáu pha, nguyên liệu, nguồn hiệu ứng và lần chuyển vùng. Đây là các tình huống phải kiểm, kể cả khi viết lại cách xử lý.
- Theo [dữ liệu bài](../../arena/data/source.json), hồ sơ Phong Ấn có 6 mã X1–X6. Trong 3 phép Nghi lễ đang hiện, SV-11 không còn đích Sinh Viên Nghi lễ trong kho mở. PK13 giữ đúng mối liên hệ với hai quái tiến hoá. Phải xử lý công dụng của từng lá trước khi đổi loại hàng loạt.
- Bản thử đầu có ngân sách nhịp và một công thức ghép đôi chung. Cả hai làm mất sự khác biệt của các đường triệu hồi. Bản bàn giao lấy giới hạn lượt và nguyên liệu làm căn cứ. Theo [sổ luật](https://www.yugioh-card.com/en/downloads/rulebook/SD_RuleBook_EN_10.pdf) và [điều chỉnh 2021](https://www.yugioh-card.com/en/play/2021_rules_update/), một quái cấp 5–6 thường cần một vật hiến tế, cấp 7 trở lên thường cần hai. Dung hợp, Đồng bộ và Xyz có thể đi vào hàng quái chính. Cần tách trường hợp Link và Pendulum ngửa từ bộ phụ.

## Mười hai thuật ngữ dùng khi giao việc

| Hạng | Từ và nghĩa | Mục tiêu | Yêu cầu có thể giao | Ví dụ dùng thuật ngữ |
|---|---|---|---|---|
| 1 | **Engine** là cụm lá cùng thực hiện một kế hoạch chơi. | “phối hợp” | Với mỗi bộ, nêu đường chính và đường dự phòng sau khi bị chặn. | [Chainzero, đọc danh sách bộ bài](https://chainzero.co/guides/read-a-decklist/) |
| 2 | **Problem-Solving Card Text** là cách tách câu chữ để đọc ra lúc dùng, việc phải làm ngay và kết quả khi xử lý. | “hiệu ứng ổn hơn” | Sinh lời trên bài và lời nhắc từ cùng định nghĩa mà Rust xử lý. | [Konami, phần 3](https://www.yugioh-card.com/en/play/psct/psct-3/) |
| 3 | **Starter** là lá bắt đầu đường chơi của bộ. | “phối hợp” | Đếm tay đầu thực sự dùng được lá mở đường mà chưa cần đồng đội. | [Chainzero](https://chainzero.co/guides/read-a-decklist/) |
| 4 | **Extender** là lá nối tiếp thế đã bày hoặc giúp chơi tiếp sau một gián đoạn. | “đa dạng” | Thử cả nhánh nối từ tay và nhánh nhặt lại tài nguyên ở mộ. | [Chainzero](https://chainzero.co/guides/read-a-decklist/) |
| 5 | **Payoff** là thứ xứng đáng để bỏ tài nguyên theo đuổi, như chủ lực có thể kết thúc trận. | “hiệu ứng” | Đặt điều kiện gọi phù hợp với sức mạnh và kiểm tra có thể đạt bằng chính bộ mẫu. | [Chainzero](https://chainzero.co/guides/read-a-decklist/) |
| 6 | **Interaction** là nước có thể can thiệp kế hoạch hoặc xử lý thế sân đối phương. | “ổn hơn” | Cho người chơi một cơ hội đáp trả có ý nghĩa và quyền bỏ qua. | [Chainzero](https://chainzero.co/guides/read-a-decklist/) |
| 7 | **Fast Effect Timing** xác định lúc mỗi bên được kích hoạt hiệu ứng nhanh. | “hệ luật” | Khi một lá được kích hoạt, trao quyền phản ứng cho đối thủ trước. | [Konami, sơ đồ thời điểm](https://www.yugioh-card.com/en/play/fast-effect-timing/) |
| 8 | **Spell Speed** là cấp tốc độ giới hạn loại hiệu ứng có thể nối vào chuỗi. | “phân loại” | Kiểm tra bẫy thường và phép nhanh không được nối sau bẫy phản công tốc độ 3. | [Sổ luật, mục Chains and Spell Speed](https://www.yugioh-card.com/en/downloads/rulebook/SD_RuleBook_EN_10.pdf) |
| 9 | **Chain Link** là một lần kích hoạt trong chuỗi được giải từ mắt xích cuối về đầu. | “luật” | Hiện từng mắt xích và thử trường hợp bẫy bị một bẫy khác vô hiệu. | [Sổ luật, mục Chains and Spell Speed](https://www.yugioh-card.com/en/downloads/rulebook/SD_RuleBook_EN_10.pdf) |
| 10 | **Activation cost** là tài nguyên đã trả lúc tuyên bố dùng, kể cả khi hiệu ứng bị chặn sau đó. | “ổn hơn” | Kiểm tra mất LP, bỏ bài, tháo nguyên liệu đúng thời điểm. | [Konami, điều kiện và kích hoạt](https://www.yugioh-card.com/en/play/psct/psct-3/) |
| 11 | **Targeting** là việc chỉ định đích khi kích hoạt và theo dõi đích đó đến lúc xử lý. | “hiệu ứng” | Bảo đảm lá khác vừa vào cùng ô không bị trúng thay lá đã rời sân. | [Konami, ví dụ về mục tiêu](https://www.yugioh-card.com/en/play/psct/psct-3/) |
| 12 | **Conjunctions** là các từ nối cho biết vế sau còn xảy ra không nếu vế trước thất bại. | “dịch lại” | Dùng “nếu phá được” khác “sau đó”, ghi rõ cả khi đối thủ chặn một phần. | [Konami, phần 7](https://www.yugioh-card.com/en/play/psct/psct-7/) |

## Mượn cơ chế, giữ ý nghĩa meme

| Ví dụ đã đối chiếu | Nguyên tắc | Cách chuyển thành việc thiết kế |
|---|---|---|
| [Reinforcement of the Army](https://www.db.yugioh-card.com/yugiohdb/card_search.action?cid=5328&ope=2&request_locale=en) | Tìm trong bộ theo nhóm và ngưỡng sức mạnh. | “Gọi đồng bọn” phải tìm đúng quái mở đường. Chỉ rõ ai chọn và có được tìm chính nó hay không. |
| [Monster Reborn](https://www.db.yugioh-card.com/yugiohdb/card_search.action?cid=4842&ope=2&request_locale=en) | Hồi sinh một mục tiêu ở mộ. | Phân biệt “Học lại” lấy về tay với “Hồi sinh” gọi xuống sân. Kiểm tra còn ô trống và giới hạn gọi lại. |
| [Book of Moon](https://www.db.yugioh-card.com/yugiohdb/card_search.action?cid=5432&ope=2&request_locale=en) | Đổi trạng thái một quái đang hiện để cắt một kế hoạch. | Dùng với meme quay xe, giật mình, né ánh mắt. Phải tính ngoại lệ của Link và quái đang úp. |
| [Solemn Strike](https://www.db.yugioh-card.com/yugiohdb/card_search.action?cid=12187&ope=2&request_locale=en) và [Solemn Judgment](https://www.db.yugioh-card.com/yugiohdb/card_search.action?cid=4861&ope=2&request_locale=en) | Cửa phản ứng hẹp hoặc giá phải trả cao cho quyền chặn. | “Ai mượn?” chờ đối thủ gọi quái. “Seen không rep” để dành cho phép hoặc bẫy. Không cho một lá miễn phí chặn mọi tình huống. |

## Hai ngành gần

- **Ngôn ngữ lập trình** dùng kiểu dữ liệu để phát hiện hai thứ không ghép được. Áp dụng vào vùng đích, cấp, số nguyên liệu và giới hạn chọn. Kiểu đúng vẫn có thể tạo thế đấu chán. Mang về Targeting và Conjunctions.
- **Biên kịch ứng tác** dùng tình huống, câu nối và câu chốt để hai người cùng xây một cảnh. Áp dụng vào ba vai mở đường, tiếp nối và chủ lực. Một trận đấu còn có đối thủ chủ động phá nhịp và thông tin ẩn. Mang về Starter, Extender, Payoff và Interaction.

## Việc cần tính thêm

Đo tay khởi đầu kẹt, số cách vào chủ lực, lá luôn bị bỏ, độ dài chuỗi, độ lệch đi trước và tần suất thắng ngoài sát thương. Chạy cả trận đổi bên với cùng hạt giống. Tách tỉ lệ thắng của bot khỏi đánh giá người chơi. Lưu tên và mã riêng, phân biệt hai phiên bản “Tung Tung Tung Sahur”. Kết quả không đổi khi bỏ qua cảnh triệu hồi. Giữ đề xuất lá mới ở tài liệu riêng.

## Bản giao việc đã viết lại

> Thiết kế lại toàn bộ kho đang chơi của Meme Duel bằng Rust, dùng Unity cho bàn đấu và linh thú 3D cùng màn triệu hồi 2D. Dựa vào hệ pha, loại bài, trả giá, chọn đích, chuỗi phản ứng và các đường triệu hồi của Yu-Gi-Oh! để tạo luật riêng nhất quán. Mỗi lá phải có loại hợp câu đùa, vai trò trong bộ, một thời điểm dùng nhìn thấy được, điều kiện và kết quả có thể kiểm tra. Mỗi bộ cần mở đường, nối được sau khi bị chặn, có chủ lực đạt tới được và có nước đáp trả. Cho các hệ có điểm chung phối hợp được mà vẫn giữ kiểu thắng riêng. Đổi bên đi trước để thử và công khai các ngoại lệ. Giữ mã, quyết định ẩn và dữ liệu người chơi. Chỉ đề xuất lá mới trên giấy.
