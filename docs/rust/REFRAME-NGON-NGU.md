# Meme Duel · Đổi ngôn ngữ giữa ván

Một người bạn mở [README](../../README.md) bằng tiếng Nhật, vào trận và muốn biết phải bấm gì để úp quái. Bạn ấy cần thấy **裏側守備表示でセット** bên cạnh đúng hành động. Đổi về tiếng Việt ở cùng lượt phải hiện **Úp quái ở thế thủ**, giữ nguyên quân trên tay và người đang chờ trả lời.

[Cách kiểm tra bản phát triển](KIEM-NGON-NGU.md) ghi các lệnh chạy thử, cách sửa bản dịch và những phần cần người chơi rà thêm.

## Từ yêu cầu đến phạm vi

| Cách hiểu | Dấu hiệu phân biệt |
|---|---|
| **Documentation translation** · Dịch tài liệu | Bấm một trong 11 tên tiếng ở đầu README để đọc cách chơi. [Công cụ kiểm tài liệu](../../scripts/arena/community-docs.mjs) đã có danh sách này. |
| **Internationalization** · Cho phần mềm đổi ngôn ngữ | Đang đấu vẫn chọn được tiếng khác. Hộp chọn mục tiêu, nhật ký và lời gợi ý đổi cùng nhau, ván và kết nối tiếp tục. |
| **Localization** · Biên tập riêng cho từng tiếng | Người chơi hiểu đúng thao tác, nhận ra tên meme, phân biệt úp quái và chuyển thế thủ ngay cả khi bản dịch dài hơn. |

