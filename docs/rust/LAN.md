# Đấu với bạn qua LAN

Hai người dùng hai máy Windows trên **cùng mạng nội bộ riêng**, qua Wi-Fi hoặc dây mạng. Cả hai giải nén đầy đủ cùng một bản game và mở `MemeDuel.exe`. Chọn một người làm chủ phòng. Máy đó giữ ván đấu trong bộ nhớ nên hãy chơi với người bạn tin tưởng.

## Chuẩn bị trên mỗi máy

1. Từ sảnh, vào **Linh thú**. Bấm tên **Mướp**, **Bit**, **Yuzu** hoặc **Quạc** để xem thử. Bấm **CHỌN** kèm tên linh thú, chẳng hạn **CHỌN BIT**. Khi thấy **ĐANG ĐỒNG HÀNH** là đã chọn xong.
2. Ở dòng **NỬA SÂN BẠN**, chọn **Toàn cầu** hoặc **Phố đèn lồng**. Bấm mũi tên góc trên bên trái để về sảnh.
3. Vào **ĐẤU VỚI BẠN**. Chọn một trong 35 bộ mẫu ở bên trái. Dùng mũi tên hoặc cuộn để đổi trang. Kiểm tra lại tên bộ, linh thú và nửa sân trước khi kết nối. LAN chưa dùng bộ tự sửa.

## Mời nhau vào trận

**Chủ phòng**

1. Chọn **Tạo phòng**. Ở **Mạng trên máy của bạn**, dùng mũi tên chọn Wi-Fi hoặc Ethernet nối với máy bạn đấu. Nếu chưa thấy, bấm **Làm mới**. Mục **Nhập IPv4 thủ công** nhận địa chỉ của chính máy chủ.
2. Chọn người đi trước. **Bạn** là chủ phòng, **Người kia** là khách. Cũng có thể chọn **Ngẫu nhiên**. Bấm **TẠO PHÒNG LAN**.
3. Khi thấy **ĐANG CHỜ BẠN ĐẤU**, bấm **SAO CHÉP LỜI MỜI** rồi gửi riêng cho bạn đấu. Gửi nguyên dòng `IPv4:cổng/mã`. Nút **Hiện mã** chỉ để đối chiếu. Hãy **Ẩn mã** trước khi chụp màn hình.

**Người vào phòng**

1. Sao chép nguyên dòng vừa nhận. Chọn thẻ **Vào phòng** rồi bấm **Dán lời mời** hoặc dán vào ô nhập.
2. Kiểm tra bộ lần cuối rồi bấm **VÀO PHÒNG**. Hai máy tự vào trận ngay khi kết nối thành công.

Lời mời dùng **một lần**. Phòng chờ tối đa **10 phút**. Nếu cần đổi bộ trong lúc chờ, bấm **Hủy chờ**. Để đổi nửa sân hoặc linh thú, về sảnh và mở **Linh thú**. Khi tạo lại phòng, gửi lời mời mới.

## Trong và sau ván đấu

- Trên mỗi máy, bạn ở phía dưới với nửa sân và linh thú mình chọn. Đối thủ ở phía trên. Bạn thấy số lá trên tay đối thủ, còn mặt các lá ấy được giấu. Xem thêm [luật chơi](LUAT.md).
- Khi thấy **ĐANG GỬI…**, chờ bàn cập nhật. Mở **Phòng LAN** để xem nhật ký hoặc cách chơi. Đối thủ vẫn có thể đi khi bạn mở menu.
- Nếu hiện **ĐANG NỐI LẠI**, giữ cả hai trò chơi mở và khôi phục kết nối mạng. Game tự thử nối lại trong **45 giây** kể từ khi phát hiện mất kết nối. Đợi bàn hiện nước đã xác nhận rồi mới đi tiếp. Lời mời cũ không dùng để nối lại.
- Muốn nhường ván mà vẫn ở trong phòng, bấm **Phòng LAN → Xin thua ván này → Xin thua**. Bấm **Quay lại** nếu đổi ý trước khi xác nhận.
- Ở bảng kết quả, dùng hai mũi tên đổi bộ **trước khi** bấm **TÁI ĐẤU**. Khi cả hai đã sẵn sàng, ván mới đổi người đi trước và giữ nguyên hai nửa sân cùng linh thú.
- **Rời phòng** kết thúc phiên. Ván LAN không lưu để chơi tiếp hay xem lại. Bản lưu đấu máy và cốt truyện vẫn được giữ.

## Khi không vào được

| Dấu hiệu | Cách xử lý |
| --- | --- |
| Không chọn được địa chỉ | Bấm **Làm mới**, chọn đúng mạng đang dùng. Game nhận IPv4 riêng thuộc `10.x.x.x`, `172.16.x.x` đến `172.31.x.x` hoặc `192.168.x.x`. |
| Sai mã, thiếu cổng hoặc đã hết thời gian chờ | Nếu còn lời mời nhập sai, bấm **Xóa**. Dán lại cả dòng. Nếu hết thời gian chờ, tạo phòng mới. |
| Phòng đã có hai người | Lời mời đã dùng. Hãy đợi bạn đấu tạo phòng mới. |
| Không tới được máy chủ | Kiểm tra cả hai đang cùng mạng. Nếu vẫn lỗi, chủ cũ bấm **Hủy chờ** rồi chọn **Vào phòng**. Người kia chọn **Tạo phòng** và gửi lời mời mới. |
| Khác phiên bản hoặc thiếu thư viện LAN | Hai người giải nén lại cùng một gói Windows đầy đủ trước khi mở phòng mới. |
| Hết 45 giây hoặc một người đã thoát game | Bấm **Về sảnh** rồi tạo phòng mới. Ván cũ đã đóng. |

