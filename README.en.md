# Meme Duel

<!-- languages -->
[Tiếng Việt](README.md) · **English** · [日本語](docs/i18n/ja/README.md) · [한국어](docs/i18n/ko/README.md) · [简体中文](docs/i18n/zh-Hans/README.md) · [繁體中文](docs/i18n/zh-Hant/README.md) · [Español (Latinoamérica)](docs/i18n/es-419/README.md) · [Português (Brasil)](docs/i18n/pt-BR/README.md) · [Français](docs/i18n/fr/README.md) · [Deutsch](docs/i18n/de/README.md) · [Italiano](docs/i18n/it/README.md)
<!-- /languages -->

**Duel with memes.** Summon Mèo “Hả?” to bring out Mèo Xoay Vòng Vòng. Use both to summon Hoàng Thượng and power up the other cats. Meme Duel is an open-source card game about global internet culture, with a Rust rules engine, a Unity client for Windows and an interface in 11 languages.

**[Download for Windows x64](https://github.com/JameSteven404/meme-duel/releases/latest)** · [Try the web prototype](https://jamesteven404.github.io/meme-duel/home.html) · [Community](https://jamesteven404.github.io/meme-duel/#community) · [Discord](https://discord.gg/dYGuRfzauB) · [GitHub Discussions](https://github.com/JameSteven404/meme-duel/discussions)

**Help build the game** · [Browse good first issues](https://github.com/JameSteven404/meme-duel/issues?q=is%3Aissue%20is%3Aopen%20label%3A%22good%20first%20issue%22) · [Contributor guide](CONTRIBUTING.en.md)

You can [test a LAN match on two PCs](docs/rust/QA.md#thử-trên-hai-máy-riêng), [fix one translation](https://github.com/JameSteven404/meme-duel/issues/new?template=dich-thuat.md) or [identify a meme’s source](https://github.com/JameSteven404/meme-duel/issues/new?template=nguon-anh.md). Want to try a new effect? Use [Meme Duel Studio](studio/README.en.md) to draft a proposal. The maintainers test interactions and make the final balance decisions.

<img src="docs/community/field-sets.jpg" width="640" alt="The Field sets screen showing Turbo, Lân, Mực and Luna on their themed stands">

[Quick start](docs/rust/CHOI-NGAY.md) · [Rules in Vietnamese](docs/rust/LUAT.md) · [Roadmap](docs/rust/LO-TRINH.md) · [Verification](docs/rust/QA.md) · [Project map](docs/BAN-DO.md)

## Try it

**On Windows**, download the Meme-Duel-Windows-x64 ZIP from the latest release. Select **Extract All** and wait until extraction finishes. Run **MemeDuel.exe** beside **UnityPlayer.dll**. If Windows reports a missing DLL, [check the extracted folder](docs/rust/CHOI-NGAY.md#khi-windows-báo-thiếu-unityplayerdll). You can play without installing Rust or Unity. Both players need the same version for LAN.

**New to Meme Duel?** In the main menu, choose **VI · Tiếng Việt → English** and then **HOW TO PLAY**. Work through [15 lessons and 39 practice steps](docs/rust/HUONG-DAN-CHOI.md) across three levels, from Basics to Combos and Advanced. If you make a mistake, try the step again. Press `H` to toggle hints or `Esc` to return to the lesson list. The game remembers your current step.

The `main` branch includes **929 playable cards**, 35 starter decks, [four additional decks with verified local artwork](docs/rust/BON-BO.md), three AI difficulties and eight story episodes. The collection has one legal replay for every card, including entries awaiting art. The reference index keeps four retired codes alongside the active set, for a total of 933 records. In the Windows game, open **Kho bài → Phóng to → Xem trên sân** to watch one. Search by original meme name in **Kho bài → Gốc meme** to see why a match was made. Use **Đấu tự do → Học cách đánh** for a guided deck opening or **Chơi cốt truyện** for story mode. Press `H` for a hint and `Enter` to confirm it.

**Xem triệu hồi** shows 19 scenes from real matches. Summons show the card itself or its artwork in 2D.

In **version 0.2.0**, open [Companions](docs/rust/LINH-THU.md) to choose one of eight 3D companions. **Originals** lists the first four. **Field sets** adds one for each of the four themes. Select **Equip full set** or pair any companion with any field. Each half of the 3D board uses one of four stands to match that side’s theme.

Try a local AI match or use [Đấu với bạn](docs/rust/LAN.md) on a private network. Two Windows clients and a WSL Linux host paired with a Windows client have been tested on one PC. A match on two separate physical machines is still unverified. The [TypeScript prototype](design/) runs separately with `npm ci` and `npx vite design`. Its rules, saves and networking are independent.

Open **Doi-chieu-meme.html** next to the Windows player to compare a card with its [meme references](arena/data/meme-review.json). The page tracks the identity of the meme and the quality of the picture match separately. Use **Xem triệu hồi → Clip X1 của bạn** in the Windows player to [preview and cue your own X1 MP4](docs/rust/CLIP-X1.md) for one session. Open **Gom-anh.html** for numbered replacements or to prepare one ZIP. Neither page submits files to a server.

Run `node scripts/arena/balance-book.mjs` and open `arena/out/guide/Can-bang.html` for the [35-deck comparison](docs/rust/DOI-CHIEU-BOT.md). Filter by opponent, compare bot levels or inspect how a one-card swap affects the six-piece win rate. The offline viewer and notes are in Vietnamese.

### Find the original six pieces

Search **Kẻ Nhảy Múa** or **Vũ Công Người Brazil** to see X1–X6 under their current names. **Ricardo Milos** also finds the equipment card US18. Only distinct X1–X6 codes in your hand and face up on your field count towards the win. Open **Xem triệu hồi → Xem Phá Phong Ấn** to review the ending with all six original prints.

The **Đã khớp** filter includes 649 active cards with a verified meme and a matching image. Another 133 need an image. The [numbered intake guide](docs/rust/NHAN-ANH.md) explains how to group originals and source notes into a single ZIP.

## Make a proposal

[Meme Duel Studio](studio/README.en.md) is a standalone offline editor. Compare a draft with its original, play paired bot trials in Rust and export a proposal for developer review. The public build leaves the art slot open for local files. Include evidence of the real meme and its reuse.

## Work on the rules

Stable Rust and Cargo are sufficient for these checks.

```sh
cargo test --locked -p meme-duel-core
cargo run --locked --release -p meme-duel-core --example album_lines -- --check
```

## Build a Windows player

Use Windows x64, PowerShell, Rust, Node.js 24 or later, Unity Editor **6000.3.30f1** and its Windows build support. Close this project in the Editor before running the batch build. From the repository root, run

```powershell
npm ci
npx playwright install chromium
.\scripts\arena\build.ps1
.\arena\out\Windows\MemeDuel.exe
```

Pass `-Unity 'path-to-Unity.exe'` for a nonstandard installation. `-StageOnly` prepares the native libraries, printed cards and assets without launching the Editor. To distribute a test build, run `.\scripts\arena\build.ps1 -ReleaseZip`. It checks a fresh staging directory and creates `arena/out/Meme-Duel-Windows.zip`. Extract the entire ZIP on each target machine. Compare the **BẢN** codes before starting a LAN match. `Choi-ngay.html` contains the offline guide.

## Source map

| Area | Entry points |
|---|---|
| Legal actions, effects, privacy and AI | [Rust core](arena/core/src/) · [Effects](arena/core/src/skills.rs) · [Private views](arena/core/src/view.rs) · [AI](docs/rust/BOT.md) |
| Card data, deck design and balance | [Assignments](arena/data/rules.tsv) · [Decks](arena/data/presets.json) · [Strategies](arena/data/strategy.tsv) · [Benchmark](docs/rust/CAN-BANG.md) |
| Game client | [Unity](unity/MemeDuel/Assets/Scripts/) · [Blender](arena/blender/) · [Visual identity](arena/brand/) |
| Performance and LAN | [Measurements](docs/rust/HIEU-NANG-KHO.md) · [Tools](docs/rust/REFRAME-TOI-UU.md) · [LAN](docs/rust/LAN.md) · [Internet rooms](docs/rust/CHOI-VOI-BAN.md) |
| Assets | [Image checks](scripts/images/README.md) · [Print layouts](arena/print/) · [Credits](docs/rust/credit/Ghi-cong.md) |

## Community

[Send an idea or a bug report](https://github.com/JameSteven404/meme-duel/issues/new/choose). The community can propose cards and effects. Maintainers test interactions and choose the final competitive values. See the [contributor guide](CONTRIBUTING.en.md). Keep private saves, identifying data and room codes out of public reports. For credit corrections or takedowns, include the card code and source.

Project code and writing are distributed under [GNU AGPL v3](LICENSE). Fonts and images have separate credits and terms. This independent community project is unaffiliated with Konami and Yu-Gi-Oh!.
