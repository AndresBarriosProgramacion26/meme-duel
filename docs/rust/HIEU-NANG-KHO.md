# Meme Duel · Hiệu năng kho bài

Với cùng **929 lá qua 52 trang**, p95 lật tới giảm từ **61,1 xuống 20,4 ms** và lật lùi từ **60,9 xuống 19,4 ms**. Sau chín giây ở sảnh, thời gian mở kho lần đầu giảm từ 271,8 xuống 148,9 ms. Nếu bấm ngay khi sảnh xuất hiện, bản mới cần 226,6 ms. Các số trên là trung vị của ba lượt đo cho mỗi phiên bản.

## Đợt 16/12/2026

[Mười hai lượt đo dạng CSV](kho-929.csv) dùng Unity 6000.3.30f1, Windows x64, Core i5-12400F, RTX 3060, Direct3D 11, 1600×900, MSAA 4× và VSync 1. Mỗi lượt đọc đủ 929 lá theo cả hai chiều. Thời gian trong bảng tính bằng ms.

| Bản | Đến sảnh | Sảnh p95 | Mở kho | Tiến p95 | Lùi p95 | Khung >33,33 | MiB ảnh | Nạp mặt lớn | Mở sân khấu |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 11b | 3.406,0 | 17,0 | 271,8 | 61,1 | 60,9 | 22 | 77,2 | 463 | 198,8 |
| 11c | 3.441,8 | 16,9 | 285,3 | 25,4 | 19,3 | 0 | 71,4 | 92 | 191,9 |
| 12f | 3.402,7 | 18,0 | 145,7 | 20,6 | 19,8 | 0 | 72,4 | 92 | 78,1 |
| 12g | 3.448,0 | 18,0 | 148,9 | 20,4 | 19,4 | 1 | 72,4 | 92 | 69,9 |

- **11b** mở JPEG lớn để vẽ cả nhãn của 133 lá đang chờ ảnh. Khi lật nhanh, nhiều lần nạp chỉ phục vụ một ô nhỏ.
- **11c** [vẽ trực tiếp mã nhận ảnh](../../unity/MemeDuel/Assets/Scripts/Client/CardThumbnails.cs) cho các ô trống. Dừng ở một lá vẫn mở được mặt lớn. Mở kho tăng 13,5 ms ở đợt này dù cả hai chiều lật đã nhanh hơn.
- **12f** chuẩn bị từng nhóm tám ký tự khi ở [sảnh](../../unity/MemeDuel/Assets/Scripts/Client/Lobby.cs). [Kho bài](../../unity/MemeDuel/Assets/Scripts/Client/CollectionRoom.cs) tính thứ tự ưu tiên một lần cho từng lá, lập chỉ mục chữ theo đợt và hoàn tất ngay nếu người chơi gõ sớm. Ảnh ở sân khấu dùng lại gói thu nhỏ. So với 11c, p95 trong hai giây đầu sảnh tăng 1,1 ms, đỉnh bộ nhớ ảnh tăng 1 MiB và p95 lùi tăng 0,5 ms.
- **12g** đo lại sau khi thêm tên in cũ của sáu mảnh, chỉnh hồ sơ AH-20, GS14 và cảnh báo khi đổi nhầm clip. Thời gian khung mở kho là 148,9, 157,4 và 144,5 ms.

Các lượt 12g có 24, 24 và 25 khung trên 20 ms khi duyệt, trong đó 1, 0 và 1 khung trên 33,33 ms. Cột này không tính khung mở và thoát kho. Tỷ lệ khung có số đo GPU là 43,2%, 39,2% và 47,5%. Không suy ra FPS khi chơi trên máy khác từ kết quả này.

### Khi người chơi mở kho ngay

Bài đo trên đợi ở sảnh chín giây để theo dõi giai đoạn chuẩn bị. Kịch bản `firstopen` dưới đây bấm ngay khi sảnh xuất hiện, đợi vẽ đủ 18 ô rồi tìm **Kẻ Nhảy Múa**. Kết quả phải là X1 đến X6, đúng thứ tự. Đơn vị trong bảng là ms.

