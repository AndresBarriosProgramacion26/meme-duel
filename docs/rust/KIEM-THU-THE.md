# Thử một lá trước khi đưa vào kho

**Người góp ý có thể dừng sau một ví dụ chơi và 4 cặp thử.** Ngay cả khi chưa mô phỏng được, vẫn có thể gửi mô tả qua [mẫu đề xuất](../../.github/ISSUE_TEMPLATE/de-xuat-la-bai.md). Người bảo trì kiểm luật, cân bằng và quyết định thay đổi theo [hướng dẫn đóng góp](../../CONTRIBUTING.md). Ba vòng dưới đây là một cách thực hiện với các công cụ hiện có.

## Vòng 1 · Từ trò đùa đến nước đi

Tìm mã gần nhất trong [kho 933 lá](../../arena/data/rules.tsv). Viết một tình huống mà người khác dựng lại được. Trước khi dùng lá, trên bàn có gì? Ai được hành động, trả gì và chọn đích nào? Điều gì xảy ra khi đối phương đáp, đích rời sân hoặc có bản thứ hai? Nêu cách phối hợp, cách chặn và dấu hiệu cho thấy thay đổi có ích. Ghi nguồn meme và ảnh nếu có. Có thể gửi luật trước khi có ảnh.

| Ý định | Cách thử và điều cần ghi |
| --- | --- |
| **Sửa lá có sẵn** | Giả thuyết với **MM-E1 Hoàng Thượng** là tăng công gốc từ 2.300 lên 2.500 sẽ khiến máy chọn đường Đồng bộ này thường xuyên hơn. Giữ nguyên các yếu tố khác. So mức hưởng lợi giữa các bộ cùng dùng lá này. |
| **Đề xuất lá mới** | [Kê thêm cái ghế](DE-XUAT.md) muốn tự gọi khi có đúng bốn quái ngửa trên hai sân và trả 500 LP. Có thể mượn ô **AE-05** ở Hội Anh Em để thử riêng một quái thường cấp 4, công 500, thủ 2.000, ghép với **AE-04** lên **AE-E1**. Ghi rõ đã thay cả hai bản AE-05, mất hiệu ứng cũ và chưa thử được điều kiện tự gọi hay phí LP. |

Hai yêu cầu dưới đây dành cho [bộ thử Rust](../../studio/sim/README.md). Yêu cầu thứ hai cố ý dùng quái thường để tách phần chưa có luật. Mã vẫn là mã mượn, chưa cấp mã mới.

```json
{"op":"preview","code":"MM-E1","draft":{"atk":2500}}
```

```json
{"op":"preview","code":"AE-05","draft":{"name":"Kê thêm cái ghế","style":"normal","skill":"Plain","route":"Base","level":4,"atk":500,"def":2000}}
```

Đọc `base`, `card.text`, `card.recipe` và `decks` để đối chiếu bản gốc, lời in, nguyên liệu và số bản bị thay. Nếu `ok` sai, sửa trường báo lỗi. `suggested` là gợi ý cần xem lại. Nếu `locked` có nội dung, gửi tình huống bằng chữ. Hiện 19 mã chỉ cho xem, trong đó có sáu mảnh Phong Ấn. Lá bộ phụ giữ phương thức gọi, cấp hoặc hạng, số nguyên liệu và mũi tên. Mượn mã cũng giữ hệ và nhãn cũ.

### Ba tình huống kiểm luật với MM-E1

Dùng **bản gốc**, Mèo Meme gặp Ai Hỏi. `rev` là số lệnh đã xử lý trước nước đang xét. Ván đầu dùng đúng hai lệnh trong băng mẫu. Hai ván sau chọn nước gợi ý của bot 1 ở cả hai ghế.

| Seed hệ 16 và bên đi trước | Kết quả cần thấy |
| --- | --- |
| `0000000000000069` · Mèo | [Băng synchro](../../arena/data/showcase.json) gọi thường **MM-01**. Tuner cấp 2 này kéo **MM-03** cấp 4 ra thủ, không tung xúc xắc. Ghép đúng hai quái thành MM-E1 cấp 6. Kiểm `paid` có đủ hai nguyên liệu. |
| `0000000000000104` · Mèo | Lượt 3, `rev 25` ghép **CE1-MM4** và **MM-01**. Ở `rev 26`, **AH-13** trả 600 LP chặn lần gọi và gây thêm 300 nhờ đồng đội. MM-E1 cùng hai nguyên liệu nằm trong mộ. LP Mèo và Ai Hỏi lần lượt từ 7.300 và 8.000 xuống 7.000 và 7.400. |
| `000000000000006b` · Ai Hỏi | Lượt 10, `rev 65` gọi MM-E1 thành công. Ở `rev 67` quái tấn công, `rev 68` **AH-11** chặn đòn rồi rút bài. MM-E1 vẫn trên sân. |

