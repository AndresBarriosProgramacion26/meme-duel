# Meme Duel · Tổ chức phòng đấu cho nhóm bạn

## Đang muốn sửa điều gì?

| Mục tiêu | Thuật ngữ | Dấu hiệu phân biệt khi chơi |
|---|---|---|
| Đồng bộ nước đi giữa hai máy | Server-authoritative multiplayer | Sau khi nối lại Wi-Fi, một máy thấy lá đã xuống sân, máy của người đánh vẫn cho phép đánh lại lá ấy. |
| Phản hồi nhanh khi đánh bài | Tail latency | Bàn cuối cùng vẫn khớp, nhưng thỉnh thoảng người chơi chờ lâu đến mức bấm lần hai. |
| Giảm chi phí vận hành nhiều phòng | Unit economics | Số ván hoàn tất không đổi trong khi tài nguyên dùng cho phòng chờ và phòng bỏ dở tăng. |

**Ưu tiên Server-authoritative multiplayer để xác định ai có quyền chốt nước.** Giả sử khách úp một lá rồi mất Wi-Fi trước khi thấy bàn mới. Máy chủ có thể đã nhận nước đó. Hai máy cần biết lá ấy còn trên tay hay đã ở trên sân và ai được thấy mặt lá. Khi đã định nghĩa rõ một lần đồng bộ thành công, ta mới đo được thời gian và chi phí của nó.

## Hai cách đặt máy chủ

- **Bản LAN hiện có.** Một người trong nhóm mở phòng trên máy mình. Rust giữ ván trong RAM. Hai người đấu trực tiếp qua mạng nội bộ riêng. Chủ phòng cần được cả hai tin tưởng vì máy đó có đủ dữ liệu của hai bộ bài. Thoát hẳn game trên máy chủ sẽ mất ván. Xem `docs/rust/LAN.md` và `arena/lan/src/network.rs`.
- **Bản thử cục bộ cho hướng chơi khác mạng.** Trong `experiments/rooms/worker.mjs`, mỗi mã phòng dẫn tới một `DuelRoom` với hai ghế, WebSocket và SQLite. `local.mjs` chỉ mở trên `127.0.0.1` bằng Miniflare. Bản thử v1 và LAN v2 cùng gọi lõi Rust trong `arena/room/src/lib.rs`, nhưng dùng hai giao thức riêng. Bản thử chưa có đầu hàng, tái đấu hay xác nhận kết quả như LAN.

**Đề xuất cho nhóm nhỏ.** Giữ cách mời trực tiếp khi cùng mạng. Nếu cần chơi từ hai nhà, thử dịch vụ phòng riêng trên cùng lõi luật. Trước khi mở cho người chơi, kiểm tra từ lúc gửi lời mời đến khi tái đấu như ở LAN. Giữ cổng LAN trong mạng riêng.

## Mười hai thuật ngữ theo mức độ ảnh hưởng đến thiết kế

### Ai quyết định và ai được thấy gì?

