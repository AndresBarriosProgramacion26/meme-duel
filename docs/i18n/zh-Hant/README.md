# Meme Duel

<!-- languages -->
[Tiếng Việt](../../../README.md) · [English](../../../README.en.md) · [日本語](../ja/README.md) · [한국어](../ko/README.md) · [简体中文](../zh-Hans/README.md) · **繁體中文** · [Español (Latinoamérica)](../es-419/README.md) · [Português (Brasil)](../pt-BR/README.md) · [Français](../fr/README.md) · [Deutsch](../de/README.md) · [Italiano](../it/README.md)
<!-- /languages -->

[下載 Windows 64 位元版](https://github.com/JameSteven404/meme-duel/releases/latest) · [試玩網頁原型](https://jamesteven404.github.io/meme-duel/home.html) · [參與貢獻](CONTRIBUTING.md) · [遊戲規則（越南文）](../../../docs/rust/LUAT.md) · [開發藍圖](../../../docs/rust/LO-TRINH.md) · [測試指南](../../../docs/rust/QA.md) · [專案結構](../../../docs/BAN-DO.md)

召喚 Mèo “Hả?”，讓 Mèo Xoay Vòng Vòng 一起上場，再用這兩隻貓當素材召喚 Hoàng Thượng，就能提高其他貓咪的攻擊力。Meme Duel 是一款由社群共同開發的卡牌遊戲，題材來自世界各地的網路迷因。

## 開始試玩

將 Windows 版 ZIP 壓縮檔完整解壓縮後，開啟資料夾中的 **MemeDuel.exe**。在主選單頂端點選 **VI · Tiếng Việt**，再選擇 **繁體中文**。遊戲會記住你的語言設定。

**第一次玩嗎？** 在 Windows 版主選單選擇 **玩法教學**。[15 堂課，共 39 個練習步驟](../../../docs/rust/HUONG-DAN-CHOI.md)，分為 **基礎**、**搭配** 和 **進階** 三個級別。選錯了可以立即重試。按 `H` 顯示或隱藏提示，按 `Esc` 返回課程清單。遊戲會記住目前的步驟，方便下次接著練習。

`main` 分支有 **929 張可用的卡片**、35 副預組牌組，另提供[逐張核對過隨附圖片的 4 副牌組](../../../docs/rust/BON-BO.md)。電腦對手有 3 種難度，故事模式共 8 集。卡片圖鑑為每張卡收錄一段符合規則的對戰回放，連還在等待合適圖片的卡片也能查看。迷因資料庫也保留了 4 張暫停使用的卡片編號，合計 933 筆資料。

在 Windows 版開啟 **Kho bài → Phóng to → Xem trên sân**（卡片圖鑑 → 放大 → 查看場上示範）就能觀看回放。用原本的迷因名稱搜尋後，選擇 **Kho bài → Gốc meme**（卡片圖鑑 → 迷因出處），即可查看辨識依據。想跟著引導練習牌組的起手打法，請選 **Đấu tự do → Học cách đánh**（自由對戰 → 學習打法）。想玩故事模式，請選 **Chơi cốt truyện**（遊玩劇情）。按 `H` 鍵查看提示，按 `Enter` 鍵確認並執行建議的行動。

**Xem triệu hồi**（觀看召喚演出）收錄 19 段來自實際對戰的場景。召喚演出以 2D 方式呈現卡面或插畫。

開啟[靈獸](../../../docs/rust/LINH-THU.md)，即可從 8 隻 3D 靈獸中任選一隻。「初始靈獸」有 4 隻，「場地套組」另有 4 隻，每個主題各 1 隻。選擇「套用整組」可同時套用靈獸與對應的場地，也可以自由搭配。底座共有 4 款，3D 對戰場地的兩側各依玩家選用的場地主題顯示對應的底座。

你可以在自己的電腦上挑戰 AI，或透過私人區域網路選擇 [Đấu với bạn](../../../docs/rust/LAN.md)（與好友對戰）。我們在同一台電腦上測過兩種組合，包括兩個 Windows 用戶端互連，以及由 WSL 中的 Linux 主機開房、Windows 用戶端加入。使用兩台獨立的實體電腦對戰仍有待驗證。

依序執行 `npm ci` 和 `npx vite design` 即可單獨啟動 [TypeScript 原型](../../../design/)。網頁原型有自己的規則、存檔和連線機制，與 Windows 版各自獨立。

在 Windows 版執行檔所在的資料夾開啟 **Doi-chieu-meme.html**，即可對照卡片與[迷因參考資料](../../../arena/data/meme-review.json)。頁面會分別記錄是否已辨認出該迷因，以及卡圖與迷因的吻合程度。從 Windows 版的 **Xem triệu hồi → Clip X1 của bạn**（觀看召喚演出 → 我的 X1 影片）可以[預覽電腦上的 X1 MP4 影片並標記動作時間點](../../../docs/rust/CLIP-X1.md)。設定僅在這次開啟遊戲期間有效。若要按照編號選擇替換圖片，或將檔案打包成一個 ZIP 壓縮檔，請開啟 **Gom-anh.html**。這兩個頁面都不會把檔案上傳到伺服器。

執行 `node scripts/arena/balance-book.mjs` 後開啟 `arena/out/guide/Can-bang.html`，就能查看[35 副牌組的比較結果](../../../docs/rust/DOI-CHIEU-BOT.md)。你可以依對手篩選、比較不同難度的 AI，或看看換一張卡後，集滿六塊碎片獲勝的比率有何變化。離線檢視器與說明皆為越南文。

### 找出最初的六塊碎片

搜尋 **Kẻ Nhảy Múa** 或 **Vũ Công Người Brazil**，會看到以目前卡名列出的 X1–X6。搜尋 **Ricardo Milos** 還會找到裝備卡 US18。想靠這個條件獲勝，得集滿 X1–X6 六個不同的編號。只有自己手牌中的卡，以及自己場上以表側表示存在的卡才算數。開啟 **Xem triệu hồi → Xem Phá Phong Ấn**（觀看召喚演出 → 觀看封印解除），即可重溫六張原版卡面一同登場的勝利畫面。

套用 **Đã khớp**（核對相符）篩選條件，可以找出 649 張已確認迷因且卡圖相符的可用卡片。另有 133 張卡片仍需合適的圖片。若要把原始檔和來源說明整理成一個 ZIP 壓縮檔，請參閱[依編號提交圖片的指南](../../../docs/rust/NHAN-ANH.md)。

## 提出卡片設計

[Meme Duel Studio](../../../studio/README.en.md) 是一套可獨立運作的離線編輯器。你可以對照草稿與原卡，使用 Rust 在相同條件下分別執行兩個版本的 AI 對戰，再匯出提案供開發團隊審查。公開版的圖片欄位留白，方便你選用自己電腦裡的檔案。請附上可證明該迷因確實存在的資料，以及社群再次使用它的實例。

## 驗證遊戲規則

使用穩定版 Rust 與 Cargo 即可執行以下檢查。

```sh
cargo test --locked -p meme-duel-core
cargo run --locked --release -p meme-duel-core --example album_lines -- --check
```

## 建置 Windows 版

請準備 Windows x64、PowerShell、Rust、Node.js 24 以上版本、Unity Editor **6000.3.30f1** 與對應的 Windows 建置支援模組。批次建置前，請先在 Unity 編輯器中關閉這個專案。接著在儲存庫根目錄執行下列指令。

```powershell
npm ci
npx playwright install chromium
.\scripts\arena\build.ps1
.\arena\out\Windows\MemeDuel.exe
```

如果 Unity 安裝在預設位置以外的路徑，請加上 `-Unity 'path-to-Unity.exe'` 參數。使用 `-StageOnly` 即可準備原生程式庫、卡面與遊戲資源，過程中無須啟動編輯器。

若要分送測試版，請執行 `.\scripts\arena\build.ps1 -ReleaseZip`。指令碼會檢查新建的暫存目錄，再產生 `arena/out/Meme-Duel-Windows.zip`。請在每台要遊玩的電腦上完整解壓縮。開始區域網路對戰前，先核對雙方的 **BẢN**（版本）代碼是否相符。離線指南收錄在 `Choi-ngay.html`。

## 原始碼與資料索引

| 領域 | 參考資料 |
|---|---|
| 可執行的行動、卡片效果、隱藏資訊與 AI | [Rust 核心](../../../arena/core/src/) · [效果](../../../arena/core/src/skills.rs) · [各玩家可見的資訊](../../../arena/core/src/view.rs) · [AI](../../../docs/rust/BOT.md) |
| 卡片資料、牌組設計與平衡 | [卡片設定](../../../arena/data/rules.tsv) · [牌組](../../../arena/data/presets.json) · [策略](../../../arena/data/strategy.tsv) · [基準測試](../../../docs/rust/CAN-BANG.md) |
| 遊戲用戶端 | [Unity](../../../unity/MemeDuel/Assets/Scripts/) · [Blender](../../../arena/blender/) · [視覺識別](../../../arena/brand/) |
| 效能與區域網路 | [實測結果](../../../docs/rust/HIEU-NANG-KHO.md) · [工具](../../../docs/rust/REFRAME-TOI-UU.md) · [區域網路對戰](../../../docs/rust/LAN.md) · [網際網路對戰房間](../../../docs/rust/CHOI-VOI-BAN.md) |
| 素材 | [圖片檢查](../../../scripts/images/README.md) · [卡面排版](../../../arena/print/) · [素材來源與署名](../../../docs/rust/credit/Ghi-cong.md) |

## 社群

歡迎[提出想法或回報問題](https://github.com/JameSteven404/meme-duel/issues/new/choose)。社群成員可以提議新卡和效果，維護者會測試卡片間的互動，決定對戰採用的最終數值。詳情請見[貢獻指南](CONTRIBUTING.md)。請勿在公開回報中附上個人存檔、可辨識身分的資料或房間代碼。申請更正署名或移除圖片時，請提供卡片編號和來源。

專案的程式碼與文字內容採用 [GNU AGPL v3](../../../LICENSE) 授權。字型和圖片另有署名及使用條款。Meme Duel 由社群獨立開發，與 Konami 及《遊戲王》沒有隸屬或合作關係。
