# Meme Duel · Tám linh thú, bốn bệ sân và bốn trang phục 3D

**Bệ trong trận luôn theo sân của từng người.** Có 32 cách phối tám linh thú với bốn sân. Lựa chọn này chỉ thay đổi hình ảnh, chuyển động và âm thanh. Mọi cách phối đều giữ nguyên bộ bài, hiệu ứng lá và kết quả do lõi Rust tính.

## Chọn linh thú trong game

Mở **Linh thú**. Mục **Ban đầu** trưng bày bốn linh thú gốc trên bệ của sân bạn đang dùng. Mục **Bộ sân** luôn trưng bày từng linh thú trên bệ đi kèm bộ đó. Bấm vào mẫu hoặc tên để thử, bấm vào bệ để xem phản ứng riêng.

| Mã linh thú | Mẫu trong Bộ sân | Mã sân | Sân đi kèm | Bệ đi kèm |
| --- | --- | --- | --- | --- |
| 4 | [Turbo](../../unity/MemeDuel/Assets/Scripts/Familiars/DuelFamiliar.Turbo.cs) · Shiba mê phá kỷ lục | 0 | Toàn cầu | [Bệ máy thùng](../../arena/blender/stage/build_arcade_dock.py) |
| 5 | [Lân](../../unity/MemeDuel/Assets/Scripts/Familiars/DuelFamiliar.Lion.cs) · lân con đêm hội | 1 | Phố đèn lồng | [Trống hội](../../arena/blender/stage/build_silk_dock.py) |
| 6 | [Mực](../../unity/MemeDuel/Assets/Scripts/Familiars/DuelFamiliar.Octopus.cs) · bạch tuộc đeo kính lặn | 2 | Vịnh san hô | [Bệ vỏ sò](../../arena/blender/stage/build_coral_dock.py) |
| 7 | [Luna](../../unity/MemeDuel/Assets/Scripts/Familiars/DuelFamiliar.Luna.cs) · thỏ phi hành gia | 3 | Trạm quỹ đạo | [Bệ quỹ đạo](../../arena/blender/stage/build_orbit_dock.py) |

* **Dùng trọn bộ** lưu cả linh thú lẫn sân đi kèm. Chọn Luna theo cách này sẽ đặt cô thỏ lên bệ quỹ đạo.
* **CHỌN MỰC** hoặc **CHỌN** kèm tên khác chỉ lưu linh thú. Nếu đang dùng Trạm quỹ đạo, vào trận bạn sẽ thấy Mực trên bệ quỹ đạo. Trong mục Bộ sân, Mực vẫn đứng trên bệ vỏ sò.
* **NỬA SÂN BẠN** lưu ngay sân vừa chọn và giữ linh thú hiện tại. Để thử trước khi lưu, vào **Xem thử sân**. **Quay lại** bỏ thay đổi ở màn thử. **Dùng sân này** chỉ lưu nửa sân của bạn.
* **Xem gần** cho phép kéo ngang để xoay và kéo dọc để đổi góc nhìn. **Góc trên sân** chuyển tới góc nhìn trong trận. **Góc mặc định** trả về chính diện. Với bốn bạn theo bộ, bấm **Theo bộ** hoặc **Sân của bạn** để so bệ mà vẫn giữ góc đang xem. **Thử bệ** cho nghe tiếng và xem chuyển động. Dùng hai mũi tên để chọn phản ứng rồi bấm tên phản ứng để phát. Tùy chọn giảm chuyển động tắt nút **Xoay 360°**.

Xem mã xử lý ở [phòng linh thú](../../unity/MemeDuel/Assets/Scripts/Client/CompanionRoom.cs), [bệ trưng bày](../../unity/MemeDuel/Assets/Scripts/Studio/WardrobeStage.cs) và [màn thử sân](../../unity/MemeDuel/Assets/Scripts/Client/FieldPreview.cs).

## Bốn linh thú ban đầu

