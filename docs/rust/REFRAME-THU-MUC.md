# Meme Duel · Tìm đúng bản chơi, công cụ và mã nguồn

## Người mở thư mục đang vướng ở đâu?

| Dấu hiệu để phân biệt | Vấn đề cần giải quyết |
|---|---|
| Muốn chơi, góp ảnh hoặc sửa game nhưng phải biết trước `arena/out` nằm ở đâu. | **Information architecture** |
| Đã tìm thấy thư mục nhưng khó phân biệt tên các bản dựng khi sắp xếp. | **File naming convention** |
| Đã chọn đúng nhóm nhưng mở nhầm bản cũ hoặc gửi nhầm gói thử. | **Release asset** |

Ưu tiên **Information architecture**. Người chơi cần mở được game ngay. Người góp ảnh cần đúng danh sách số. Người sửa game cần trở lại kho Git đang dùng. Một thư mục chung có thể phục vụ cả ba khi tên từng nhóm cho biết có thể làm gì ở đó.

## Trước và sau khi sắp xếp

**Đã có trong mã nguồn.** [Công cụ dựng Windows](../../scripts/arena/build.ps1) tạo bản chơi, tài liệu và gói chuyển máy theo từng chế độ. [Studio](../../studio/README.md) có lệnh đóng gói riêng. [Công cụ kiểm thử](../../scripts/arena/check-player.ps1) ghi kết quả theo nhãn trong `arena/out/qa/`. [Bản đồ mã nguồn](../BAN-DO.md) chỉ tới tệp cần sửa.

**Đã chốt cách chia nhóm.** Thư mục `Meme-Duel/` dành cho người dùng nằm ngoài kho Git. Cột cuối mô tả đích cần kiểm sau mỗi lần cập nhật. Công cụ dựng vẫn dùng các đường dẫn cũ.

| Cần làm gì | Trước đây tìm trong kho | Nhóm ở thư mục chung và đích cần mở |
|---|---|---|
| Chơi trên máy này | `arena/out/Windows/` | **01 - Game Windows** · Mở lối tắt **Chơi Meme Duel** ở thư mục chung. Giữ `MemeDuel.exe` cùng thư mục dữ liệu đi kèm. |
| Thử ý tưởng cho thẻ | `arena/out/studio/portable/` | **02 - Studio** · Mở `Meme-Duel-Studio.html`. |
| Xem thử một ván | Các video đã chọn từ `arena/out/guide/` | **03 - Video demo** · Mở video đã chọn, giữ ảnh từng khung ở nơi kiểm thử. |
| Góp ảnh | [Bộ gom ảnh](../../scripts/arena/inbox/build.mjs) trong `arena/out/guide/` | **04 - Góp ảnh** · Mở `Gom-anh.html`, đối chiếu `Danh-sach-anh.csv` và gửi một ZIP theo [hướng dẫn](NHAN-ANH.md). |
| Đọc luật, tìm hướng dẫn | `docs/rust/` và các trang do [album.mjs](../../scripts/arena/album.mjs) tạo | **05 - Tài liệu** · Mở `Hướng dẫn.html`. Trong kho có [Chơi ngay](CHOI-NGAY.md), [Luật](LUAT.md) và [Đấu với bạn](LAN.md). |
| Sửa game | Kho Git và dự án Unity | **06 - Mã nguồn** · Theo lối tắt về kho hiện có, mở `docs/BAN-DO.md` để chọn tệp. |
| Chuyển sang máy khác | Các tệp ZIP trong `arena/out/` | **07 - Gói chuyển máy** · Chọn `Meme-Duel-Windows.zip` và giải nén đầy đủ trên máy nhận. |

## Tám thuật ngữ theo mức ảnh hưởng đến cách làm