Để xem tóm tắt hai ván cuối, thay `seed` trong ví dụ vòng 2, đặt `pairs` bằng 1 và bỏ `draft`. Đọc `before.examples` theo `first` bằng 0 cho Mèo hoặc 1 cho Ai Hỏi. Để kiểm cả ba tình huống, chạy [các phép thử Rust](../../studio/sim/tests/recipes.rs) từ gốc repo. Chúng so kết quả phát lại từ cả hai ghế.

```powershell
cargo test --locked --manifest-path studio/sim/Cargo.toml --test recipes
```

## Vòng 2 · So sánh nhỏ với máy

```json
{"op":"simulate","code":"MM-E1","draft":{"atk":2500},"home":"meo","away":"ai-hoi","seed":"0000000000000069","pairs":4,"bot":1}
```

Ví dụ dùng luật Rust v2, bộ mẫu v2.1 và [bot Chiến thuật](BOT.md). Với từng seed từ 105 đến 108, cho mỗi bên đi trước một lần. Tổng cộng 8 ván cho mỗi bản, tức 16 ván. Chỉ bộ `home` được sửa. Ngay cả khi chọn hai bộ giống nhau, `away` vẫn dùng bản gốc.

| Mèo Meme | Công 2.300 | Công 2.500 |
| --- | ---: | ---: |
| Thắng khi đi trước / đi sau | 2/4 và 3/4 | 2/4 và 3/4 |
| Ván có lệnh dùng MM-E1 | 1/8 | 6/8 |
| Số lượt trung bình | 10,13 | 10,63 |

**Đủ để gửi một quan sát.** Máy chọn lá nhiều hơn, cả tám kết quả thắng thua đều giữ nguyên. Chưa đủ cơ sở tăng công trong game. Đính kèm phiên bản, mã, nội dung thay đổi, hai bộ, bot, seed, số cặp và số liệu hai bên. Nếu gặp lỗi, giữ yêu cầu gây lỗi để báo lại, bỏ kết luận thắng thua.

- `playedGames` đếm ván có dùng lá, `plays` đếm số lệnh kể cả lệnh bị chặn, `sets` đếm úp riêng. Dùng làm nguyên liệu, được gọi kèm hoặc hưởng hiệu ứng thường trực có thể không tăng `plays`. `changed` đếm kết quả khác nhau khi ghép đúng seed và bên đi trước, kể cả hòa.
- Studio cảnh báo nếu bản thử được dùng trong **dưới một phần tư** số ván. Kiểm cả bản gốc như trường hợp 1/8 ở trên. Khi ít gặp lá, ưu tiên dựng lại nước đi hoặc thử đối thủ khác và lưu cả kết quả ban đầu. Hai ví dụ nhật ký được ưu tiên theo mức có dùng lá nên không đại diện cho cả mẫu.
- Mặc định 4 cặp, tối đa 16 cặp mỗi yêu cầu. Giới hạn là 3.000 nước mỗi ván và 32.000 nước cho cả loạt. Nếu vượt tổng, giảm số cặp và ghi dải seed đã dùng. Cùng seed vẫn có thể khác tay đầu nếu đổi loại hoặc cấp làm thay đổi việc bảo đảm quái nhỏ.

## Vòng 3 · Kiểm các bộ bị ảnh hưởng và quyết định

Trước khi sửa dữ liệu, thử từng bộ có MM-E1 với 34 đối thủ còn lại. Mỗi cặp bộ chạy 16 seed mới với cả hai thứ tự đi trước. Có 102 loạt so sánh. Chạy thêm cùng lịch với bản nháp bỏ trống để kiểm đối chứng. Cả 102 loạt đối chứng cho kết quả trước và sau giống nhau.

| Bộ thử · 1.088 ván mỗi phiên bản | Thắng trước → sau | Ván có dùng lá trước → sau | Ván đổi kết quả |
| --- | ---: | ---: | ---: |
| Mèo Meme · 2 bản | 523 → 558 | 146 → 419 | 75 |
| Túi Thần Kỳ · 1 bản | 555 → 559 | 77 → 88 | 4 |
| Triều Đình · 2 bản | 621 → 645 | 556 → 572 | 36 |
| **Cả ba bộ** | **1.699 → 1.762** | **779 → 1.079** | **115** |