| Lượt | Mở kho | Tìm sáu lá ngay sau khi mở |
| --- | ---: | ---: |
| 1 | 226,6 | 63,1 |
| 2 | 233,2 | 63,9 |
| 3 | 225,1 | 62,5 |
| Trung vị | 226,6 | 63,1 |

Bấm ngay tốn thêm 77,7 ms so với trung vị mở kho của 12g sau khi chờ. Lúc này game vẫn phải hoàn tất một phần công việc thường được làm ở sảnh. Xem [cách tách các nguyên nhân](REFRAME-TOI-UU.md) để chọn bước đo tiếp theo.

## Cách đo lại

Từ gốc dự án, chạy [bản đo Windows riêng](../../scripts/arena/build.ps1) rồi gọi [kịch bản kiểm tra](../../scripts/arena/check-player.ps1) ba lần liên tiếp. Giữ cùng độ phân giải và tránh chạy tác vụ nặng trong lúc đo.

```powershell
.\scripts\arena\build.ps1 -Timings
$player = (Resolve-Path '.\arena\out\Timings\MemeDuel.exe').Path
$batch = 'kho-' + (Get-Date -Format 'yyyyMMdd-HHmmss')
1..3 | ForEach-Object {
    .\scripts\arena\check-player.ps1 -Scenario performance -Player $player -Label "$batch-$_" -Width 1600 -Height 900
}
node .\scripts\arena\performance.mjs "$batch-1" "$batch-2" "$batch-3"
1..3 | ForEach-Object {
    .\scripts\arena\check-player.ps1 -Scenario firstopen -Player $player -Label "$batch-now-$_" -Width 1600 -Height 900
    Select-String 'First binder' -LiteralPath ".\arena\out\qa\$batch-now-$_\player.log"
}
```

[Kịch bản](../../unity/MemeDuel/Assets/Scripts/Client/PerformanceAudit.cs) mở kho từ sảnh, kiểm toàn bộ lá đang chơi qua 52 trang theo cả hai chiều. Sau mỗi lần lật, kịch bản dừng khoảng 250 ms khi đi tới và 160 ms khi quay lại. [Bộ ghi](../../unity/MemeDuel/Assets/Scripts/Client/PerformanceRecorder.cs) dùng `Stopwatch` giữa hai mốc `WaitForEndOfFrame`. Khi đo xong, xem `performance.csv`, `performance.json` và `player.log` trong `arena/out/qa/<nhãn>/`.

[Tập lệnh tổng hợp](../../scripts/arena/performance.mjs) nhận nhãn của từng lần chạy. Thêm `--json` để đọc bằng phần mềm. Tập lệnh từ chối nhãn trùng, cấu hình khác nhau, thiếu khung hoặc sai số lần lật. Để so sánh các phiên bản, chạy từng nhóm riêng.

## Các lần thử trước khi chuyển sang 929 lá

Kho ở các lượt 01–05 có 933 lá, trong đó 907 lá có ảnh. Giữ các số này để tra lịch sử của phần lấy ảnh trước, vì thay đổi kho làm thay đổi chi phí nạp.

Unity 6000.3.30f1, Windows x64, bản thường có bật Frame Timing Stats, Core i5-12400F, RTX 3060, Direct3D 11, 1600 × 900, MSAA 4×, VSync 1. Lượt `05-1` tương ứng thư mục `measure05-1`.

- **01** dùng mặt bài đầy đủ cho mọi ô.
- **03** dùng [gói ảnh nhỏ BC1](../../arena/examples/card_thumbnails.rs) cho 907 lá, thêm 20,94 MiB khi đóng gói. 26 lá chờ ảnh dùng mặt bài đi kèm.
- **04** [rút gọn nhãn theo cụm chữ](../../unity/MemeDuel/Assets/Scripts/Client/CollectionRoom.cs) và chuẩn bị trang liền kề khi người chơi dừng lật.
- **05** giải mã trước JPEG của mặt bài đi kèm trên [luồng nền](../../unity/MemeDuel/Assets/Scripts/Client/CardThumbnails.cs). Unity đưa ảnh lên GPU trên luồng chính. Ảnh người chơi đã căn bỏ qua bước nạp trước.

