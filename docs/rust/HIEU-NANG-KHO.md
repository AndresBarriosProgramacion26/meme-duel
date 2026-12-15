# Meme Duel · Hiệu năng kho bài

So với lần đo đầu, p95 lật tiến giảm từ **168,3 xuống 25,0 ms**. Chiều lùi giảm từ **154,8 xuống 19,5 ms**. Đây là trung vị của ba lượt cho mỗi phiên bản.

## Cách đo lại

Từ gốc dự án, chạy [bản đo Windows riêng](../../scripts/arena/build.ps1) rồi gọi [kịch bản kiểm tra](../../scripts/arena/check-player.ps1) ba lần liên tiếp. Giữ cùng độ phân giải và tránh chạy tác vụ nặng trong lúc đo.

```powershell
.\scripts\arena\build.ps1 -Timings
$player = (Resolve-Path '.\arena\out\Timings\MemeDuel.exe').Path
$batch = 'kho-' + (Get-Date -Format 'yyyyMMdd-HHmmss')
1..3 | ForEach-Object {
    .\scripts\arena\check-player.ps1 -Scenario performance -Player $player -Label "$batch-$_"
}
```

[Kịch bản](../../unity/MemeDuel/Assets/Scripts/Client/PerformanceAudit.cs) mở kho từ sảnh, kiểm đủ 933 mã qua 52 trang theo cả hai chiều. Sau mỗi lần lật, kịch bản dừng khoảng 250 ms khi đi tới và 160 ms khi quay lại. [Bộ ghi](../../unity/MemeDuel/Assets/Scripts/Client/PerformanceRecorder.cs) dùng `Stopwatch` giữa hai mốc `WaitForEndOfFrame`. Khi đo xong, xem `performance.csv`, `performance.json` và `player.log` trong `arena/out/qa/<nhãn>/`.

## Số liệu từng lượt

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