| Thuật ngữ và ví dụ thật | Nghĩa và chỗ dùng trong Meme Duel | Việc có thể giao |
|---|---|---|
| 1 · [Information architecture](https://learn.microsoft.com/en-us/sharepoint/information-architecture-modern-experience) · Microsoft SharePoint | Cách chia nhóm và đặt nhãn giúp người mở thư mục tìm đúng việc cần làm. | Đặt **Game Windows** ở đầu và tách **Gói chuyển máy** để người muốn chơi không phải chọn giữa các ZIP. |
| 2 · [Shell link](https://learn.microsoft.com/en-us/windows/win32/shell/links) · Windows | Lối tắt mở tệp hoặc thư mục đích ở vị trí hiện tại của nó. | Tạo lối tắt trong nhóm **Mã nguồn** rồi kiểm tra nó mở đúng kho đang sửa. |
| 3 · [Release asset](https://docs.github.com/en/repositories/releasing-projects-on-github/about-releases) · GitHub Releases | Tệp đi kèm một phiên bản để người khác tải và dùng, như gói Windows đã kiểm. | Đưa ZIP của đúng phiên bản sang nhóm **Gói chuyển máy**, giữ gói Studio có ảnh nội bộ ở nơi riêng. |
| 4 · [File naming convention](https://data.utdallas.edu/research-project-lifecycle/organize/) · Đại học Texas tại Dallas | Quy ước đặt tên nhất quán giúp đọc tên và sắp xếp đúng thứ tự. | Dùng hai chữ số cho bảy nhóm. Giữ nguyên số ảnh của đợt góp, kể cả khi bỏ qua nhiều số. |
| 5 · [Workflow artifact](https://docs.github.com/en/actions/concepts/workflows-and-actions/workflow-artifacts) · GitHub Actions | Tệp do một lần chạy tạo ra để kiểm lại kết quả, như ảnh chụp bàn và nhật ký. | Giữ mỗi lượt thử trong `arena/out/qa/` theo nhãn. Chỉ chọn video cần giới thiệu cho nhóm **Video demo**. |
| 6 · [File hash](https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.utility/get-filehash?view=powershell-7.5) · PowerShell | Giá trị tính từ nội dung giúp phân biệt hai gói ZIP cùng tên. | So SHA-256 của bản sao với gói đã kiểm bằng `Get-FileHash` trước khi đưa cho bạn chơi. |
| 7 · [Rollback](https://kubernetes.io/docs/concepts/workloads/controllers/deployment/#rolling-back-a-deployment) · Kubernetes | Quay về phiên bản từng hoạt động khi bản thay thế gặp lỗi. | Giữ gói cũ theo phiên bản và thử mở lại trong thư mục riêng trước khi đổi lối tắt về bản đó. |
| 8 · [Tree testing](https://www.nngroup.com/articles/navigation-ia-tests/) · Nielsen Norman Group | Cho người mới tìm đích chỉ bằng tên nhóm để biết nhãn nào dễ gây nhầm. | Đưa bảy tên nhóm cho người chưa quen. Nhờ họ tìm cách chơi ngay, gửi ảnh và chuyển game sang máy khác. Ghi lại lần chọn nhầm đầu tiên. |

## Học gì từ ba lĩnh vực gần bên?

- **Thiết kế điều hướng.** Mượn *Information architecture* và *Tree testing* để thử tên nhóm trước. Chọn đúng tên vẫn chưa đủ để chứng minh lối tắt hay chương trình mở được.
- **Quản lý dữ liệu nghiên cứu.** Mượn *File naming convention* và *File hash* để theo dõi thứ tự và bản sao. Hai ảnh có nội dung khác nhau vẫn có thể cùng minh họa một meme. Việc nhận diện cần [đối chiếu nguồn](NGUON-MEME.md).
- **Phát hành phần mềm.** Tách *Workflow artifact* khỏi *Release asset* và dự trù *Rollback*. Trên máy cá nhân, đổi bản chạy bằng thư mục và lối tắt. Bản lưu của người chơi cần kiểm tương thích riêng.

## Điều dễ quên khi đổi phiên bản

[Trình đóng gói](../../scripts/arena/pack-player.ps1) đã kiểm từng tệp trong ZIP theo danh sách và mã băm. Tên ZIP dùng chung qua các lần dựng. **Đề xuất** lưu riêng gói đã kiểm theo phiên bản, kèm mã lần dựng và SHA-256 để tìm lại đúng bản. Khi cập nhật, giải nén vào thư mục mới, mở thử rồi mới đổi đích lối tắt. Trên hai máy đấu LAN, đối chiếu thêm mã **BẢN** trong game.

Lối tắt trỏ về máy hiện tại. Để gửi cho bạn, dùng ZIP ở nhóm **07**, giữ riêng clip cá nhân, ảnh chờ duyệt và nhật ký. Hãy thử giải nén ở một vị trí khác để phát hiện tệp còn phụ thuộc vào đường dẫn trên máy dựng.

## Viết lại yêu cầu

Tổ chức `Meme-Duel/` theo việc người dùng muốn làm, với bảy nhóm đánh số từ **01** đến **07**. Giữ nguyên kho Git và dùng *Shell link* để mở mã nguồn. Tách bản đang chơi khỏi gói chuyển máy và kết quả kiểm thử. Mỗi bản chuyển máy cần truy được về đúng phiên bản đã kiểm, có thể so mã băm và quay lại bản trước. Thử cho người mới tự tìm game, gửi một ZIP ảnh và chọn đúng gói mang sang máy khác.