Thời gian tính bằng ms. Mở kho là một khung riêng. Bốn cột kế tiếp ghi p95, ngưỡng bao phủ 95% số khung. Mỗi chiều gồm 51 khung đổi trang và các khung đọc giữa hai lần lật. Hai cột khung chậm đếm từ sau khi mở đến khi thoát kho. MiB là đỉnh bộ nhớ texture Unity khi ở kho, gồm cả texture của phần khác trong game.

| Lượt | Mở | Tiến | Lùi | Đọc tới | Đọc lùi | >20 ms | >33,33 ms | MiB | Lượt nạp mặt bài |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 01-1 | 475 | 168,3 | 154,8 | 18,5 | 24,0 | 180 | 114 | 258,8 | 1796 |
| 01-2 | 422 | 165,3 | 150,9 | 18,0 | 24,8 | 177 | 125 | 258,8 | 1796 |
| 01-3 | 476 | 183,6 | 157,0 | 18,6 | 22,5 | 179 | 115 | 258,8 | 1796 |
| 03-1 | 317 | 66,1 | 35,1 | 17,1 | 17,1 | 98 | 43 | 66,9 | 145 |
| 03-2 | 262 | 65,2 | 34,4 | 16,9 | 16,9 | 98 | 41 | 66,9 | 145 |
| 03-3 | 290 | 64,0 | 33,2 | 16,9 | 17,0 | 98 | 40 | 66,9 | 145 |
| 04-1 | 277 | 23,9 | 19,5 | 22,5 | 22,4 | 125 | 0 | 60,5 | 141 |
| 04-2 | 315 | 27,4 | 21,3 | 23,3 | 22,8 | 137 | 1 | 60,5 | 141 |
| 04-3 | 299 | 24,3 | 18,9 | 22,4 | 22,5 | 125 | 0 | 60,5 | 141 |
| 05-1 | 292 | 26,1 | 19,5 | 19,5 | 18,7 | 50 | 0 | 71,3 | 141 |
| 05-2 | 276 | 25,0 | 19,3 | 18,8 | 18,8 | 42 | 1 | 71,3 | 141 |
| 05-3 | 326 | 25,0 | 19,5 | 19,1 | 18,7 | 46 | 0 | 71,3 | 141 |

Từ 04 sang 05, trung vị số khung vượt 20 ms giảm từ 125 xuống 46. P95 đọc tới giảm từ 22,5 xuống 19,1 ms. P95 lật tiến tăng từ 24,3 lên 25,0 ms. Mặt bài RGBA32 cần thêm 10,8 MiB ở đỉnh so với 04. Mỗi lần chạy 05 có 1.685 lượt nạp và 1.685 lượt giải phóng ảnh nhỏ, tối đa 148 ảnh cùng lúc.

## Giới hạn

Lượt `03-1` có tác vụ kiểm ảnh chạy song song lúc đầu. Bản `05` còn thay hiệu ứng nứt khi đấu. Bảng chỉ tính giai đoạn ở kho.

Cửa sổ QA nằm ngoài màn hình. Unity báo thiếu mốc trình bày DXGI và chuyển sang đồng hồ CPU. [Microsoft mô tả các giới hạn của thống kê trình bày](https://learn.microsoft.com/en-us/windows/win32/api/dxgi/nf-dxgi-idxgiswapchain-getframestatistics). Tỷ lệ khung có số đo GPU chỉ đạt 25,2–58,1% theo lượt. Bản đo cũng thiếu số byte cấp phát theo luồng. Ô trống biểu thị dữ liệu thiếu. Độ trễ từ thao tác đến hình thực trên màn hình chưa được đo. Với [VSync bật trên desktop](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Application-targetFrameRate.html), tốc độ còn phụ thuộc tần số quét.
