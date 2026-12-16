# Ảnh lá bài: ứng viên và duyệt

`node scripts/images/build-index.mjs` gộp các file `public/cards/_candidates/manifest*.json` thành chỉ mục cho game và trang `design/images-review.html`. Nếu một lá có trong nhiều manifest, dữ liệu từ file đứng sau theo thứ tự tên được dùng. GitHub Pages chạy lệnh này trước khi build.

## Duyệt và gắn ảnh theo đợt

- Trang mở ở **Cần duyệt**. Chọn một hệ để duyệt hàng loạt các gợi ý chắc chắn của hệ đó. Trong **Duyệt từng lá**, dùng `1`–`9` để chọn ảnh, `Enter` hoặc `A` để duyệt, `R` để loại cả lượt ứng viên của lá, `S` để bỏ qua và `←` / `→` để chuyển lá.
- **Cần ảnh mới** hiện các lá chưa có ảnh chính thức và đã hết ứng viên để duyệt. **Bạn đã loại ảnh** lọc theo lịch sử loại, kể cả khi lá đã nhận ứng viên mới. Thanh tiến độ hiển thị số lá đã gắn ảnh chính thức trên tổng số lá của hệ hoặc toàn kho.
- **Xuất kết quả** tạo một file theo thời điểm xuất và ghi nhớ các quyết định đã xuất trong trình duyệt. Để xuất lại một lựa chọn, dùng **Mở lại** rồi xác nhận lại ảnh. Các lựa chọn từ bản cũ chỉ ghi số thứ tự ảnh nên cần xác nhận lại khi sang trang mới.
- Dùng **Đổi ảnh đã duyệt** để so ứng viên với ảnh chính thức hiện tại và chọn ảnh thay thế. File xuất mang SHA-256 của ảnh hiện tại để lần gắn chỉ thay đúng phiên bản đã xem.

```sh
node scripts/images/apply-approved.mjs approved-dot-1.json approved-dot-2.json
node scripts/images/apply-approved.mjs approved-dot-1.json approved-dot-2.json --out ./thu-gan-anh
node --test scripts/images/apply-approved.test.mjs
```

Script cần `ffmpeg` trong `PATH`. Truyền các đợt theo thứ tự xuất. Nếu lá đã có ảnh chính thức, chỉ quyết định thay thế có SHA-256 khớp mới ghi được. Một lượt loại mới liệt kê đúng tên file đã xem để các ứng viên thêm sau vẫn xuất hiện. File cũ có `rejected: [id, ...]` vẫn dùng được và lấy danh sách ứng viên từ manifest hiện tại. `--clean` dọn các ứng viên của những lá vừa gắn sau khi xử lý tất cả các đợt.

Kết quả **Căn ảnh chính thức** cũng xuất trong file này. Khi đợt chỉ có bản căn ảnh chính thức, script chỉ cập nhật `public/cards/art-adjust.json` và có thể chạy với `ffmpeg` vắng mặt. Script kiểm SHA-256 của ảnh đang gắn, cập nhật đúng mã lá và dùng `Đặt lại` để gỡ bản ghi. Ứng viên đã căn tự do đi kèm quyết định duyệt của chính ảnh đó. Script chép nguyên tệp WebP ứng viên và ghi bản căn vào JSON trong cùng lượt. Ảnh chỉ dùng kiểu cắt cố định vẫn đi qua quy trình cũ. Khi thay ảnh, thông số gắn với ảnh trước được gỡ.

`review-hints.json` lưu theo id lá. Mỗi dòng gợi ý có `file`, `confidence` (`high`, `medium` hoặc `low`), `reason` và `crop` nếu cần. Khi rà, xem ảnh gốc và bản cắt giữa, đối chiếu dòng meme trong tài liệu bài, rồi so pHash với ảnh của các lá khác. Trang bỏ qua gợi ý nếu file đã biến mất hoặc bị loại.

## Tìm đúng ảnh và đưa vào hàng duyệt

Mặc định `fetch.mjs` chỉ xếp hạng các URL trong hồ sơ nghiên cứu có sẵn. Lệnh đầu chạy ngoại tuyến, không tạo tệp. Lệnh thứ hai tải tối đa ba ứng viên đạt yêu cầu cho mỗi lá vào hàng duyệt. Thêm `--replace` để tìm phương án thay ảnh đã có. Việc gắn ảnh chính thức vẫn cần file duyệt và kiểm SHA-256 như trên.

```sh
node scripts/images/fetch.mjs cards.json research --json
node scripts/images/fetch.mjs cards.json research ../anh-goc manifest.zzz-review.json p --download
node --test scripts/images/fetch.test.mjs scripts/images/apply-approved.test.mjs
```

Dùng Node có hỗ trợ tệp TypeScript của dự án. Tải ảnh và chạy bộ thử cần `ffmpeg` cùng `ffprobe`. Để thư mục ảnh gốc ngoài repo. Tên manifest phải xếp sau hoặc trùng tên đợt gần nhất của lá. Có thể giữ nguyên dạng đối số cũ `cards.json research-dir raw-dir [manifest-name] [tag]` và thêm `--download` khi muốn tải.

