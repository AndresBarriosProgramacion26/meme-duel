# Mười lá cho một bữa tiệc quá đông

**Đề xuất trên giấy. [Bảng luật](../../arena/data/rules.tsv) lưu 933 mã, gồm 929 lá mở và bốn mã tạm rút.** Mười lá dưới đây chưa có mã, chưa vào bộ mẫu và chưa qua thử nghiệm cân bằng.

Từ [tám tập mùa đầu](../../scripts/arena/story.mjs), chọn những trò đùa nhìn hình là hiểu. Một bánh xe thò sang ô xác minh kế bên. Bốn người ôm bốn chân ghế. Cả sàn nhảy đứng một chân đợi vòng tải xoay nốt.

Chỉ số quái ghi theo công/thủ. Mỗi hiệu ứng mới dùng tối đa một lần mỗi lượt theo tên. Chi phí trả khi kích hoạt. Các mã in đậm là lá hiện có trong [bản Rust](LUAT.md).

## Từ cổng vào đến lúc giao bánh

| Tập và lá đề xuất | Dùng thế nào? | Ghép thử | Cách đối phó |
|---|---|---|---|
| **1 · Tích cả cái bánh xe à?**<br>Bẫy thường | Khi đối thủ gọi quái ngửa, trả 300 LP. Chọn 1 lá úp ở hàng sau của họ, đoán phép hay bẫy rồi cho cả hai xem. Đúng thì chặn hiệu ứng vào sân của quái đó. | **AH-20** cho xem trước hàng sau. | Gọi quái trước khi úp bài. |
| **2 · Ghế chung, tựa riêng**<br>Xyz hạng 3 · Đồng đội · 1500/2000 | Chồng 2 quái cấp 3 vào ô chính. Thay vì tăng 500 công, tháo 1 nguyên liệu và gọi nó ra ô kề bên ở thế thủ. Nó bỏ qua hiệu ứng vào sân và không thể làm nguyên liệu lượt này. | **AE-10** gọi kèm **AE-05**, vừa đủ ghép đôi. | **AH-13** chặn lần gọi Xyz. |
| **3 · Xi nhan trái, ghế rẽ phải**<br>Bẫy thường | Khi quái ngửa ở ô chính của bạn bị đánh, trả 400 LP đổi chỗ nó với đồng đội ngửa liền kề. Quái thế chỗ đỡ đòn. | **CK-01** đỡ hộ, người đánh mất 400 LP. | **AH-17** khóa bẫy trước khi đánh. |
| **4 · Mặt này hướng lên**<br>Phép trang bị | Trả 400 LP, gắn hộp bánh lên 1 quái thủ ngửa của bạn. Quái đổi thế thì phá hộp. Đầu lượt tới của bạn, nếu hộp còn gắn, gửi hộp xuống mộ để rút 2 lá. | **TG-11** thêm 500 thủ nhờ có bài ở hàng sau. | **AH-14** gỡ hộp và rút 1 lá. |
| **4 · Cả hội cười, một đứa tỉnh**<br>Tuner cấp 2 · Lên sóng · 400/1100 | Ở pha Chính, chọn 1 đồng đội ngửa. Đến hết lượt, nó được thêm 200 công cho mỗi quái ngửa khác trên cả hai sân, tối đa 800. Đổi lại, lá này không được đánh hay làm nguyên liệu trong lượt. | **GS1** gọi kèm lá này. Bỏ qua hiệu ứng để ghép Đồng bộ **TL-E4**. | **LK-13** trả quái vừa tăng công về tay khi nó đánh. |

## Từ đường truyền đến chiếc ghế cuối cùng

| Tập và lá đề xuất | Dùng thế nào? | Ghép thử | Cách đối phó |
|---|---|---|---|
| **5 · Đẹp trai nhờ mạng yếu**<br>Quái cấp 4 · Lan truyền · 1300/900 | Khi gọi thường, bỏ 1 phép để gọi 1 quái thường cấp 1 từ bộ ở thế thủ. Đến hết lượt, nếu gọi từ bộ phụ, chỉ được gọi Đồng bộ. | Gọi Tuner **RL28** lên, ghép 4 + 1 thành **RL-E2**. | **N12** khóa hiệu ứng vào sân. |
| **6 · Khoan về, còn cảnh cuối!**<br>Phép thường | Chỉ dùng ở Chính 2. Bỏ 1 lá trên tay, gọi lại từ mộ 1 quái cấp 4 trở xuống của bạn bị phá trong giao tranh lượt này. Nó vào thế thủ, bỏ qua hiệu ứng vào sân. | **CK-02** lại gây 700 sát thương nếu bị phá lần nữa. | **AH-12** chặn phép sau khi đối thủ đã bỏ bài. |
| **7 · Mình bấm có một lần**<br>Phép thường | Trả 500 LP và cho xem 1 quái cấp 2–4 trên tay. Gọi bản khác cùng mã từ bộ ở thế thủ, bỏ qua hiệu ứng vào sân. | Cho xem **MM-01** để lấy Tuner, rồi gọi đặc biệt **MM-03** từ tay. | **CK-20** chặn lời mời và rút 1 lá. |
| **8 · Điệu nhảy kẹt ở 99%**<br>Bẫy thường | Khi đối thủ gọi quái ngửa, trả 500 LP. Nếu hiệu ứng vào sân tìm 1 lá từ bộ lên tay, đặt lá đó lên đầu bộ thay vì đưa lên tay. | Buộc **X1** để mảnh vừa tìm lên đầu bộ. Giữ **AH-12** chặn phép rút bù. | Nếu phép lọt qua, **TG-16** rút ngay lá bị treo. |
| **8 · Kê thêm cái ghế**<br>Quái cấp 4 · Đồng đội · 500/2000 | Ở pha Chính, khi hai sân có tổng cộng đúng 4 quái ngửa, trả 500 LP gọi đặc biệt lá này từ tay ở thế thủ. | Chồng cùng **AE-04** để gọi **AE-E1** và rút 1 lá nhờ Di sản. | **AH-13** chặn lần gọi. Người kê ghế vẫn mất 500 LP. |