Chế độ này dành cho mạng riêng. Giữ nguyên tường lửa và không chuyển tiếp cổng ra Internet. Nếu cả hai chiều đều thất bại, thử trên một mạng nội bộ khác cho phép hai máy liên lạc.

## Kiểm thử trên hai máy Windows vật lý

- [ ] Chọn hai bộ khác nhau, chẳng hạn **Mèo Meme** và **Ai Hỏi**. Máy A dùng **Bit** với **Toàn cầu**, máy B dùng **Quạc** với **Phố đèn lồng**.
- [ ] A tạo phòng, chọn **Bạn** đi trước. B dán lời mời. Cả hai thấy A đi trước và thấy hai nửa sân đúng phía theo góc nhìn của mình.
- [ ] Mỗi bên úp một lá khi có thể. Đối thủ chỉ thấy mặt lưng. So sánh lượt, LP, số lá trên tay và kết quả một chuỗi đáp trả. Bấm nhanh hai lần vào cùng lệnh chỉ thực hiện một nước.
- [ ] Ngắt mạng ngắn trên máy B rồi kết nối lại trước khi hết đếm ngược. Xác nhận đúng quyền đi, không mất hay nhân đôi nước đã nhận.
- [ ] Kết thúc ván, đổi bộ và để một bên bấm **TÁI ĐẤU** trước. Ván mới chỉ bắt đầu khi bên kia đồng ý. B đi trước, hai nửa sân và linh thú giữ nguyên.
- [ ] Thử hủy rồi xác nhận xin thua. Đối chiếu thắng thua, rời phòng và kiểm tra bản lưu đấu máy cũ. Đổi vai để B mở phòng mới cho A vào.
- [ ] Trong ván thử riêng, để hết thời hạn nối lại. Ghi nhận bản game, máy chủ, loại kết nối, bước xảy ra lỗi và thông báo trên mỗi máy. Che địa chỉ và mã mời trong ảnh gửi kèm.

## Kết quả đã đối chiếu

| Phép thử | Kết quả |
| --- | --- |
| `meme05-lan` · hai tiến trình Windows sau khi rút bốn mã | 52 nước, hai lần nối lại và 55 dòng công khai khớp ở cả hai ghế, gồm cả phần thử tái đấu. |
| `bridge04` · chủ Linux trong WSL2 và khách Windows, cùng bản luật mới | 35 ván trên 35 bộ, 2.826 nước và 70 lần nối lại. Đã đối chiếu 2.861 trạng thái công khai, gồm 35 bàn ban đầu. |
| `duo02-lan` · hai tiến trình Unity Windows trên cùng một máy | Hai tệp `public.trace` khớp cả 32 dòng, gồm 30 ở ván đầu và 2 ở ván tái đấu có đầu hàng. Kịch bản còn kiểm bài ẩn, gửi lặp, nối lại, đổi bộ, đổi người đi trước và bản lưu đấu máy. |
| `bridge03` · Unity Windows vào máy chủ Rust chạy Linux x86_64 trong WSL2 qua IPv4 riêng | 35 ván, mỗi bộ mẫu làm chủ một lần. Khách dùng **Ai Hỏi** cả 35 ván. Có 3.069 nước, 70 lần nối lại và 3.104 mã băm trạng thái công khai khớp từng bước, tính cả 35 bàn ban đầu. |

Các phép thử ở đây cùng dùng một máy vật lý. **Chưa xác nhận trên hai máy Windows vật lý.** Chiều ngược lại, máy chủ Windows và khách WSL2, chưa kết nối thành công. Kịch bản tự động dùng nước gợi ý và rút ngắn hiệu ứng. Mã băm đối chiếu phần công khai của bàn, không so nội dung tay riêng của hai người.

## Chạy lại cho người bảo trì

Chạy PowerShell từ gốc repo với bản Windows đã dựng tại `arena\out\Windows\MemeDuel.exe`. Lệnh đầu mở hai tiến trình Unity trên một máy. Có thể truyền thêm `-Player` với đường dẫn bản dựng khác.

```powershell
.\scripts\arena\check-player.ps1 -Scenario lan
```

Để thử chiều Windows vào Linux, dùng bản `lan_peer` Linux x86_64 cùng mã nguồn, đặt trên ổ Windows mà bản WSL2 hiện có truy cập được. Thay đường dẫn và tên bản phân phối cho đúng máy thử. Lệnh sau thử một ván với chủ phòng dùng bộ Mèo.

```powershell
$peer = 'E:\MemeDuel-QA\linux\lan_peer'
.\scripts\arena\check-guest.ps1 -LinuxPeer $peer -Distro Ubuntu -Deck meo
```

Để lặp lại đủ 35 bộ như `bridge03`, dùng cùng biến `$peer` và nhãn mới cho từng ván.

```powershell
$run = Get-Date -Format 'yyyyMMdd-HHmmss'
$sets = Get-Content .\arena\data\presets.json -Raw -Encoding UTF8 | ConvertFrom-Json
foreach ($deck in $sets.decks) {
    $label = "lan-$run-$($deck.id)"
    .\scripts\arena\check-guest.ps1 -LinuxPeer $peer -Distro Ubuntu -Deck $deck.id -Label $label
}
```

Kết quả nằm dưới `arena\out\qa`. Kiểm tra thông báo khớp trạng thái ở cả hai tiến trình hoặc dòng `PASS` khi đối chiếu Linux. Tệp `room.once` chỉ dùng tạm để trao lời mời trong phép thử. Nếu thử nghiệm bị dừng giữa chừng, xóa tệp còn sót sau khi đóng phòng. Không gửi tệp này kèm báo cáo. Xem [kiểm thử Rust và cách dựng lan_peer](../../arena/lan/README.md) để kiểm tra riêng phần kết nối.