Dàn nhân vật trong cốt truyện và bốn mẫu trưng bày lớn `Headliner` giữ các mã 0–3. Trong **Ban đầu**, chọn **Xem trang phục 3D** để xem từng mẫu lớn, rồi **Bốn linh thú** để trở về danh sách. Trang phục lớn chỉ dùng trong phòng trưng bày.

Cảnh triệu hồi dùng hình ảnh 2D của chính lá bài. Với các lá được [SpotlightArt](../../unity/MemeDuel/Assets/Scripts/Illustrations/SpotlightArt.cs) hỗ trợ, nhân vật cử động nhẹ nhờ mặt nạ bám theo tranh gốc. Người chơi dùng ảnh tùy chỉnh sẽ thấy nguyên mặt bài đã chọn. Mướp Atlas là tên trang phục của Mướp. Nhân vật Atlas gánh địa cầu trong lá TG-11 lấy từ tranh của lá đó.

| ID | Linh thú | Dáng ở bàn | Trang phục 3D | Chuyển động đặc trưng |
|---|---|---|---|---|
| 0 | Mướp | Mèo tam thể đeo tai nghe bạc hà, áo vàng, giơ đệm chân | Mướp Atlas | Xòe sáu cánh, xoay quạt và vẫy tay giáp |
| 1 | Bit | Sứa mây có vương miện, mắt LED và găng tay nổi | Bit Nova | Hai vòng đèn quay ngược nhau, tua đung đưa theo nhịp |
| 2 | Yuzu | Capybara đeo kính, đội quýt, ôm cốc nước | Yuzu Zen | Mở hai quạt hình múi quýt, nhấc kính và nháy mắt |
| 3 | Quạc | Vịt vàng đeo băng đỏ, áo khoác thể thao xanh | Quạc Nitro | Bung cánh đua và xoay hai động cơ |

## Gắn linh thú và bệ vào bàn

[Đối tượng linh thú](../../unity/MemeDuel/Assets/Scripts/Familiars/DuelFamiliar.cs) nhận một lưới cho từng khớp khi gọi `Setup`. [Bước đóng gói](../../unity/MemeDuel/Assets/Editor/BakeFamiliars.cs) dựng sẵn tám bộ lưới, lưu tạm trong `Resources/GeneratedFamiliars` và gỡ đúng tài nguyên đã tạo sau khi đóng gói xong. Hai bên có thể dùng chung lưới với tư thế và bệ độc lập. Khi chạy trong trình biên tập hoặc khi thiếu bộ lưới, Unity dựng từ mã C# và lưu vào bộ nhớ dùng chung của sân. Mã 0–7 giữ nguyên khi lưu hồ sơ và gửi qua LAN. [Bệ](../../unity/MemeDuel/Assets/Scripts/Studio/Podiums.cs) lấy mã sân 0–3 của chính nửa bàn đó. Mỗi bên có trạng thái đèn và chuyển động riêng ngay cả khi trùng sân.

Đặt một đối tượng con rỗng `holder` ở tâm mặt bệ, trục Y hướng lên, mặt nhìn về −Z. Trong [DuelStage](../../unity/MemeDuel/Assets/Scripts/Studio/DuelStage.cs), điểm đặt linh thú cao 0,285 m so với gốc bệ. Gắn linh thú vào đối tượng này để giữ chuyển động của nó độc lập với vòng đèn.

```csharp
var pet = holder.AddComponent<MemeDuel.DuelFamiliar>();
pet.Setup(2);
pet.SetLookElevation(60f);
pet.SetReducedMotion(false);
pet.React("tap");
```

`SetLookElevation` nhận góc tính từ đường chân trời. Trong danh sách, góc nhìn là 14,3°. Trên bàn, góc nhìn là 60°. Khi xem gần, có thể chỉnh từ 7° đến 64°. `SetReducedMotion(true)` dừng nhún, trôi và chớp màu. Biểu cảm vẫn báo hiệu kết quả lượt.

