# Meme Duel · Chốt bản thử

## “Tới đâu rồi?” có ba cách trả lời

- **Chơi thử** (*Playtest*) ngay trên Windows với Mèo Meme đấu Ai Hỏi.
- Khi **nghiệm thu** (*User acceptance testing*), hãy để hai người mới tự vào phòng, đánh hết ván và giải thích kết quả.
- **Duyệt phát hành** (*Go/No-Go Meeting*) để chốt từng gói được chia sẻ và lý do hoãn các gói còn lại.

**Ưu tiên nghiệm thu ván đầu.** QA đã đối chiếu bàn LAN trên cùng máy, kể cả với WSL2. Chưa xác nhận trên hai máy Windows vật lý.

## Tám câu hỏi theo thứ tự ưu tiên

| Thuật ngữ và nơi áp dụng | Nghĩa | Câu hỏi giao nhóm thử |
| --- | --- | --- |
| [Acceptance criteria](https://www.gov.uk/service-manual/agile-delivery/writing-user-stories#acceptance-criteria) · GOV.UK | Kết quả cần thấy để tính là đạt. | Nối lại có giữ đúng lượt và chỉ tính mỗi nước một lần? |
| [Release candidate](https://fedoraproject.org/wiki/QA:Release_validation_test_plan) · Fedora | Bản đang được xét phát hành. | Cả hai đã giải nén cùng tệp `Meme-Duel-Windows.zip` vào thư mục mới chưa? |
| [User acceptance testing](https://learn.microsoft.com/en-us/dynamics365/guidance/implementation-guide/testing-strategy-test-types#user-acceptance-testing) · Dynamics 365 | Người dùng tự kiểm theo nhu cầu thật. | Họ tự đổi bộ tái đấu rồi đổi vai chủ phòng được không? |
| [Playtest](https://partner.steamgames.com/doc/features/playtest) · Steam | Mời người chơi trải nghiệm để lấy phản hồi. | Họ nhận ra meme nào và hiểu sai hiệu ứng nào ở nước quyết định? |
| [Requirements traceability](https://learn.microsoft.com/en-us/azure/devops/pipelines/test/requirements-traceability?view=azure-devops) · Azure Pipelines | Truy từ yêu cầu đến kết quả kiểm tra. | Lượt thử tự động nào trong `arena/out/qa` có hai tệp `public.trace` khớp nhau? |
| [Regression testing](https://learn.microsoft.com/en-us/dynamics365/guidance/implementation-guide/testing-strategy-test-types#regression-testing) · Dynamics 365 | Kiểm lại tính năng cũ sau thay đổi. | Đổi tên BR-13 trong Studio, người duyệt còn thấy mã gốc đang tạm rút? |
| [Release blocker](https://fedoraproject.org/wiki/QA:SOP_blocker_bug_process) · Fedora | Lỗi phải sửa trước khi phát hành. | Lộ bài kín cho đối thủ có buộc hoãn bản LAN? |
| [Go/No-Go Meeting](https://fedoraproject.org/wiki/Go_No_Go_Meeting) · Fedora | Nhóm duyệt xem bằng chứng để quyết định phát hành hay hoãn. | Windows và Studio, gói nào đủ điều kiện chia sẻ? |

## Hai cách làm có thể mượn

- **Dịch vụ công** dùng *Acceptance criteria* để xét khả năng tự hoàn tất thủ tục. Với game, hỏi thêm người chơi có muốn chơi lại.
- **Phân phối hệ điều hành** thử đúng *Release candidate* trên nhiều cấu hình. WSL2 trên cùng máy chưa kiểm được Wi-Fi giữa hai máy.

**Mã bàn chỉ phản ánh phần công khai.** So cùng ván và nước, kiểm riêng bài kín mỗi bên. Che tay bài, địa chỉ và lời mời khi gửi ảnh. Meme đã nhận diện vẫn cần kiểm quyền chia sẻ ảnh.

## Giao việc

> Cho hai người mới thử cùng bản ZIP theo phiếu trong `QA.md`. Ghi bước đầu cần giúp và lý do thắng theo lời mỗi người. Trước khi đề nghị phát hành, nêu bằng chứng, phần chưa thử và lỗi cần sửa cho từng gói.
