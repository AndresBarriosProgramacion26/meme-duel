# Mở kho, lật bài và giữ hai máy cùng nhịp

## Đọc triệu chứng trước khi tối ưu

- **Mở kho chậm lần đầu.** Phân tách thời gian đọc ví dụ, lập chỉ mục, xếp bộ và vẽ trang. Khi chỉ lần đầu chậm, đo cả khâu nạp phông chữ và tạo giao diện.
- **Lật liên tục bị khựng.** So trang nhiều ảnh đã duyệt với trang còn thiếu ảnh. Theo dõi số ảnh lớn phải mở cho một trang 18 ô.
- **Bên kia đi rồi mà vẫn phải chờ.** So mã bàn ở cùng lượt khi hoạt ảnh đã xong. Nếu khớp, đo lúc gửi lệnh, lúc Rust chốt và lúc Unity hiển thị. Nếu khác nhau, dừng và ghi bằng chứng.

**Nút thắt rõ nhất của kho mới là mở mặt bài lớn cho các ô chưa có ảnh.** Cùng 929 lá và 52 trang, việc vẽ nhãn chờ trực tiếp đã giảm lượt nạp mặt lớn từ 463 còn 92 trong hai chiều duyệt. Lượt mở kho đầu vẫn phải trả chi phí dựng giao diện riêng. Xem [kết quả đo và giới hạn](HIEU-NANG-KHO.md) trước khi đặt mục tiêu.

## Mười hai thuật ngữ theo thứ tự nên dùng

