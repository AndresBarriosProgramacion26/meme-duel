# Phông chữ Đông Á cho bản Windows

Game đọc bốn tệp TrueType tĩnh kèm bản cài. Người chơi không cần tải hay cài phông. Khi cập nhật bản dịch, tên thẻ hoặc giao diện, người đóng gói chạy lại công cụ ở thư mục gốc dự án.

| Ngôn ngữ | Tệp trong [arena/assets/fonts](../../../arena/assets/fonts) |
|---|---|
| ja | `MemeDuelSansJP.ttf` |
| ko | `MemeDuelSansKR.ttf` |
| zh-Hans | `MemeDuelSansSC.ttf` |
| zh-Hant, Đài Loan | `MemeDuelSansTC.ttf` |

## Dựng và kiểm

Đã thử với Python 3.14. Có thể đặt `MD_FONT_WORK` vào thư mục riêng để dùng lại nguồn giữa nhiều nhánh. Nếu bỏ qua, công cụ dùng `arena/out/font-work`.

```powershell
$env:MD_FONT_WORK = Join-Path (Get-Location) 'arena\out\font-work'
python -B scripts/arena/fonts/fetch.py
python -B scripts/arena/fonts/prepare.py
python -B scripts/arena/fonts/prepare.py --check
```

- [fetch.py](fetch.py) chỉ tải những tệp còn thiếu. Địa chỉ phiên bản và mã SHA-256 của từng tệp nằm trong mã nguồn. Công cụ đọc trực tiếp gói Python của fontTools, không cài lên máy. Khi đã có đủ nguồn có thể bỏ qua lệnh này và dựng ngoại tuyến.
- [corpus.py](corpus.py) đọc chữ dùng chung trong thẻ gốc, hồ sơ meme, mã giao diện và dữ liệu luyện tập. Mỗi vùng nhận thêm đúng cột tương ứng trong các bảng [i18n](../../../arena/data/i18n) cùng bản dịch bài học của vùng đó.
- [prepare.py](prepare.py) ưu tiên nét chữ bản địa. Nếu thiếu một ký tự, công cụ tìm trong ba bộ còn lại và nguồn biểu tượng đơn sắc. Nếu cả năm bộ đều thiếu, lệnh dừng và báo mã Unicode trước khi thay tệp. Dùng `--out <thư-mục>` để thử ở thư mục riêng.
- `--check` dựng lại trong bộ nhớ, kiểm bảng ký tự, cấu trúc và so sánh bản dựng với bốn TTF cùng thông báo giấy phép. Lệnh này không ghi tệp. [build.ps1](../build.ps1) chép các TTF vào tài nguyên Unity và [CJK-OFL.txt](../../../arena/assets/fonts/CJK-OFL.txt) vào thư mục giấy phép của bản Windows.

Sau khi đóng gói, đổi qua cả bốn ngôn ngữ. Xem tên lá, bài học, thoại và danh sách ngôn ngữ trên máy thiếu phông Đông Á. Thử riêng US7 và OP20. Hai biểu tượng 🤠 và 🥶 cần hai đơn vị UTF-16 mỗi ký tự nên phép thử từng [Font.HasCharacter(char)](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Font.HasCharacter.html) chưa đủ. Nội dung người chơi tự gõ có thể chứa ký tự ngoài tập đã chọn.

## Nguồn và giấy phép

Bản dựng dùng [Noto Sans CJK 2.004](https://raw.githubusercontent.com/notofonts/noto-cjk/523d033d6cb47f4a80c58a35753646f5c3608a78/Sans/README.md) theo từng vùng cùng [Noto Emoji](https://raw.githubusercontent.com/google/fonts/8b0a1d0f5983c89bc2b93f1b5fb55f9e252744b5/ofl/notoemoji/METADATA.pb). Công cụ [lọc ký tự](https://fonttools.readthedocs.io/en/latest/subset/index.html), [cố định độ đậm](https://fonttools.readthedocs.io/en/latest/varLib/instancer.html) ở 500 và đổi tên các phông thành Meme Duel Sans. Khi chia sẻ tệp, gửi kèm `CJK-OFL.txt` chứa ghi công và giấy phép gốc của [Noto Sans CJK](https://raw.githubusercontent.com/notofonts/noto-cjk/523d033d6cb47f4a80c58a35753646f5c3608a78/LICENSE) và [Noto Emoji](https://raw.githubusercontent.com/google/fonts/8b0a1d0f5983c89bc2b93f1b5fb55f9e252744b5/ofl/notoemoji/OFL.txt).
