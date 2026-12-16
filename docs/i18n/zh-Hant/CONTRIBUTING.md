# 一起參與 Meme Duel

<!-- languages -->
[Tiếng Việt](../../../CONTRIBUTING.md) · [English](../../../CONTRIBUTING.en.md) · [日本語](../ja/CONTRIBUTING.md) · [한국어](../ko/CONTRIBUTING.md) · [简体中文](../zh-Hans/CONTRIBUTING.md) · **繁體中文** · [Español (Latinoamérica)](../es-419/CONTRIBUTING.md) · [Português (Brasil)](../pt-BR/CONTRIBUTING.md) · [Français](../fr/CONTRIBUTING.md) · [Deutsch](../de/CONTRIBUTING.md) · [Italiano](../it/CONTRIBUTING.md)
<!-- /languages -->

[快速上手](README.md) · [遊戲規則（越南文）](../../../docs/rust/LUAT.md)

一句台詞、一個能說明規則問題的反例，甚至一張全新的卡片，都可以成為提案。歡迎用英文或越南文[提出建議](https://github.com/JameSteven404/meme-duel/issues/new?template=de-xuat-la-bai.md)。請附上卡面印的編號，讓使用不同語言的玩家也能找到同一張卡。

## 開啟獨立編輯器

使用 [Meme Duel Studio](../../../studio/README.en.md)，你可以離線編輯卡片範本，並在相同條件下重現兩組 AI 對戰。使用 **Đề xuất lá mới**（提議新卡）加入新迷因時，請寫出原本的名稱，舉出社群再度使用該迷因的例子，並說明對手可以怎麼應對這張卡。請在提案中附上匯出的 JSON 檔案。私人影片和來路不明的圖片請勿公開提交。維護者可以從可信任的來源簽出程式碼，再執行 `node studio/review.mjs packet.json` 進行審查。

### 先核對迷因原型

請同時搜尋舊卡名與國際上常用的迷因名稱。搜尋 **Kẻ Nhảy Múa** 會找到 X1–X6，搜尋 **Ricardo Milos** 還會找到 US18。修改卡名時，請保留卡片 ID 和原圖，確保舊對戰仍能回放。把舊卡名加進[搜尋別名清單](../../../arena/data/print-aliases.json)，分別用保留越南文附加符號的拼法、省略符號的拼法，以及每張卡的編號測試搜尋功能。

請附上原始出處和一個社群沿用這個迷因的實例。如為影片，請標明時間點，並指出辨認迷因時不可少的細節。找不到合適的原始檔，就先將圖片欄位留白。[依編號收集圖片的工具](../../../docs/rust/NHAN-ANH.md)可以一次整理多個原始檔。匯出 ZIP 壓縮檔和在 Studio 編輯的操作都在自己的電腦上完成。

## 從構想到正式卡片

1. **找出最接近的卡片。** 在 **Kho bài**（卡片圖鑑）或[編號清單](../../../arena/data/rules.tsv)中查找。若已經收錄同一個迷因，請具體描述想改善的地方及適用情境。全新的卡片也可以先用草稿試做。
2. **寫出一個實際可行的回合。** 說明卡片種類、發動條件、代價、對象、效果處理、使用次數限制，以及對象消失時要怎麼處理。舉例說明如何搭配其他卡片，還有對手可以在哪個環節打斷連招。建議數值可以先留白。
3. **單獨測試。** 請提供草稿、參考資料，以及重現同一情境的步驟。卡圖可以日後補上。若需要為新效果撰寫程式碼，請說明現有效果無法實現哪些部分。
4. **由開發團隊決定平衡性。** 規則維護者會輪流測試先攻與後攻，檢查同名卡重複使用、循環、隱藏資訊和明顯一面倒的對戰組合。請記錄版本、對手牌組、對戰場數、亂數種子，以及與[現有基準測試](../../../docs/rust/CAN-BANG.md)的比較結果。只贏了幾場 AI 對戰，還不足以下定論。
5. **通過審查後正式採用。** 維護者會檢視實際的資料變更與測試。草稿、模擬結果和附件都不會自動套用到正式遊戲。請保留原有識別碼，說明如何還原變更，並確認舊存檔仍可使用。

### 可以實際測試的提案範例

> 另一隻同系列的怪獸因戰鬥離場時，可以支付 500 LP，以自己墓地中一隻等級 3 以下的怪獸為對象，將其以守備表示召喚。同一卡名每回合只能使用一次。若對象在效果處理前離開墓地，就不召喚任何怪獸。這個效果可為下次召喚準備素材。對手可以回應效果的發動，把對象移出墓地來阻止召喚。

## 圖片與社群規範

- 盡量讓不同文化背景的玩家都能理解笑點。請避免拿種族、族裔或奴隸制度開玩笑，也不要貶低特定群體。
- 請勿針對一般民眾，或捏造公眾人物的故事。避免嘲弄受害者、拿刑事指控當笑點或鼓勵犯罪。
- 請勿提交色情內容、真實的血腥畫面或私人照片。只提供你有權分享的素材。若權利歸屬不明，請提供來源連結與說明。註明創作者、原始頁面、使用條款和編輯內容。要求更正或移除圖片時，可以用卡片編號指明是哪一張圖。
- 保留原始檔，讓臉部、文字與關鍵笑點都清楚可見。請建議正方形框內的視覺焦點。避免重畫主體、拉伸圖片，或用模糊的邊緣填滿畫框。詳見[圖片審查說明](../../../scripts/images/README.md)。

## 開發

請從最新的 `main` 建立分支，並在提出拉取請求（PR）時將目標分支設為 `main`。網頁原型使用獨立的規則。請確保每項變更都可以單獨測試和還原。

| 領域 | 參考資料與檢查重點 |
|---|---|
| 效果、種類和代價 | 參閱[卡片設定](../../../arena/data/rules.tsv)、[技能](../../../arena/core/src/skills.rs)與[效果處理](../../../arena/core/src/resolve.rs)。測試合法的行動、應被拒絕的行動，以及回應對手的行動。 |
| 預組牌組和 AI | 參閱[牌組](../../../arena/data/presets.json)、[策略](../../../arena/data/strategy.tsv)與[對戰 AI 設計](../../../docs/rust/BOT.md)。比較時使用相同的對手、亂數種子及先後攻順序。 |
| 對戰、存檔與連線 | 參閱[各玩家可見的資訊](../../../arena/core/src/view.rs)與[房間模型](../../../arena/room/README.md)。確保相同的種子和操作會產生相同的結果。AI 和遠端玩家都只能看見自己的手牌內容。 |
| 畫面與演出 | 參閱[用戶端](../../../unity/MemeDuel/Assets/Scripts/Client/)和[2D 插畫](../../../unity/MemeDuel/Assets/Scripts/Illustrations/)。測試小視窗、減少動態效果與靜音設定。分享螢幕截圖前請先移除個人資料。 |
| 網頁版 | 參閱[原始碼](../../../src/)與[測試](../../../tests/)。使用 TypeScript 嚴格模式，確保 `src/engine/` 內的規則不依賴 DOM、網路或 `Math.random`。 |

在儲存庫根目錄執行相關檢查。修改規則只需穩定版 Rust 和 Cargo。另請參閱[Windows 版建置說明](README.md)。

```sh
cargo fmt --all -- --check
cargo clippy --locked --workspace --all-targets -- -D warnings
cargo test --locked --workspace --release
cargo run --release --locked -p meme-duel-core --example album_lines -- --check
```

共用資料與網頁版的檢查需要 Node.js 24 以上版本。測試圖片時，PATH 中還需要有 `ffmpeg` 和 `ffprobe`。

```sh
npm ci
node scripts/arena/export.mjs --check
node scripts/arena/sources.mjs --inputs-only
node --test scripts/images/*.test.mjs
npm run typecheck
npm test
```

請一併提交 Unity 的 `.meta` 檔案。自動產生的檔案應從來源重新產生。實驗用的檔案放在 `arena/local/`，建置結果放在 `arena/out/`。請勿提交金鑰、邀請碼、個人存檔、未取得授權的素材或含私人路徑的記錄檔。

## 提交前檢查

請[依照變更內容選擇適用的檢查](../../../docs/rust/QA.md)。若修改卡片圖鑑，請比較遊戲一啟動就開啟圖鑑，和等選單載入穩定後再開啟的表現。若修改區域網路功能，請分別以房主和加入者的身分測試，中途斷開連線後再重新連線，並註明兩位玩家是否使用兩台獨立的實體裝置。

翻譯時，請在說明旁保留越南文按鈕名稱，指令則沿用英文版。執行 `node scripts/arena/community-docs.mjs` 即可檢查連結。新增語言後，加上 `--write` 參數以更新語言選單。

## 問題回報與審查

[回報問題](https://github.com/JameSteven404/meme-duel/issues/new?template=bao-loi.md)時請附上版本、卡片編號、牌組、重現步驟和預期結果。若涉及敏感資訊，請優先使用 Security 提供的非公開回報功能（如有），公開內容只簡述影響範圍。每個 PR 都應列出已執行的指令、驗證限制及後續驗證計畫。程式碼與文字內容適用[專案授權條款](../../../LICENSE)。字型、圖片及音訊請分別確認使用條款。