| Tín hiệu | Phản ứng |
|---|---|
| `idle` | Trở về tư thế chờ |
| `summon`, `extra` | Linh thú reo mừng ngay trên đế khi người chơi gọi lá, bật cao hơn ở lượt đặc biệt |
| `attack`, `damage` | Nghiêng tới hoặc giật lùi, đổi nét mặt |
| `heal`, `tap` | Vui mừng hoặc tương tác theo mẫu |
| `trap` | Giật mình và quay đầu |
| `win`, `lose` | Giữ thế mừng hoặc buồn cho tới tín hiệu tiếp theo |

[Đòn trực tiếp](../../unity/MemeDuel/Assets/Scripts/Studio/DefendedSeat.cs) nhắm vào thân linh thú. [Defend](../../unity/MemeDuel/Assets/Scripts/Familiars/DuelFamiliar.Defense.cs) nhận thời gian tính từ lúc va chạm, cường độ, hướng đẩy và cờ kết thúc ván. Gọi `EndDefense()` khi kết thúc động tác.

## Điều khiển trang phục trong phòng linh thú

[Mẫu trưng bày 3D](../../unity/MemeDuel/Assets/Scripts/Headliner/Headliner.cs) nhận mã 0–3 của nhóm Ban đầu. Gọi `Setup(tint, id)` một lần khi bắt đầu, sau đó gọi `Animate(progress)` ở mỗi khung. `Setup(tint)` và ID ngoài dải 0–3 chọn Mướp Atlas. Đổi màu trên cùng một mẫu tái sử dụng đối tượng đã nạp.

```csharp
var outfit = display.AddComponent<MemeDuel.Headliner>();
outfit.Setup(new Color(.33f, 1f, .74f), 2);
outfit.Animate(.55f);
```

Hoạt ảnh đọc trực tiếp tiến độ chuẩn hóa từ 0 đến 1, có thể tua ngược hoặc giữ nguyên khi tạm dừng. Để xem rõ bộ trang phục, đặt tiến độ ở 0,55 và chừa khoảng 6 m chiều ngang và 4 m chiều cao ở tỉ lệ gốc. Clip dùng đoạn từ 0,49 đến 0,71 để giữ mẫu trên bục, cho camera đi vòng qua hai bên từ góc −30° đến +30° hoặc ngược lại.

## Dựng bệ và trang phục bằng Blender

Các ví dụ PowerShell dưới đây chạy từ thư mục gốc kho mã trên Windows. Đổi đường dẫn tới Blender 5.3.1 và Unity 6000.3.30f1 nếu máy dùng thư mục khác. Các lệnh dựng bệ và trang phục ghi vào thư mục thử bên cạnh kho mã.

```powershell
$blender = (Resolve-Path '..\tooling\blender-5.3.1-windows-x64\blender.exe').Path
$out = [IO.Directory]::CreateDirectory((Join-Path $PWD '..\tooling\MemeDuel-Models')).FullName
foreach ($style in 'arcade','silk','coral','orbit') {
    $script = "arena\blender\stage\build_$($style)_dock.py"
    & $blender -b --factory-startup --python-exit-code 2 --python $script -- "$out\Studio" "$out\Blender"
    if ($LASTEXITCODE -ne 0) { throw "Blender failed for $style" }
}
```

Mỗi bệ có thân cố định **Body**, vòng xoay **Meter** và chi tiết nhấc lên **Pulse**. Giữ ba gốc xoay tại vị trí nghỉ, chừa 4 cm cho chuyển động nâng và giữ khoảng trống ở tâm cho chân linh thú. Để xuất lại bệ đã sửa, dùng tệp Blender thay cho cảnh khởi động. Ví dụ với vỏ sò.

```powershell
& $blender -b "$out\Blender\CoralDock.blend" --python-exit-code 2 --python 'arena\blender\stage\build_coral_dock.py' -- "$out\Studio" --edited
```

Đưa đúng tệp `.bytes` từ thư mục Studio vừa dựng vào [Resources/Studio](../../unity/MemeDuel/Assets/Resources/Studio), giữ tệp `.meta` cùng tên. Bốn mẫu trang phục [Resources/Headliner](../../unity/MemeDuel/Assets/Resources/Headliner) dùng FBX. Để dựng lại, dùng tiếp hai biến ở trên.

