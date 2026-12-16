# Meme Duel · Linh thú và bộ sưu tập trang phục 3D

Bốn linh thú đứng trên đế cạnh bàn và phản ứng theo diễn biến trận đấu. Các mẫu trang phục 3D cỡ lớn chỉ dành cho phòng trưng bày linh thú. Đổi linh thú giữ nguyên bộ bài, hiệu ứng lá và kết quả do lõi Rust tính.

Cảnh triệu hồi dùng hình ảnh 2D của chính lá bài. Với các lá được [SpotlightArt](../../unity/MemeDuel/Assets/Scripts/Illustrations/SpotlightArt.cs) hỗ trợ, nhân vật cử động nhẹ nhờ mặt nạ bám theo tranh gốc. Người chơi dùng ảnh tùy chỉnh sẽ thấy nguyên mặt bài đã chọn. Mướp Atlas là tên trang phục của Mướp. Nhân vật Atlas gánh địa cầu trong lá TG-11 lấy từ tranh của lá đó.

| ID | Linh thú | Dáng ở bàn | Trang phục 3D | Chuyển động đặc trưng |
|---|---|---|---|---|
| 0 | Mướp | Mèo tam thể đeo tai nghe bạc hà, áo vàng, giơ đệm chân | Mướp Atlas | Xòe sáu cánh, xoay quạt và vẫy tay giáp |
| 1 | Bit | Sứa mây có vương miện, mắt LED và găng tay nổi | Bit Nova | Hai vòng đèn quay ngược nhau, tua đung đưa theo nhịp |
| 2 | Yuzu | Capybara đeo kính, đội quýt, ôm cốc nước | Yuzu Zen | Mở hai quạt hình múi quýt, nhấc kính và nháy mắt |
| 3 | Quạc | Vịt vàng đeo băng đỏ, áo khoác thể thao xanh | Quạc Nitro | Bung cánh đua và xoay hai động cơ |

## Gắn vào bàn

[Đối tượng nhỏ](../../unity/MemeDuel/Assets/Scripts/Familiars/DuelFamiliar.cs) tạo lưới theo từng khớp khi gọi `Setup`. Đặt đối tượng gốc ở tâm mặt đĩa, trục Y hướng lên, mặt nhìn về −Z. Toàn bộ chuyển động nằm ở các đối tượng con. Mặt đĩa, camera, hiệu ứng và vị trí gốc thuộc về bàn.

```csharp
var pet = dock.AddComponent<MemeDuel.DuelFamiliar>();
pet.Setup(2);
pet.SetLookElevation(60f);
pet.SetReducedMotion(false);
pet.React("tap");
```

`SetLookElevation` nhận góc tính từ đường chân trời. `14` phù hợp phòng trưng bày và `60` phù hợp góc nhìn trên bàn. `SetReducedMotion(true)` dừng nhún, trôi và chớp màu. Biểu cảm vẫn báo hiệu kết quả lượt.

| Tín hiệu | Phản ứng |
|---|---|
| `idle` | Trở về tư thế chờ |
| `summon`, `extra` | Linh thú reo mừng ngay trên đế khi người chơi gọi lá, bật cao hơn ở lượt đặc biệt |
| `attack`, `damage` | Nghiêng tới hoặc giật lùi, đổi nét mặt |
| `heal`, `tap` | Vui mừng hoặc tương tác theo mẫu |
| `trap` | Giật mình và quay đầu |
| `win`, `lose` | Giữ thế mừng hoặc buồn cho tới tín hiệu tiếp theo |

## Xem trang phục trong phòng linh thú

[Mẫu trưng bày 3D](../../unity/MemeDuel/Assets/Scripts/Headliner/Headliner.cs) nhận cùng ID. Gọi `Setup(tint, id)` một lần khi bắt đầu, sau đó gọi `Animate(progress)` ở mỗi khung. `Setup(tint)` và ID ngoài dải 0–3 chọn Mướp Atlas. Đổi màu trên cùng một mẫu tái sử dụng đối tượng đã nạp.

```csharp
var outfit = display.AddComponent<MemeDuel.Headliner>();
outfit.Setup(new Color(.33f, 1f, .74f), 2);
outfit.Animate(.55f);
```