**Danh sách lá** nhận mảng như dưới đây hoặc đối tượng có mảng `cards` như `arena/data/source.json`. Khi đổi tên lá, `id` giữ định danh hiện tại còn `assetId` lấy theo `src/cards/art-ids.json` hoặc `original.art`. Các đợt duyệt và credit vẫn dùng `assetId`. Tên meme trong lịch sử chỉ được dùng bổ sung nếu khớp cả định danh ảnh, mã và tên. Thêm `aliases` cho các cách gọi đúng, `exclude` cho cụm dễ nhận nhầm.

```json
[{
  "code": "MM-01", "meme": "Huh Cat", "aliases": ["Confused Cat"], "exclude": ["Doge"],
  "system": "Mèo Meme", "file": "expansion-01.md",
  "view": { "id": "meo-ha", "name": "Mèo Hả?", "kind": "monster", "tags": [] }
}]
```

**Hồ sơ nghiên cứu** nằm trong `research/out-*.json`, `out2-*.json`… Vòng có số lớn hơn được ưu tiên. Mỗi hàng chọn lá qua `id`, `code`, `name`, `alias` hoặc `query` chính xác. Các trường định danh phải khớp cùng một lá. Mẫu dưới dùng URL minh họa.

```json
[{
  "id": "meo-ha", "code": "MM-01",
  "candidates": [{
    "url": "https://img.example.org/photo.webp", "page": "https://example.org/memes/huh-cat",
    "title": "Huh Cat", "context": null, "width": 1200, "height": 900,
    "author": null, "license": null, "license_url": null, "seen": false, "note": ""
  }]
}]
```

**Đọc kết quả** qua `--json` hoặc `fetchCandidates({ cardsPath, researchDir, rawDir, manName, tag, download, replace })`. Mỗi lá có `queries` gợi ý tìm kiếm, `candidates` xếp theo điểm và `failed` ghi lý do loại. `issues` ghi hàng chưa xác định được lá.

| Trạng thái | Việc tiếp theo |
|---|---|
| `official` | Có ảnh hoặc credit cũ. Mặc định giữ nguyên. |
| `needs-research` | Bổ sung hồ sơ. Nếu `queries` rỗng, thêm cách gọi riêng để phân biệt các lá trùng tên hoặc tên quá ngắn. |
| `ready-to-fetch` | Đủ dữ liệu để thử tải. Kiểm lại nguồn trước khi dùng `--download`. |
| `pending-review` | Có file thì đối chiếu bằng mắt trong trang duyệt. Chưa có file thì xem `skip` và `failed` để bổ sung bằng chứng. |

Cần có trang nguồn hoặc ngữ cảnh riêng cùng cụm từ khớp ở tiêu đề, mô tả ảnh hoặc đường dẫn. Truy vấn và ghi chú tự khai không đủ. Ảnh thu nhỏ cần thêm xác nhận đã xem và bằng chứng ngoài đường dẫn ảnh. URL trùng, nguồn đã bị loại, ảnh hỏng và ảnh có cạnh ngắn dưới 420 px ở bản gốc hoặc bản WebP đều bị chặn. Trang nguồn dùng lại bị hạ điểm. Cạnh ngắn dưới 840 px được đánh dấu `lowRes`. Ảnh được giữ tỉ lệ, tối đa 840×1260 px và 250 KiB, không phóng to hay cắt trước.

Mỗi tệp mới có `status: "pending-review"`, chỉ xuất hiện trong hàng duyệt. Chỉ mục game giữ ảnh chính thức hoặc ứng viên cũ còn hợp lệ. Bộ so trùng dùng URL và SHA-256 của cả ảnh tải về lẫn WebP. Người duyệt vẫn cần nhìn ảnh, kiểm cảnh meme, phần chữ có bị cắt và quyền sử dụng. Hai bản nén khác nhau có thể cho mã băm khác nhau.
## Cấu trúc manifest
```json
{ "cards": [ {
  "id": "slug-la", "code": "XX1", "name": "Tên lá", "meme": "meme gốc", "origin": "nguồn gốc (1 câu) | null",
  "system": "Tên hệ", "file": "expansion-XX.md", "view": { "id": "slug-la", "name": "Tên lá", "kind": "monster", "tags": [] },
  "candidates": [ { "file": "slug-la-1.webp", "url": "ảnh gốc", "page": "trang nguồn", "context": "link pin / trang ngữ cảnh",
    "license": null, "note": "thấy gì, vì sao đúng meme", "width": 1280, "height": 720, "lowRes": false, "seen": true, "dupOf": null } ],
  "skip": null
} ] }
```
`skip` là lý do khi không có ảnh. `lowRes` = cạnh ngắn của ảnh gốc hoặc bản WebP dưới 840 px.
