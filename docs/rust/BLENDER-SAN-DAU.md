# Chỉnh mô hình 3D của sân đấu

Chạy `node scripts/arena/check-scenery.mjs` tại gốc repo với Node.js 24 trở lên. Lệnh chỉ đọc dữ liệu. Bạn có thể kiểm tra cả 24 mô hình trước khi mở Unity, không cần cài gói npm.

## Chọn nguồn Blender

Giữ các script trong [arena/blender/stage](../../arena/blender/stage/) cùng thư mục. Cột cuối liệt kê cả thư viện gián tiếp. Sau dấu `--`, đối số đầu là thư mục nhận `.bytes`. Đối số thứ hai tùy chọn dùng để lưu bản Blender chỉnh được.

| Script | Mô hình xuất ra | Đối số thứ hai khi dựng từ mã | Hỗ trợ `--edited` | Script dùng chung |
|---|---|---|---|---|
| `build_scenery.py` | ArcadeCabinet, PixelHeart, SilkLantern, LotusLight | Đường dẫn tệp `.blend` | Không | — |
| `build_arcade_toys.py` | EmotePod, CursorKey | Đường dẫn tệp `.blend` | Không | — |
| `build_districts.py` | ArcadeBlock, CanalEaves | Đường dẫn tệp `.blend` | Không | — |
| `build_prize_arcade.py` | PrizeArcade | Đường dẫn tệp `.blend` | Có | `build_orbit_edge.py`, `build_arcade_toys.py` |
| `build_festival_toys.py` | MoonPavilion, LotusPool | Thư mục chứa Lantern-Street.blend | Có | — |
| `build_silk_eaves.py` | SilkEaves | Thư mục chứa SilkEaves.blend | Có | `build_festival_toys.py` |
| `build_reef_toys.py` | RubberDuck, TreasureChest | Thư mục chứa Coral-Bay.blend | Có | `build_arcade_toys.py` |
| `build_reef_edge.py` | ReefLine, SeaPearl, ClawCrab | Thư mục chứa Reef-Garden.blend | Có | `build_arcade_toys.py` |
| `build_water_mill.py` | WaterMill | Thư mục chứa WaterMill.blend | Có | `build_arcade_toys.py` |
| `build_orbit_toys.py` | Saucer, MiniRocket | Thư mục chứa Orbital-Station.blend | Có | `build_arcade_toys.py` |
| `build_orbit_edge.py` | OrbitStation, RadarDish, RingPlanet | Thư mục chứa Orbit-Edge.blend | Có | `build_arcade_toys.py` |
| `build_star_gate.py` | StarGate | Thư mục chứa StarGate.blend | Có | `build_orbit_edge.py`, `build_arcade_toys.py` |

Với ba dòng đầu, sửa trực tiếp `.py` để tái tạo mô hình. Các script này luôn dựng lại cảnh. Nếu truyền `--edited`, chúng sẽ hiểu đó là tên tệp để lưu.

## Thử sửa mái hiên

Dùng PowerShell tại gốc repo với Blender 5.3 trong PATH. Các lệnh sau dựng bản nháp trong thư mục mới. Khi đã có `.blend` chỉnh tay, giữ riêng bản đó để tránh ghi đè khi dựng lại từ mã.

```powershell
$work = Join-Path $PWD ('arena/out/silk-' + [guid]::NewGuid().ToString('N'))
$out = Join-Path $work 'meshes'
$script = 'arena/blender/stage/build_silk_eaves.py'
blender -b --factory-startup --python-exit-code 1 --python $script -- $out $work
if ($LASTEXITCODE) { throw 'Dựng mô hình thất bại' }
```

Mở `SilkEaves.blend` trong `$work`. Sửa hình ở Edit Mode, giữ khớp `Body`, `LanternL`, `LanternC`, `LanternR` đúng tên và tư thế nghỉ. Mỗi đèn quay quanh móc riêng. Đổi màu ở Viewport Display. Áp dụng biến đổi trên lưới con trước khi lưu. Đơn vị là mét, phía trước là −Y trong Blender và −Z trong Unity. Bộ xuất tự đổi hệ trục và chiều tam giác.

```powershell
$blend = Join-Path $work 'SilkEaves.blend'
blender -b $blend --python-exit-code 1 --python $script -- $out --edited
if ($LASTEXITCODE) { throw 'Xuất bản chỉnh sửa thất bại' }
node scripts/arena/check-scenery.mjs --staged $out
if ($LASTEXITCODE) { throw 'Cần sửa mô hình trước khi chép' }
```

`--staged` ưu tiên các tệp `.bytes` đang thử và đọc các mô hình còn lại từ repo. Mỗi script có thể xuất nhiều mô hình cùng lần. Khi đã kiểm tra hình và âm thanh, chép riêng các tệp `.bytes` cần đổi vào [Resources/Studio](../../unity/MemeDuel/Assets/Resources/Studio/). Giữ nguyên `.meta` của mô hình cũ. Chạy lại lệnh kiểm tra không kèm `--staged`.

## Kiểm tra chuyển động

Lệnh kiểm tra giải mã MDA1, đối chiếu thứ tự với [FieldScenery.cs](../../unity/MemeDuel/Assets/Scripts/Studio/FieldScenery.cs), rà GUID trong Unity, kích thước, tên khớp, chỉ số đỉnh, chiều mặt và pháp tuyến. Lệnh kiểm thêm khoảng hở của ba đèn, tầm với càng gắp, guồng nước và các vòng cổng sao theo [PropMotion.cs](../../unity/MemeDuel/Assets/Scripts/Studio/PropMotion.cs). Khi đổi biên độ trong game, cập nhật phép kiểm tương ứng.

Các phép tính hình học chỉ bao quát một số chuyển động. Sau khi dựng bản Windows mới, vào **Linh thú → Xem thử sân**. Chọn từng nửa sân, bấm mái hiên, đổi **Góc thấp** và thử **Xem gần**. Kiểm tra tua đèn có quệt cột hoặc che ô bài không. Chạy thêm `./scripts/arena/check-player.ps1 -Scenario ornaments` để thử giao diện và các cặp sân trong game.
