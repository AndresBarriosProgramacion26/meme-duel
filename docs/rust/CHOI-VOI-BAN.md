# Chơi với bạn trong cùng nhà và ở hai nơi khác nhau

**Nếu có hai máy Windows cùng Wi-Fi riêng hoặc cùng mạng dây, dùng [Đấu với bạn qua LAN](LAN.md).** Không cần thuê máy chủ. Một bên tạo phòng, gửi lời mời cho bạn. Chủ giữ cả hai bộ và chốt các nước đi. Hãy chọn người mình tin làm chủ phòng.

Nếu hai người ở hai nơi khác nhau, lựa chọn tiếp theo đáng thử là **một phòng có hai ghế trên máy chủ trung lập**, dùng WebSocket, Rust biên dịch thành WebAssembly và lưu từng nước đã chấp nhận. Có [bản thử chạy trên máy phát triển](../../experiments/rooms/README.md). Phiên bản Unity hiện kết nối LAN. Chưa có dịch vụ Internet để nhập mã từ hai mạng khác nhau.

## So cùng một nhu cầu chơi

| Cách kết nối | Ai chốt nước | Chi phí dịch vụ cho nhóm nhỏ | Đã kiểm đến đâu |
|---|---|---|---|
| Máy chủ là một trong hai máy ở LAN | Lõi Rust của chủ phòng | 0 USD tiền thuê máy chủ | Hai tiến trình Unity trên Windows và một hướng nối giữa Windows và Linux trong WSL2. Chưa có thử nghiệm hai máy vật lý. |
| Máy chủ của game, mỗi phòng một Durable Object | Cùng lõi Rust chạy trên máy chủ | Có thể nằm trong hạn mức miễn phí nếu phòng ngủ được khi chờ | Đã chạy hai máy khách mô phỏng với Miniflare, WebSocket và SQLite trên một máy. Cần thử thật từ hai nhà mạng. |
| Unity Relay | Máy chủ do một trong hai người vận hành | [Giá Unity](https://unity.com/products/gaming-services/pricing) miễn phí 50 người đồng thời tính theo trung bình tháng, có hạn mức truyền riêng | Cần tích hợp Relay và cơ chế kết nối tương ứng. Chủ phòng vẫn nắm dữ liệu cả hai bộ. |
| Mạng riêng ảo | Máy tham gia do hai người chọn | Tùy gói và điều kiện sử dụng | Bản LAN giới hạn dải địa chỉ. Chỉ kết nối được khi địa chỉ và đường đi thực sự tương thích. |

[Unity Relay](https://docs.unity.com/ugs/en-us/manual/relay/manual/relay-servers) thích hợp nếu vẫn muốn máy của bạn bè giữ ván. Miễn phí băng thông 3 GiB trên mỗi CCU, trần cộng chung 150 GiB/tháng. Vượt hạn mức tại châu Á và Úc là 0,16 USD/GiB theo [bảng giá](https://unity.com/products/gaming-services/pricing). Đối với mạng riêng ảo, kiểm cả [giá](https://tailscale.com/pricing) và [đường kết nối trực tiếp hoặc chuyển tiếp](https://tailscale.com/docs/reference/connection-types). Chưa thử một VPN cụ thể với bản chơi này.

## Tính tiền cho 20 ván mỗi ngày

Mở **Choi-ngay.html → Đấu LAN trên hai máy → ước tính chi phí cho nhóm bạn**. Có thể mở riêng **Phong-ban.html** cạnh bản chơi. Trang này chạy ngoại tuyến, không đăng nhập hay tạo hạ tầng. Giá tham chiếu và hạn mức có thể thay đổi. Các liên kết sau là nơi kiểm lại trước khi sử dụng.

- [Workers](https://developers.cloudflare.com/workers/platform/pricing/) nhận yêu cầu tạo, tham gia và nâng cấp WebSocket. Free cho 100.000 yêu cầu/ngày và 10 ms CPU mỗi lượt gọi theo bảng giá. Trên Free, chạm trần có thể làm các yêu cầu kế tiếp thất bại.
- [Durable Objects](https://developers.cloudflare.com/durable-objects/platform/pricing/) tính riêng yêu cầu, thời gian chạy, dòng đọc, dòng ghi và dung lượng SQLite. Trên Free, ngân sách mỗi ngày tương ứng 100.000 yêu cầu, 13.000 GB-giây, 5 triệu dòng đọc và 100.000 dòng ghi. Giới hạn lưu trữ cộng chung 5 GB. Chỉ loại lưu trữ SQLite có trên Free. Đặt lại hạn mức hằng ngày vào 00:00 UTC, tức 07:00 Việt Nam.
- Với 100 nước và một lần kết nối lại, hai yêu cầu ban đầu cùng ba lần mở WebSocket tương đương năm yêu cầu Worker cho một ván. Mỗi 20 tin đến được quy đổi một yêu cầu Durable Object. Cộng một lần báo hết hạn thành 11 yêu cầu. Tin gửi từ phòng về người chơi không tính vào số này.
- [Bộ đo truy vấn](../../experiments/rooms/cost/probe.mjs) ghi 209 dòng đọc và 104 dòng ghi SQL trong một ván 100 nước. Mô hình dự phòng cộng thêm đọc khi phòng phải nạp lại, chi phí đặt báo thức và xóa dữ liệu hết hạn, thành 425 dòng đọc và 106 dòng ghi. Đây là số dùng để lên kế hoạch.

| Giả định cho 20 ván mỗi ngày, 30 ngày | GB-giây/ngày | Khả năng dùng Free khi còn đủ hạn mức khác | Ước tính nếu chủ động chọn Paid |
|---|---:|---|---:|
| Ngủ khi chờ, 20 ms cho mỗi sự kiện | 5,58 | Trong hạn mức | 5 USD |
| Chạy liên tục 20 phút mỗi ván | 3.072,05 | Trong hạn mức | 5 USD |
| Kẹt ở trạng thái hoạt động hai giờ mỗi ván | 18.432,05 | Vượt ngân sách thời gian | 17,50 USD |

Với cấu hình mặc định, 20 ván dùng 100 yêu cầu Worker, 220 yêu cầu Durable Object, 8.500 dòng đọc và 2.120 dòng ghi một ngày. Ở chế độ ngủ, 100.000 chia 106 cho trần lý thuyết **943 ván/ngày** theo số dòng ghi. Đây là giới hạn của một phép tính, chưa chứng minh hệ thống chịu được từng ấy người chơi. Thêm phòng bỏ dở, từ chối, tự động thử lại, nhật ký, tài khoản dùng chung hạn mức hay phải nạp lại nhiều lần đều làm con số thay đổi. Giá Paid mô phỏng cả phí nền, chưa tính thuế. Chưa có hóa đơn hay tài khoản triển khai nào được tạo.

## Thử nghiệm tiếp theo trước khi mời bạn ở xa

1. Dùng hai mạng thật, mỗi mạng một máy Windows. Giữ màn hình của mỗi bên để so riêng khi cần, che mã phòng và thông tin mạng khi chia sẻ. Thử trước ở LAN để biết độ trễ của máy và thời gian vẽ.
2. Với bản máy chủ thử nghiệm, giữ riêng lớp nhận kết nối và lớp chốt nước. Máy khách chỉ gửi phiên bản bàn đang thấy cùng lựa chọn hợp lệ. Máy chủ kiểm ghế và phiên bản, ghi nước cùng biên nhận, sau đó gửi hai góc nhìn riêng. Gửi lại cùng lệnh chỉ lấy biên nhận cũ. Không gửi tay đối thủ, hạt giống hay lịch sử đầy đủ qua đường người chơi.
3. Ghép địa điểm hai người khi tạo phòng. [Gợi ý khu vực](https://developers.cloudflare.com/durable-objects/reference/data-location/) `apac-se` ưu tiên Đông Nam Á. Cần đo đường đi từ cả hai phía vì nhà cung cấp không bảo đảm địa điểm cụ thể. Đo từ lúc mỗi người bấm tới lúc cả hai xác nhận bàn mới. Ghi p50, p95, p99, số nước thiếu, số lần xác nhận lặp và thời gian nối lại, tách thời gian trình diễn.
4. Đo riêng phòng đang chơi, chờ, rớt mạng rồi trở lại, bỏ dở và tải đồng thời. [WebSocket Hibernation](https://developers.cloudflare.com/durable-objects/best-practices/websockets/) cho phép phòng ngủ khi chờ. Kiểm lại số dòng bằng [SQLite](https://developers.cloudflare.com/durable-objects/api/sqlite-storage-api/) và hành vi [báo thức](https://developers.cloudflare.com/durable-objects/api/alarms/).
5. Trước thử công khai, đưa bản thử theo kịp LAN về tái đấu, xin thua và xác nhận kết quả. Kiểm luồng ghép phiên bản, đóng ghế, giới hạn tải, lưu tối thiểu và việc khôi phục sau khi máy chủ khởi động lại. Cần quyết định riêng về tài khoản, khu vực và ngân sách trước lúc triển khai.

Xem [lý do chọn giao thức](REFRAME-MANG.md) và [lệnh đo cùng các hạn chế](../../experiments/rooms/README.md).