Chọn việc thứ hai làm bước đầu, rồi kiểm từng bản dịch theo việc thứ ba. [Bàn web](../../design/play.ts) lấy nước đi từ máy luật rồi dựng chữ cho người chơi. [Bản Windows](../../unity/MemeDuel/Assets/Scripts/Client/Decisions.cs) phân biệt hai cách ra quân bằng cùng hành động `summon` và cờ `guard`. Chỉ nhìn tên hành động để dịch sẽ cho ra cùng một nút trong hai tình huống khác nhau. [W3C giải thích ranh giới giữa hai công việc](https://www.w3.org/International/questions/qa-i18n).

Đã có [bảng thuật ngữ chung](../../arena/data/i18n/common.json). Các mục dưới đây mô tả cách triển khai và nghiệm thu. Việc có bản README ở một ngôn ngữ chưa xác nhận mọi màn hình đã dịch xong.

## Mười thuật ngữ theo thứ tự nên giao việc

| Ưu tiên | Thuật ngữ và ý nghĩa | Việc cụ thể ở Meme Duel |
|---|---|---|
| 1 | [**String table** trong Unity](https://docs.unity3d.com/Packages/com.unity.localization@1.5/manual/StringTables.html) lưu mỗi thông báo theo một khóa để lấy lời đúng ngôn ngữ. | Dùng chung khóa `nav.library` cho Kho bài trên web và Windows. Cho hai bản dùng câu luật riêng ở những chỗ luật khác nhau. |
| 2 | [**Language tag** theo BCP 47 của IETF, qua hướng dẫn W3C](https://www.w3.org/International/articles/language-tags/), định danh tiếng, hệ chữ hoặc vùng dùng tiếng ấy. | Dùng đúng 11 mã `vi`, `en`, `ja`, `ko`, `zh-Hans`, `zh-Hant`, `es-419`, `pt-BR`, `fr`, `de`, `it`. Giữ riêng giản thể và phồn thể. Ghi mã người chơi chọn, tránh lưu số thứ tự trong danh sách. |
| 3 | [**Context** trong i18next](https://www.i18next.com/translation-function/context) phân biệt các cách dùng cùng một từ theo tình huống. | Đặt nhãn riêng cho **Công** khi nói về tư thế và **Tấn công** khi ra lệnh. Tiếng Pháp dùng **Attaque** và **Attaquer**. Kiểm cả nút, chú giải và lời đọc màn hình. |
| 4 | [**Indexed placeholder** trong .NET](https://learn.microsoft.com/en-us/dotnet/standard/base-types/composite-formatting) giữ vị trí cho từng giá trị để người dịch được đổi trật tự câu. | Giữ `{0}` trong **Lượt {0}** và **{0}턴**. Kiểm đủ tham số trước khi đóng gói. Chèn tên người và tên lá dưới dạng chữ thuần sau khi dịch mẫu câu. |
| 5 | [**Language fallback** trong i18next](https://www.i18next.com/principles/fallback) xác định tiếng thay thế khi câu cần hiện còn thiếu. | Khi tệp dịch hỏng hoặc thiếu khóa, hiển thị câu gốc tiếng Việt và ghi nhận mục còn thiếu trong đợt kiểm. Đừng để một nút quyết định lượt chơi trống chữ. |
| 6 | [**Font fallback** trong Windows](https://learn.microsoft.com/en-us/globalization/fonts-layout/fonts) chọn phông thay thế cho những ký tự phông chính không vẽ được. | Kiểm **日本語**, **한국어**, **简体中文**, **繁體中文** ngay trong danh sách ngôn ngữ khi máy đang để tiếng Việt. Thử [hệ chữ của giao diện Unity](../../unity/MemeDuel/Assets/Scripts/Client/DuelGui.cs) trên máy sạch và cả khi ngoại tuyến. |
| 7 | [**Text expansion** qua ví dụ Flickr của W3C](https://www.w3.org/International/articles/article-text-size/) là hiện tượng câu dịch chiếm nhiều chỗ hơn câu gốc. | Cho thanh điều hướng xuống dòng hoặc cuộn, đo lại chữ trên lá và giữ vùng nhấn dễ bấm. Kiểm **Normalbeschwörung** ở màn nhỏ và cả khi phóng to. |
| 8 | [**Plural rules** trong Unicode CLDR](https://www.unicode.org/cldr/charts/latest/supplemental/language_plural_rules.html) xác định dạng từ ứng với con số trong từng tiếng. | Thử 0, 1 và 2 lá. Có thể dùng nhãn **Cards in hand** kèm số ở thanh trạng thái. Trong câu hướng dẫn hãy viết đúng **Draw 1 card** và **Draw 2 cards**. |
| 9 | [**Language selection** trên web theo W3C](https://www.w3.org/International/questions/qa-navigation-select) cho người đọc tự chọn tiếng qua danh sách nhìn thấy được. | Hiện tên từng tiếng bằng chính chữ của nó. Đặt lựa chọn ngay ở sảnh và trong trận, dùng được bằng bàn phím. Đổi tiếng tại chỗ để giữ [phòng đấu web](../../design/net-lobby.ts). |
| 10 | [**Pseudolocale** trong Android](https://developer.android.com/guide/topics/resources/pseudolocales) mô phỏng bản dịch để tìm chữ còn viết cứng và chỗ dễ vỡ bố cục. | Trong bản kiểm, thêm dấu ngoặc và kéo dài nhãn trước khi đo. Nút còn nguyên tiếng Việt cần được xem lại, trừ những tên riêng và trích dẫn đã chủ ý giữ. |

## Ba bài học gần với game

- **Xuất bản đa ngữ.** Mượn danh sách tiếng và cách gọi nhất quán của README qua *language tag* và *language selection*. Trên tài liệu, mở trang khác là đủ. Trong trận, phải duy trì lượt, mục tiêu đã chọn và kết nối với bạn.
- **Phần mềm kế toán.** Mượn cách điền số vào câu hoàn chỉnh qua *indexed placeholder* và *plural rules*. Trong game, `+500 ATK` có cả dấu, lượng và chỉ số. Bản dịch bỏ dấu cộng hay đổi bên nhận sát thương sẽ làm người chơi chọn sai nước.
- **Ứng dụng di động.** Mượn *pseudolocale*, *text expansion* và *font fallback* để kiểm màn nhỏ. Trên bàn bài, dồn thêm một hàng chữ có thể che ô cần kéo tới. Cần kiểm cả chỗ thả và đường đi của ngón tay.

## Những điều dễ quên khi nghiệm thu

- Đổi tiếng sau khi xem gợi ý, lúc một chuỗi đang chờ đáp trả, giữa hai lần chọn nguyên liệu và khi xem kết quả. So cùng mã lá, lượt và lựa chọn hợp lệ trước và sau. Thử hai người trong một phòng dùng hai tiếng khác nhau.
- Tách ngôn ngữ khỏi mã phòng, mã lá, hạt giống xáo bài, dữ liệu bộ bài và bản lưu. Dữ liệu người dùng tự nhập, câu meme gốc và chữ nằm trong ảnh được giữ nguyên. Ở [Kho bài](../../design/catalog.ts), tìm theo tên gốc lẫn thuật ngữ đã dịch.
- Kiểm chi tiết lá, tên nút khi rê chuột, thông báo lỗi, bộ lọc và lời đọc cho người dùng bàn phím. Lá úp chỉ được đọc là lá úp, kể cả sau khi đổi tiếng.
- Đối chiếu câu luật theo từng bản. [Luật nhanh của web](../../design/home.html) cho bộ chính 40–60 lá. Khi bản Windows điều chỉnh luật, giữ lời hướng dẫn web theo đúng máy luật web.

## Yêu cầu viết lại

Cho người chơi đổi giữa 11 ngôn ngữ của README ngay từ sảnh và trong trận, mặc định tiếng Việt. Dùng chung bảng thuật ngữ và mã ngôn ngữ cho Windows và web. Dịch trọn câu theo tình huống, giữ tên meme, mã lá và giá trị luật. Nhớ lựa chọn trên máy. Đổi tiếng không làm mất ván, đóng phòng hay lộ thông tin bài úp. Kiểm phông, chiều dài, số lượng và thao tác trên từng bản trước khi công bố phạm vi hỗ trợ.