Trên 3.264 ván mỗi bản, tỷ lệ thắng tăng từ **52,05% lên 53,98%**. Số thắng tăng ròng 63, có 115 ván đổi kết quả. Hai bản đều có một ván hòa, không có lỗi hay chiến thắng lượt 1 của bộ thử. **Đề nghị giữ nguyên chỉ số trong lúc xem xét.** Máy dùng MM-E1 nhiều hơn rõ nhất ở Mèo Meme, nhưng Triều Đình vốn đã thắng 57,08% còn lên 59,28%. Khi thử với người thật, hãy ghi lại quái bộ phụ nào ít được gọi hơn và đối thủ còn cách chặn nào. Máy chỉ dùng lá ở 88 trong 1.088 ván sau sửa với Túi Thần Kỳ. Nên xem vì sao bộ này ít chọn đường Đồng bộ đó.

<details>
<summary>Chạy lại ví dụ và bảng trên bằng Node.js</summary>

Từ gốc repo, dùng [WASM đã dựng từ đúng dữ liệu](../../studio/sim/README.md). Lệnh PowerShell này chỉ đọc tệp và in kết quả. Seed mỗi loạt dựa trên vị trí hai bộ trong `presets.json`, đếm từ 0.

```powershell
@'
import assert from 'node:assert/strict'
import {readFileSync as read} from 'node:fs'
import {runStudio} from './studio/sim/bridge.mjs'
const wasm = await WebAssembly.compile(read('arena/out/studio/engine.wasm'))
const ids = JSON.parse(read('arena/data/presets.json','utf8')).decks.map(d => d.id)
const ask = async q => {
  const r = await runStudio(wasm, q)
  assert.ok(r.ok, JSON.stringify(r.issues))
  return r
}
const edit = {code:'MM-E1', draft:{atk:2500}}
const p = await ask({op:'preview', ...edit})
console.log(p.ruleset, p.card.recipe, p.decks)
const small = await ask({...edit, op:'simulate', home:'meo', away:'ai-hoi',
                         seed:'0000000000000069', pairs:4, bot:1})
console.log(small.before, small.after, small.changed)
for (const {id:home} of p.decks) {
  const i = ids.indexOf(home)
  const row = {home, games:0, oldWins:0, newWins:0, oldUse:0, newUse:0, changed:0}
  for (const [j,away] of ids.entries()) {
    if (home === away) continue
    const seed = (2**32 + 16*(35*i+j)).toString(16).padStart(16,'0')
    const q = {op:'simulate', code:edit.code, home, away, seed, pairs:16, bot:1}
    const control = await ask(q)
    assert.deepEqual(control.before, control.after)
    assert.equal(control.changed, 0)
    const {before:b,after:a,changed} = await ask({...q, ...edit})
    assert.equal(b.errors + a.errors, 0)
    row.games += a.games
    row.oldWins += b.wins
    row.newWins += a.wins
    row.oldUse += b.playedGames
    row.newUse += a.playedGames
    row.changed += changed
  }
  console.log(row)
}
'@ | node --input-type=module -
```

</details>

### Khi chuẩn bị duyệt

1. Nếu cần cơ chế mới, [viết kiểm thử luật](VIET-HIEU-UNG.md) trên nhánh riêng cho cả nước hợp lệ, bị cấm, bị chặn, mất đích, trả phí, bài trùng, vòng lặp và hai góc nhìn khi phát lại. Tách giới hạn số bản trong bộ khỏi giới hạn dùng mỗi lượt.
2. Khi có bản tích hợp, chạy [lịch cân bằng toàn kho](CAN-BANG.md) ở cả bản gốc và bản sửa. Lịch hiện tại dùng 23.800 ván để chỉnh và 28.560 ván để kiểm. Giữ tập kiểm riêng. Studio thay một bên, còn thay đổi chính thức ảnh hưởng cả hai bên nếu cùng mang lá. Không gộp số từ hai phép đo.
3. So lượt đi trước, từng cặp bộ lệch nhất, ván thắng quá sớm, ván dài, đường ghép và khả năng dùng các lá còn lại. [Trình kiểm](../../scripts/arena/balance.mjs) đối chiếu dữ liệu, công thức, lịch và kết quả. Khoảng 40–60% trong báo cáo v2.1 là số tham khảo. Trong `meme-lab balance`, `played` tính cả úp quái bằng `Summon`. Studio tính riêng việc úp quái trong `sets`.
4. Ghi vào [phiếu thay đổi](../../.github/pull_request_template.md) phần đã kiểm, điều chưa mô phỏng, cách khôi phục, tác động đến mã lá và bản lưu cũ. Người bảo trì có thể nhận, đề nghị sửa hoặc giữ ý tưởng ở dạng đề xuất. Kho chính vẫn có 933 mã trong toàn bộ ví dụ trên.