```powershell
foreach ($model in 'MuopAtlas','BitNova','YuzuZen','QuacNitro') {
    $script = if ($model -eq 'MuopAtlas') { 'build_headliner.py' } else { 'build_variants.py' }
    & $blender -b --factory-startup --python-exit-code 2 --python "arena\blender\hero\$script" -- "$out\$model.fbx" "$out\$model.blend"
    if ($LASTEXITCODE -ne 0) { throw "Blender failed for $model" }
}
```

Tên tệp FBX quyết định biến thể. Khi đưa bản mới vào Unity, thay đúng tệp `.fbx` và giữ `.fbx.meta` bên cạnh. Bộ nhập dùng `bakeAxisConversion = 1`, lấy pháp tuyến từ Blender và tắt nhập vật liệu. Tên khớp dùng trong C# phải trùng với tên đối tượng đã xuất. Màu sơn nằm ở thuộc tính đỉnh `Paint`. UV đầu tiên lưu độ dày nét viền và kiểu bề mặt. Shader [Atlas](../../unity/MemeDuel/Assets/Resources/Headliner/Atlas.shader) điều khiển lớp men, đèn, hiệu ứng quét và mảng lông tam thể. Dáng cuối cùng do mã Unity điều khiển.

## Xuất linh thú, bệ và phòng xem 3D

Các mẫu nhỏ trong trận do [mã Unity](../../unity/MemeDuel/Assets/Scripts/Familiars/DuelFamiliar.Rig.cs) dựng. Để xem chúng trong Blender, đóng phiên Unity đang mở cùng dự án rồi chạy [ExportCompanionAssets](../../unity/MemeDuel/Assets/Scripts/Studio/ScenerySamples.cs) để lấy [các tư thế](../../unity/MemeDuel/Assets/Scripts/Familiars/DuelFamiliar.Export.cs) và âm thanh. Dùng [export-glb.mjs](../../scripts/arena/familiars/export-glb.mjs) để chuyển nhân vật thành GLB, [pedestals.mjs](../../scripts/arena/familiars/pedestals.mjs) để chuyển bệ và [gallery.mjs](../../scripts/arena/familiars/gallery.mjs) để ghép phòng xem. Cần có Node.js trên đường dẫn thực thi.

```powershell
$unity = (Resolve-Path '..\tooling\Unity-6000.3.30f1\Editor\Unity.exe').Path
$project = (Resolve-Path '.\unity\MemeDuel').Path
$flags = @('-batchmode','-quit','-projectPath',('"{0}"' -f $project),
           '-executeMethod','MemeDuel.DuelStage.ExportCompanionAssets')
$run = Start-Process -FilePath $unity -ArgumentList $flags -WindowStyle Hidden -Wait -PassThru
if ($run.ExitCode -ne 0) { throw "Unity exit $($run.ExitCode)" }
foreach ($step in 'export-glb','pedestals','check-docks','gallery') {
    $options = if ($step -eq 'check-docks') { @('--glb', 'arena/out/guide/companions') } else { @() }
    node ".\scripts\arena\familiars\$step.mjs" @options
    if ($LASTEXITCODE -ne 0) { throw "Export failed for $step" }
}
```

Unity ghi `rigs.bin` theo định dạng MDF2, `rigs.gaze` cho góc nhìn cao và `cues.bin` cho 20 tiếng hiệu ứng vào `arena/out/guide/companions`. Node.js tạo tám tệp GLB linh thú và bốn tệp GLB bệ bên cạnh. Lân dùng tên `Lion.glb`, Mực dùng `Octopus.glb`. Mỗi mẫu có ba hoạt ảnh **Tap**, **Defend** và **Knockout**, mỗi hoạt ảnh gồm 98 mẫu ở 60 Hz. Hai hoạt ảnh đỡ đòn chạm ở chỉ số khung 30, tức 0,5 giây. Bệ được lưu riêng. Khi muốn thay đổi mẫu trong game, sửa mã dựng linh thú rồi xuất lại GLB.

