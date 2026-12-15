# Meme Duel

[Tiếng Việt](README.md) · English · [Contributing](CONTRIBUTING.en.md) · [Rules in Vietnamese](docs/rust/LUAT.md)

Summon Mèo “Hả?”, bring out Mèo Xoay Vòng Vòng, then use both to summon Hoàng Thượng and buff the rest of the team. Meme Duel is a Vietnamese-language community card game built around global Internet jokes.

## Try it

The `rust/arena` branch includes **929 playable cards**, 35 starter decks, [four additional decks with verified local artwork](docs/rust/BON-BO.md), three AI difficulties and eight story episodes. The collection has one legal replay for every card, including entries awaiting art. The reference index keeps four retired codes alongside the active set, for a total of 933 records. In the Windows game, open **Kho bài → Phóng to → Xem trên sân** to watch one. Search by original meme name in **Kho bài → Gốc meme** to see why a match was made. Use **Đấu tự do → Học cách đánh** for a guided deck opening or **Chơi cốt truyện** for story mode. Press `H` for a hint and `Enter` to confirm it.

**Xem triệu hồi** shows 19 scenes from real matches. The board and four companions are 3D. The summon is a 2D presentation of the actual card or its art. Try a local AI match or use [Đấu với bạn](docs/rust/LAN.md) on a private network. Two Windows clients and a WSL Linux host paired with a Windows client have been tested on one PC. A match on two separate physical machines is still unverified. The [TypeScript prototype](design/) runs separately with `npm ci` and `npx vite design`. Its rules, saves and networking are independent.

Open **Doi-chieu-meme.html** next to the Windows player to compare a card with its [meme references](arena/data/meme-review.json). The page tracks the identity of the meme and the quality of the picture match separately. Use **Xem triệu hồi → Clip X1 của bạn** in the Windows player to [preview and cue your own X1 MP4](docs/rust/CLIP-X1.md) for one session. Open **Gom-anh.html** for numbered replacements or to prepare one ZIP. Neither page submits files to a server.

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
.\scripts\arena\build.ps1 -ReleaseZip
.\arena\out\Windows\MemeDuel.exe
```

Pass `-Unity 'path-to-Unity.exe'` for a nonstandard installation. `-StageOnly` prepares the native libraries, printed cards and assets without launching the Editor. Extract the entire `arena/out/Meme-Duel-Windows.zip` on the target machine. `Choi-ngay.html` contains the offline guide.

## Source map

| Area | Entry points |
|---|---|
| Legal actions, effects, privacy and AI | [Rust core](arena/core/src/) · [Effects](arena/core/src/skills.rs) · [Private views](arena/core/src/view.rs) · [AI](docs/rust/BOT.md) |
| Card data, deck design and balance | [Assignments](arena/data/rules.tsv) · [Decks](arena/data/presets.json) · [Strategies](arena/data/strategy.tsv) · [Benchmark](docs/rust/CAN-BANG.md) |
| Game client | [Unity](unity/MemeDuel/Assets/Scripts/) · [Blender](arena/blender/) · [Visual identity](arena/brand/) |
| Assets | [Image checks](scripts/images/README.md) · [Print layouts](arena/print/) · [Credits](docs/rust/credit/Ghi-cong.md) |

## Community

[Send an idea or a bug report](https://github.com/JameSteven404/meme-duel/issues/new/choose). The community can propose cards and effects. Maintainers test interactions and choose the final competitive values. See the [contributor guide](CONTRIBUTING.en.md). Keep private saves, identifying data and room codes out of public reports. For credit corrections or takedowns, include the card code and source.

Project code and writing are distributed under [GNU AGPL v3](LICENSE). Fonts and images have separate credits and terms. This independent community project is unaffiliated with Konami and Yu-Gi-Oh!.