1. **[Server-authoritative multiplayer](https://heroiclabs.com/docs/nakama/concepts/multiplayer/authoritative/)** · Nakama giao cho máy chủ quyền kiểm tra nước đi và quyết định trạng thái tiếp theo. Trong Meme Duel, người được đáp trả (`actor`) có thể khác người đang giữ lượt (`active`).

   **Giao việc** — Viết thử nghiệm cho A đánh lá mở chuỗi, B được đáp trả. Trong lúc chờ B chọn, chỉ chấp nhận lệnh `play` của B.

2. **[Listen server](https://dev.epicgames.com/documentation/en-us/unreal-engine/networking-overview-for-unreal-engine)** · Trong Unreal Engine, một người có thể vừa chơi vừa chạy máy chủ ngay trên máy của mình. Đây là cách hai người cùng Wi-Fi có thể đấu mà không cần thuê máy trung gian.

   **Giao việc** — Đổi vai chủ và khách trên hai máy Windows, kiểm tra lời mời hết hiệu lực sau khi kết nối thành công và máy khách nhận thông báo khi chủ thoát hẳn.

3. **[Per-client state visibility](https://docs.colyseus.io/state/view)** · Colyseus dùng `StateView` để giới hạn phần trạng thái mỗi máy được nhận. Hai bàn cần khớp điểm sống và lượt đấu, còn tay bài, lá úp và gợi ý phải theo quyền của từng ghế.

   **Giao việc** — Kiểm tra lại hai góc nhìn sau khi nối mạng theo mẫu `arena/room/tests/room.rs`. Đối thủ chỉ thấy số lá trên tay. Dữ liệu hiệu ứng cũng phải giấu mã lá úp chưa lộ.

4. **[Actor model](https://developers.cloudflare.com/durable-objects/concepts/what-are-durable-objects/)** · Mỗi đối tượng trong Cloudflare Durable Objects có thể quản lý trạng thái riêng và nhận yêu cầu qua tin nhắn. Chọn mỗi phòng làm một actor để các cặp bạn có thể đấu độc lập. Trường `state.actor` trong lõi luật lại chỉ ghế được quyền hành động.

   **Giao việc** — Cho nhiều phòng chơi xen kẽ, làm gián đoạn một phòng rồi kiểm các phòng còn lại vẫn đi được và không nhận nhầm trạng thái.

### Làm sao nối lại đúng nước?

5. **[Optimistic concurrency](https://learn.microsoft.com/en-us/ef/core/saving/concurrency)** · Entity Framework Core kiểm tra phiên bản lúc ghi để phát hiện dữ liệu đã đổi từ lúc đọc. Ở LAN, `round` xác định ván và `rev` đếm số nước `play` hợp lệ đã thực hiện trong ván đó.

   **Giao việc** — Tái đấu để `rev` về 0 rồi gửi thử một lệnh từ đầu ván trước. Kiểm tra máy chủ từ chối vì sai `round`, dù chỉ số nước đi vẫn hợp lệ.

6. **[Idempotency](https://aws.amazon.com/builders-library/making-retries-safe-with-idempotent-APIs/)** · Khi nhận lại cùng yêu cầu tạo máy với cùng mã định danh, Amazon EC2 chỉ tạo máy một lần. LAN từ chối nước đã cũ, còn bản thử có thể trả `duplicate` khi một ghế gửi lại đúng lệnh `play` gần nhất đã được chấp nhận.

   **Giao việc** — Gửi hai lần cùng lệnh úp bài rồi kiểm số lá trên tay chỉ giảm một, `rev` chỉ tăng một và hiệu ứng chỉ chạy một lần.

7. **[Connection state recovery](https://socket.io/docs/v4/connection-state-recovery/)** · Socket.IO dùng thuật ngữ này cho việc khôi phục trạng thái của máy khách sau một lần đứt kết nối ngắn. LAN dùng vé riêng trong RAM và gửi lại góc nhìn hiện tại, kể cả khi máy chủ đã nhận nước đi mà khách chưa thấy phản hồi.

   **Giao việc** — Thử ngắt Wi-Fi ở hai thời điểm, ngay trước và ngay sau lúc chủ nhận nước. Kết nối lại trong 45 giây kể từ lúc phát hiện lỗi. Bỏ lệnh cũ đang chờ và mở thao tác theo bàn vừa nhận.

8. **[Consumer acknowledgements](https://www.rabbitmq.com/docs/confirms)** · Trong RabbitMQ, bên nhận gửi tín hiệu báo mình đã xử lý xong thông điệp. Với LAN, `resultAck` chỉ xác nhận ứng dụng khách đã lấy gói kết quả qua `lan_poll`. Người chơi có thể vẫn đang xem hiệu ứng.

   **Giao việc** — Dùng `arena/lan/tests/receipt.rs` để kiểm tra hai trường hợp khách nhận kết quả rồi rời ngay và khách bấm tái đấu ngay. Mỗi ván, chủ chỉ ghi nhận một lần khi `round`, `rev` và `winner` đều khớp.

### Chờ bao lâu và tốn bao nhiêu?

9. **[Tail latency](https://sre.google/sre-book/service-level-objectives/)** · Google SRE dùng thuật ngữ này để chỉ độ trễ của những yêu cầu chậm nhất, vốn dễ bị số trung bình che khuất. Với 200 lần đo xếp từ nhanh đến chậm, p95 trong phép thử LAN là thời gian của mẫu thứ 190, p99 là mẫu thứ 198.

   **Giao việc** — Trên máy khách, đo từ lúc bấm đánh bài đến khi nhận bàn mới và đến khung hình đầu tiên hiện bàn ấy. Báo số mẫu, trung vị, p95, p99 và số lần thất bại. Đo riêng thời gian vào phòng và nối lại.

10. **[Readiness events](https://docs.rs/mio/latest/mio/struct.Poll.html)** · Thư viện Rust Mio dùng sự kiện báo khi kết nối có thể đã sẵn sàng để đọc hoặc ghi. LAN dùng thư viện `polling` trong `arena/lan/src/readiness.rs` để luồng mạng có thể ngủ khi hai người đang nghĩ.

    **Giao việc** — So hai cách chờ trên cùng máy bằng `arena/lan/examples/latency_ab.py` với tùy chọn `--idle`. Đối chiếu p95 của `sync`, thời gian CPU lúc rảnh và các mẫu ping.

11. **[Unit economics](https://www.finops.org/framework/capabilities/unit-economics/)** · FinOps Foundation gắn chi phí công nghệ với một đơn vị kết quả hữu ích. Với nhóm bạn, đơn vị đề xuất là một ván kết thúc có kết quả, kể cả đầu hàng.

    **Giao việc** — Trong cùng kỳ, tính riêng số byte truyền, số lần ghi và thời gian CPU trên mỗi ván hoàn tất. Tính cả tài nguyên của phòng bị bỏ dở vào tổng trước khi chia. Chỉ quy ra tiền khi có chi phí thực tế.

12. **[Hibernation WebSocket API](https://developers.cloudflare.com/durable-objects/best-practices/websockets/)** · Cloudflare cho phép phòng tạm ngừng chạy khi rảnh mà vẫn giữ kết nối của người chơi. Bản thử dùng `acceptWebSocket` và lưu số ghế trên kết nối. Dữ liệu ván nằm trong SQLite.

    **Giao việc** — Để phòng nghỉ giữa một chuỗi đáp trả. Kiểm tra phòng thực sự đã tạm ngừng chạy, đo độ trễ của nước đầu sau khi hoạt động lại và so hai góc nhìn với ván đối chứng.

## Ba lĩnh vực có thể học theo

| Lĩnh vực | Điều áp dụng được | Giới hạn khi đưa vào game |
|---|---|---|
| Cơ sở dữ liệu | Dùng Optimistic concurrency để từ chối thao tác dựa trên bản cũ. | Không tự thử lại chỉ số lệnh trên bàn mới. Cùng một chỉ số có thể đã trỏ sang lá khác. |
| Hàng đợi tin nhắn | Kết hợp Idempotency với Consumer acknowledgements để tách việc xử lý lệnh khỏi báo đã nhận. | Nhận kết quả và đồng ý tái đấu là hai quyết định riêng. Phải có đủ hai phiếu mới bắt đầu ván mới. |
| Vận hành dịch vụ | Đọc Tail latency cùng Unit economics để thấy lúc nào tiết kiệm tài nguyên làm người chơi chờ lâu hơn. | Một lượt chạy tự động bỏ qua thời gian suy nghĩ của người thật và có thể đánh giá thấp chi phí phòng chờ. |

## Những điều dễ bỏ sót khi nghiệm thu

- **Cùng `rev` vẫn có thể có kết quả mới.** Trong `arena/lan/src/duel.rs`, đầu hàng giữ nguyên `rev`. Lọc bỏ mọi gói cùng số nước sẽ làm mất kết quả hoặc phiếu tái đấu. Khi thêm tính năng này vào bản thử, cần lưu cả kết quả đầu hàng bên cạnh bản ghi nước đi `tape`.
- **Che trên màn hình chưa đủ.** Chỉ chuyển `packets[seat]` cho đúng ghế. Giữ riêng `tape` và hạt xáo bài. Loại lời mời, vé nối lại và nội dung bài ẩn khỏi nhật ký đo. Đối chiếu phiên bản luật và dữ liệu lá trước khi chia bài.
- **Đo đúng điểm kết thúc.** `arena/lan/README.md` ghi nhận p95 của `sync` giảm từ 32,697 ms xuống 2,033 ms khi đổi cách chờ, với 200 mẫu mỗi bản trên cùng máy. Phép đo kết thúc khi chương trình thử đọc xong dữ liệu. `experiments/rooms/measure.mjs` lại đo một nước tới lúc cả hai máy khách mô phỏng kiểm xong bàn. Cả hai đều chưa đo lúc Unity hiện bàn trên hai máy Windows vật lý.
- **Giữ cùng điều kiện so sánh.** Dùng `experiments/rooms/compute.mjs` để kiểm cùng chuỗi nước khi chạy xen kẽ nhiều phòng. Bổ sung lượt đo có quãng nghỉ và phòng hết hạn cho `measure.mjs`. Nếu kỳ đo chưa có ván hoàn tất, báo tổng tài nguyên và số phòng đã mở.

## Bản giao việc viết lại

**Tiếng Việt**

Giữ mô hình listen server cho hai người tin nhau trong cùng mạng. Để Rust kiểm tra từng nước, gửi riêng góc nhìn của mỗi ghế và ngăn lệnh gửi lặp làm thay đổi bàn lần hai. Thử mất Wi-Fi lúc úp bài và lúc kết thúc, xác nhận đúng kết quả trước khi rời hoặc tái đấu. Trên hai máy Windows, đo cả lúc nhận bàn lẫn lúc nhìn thấy bàn. Với nhóm khác mạng, thử một actor cho mỗi phòng, so độ trễ p95, p99 và tài nguyên trên mỗi ván hoàn tất khi có người chờ, chơi hoặc bỏ phòng. Chỉ đề xuất triển khai khi có số đo và chi phí kiểm chứng được.

**English**

Keep a listen server for two trusted players on a private LAN. Use server-authoritative Rust rules, send each seat its own view and make move processing idempotent. Test Wi-Fi loss while setting a card and at match end. Verify the final acknowledgement when the guest leaves or requests a rematch immediately. On two Windows PCs, measure both receipt of the confirmed state and its first visible frame. For friends on different networks, test one actor per room. Compare p95 and p99 latency and resource use per completed match across active, idle and abandoned rooms. Base any deployment proposal on measured performance and verified costs.