Mở `arena/out/guide/Linh-thu-3D.html` trong Chrome hoặc Edge có WebGL 2. Tệp chứa sẵn mô hình, tiếng và phông chữ. Có thể mở thẳng `Linh-thu-3D.html#Octopus/OrbitDock` để thử Mực trên bệ của Luna. Kéo chuột hoặc chạm để xoay, cuộn hay chụm hai ngón để thu phóng. Phím cách phát và dừng. Phím mũi tên trái hoặc phải tua từng khung. Chọn bệ sẽ giữ bệ ấy cho tới khi chọn lại một bộ. Thao tác trên trang chỉ dùng để xem thử. Ván đấu, dữ liệu lưu và ánh sáng trong trận thuộc về game Unity.

[Kiểm tra bệ](../../scripts/arena/familiars/check-docks.mjs) chạy được trước khi xuất GLB bằng `node scripts/arena/familiars/check-docks.mjs`. Thêm `--glb` kèm tên thư mục để đối chiếu từng đỉnh, tam giác, màu và khớp của cả bốn bệ với dữ liệu Unity.

Sau khi xuất trang 3D, chạy `node scripts/arena/familiars/check-gallery.mjs` để thử bản HTML vừa dựng. Có thể thêm đường dẫn tệp HTML đã chép sang thư mục khác. [Phép thử phòng xem](../../scripts/arena/familiars/check-gallery.mjs) dùng Playwright và Chromium có WebGL 2. Khi cần, đặt `MEME_CHROMIUM` thành đường dẫn tệp chạy trình duyệt. Phép thử chặn kết nối web, quét các tư thế ở 13 góc nghiêng, kiểm tra khoảng cách tới chữ và nút ở 16 kích thước cửa sổ và phân biệt bấm vào linh thú, bệ hoặc khoảng trống. Phần đo khoảng cách dùng mức thu phóng mặc định. Nếu đổi dáng nhân vật, kiểm tra lại [khung nhìn](../../arena/print/companions/ink.js) ở cả chính diện và góc sân.

## Xem và sửa chuyển động trong Blender

Dùng [blender-companions.py](../../scripts/arena/familiars/blender-companions.py) với thư mục đầu ra mới. Mỗi tệp chứa một con và các bộ phận chỉnh sửa riêng. Thêm `--verify-only` ở cuối để mở lại và kiểm tra mà vẫn giữ bản hiện có.

```powershell
$bo = Join-Path $out 'Blender'
$blendDir = Join-Path $bo 'Linh-thu'
& $blender -b --factory-startup --disable-autoexec --offline-mode -t 1 --python-exit-code 1 --python 'scripts/arena/familiars/blender-companions.py' -- --out $blendDir
```

Để mở cả linh thú lẫn bệ trong một cảnh, dựng bốn tệp `*Dock.blend` như hướng dẫn ở trên rồi chạy [blender-packs.py](../../scripts/arena/familiars/blender-packs.py). Thư mục `$bo` phải chứa cả bốn bệ và thư mục con `Linh-thu`. Mỗi cảnh giữ riêng nhân vật, phần cố định, vòng xoay và chi tiết nhún của bệ. Kiểm tra sau khi lưu sẽ mở lại từng cảnh, đối chiếu tư thế và đo khoảng cách tới mặt bệ.

```powershell
$packs = Join-Path $bo 'Bo-san'
& $blender -b --factory-startup --disable-autoexec --offline-mode -t 2 --python-exit-code 1 --python 'scripts/arena/familiars/blender-packs.py' -- --input $bo --out $packs
```

Mở tệp và nhấn **Space**. Ba đoạn trong NLA giữ tốc độ 60 khung mỗi giây. Đoạn chào nằm ở 1–98, đỡ đòn ở 99–196 và bị hạ ở 197–294. Hai điểm chạm ở khung 129 và 227. Các tệp này dùng để xem và chỉnh sửa. Nếu muốn thay đổi nhân vật đang chạy trong game, sửa bộ phận hoặc tư thế trong mã gốc rồi dựng lại.

## Kiểm tra tám linh thú trong dự án Unity riêng

