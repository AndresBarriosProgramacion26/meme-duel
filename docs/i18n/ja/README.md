# Meme Duel

<!-- languages -->
[Tiếng Việt](../../../README.md) · [English](../../../README.en.md) · **日本語** · [한국어](../ko/README.md) · [简体中文](../zh-Hans/README.md) · [繁體中文](../zh-Hant/README.md) · [Español (Latinoamérica)](../es-419/README.md) · [Português (Brasil)](../pt-BR/README.md) · [Français](../fr/README.md) · [Deutsch](../de/README.md) · [Italiano](../it/README.md)
<!-- /languages -->

[Windows 64 ビット版をダウンロード](https://github.com/JameSteven404/meme-duel/releases/latest) · [Web 版を試す](https://jamesteven404.github.io/meme-duel/home.html) · [貢献ガイド](CONTRIBUTING.md) · [ルール（ベトナム語）](../../../docs/rust/LUAT.md) · [ロードマップ](../../../docs/rust/LO-TRINH.md) · [テスト手順](../../../docs/rust/QA.md) · [プロジェクト案内](../../../docs/BAN-DO.md)

Mèo “Hả?” を召喚すると、Mèo Xoay Vòng Vòng がフィールドに登場！ この2体を素材に Hoàng Thượng を召喚して、ほかのネコたちの攻撃力を上げましょう。Meme Duel は、世界各地のネットミームを題材にしたコミュニティ制作のカードゲームです。

## 遊んでみる

Windows 版の ZIP ファイルをすべて展開し、展開先の **MemeDuel.exe** を起動します。メインメニュー上部の **VI · Tiếng Việt** を押して **日本語** を選ぶと、次回からも日本語で表示されます。

**初めて遊ぶ方へ** Windows 版のメインメニューで **遊び方** を選びます。[全15レッスン、計39ステップ](../../../docs/rust/HUONG-DAN-CHOI.md)で、**基本**、**組み合わせ**、**応用** の3段階に分けて練習できます。間違えても、その場でやり直せます。`H` キーでヒントの表示を切り替え、`Esc` キーでレッスン一覧に戻ります。途中でやめても、練習中のステップから再開できます。

`main` ブランチでは、**929枚のカード**、35種類の構築済みデッキ、[収録画像をすべて照合済みの追加デッキ4種](../../../docs/rust/BON-BO.md)、3段階の AI 難易度、全8話のストーリーを楽しめます。カード一覧では、画像の準備中のカードも含め、各カードの使い方をルールに沿ったリプレイで確認できます。資料集には使用を一時停止した4枚のカードコードも残してあり、登録件数は計933件です。

Windows 版では、**Kho bài → Phóng to → Xem trên sân**（カード一覧 → 拡大 → フィールドで確認）でリプレイを再生できます。**Kho bài → Gốc meme**（カード一覧 → ミームの出典）では、元のミームの名前で検索し、特定の根拠を確認できます。デッキの初動を練習するには **Đấu tự do → Học cách đánh**（フリー対戦 → 遊び方を学ぶ）、物語を進めるには **Chơi cốt truyện**（ストーリー）を選びます。`H` キーでヒントを表示し、`Enter` キーで提案された手を実行します。

**Xem triệu hồi**（召喚演出を見る）には、実際の対戦から切り出した19の場面があります。召喚演出にはカードの表面やイラストを 2D で使用します。

[相棒](../../../docs/rust/LINH-THU.md)では、全8体の 3D モデルから相棒を選べます。「初期メンバー」の4体に加え、「フィールドセット」にはテーマごとに1体ずつ、計4体の相棒がいます。「セットで使う」で相棒とフィールドをまとめて選ぶことも、自由に組み合わせることもできます。台座は全4種類で、3D の対戦ボード上では、各プレイヤーのフィールドのテーマに合わせて台座が変わります。

ローカルで AI と対戦したり、プライベートネットワークで [Đấu với bạn](../../../docs/rust/LAN.md)（友達と対戦）を試したりできます。1台の PC 上で、Windows 版のクライアント同士の接続と、WSL 上の Linux ホストに Windows 版から接続する構成をテストしました。物理的に別の PC 2台での対戦は未検証です。

[TypeScript 版プロトタイプ](../../../design/)は `npm ci` の後に `npx vite design` を実行すると起動します。ルール、セーブデータ、通信機能は Windows 版から独立しています。

Windows 版の実行ファイルと同じフォルダーにある **Doi-chieu-meme.html** を開くと、カードと[ミームの出典](../../../arena/data/meme-review.json)を照合できます。ミーム自体の特定と、画像がどの程度一致するかは別々に記録されます。Windows 版の **Xem triệu hồi → Clip X1 của bạn**（召喚演出を見る → 自分の X1 動画）では、[手元の X1 用 MP4 をプレビューして、演出のタイミングを指定](../../../docs/rust/CLIP-X1.md)できます。設定は今回の起動中のみ有効です。番号に合わせて差し替え画像を選ぶ場合や、まとめて1つの ZIP にする場合は **Gom-anh.html** を開きます。どちらのページもファイルをサーバーに送信しません。

`node scripts/arena/balance-book.mjs` を実行し、`arena/out/guide/Can-bang.html` を開くと、[35デッキの比較結果](../../../docs/rust/DOI-CHIEU-BOT.md)を確認できます。対戦相手で絞り込んだり、AI の難易度別に比べたり、カードを1枚入れ替えたときに6枚をそろえて勝つ確率がどう変わるかを調べたりできます。オフラインビューアーと解説はベトナム語です。

### もとの6枚を見つける

**Kẻ Nhảy Múa** または **Vũ Công Người Brazil** で検索すると、X1–X6 が現在のカード名で表示されます。**Ricardo Milos** では装備カード US18 も見つかります。勝利条件に数えるのは、手札と自分のフィールドの表側表示のカードにある、コードの異なる X1–X6 だけです。**Xem triệu hồi → Xem Phá Phong Ấn**（召喚演出を見る → 封印解除を見る）で、オリジナルのカード6枚がそろう決着シーンを再生できます。

**Đã khớp**（照合済み）で絞り込むと、使用可能なカードのうち、ミームを特定でき、画像も一致した649枚が表示されます。ほかに133枚が画像を待っています。元画像と出典メモを1つの ZIP にまとめる手順は[受付番号別の画像提出ガイド](../../../docs/rust/NHAN-ANH.md)をご覧ください。

## カードを提案する

[Meme Duel Studio](../../../studio/README.en.md) は単独で動くオフラインエディターです。草案を元のカードと見比べ、Rust で同じ条件の AI 対戦を両方のカードで試し、開発チームのレビュー用に提案を書き出せます。公開版では手元のファイルを選べるよう、画像欄を空けてあります。ミームの実在を確認できる出典と、コミュニティで使われた例を添えてください。

## ルールを検証する

以下の確認には、安定版の Rust と Cargo があれば十分です。

```sh
cargo test --locked -p meme-duel-core
cargo run --locked --release -p meme-duel-core --example album_lines -- --check
```

## Windows 版をビルドする

Windows x64、PowerShell、Rust、Node.js 24 以降、Unity Editor **6000.3.30f1** とその Windows ビルドサポートを用意します。バッチビルドの前に、Unity Editor でこのプロジェクトを閉じてください。リポジトリのルートで次のコマンドを実行します。

```powershell
npm ci
npx playwright install chromium
.\scripts\arena\build.ps1
.\arena\out\Windows\MemeDuel.exe
```

Unity を標準以外の場所にインストールした場合は `-Unity 'path-to-Unity.exe'` を指定します。`-StageOnly` を使うと、エディターを起動せずにネイティブライブラリ、カードの印刷用データ、アセットを準備できます。

テスト版を配布するには `.\scripts\arena\build.ps1 -ReleaseZip` を実行します。新しい作業用ディレクトリで内容を検査し、`arena/out/Meme-Duel-Windows.zip` を作成します。対戦に使う各 PC で ZIP 全体を展開し、LAN 対戦前に **BẢN**（バージョン）のコードが一致するか確認してください。`Choi-ngay.html` でオフラインガイドを読めます。

## ソースコードと資料の案内

| 分野 | 主な参照先 |
|---|---|
| 実行可能な操作、効果、非公開情報、AI | [Rust のコア](../../../arena/core/src/) · [効果](../../../arena/core/src/skills.rs) · [プレイヤー別の公開範囲](../../../arena/core/src/view.rs) · [AI](../../../docs/rust/BOT.md) |
| カードデータ、デッキ設計、バランス | [カード別の設定](../../../arena/data/rules.tsv) · [デッキ](../../../arena/data/presets.json) · [戦略](../../../arena/data/strategy.tsv) · [比較基準](../../../docs/rust/CAN-BANG.md) |
| ゲームクライアント | [Unity](../../../unity/MemeDuel/Assets/Scripts/) · [Blender](../../../arena/blender/) · [ビジュアルデザイン](../../../arena/brand/) |
| パフォーマンスと LAN | [計測結果](../../../docs/rust/HIEU-NANG-KHO.md) · [ツール](../../../docs/rust/REFRAME-TOI-UU.md) · [LAN](../../../docs/rust/LAN.md) · [インターネット対戦ルーム](../../../docs/rust/CHOI-VOI-BAN.md) |
| アセット | [画像の確認](../../../scripts/images/README.md) · [カードのレイアウト](../../../arena/print/) · [クレジット](../../../docs/rust/credit/Ghi-cong.md) |

## コミュニティ

[アイデアや不具合を報告する](https://github.com/JameSteven404/meme-duel/issues/new/choose)。コミュニティからカードや効果を提案できます。メンテナーがカード同士の相互作用を検証し、対戦で使う最終的な数値を決定します。詳しくは[貢献ガイド](CONTRIBUTING.md)をご覧ください。公開の報告には個人のセーブデータ、個人を特定できる情報、ルームコードを含めないでください。クレジットの訂正や画像の削除を依頼する際は、カードコードと出典を添えてください。

プロジェクトのコードと文章は [GNU AGPL v3](../../../LICENSE) に基づいて配布されます。フォントと画像には個別のクレジットと利用条件があります。Meme Duel はコミュニティによる独立したプロジェクトで、KONAMI および『遊☆戯☆王』とは提携していません。