Hoạt ảnh đọc trực tiếp tiến độ chuẩn hóa từ 0 đến 1, có thể tua ngược hoặc giữ nguyên khi tạm dừng. Để xem rõ bộ trang phục, đặt tiến độ ở 0,55 và chừa khoảng 6 m chiều ngang và 4 m chiều cao ở tỉ lệ gốc. Clip dùng đoạn từ 0,49 đến 0,71 để giữ mẫu trên bục, cho camera đi vòng qua hai bên từ góc −30° đến +30° hoặc ngược lại.

## Dựng lại từ Blender

Các FBX đã nằm trong [Resources/Headliner](../../unity/MemeDuel/Assets/Resources/Headliner). Khi cần sửa hình khối, chạy từ thư mục gốc kho mã với Blender 5.3.1. Đoạn lệnh dưới đây ghi vào thư mục thử riêng. Tham số cuối tùy chọn xuất thêm tệp Blender.

```powershell
$blender = 'C:\Program Files\Blender Foundation\Blender 5.3\blender.exe'
$out = Join-Path ([IO.Path]::GetTempPath()) 'MemeDuel-Models'
[void][IO.Directory]::CreateDirectory($out)
foreach ($model in 'MuopAtlas','BitNova','YuzuZen','QuacNitro') {
    $script = if ($model -eq 'MuopAtlas') { 'build_headliner.py' } else { 'build_variants.py' }
    & $blender -b --factory-startup --python-exit-code 2 --python "arena\blender\hero\$script" -- "$out\$model.fbx" "$out\$model.blend"
    if ($LASTEXITCODE -ne 0) { throw "Blender failed for $model" }
}
```

Tên tệp FBX quyết định biến thể. Khi đưa bản mới vào Unity, thay đúng tệp `.fbx` và giữ `.fbx.meta` bên cạnh. Bộ nhập dùng `bakeAxisConversion = 1`, lấy pháp tuyến từ Blender và tắt nhập vật liệu. Tên khớp dùng trong C# phải trùng với tên đối tượng đã xuất. Màu sơn nằm ở thuộc tính đỉnh `Paint`. UV đầu tiên lưu độ dày nét viền và kiểu bề mặt. Shader [Atlas](../../unity/MemeDuel/Assets/Resources/Headliner/Atlas.shader) điều khiển lớp men, đèn, hiệu ứng quét và mảng lông tam thể. Dáng cuối cùng do mã Unity điều khiển.

## Kiểm tra trong Unity riêng

[check.ps1](../../scripts/arena/familiars/check.ps1) tạo dự án thử tách biệt và chép các tệp liên quan từ kho mã. Chạy trên Windows bằng Unity 6000.3.30f1 có Direct3D 11. Dùng `-Video` khi có FFmpeg hỗ trợ `libx264` để xuất hai clip không tiếng.

```powershell
.\scripts\arena\familiars\check.ps1 -Unity 'C:\Program Files\Unity\Hub\Editor\6000.3.30f1\Editor\Unity.exe' -Video
```

Bản chạy mới in đường dẫn thư mục báo cáo gồm nhật ký Unity, ảnh chung bốn linh thú, ảnh bốn trang phục và ảnh riêng của mỗi mẫu. Mỗi lần chạy có thư mục riêng. Mặc định, bộ nhớ đệm Unity nằm trong `MemeDuel-FamiliarCheck` dưới thư mục tạm của Windows. Dùng `-Workspace` để đổi chỗ lưu. Bộ kiểm tra đọc 8.800 mẫu của linh thú và 1.683 mẫu của các trang phục 3D, gồm đổi đối tượng, đổi màu, tua lại, góc nhìn, giảm chuyển động và giải phóng tài nguyên.

| Mẫu | Tam giác linh thú | Tam giác trang phục 3D |
|---|---:|---:|
| Mướp | 41.434 | 64.740 |
| Bit | 28.390 | 66.936 |
| Yuzu | 29.116 | 73.512 |
| Quạc | 34.144 | 64.842 |

Số tam giác tính toàn bộ lưới của từng mẫu, gồm cả mi mắt hoặc nét mặt đang ẩn. Các ảnh và clip dùng phòng trưng bày riêng. `MemeDuel-4-linh-thu.png` và `MemeDuel-4-linh-thu.mp4` giới thiệu bốn linh thú ở kích thước trên bàn. `Bo-suu-tap-linh-thu.png` và `Bo-suu-tap-linh-thu.mp4` giới thiệu bốn trang phục 3D. Nếu thay góc camera bàn đấu hoặc vị trí đĩa, hãy kiểm tra thêm bốn linh thú nhỏ trong trận.