Từ thư mục gốc kho mã, chạy [check.ps1](../../scripts/arena/familiars/check.ps1) trong PowerShell 5.1 trở lên trên Windows có Direct3D 11. Chọn thư mục thử trống lần đầu. Các lần sau có thể dùng lại thư mục đó để tận dụng bộ nhớ đệm Unity.

```powershell
$unity = (Resolve-Path '..\tooling\Unity-6000.3.30f1\Editor\Unity.exe').Path
$workspace = Join-Path $PWD '..\tooling\MemeDuel-FamiliarCheck'
.\scripts\arena\familiars\check.ps1 -Unity $unity -Workspace $workspace
```

Thêm `-FloorSweep` để [đo khoảng hở dưới linh thú](../../scripts/arena/familiars/probes/DuelFamiliar.GroundAudit.cs) ở bảy góc nhìn. Phép thử duyệt các đỉnh sau khi biến đổi, kể cả khi đỡ đòn. Nếu thấy linh thú lún, mở `Floor/worst.csv` để xác định bộ phận và thời điểm, rồi đối chiếu `Floor/frames.csv`. Trong bản 11 có 405.104 tư thế được đo. Đây là các mẫu rời rạc.

Thêm `-Video` vào cuối lệnh nếu muốn xuất hai clip MP4 không tiếng. Cần FFmpeg có `libx264`. Chỉ định `-FFmpeg` cùng đường dẫn tới `ffmpeg.exe` nếu chưa thêm vào PATH. Khi bỏ `-Workspace`, bộ nhớ đệm mặc định nằm ở `MemeDuel-FamiliarCheck` trong thư mục tạm Windows.

Mỗi lần chạy có thư mục riêng trong `Reports`. Khi hoàn tất, lệnh in đường dẫn báo cáo. Đối chiếu các mục sau.

| Tệp | Cần kiểm tra |
| --- | --- |
| `unity.log` | Tìm đủ tám dòng `Verified familiar` cho mã 0–7. Mỗi dòng ghi số bộ dựng hình và số tam giác của toàn bộ lưới, gồm cả nét mặt đang ẩn. |
| `MemeDuel-8-linh-thu.png` | Tám linh thú xếp thành hai hàng, mỗi hàng bốn con. |
| `Bo-suu-tap-linh-thu.png` | Bốn trang phục lớn, kèm ảnh riêng `MuopAtlas.png`, `BitNova.png`, `YuzuZen.png` và `QuacNitro.png`. |
| `MemeDuel-8-linh-thu.mp4` và `Bo-suu-tap-linh-thu.mp4` | Có khi chạy với `-Video`. |

[Bộ kiểm tra linh thú](../../scripts/arena/familiars/FamiliarCheck.cs) lấy 17.600 mẫu phản ứng và 5.120 mẫu trúng đòn trực tiếp qua 16 lần gắn mẫu, 5 góc nhìn và 2 chế độ chuyển động. [Bộ kiểm tra trang phục](../../scripts/arena/familiars/HeroCheck.cs) lấy 1.683 mẫu tư thế và kiểm tra đổi màu, tua lại, tái sử dụng và giải phóng tài nguyên.

Để chạy trên bản Windows, dùng `scripts/arena/check-player.ps1 -Scenario companions -Player 'đường-dẫn-tới-MemeDuel.exe'`. Có thể thêm `-CompanionLanguage ja` hoặc một mã ngôn ngữ giao diện khác để thử với hồ sơ tách riêng. Phép thử dùng các nút trong phòng xem để đổi đủ 32 tổ hợp, kiểm tra chọn và lưu bộ, phối riêng, chạm vào bệ và linh thú, rồi nạp lại bản ghi. Các kịch bản `impact`, `fieldstress` và `lan` lần lượt kiểm tra đòn trực tiếp, chi phí đổi chủ đề và đồng bộ giữa hai máy khách.

Ảnh và clip trên dùng cảnh thử riêng. Sau khi thay bệ hoặc góc máy, cần kiểm tra thêm trong trận ở cả hai phía, nhất là khoảng trống dưới bảng LP, điểm trúng đòn và trường hợp cùng một linh thú đứng trên hai sân khác nhau.