| Tài liệu | Cách đọc trong dự án | Việc nên giao |
| --- | --- | --- |
| 1. [Frame time](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/FrameTimingManager.html) | Thời gian để vẽ một khung. 60 khung mỗi giây tương ứng khoảng 16,67 ms mỗi khung. | Đo đúng khung nhận lệnh lật trang, tách các khung đứng đọc. |
| 2. [Percentile](https://www.itl.nist.gov/div898/handbook/prc/section2/prc262.htm) | P95 mô tả phần chậm ở đuôi phân bố. Với 51 lần lật, vẫn có thể còn những khung chậm hơn. | Báo p95 cùng số khung trên 33,33 ms và số mẫu thực tế. |
| 3. [Warmup](https://github.com/sharkdp/hyperfine) | Lượt đầu còn phải khởi tạo chữ, nạp tệp và tạo tài nguyên. | Giữ số mở lần đầu riêng. Đổi thứ tự hai phiên bản khi đo lại. |
| 4. [Profiler markers](https://docs.unity3d.com/6000.0/Documentation/Manual/profiler-markers.html) | Các mốc cho biết thời gian trên luồng chính dùng để tính, vẽ hay đợi. | Tìm phần chậm từ lúc chọn Kho bài đến khung nhìn thấy đủ 18 ô. |
| 5. [Block compression](https://learn.microsoft.com/en-us/windows/win32/direct3d11/texture-block-compression-in-direct3d-11) | Ảnh nhỏ BC1 lưu theo khối màu, tiết kiệm bộ nhớ. Chi tiết chữ nhỏ có thể giảm. | Dùng ảnh nhỏ cho lưới. Khi phóng to phải đọc đúng bản in. |
| 6. [Mipmaps](https://docs.unity3d.com/6000.0/Documentation/Manual/texture-mipmaps-introduction.html) | Một ảnh nhỏ có thêm các mức giảm cỡ để dùng ở nhiều kích thước màn hình. | Đối chiếu mắt, chữ meme và viền ảnh ở 1280×720 và 1600×900. |
| 7. [Texture upload](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Texture2D.LoadRawTextureData.html) | Đưa mảng điểm ảnh đã chuẩn bị lên GPU vẫn tốn thời gian. | Đếm ảnh mới mỗi khung. Thử lật nhanh rồi đổi chiều. |
| 8. [Asset unloading](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Resources.UnloadAsset.html) | Có thể nhả tệp dữ liệu nguồn khi đã đọc thành cấu trúc trong bộ nhớ. | Thử thoát, mở lại kho, xem ví dụ của lá đầu và lá cuối. |
| 9. [VSync](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/QualitySettings-vSyncCount.html) | Nhịp trình bày khung có thể phụ thuộc tần số quét. | Ghi độ phân giải, chế độ đồng bộ và loại GPU cho cả hai bản. |
| 10. [Present statistics](https://learn.microsoft.com/en-us/windows/win32/api/dxgi/nf-dxgi-idxgiswapchain-getframestatistics) | Dữ liệu trình bày từ hệ điều hành có thể thiếu hoặc gián đoạn. | Tách khung có số đo GPU và ghi rõ tỷ lệ. Dùng [PresentMon](https://github.com/GameTechDev/PresentMon) khi đo cửa sổ thật. |
| 11. [Tail latency](https://sre.google/sre-book/monitoring-distributed-systems/) | Vài lần chờ lâu có thể ảnh hưởng một ván dù độ trễ trung bình nhỏ. | Đo riêng lúc đi bình thường, lúc nối lại và lúc chốt thắng của hai máy. |
| 12. [Path remapping](https://doc.rust-lang.org/rustc/remap-source-paths.html) | Đổi tiền tố đường dẫn trong mã đã biên dịch để hạn chế lộ thư mục máy dựng. | Quét lại cả DLL và tệp giải nén. Xác nhận thư mục riêng, video, ký hiệu gỡ lỗi đều vắng mặt. |

## Ba lĩnh vực có thể học cách đo

- **Xử lý ảnh.** Gói ảnh thu nhỏ giúp xem nhanh. Để đánh giá cắt mất chữ, cần quay về ảnh đầy đủ và đúng phép căn. Kiểm ảnh thứ hai sau khi sửa ảnh thứ nhất, kể cả khi mã lá trùng tên.
- **Hệ thống phân tán.** Dùng dấu thời gian và mã trạng thái công khai để phân biệt đường truyền chậm với hai máy hiển thị khác ván. Mã bàn không chứng minh hai tay bài kín giống nhau. Giữ phần kín trên đúng máy.
- **Kiểm thử phần mềm.** [Cargo test](https://doc.rust-lang.org/cargo/commands/cargo-test.html) là lệnh chuẩn, [nextest](https://nexte.st/docs/running/) hữu ích khi tách phép thử và tìm test chậm. Chạy riêng các bài cần đồng hồ thật. Tách lượt dựng, kiểm dữ liệu và đo hiệu năng để tránh tranh tài nguyên.

## Chạy lại ở máy khác

Đọc [cách đo trong kho](HIEU-NANG-KHO.md), [cách thử LAN](LAN.md) và [các bước đóng gói](../../scripts/arena/build.ps1). [Danh sách công cụ Windows](../../scripts/arena/tools.windows.json) giữ phiên bản và SHA-256. Chọn thư mục có quyền ghi trên ổ ngoài C. Lệnh đầu chỉ cần khi muốn cài thêm bộ công cụ hỗ trợ. Lệnh sau kiểm lại những tệp đã cài.

```powershell
. .\scripts\arena\tools.ps1 -Root E:\MemeDuelTools -Install -IncludeGraphics
. .\scripts\arena\tools.ps1 -Root E:\MemeDuelTools -Verify -IncludeGraphics
```

Kiểm tra phụ thuộc bằng [cargo-deny](https://github.com/EmbarkStudios/cargo-deny) trước khi đổi thư viện. Ghi lại lý do, phiên bản và cách quay lại bản cũ. Với game, các phép thử còn thiếu giá trị nhất là hai máy Windows thật, một máy chỉ có GPU tích hợp và một lượt nhập ảnh từ điện thoại có cả ảnh đứng lẫn ảnh ngang.

## Yêu cầu có thể giao lại

**Tiếng Việt.** Dùng cùng bộ bài, tệp ảnh, độ phân giải và nhịp thao tác để đo thời gian từ lúc bấm đến khi xem được bài. Tách lần đầu và những lượt sau. Giữ đúng khuôn mặt, nguồn meme và vị trí cắt riêng. Chơi lại cùng một ván qua LAN, ngắt một lần rồi kiểm mã bàn. Chỉ giao gói đã giải nén và thử lại, kèm cách lặp phép đo.

**English.** Measure input to first usable card with the same decks, images, resolution and input cadence. Report first use separately from steady use. Preserve the original meme, source notes and personal crop. Repeat a LAN duel with one interruption and compare the public table code after reconnecting. Test the extracted package and publish the reproduction steps.
