# Contributing to Meme Duel

<!-- languages -->
[Tiếng Việt](CONTRIBUTING.md) · **English** · [日本語](docs/i18n/ja/CONTRIBUTING.md) · [한국어](docs/i18n/ko/CONTRIBUTING.md) · [简体中文](docs/i18n/zh-Hans/CONTRIBUTING.md) · [繁體中文](docs/i18n/zh-Hant/CONTRIBUTING.md) · [Español (Latinoamérica)](docs/i18n/es-419/CONTRIBUTING.md) · [Português (Brasil)](docs/i18n/pt-BR/CONTRIBUTING.md) · [Français](docs/i18n/fr/CONTRIBUTING.md) · [Deutsch](docs/i18n/de/CONTRIBUTING.md) · [Italiano](docs/i18n/it/CONTRIBUTING.md)
<!-- /languages -->

[Get started](README.en.md) · [Rules in Vietnamese](docs/rust/LUAT.md)

A suggestion can be one line of dialogue, a counterexample to a rule or an entirely new card. You can [open a proposal](https://github.com/JameSteven404/meme-duel/issues/new?template=de-xuat-la-bai.md) in English or Vietnamese. Use the code printed on a card so others can identify it across translations.

## Open the standalone editor

[Meme Duel Studio](studio/README.en.md) lets you edit a template and replay paired bot games offline. For a new meme, include the original name, an example of community reuse and a way to respond to the card. Attach the exported JSON to your proposal. Keep private clips and art of uncertain origin out of public submissions. Maintainers can use `node studio/review.mjs packet.json` on a trusted checkout.

### Check the original meme first

Search its earlier printed name and its common international name. **Kẻ Nhảy Múa** finds X1–X6. **Ricardo Milos** also finds US18. For a rename, keep the card ID, picture and replay compatibility. Include the original title in [search aliases](arena/data/print-aliases.json). Check accented and plain text queries as well as the individual codes.

Include a source for the original and an example of community reuse. Mention the timestamp and the recognizable detail to preserve. Leave the art slot open while the right file is missing. You can collect several originals with [the numbered intake tool](docs/rust/NHAN-ANH.md). Local ZIP export and editing in Studio keep files on your computer.

## From idea to official card

1. **Find the closest match** in the collection or the [code list](arena/data/rules.tsv). If a meme already exists, describe a specific improvement. You can also experiment with a new card as a draft.
2. **Describe one playable turn.** Include the card type, trigger, cost, targets, resolution, frequency limit and what happens when a target disappears. Suggest a combo and a way to interrupt it. Suggested stats are optional.
3. **Test in isolation.** Submit the draft, reference and a repeatable example. Art can come later. If a new effect needs code, explain what existing skills cannot express.
4. **The development team decides balance.** Rules maintainers check both starting orders, duplicates, loops, hidden information and lopsided matchups. Record version, opponents, number of games, seeds and a comparison with the [existing benchmark](docs/rust/CAN-BANG.md). A few bot wins are weak evidence.
5. **Promote through a reviewed change.** Maintainers review the actual data changes and tests. Drafts, simulation results and attachments never update the official game automatically. Preserve identifiers, describe rollback and check old saves.

Example of a testable proposal

> When another monster of the same family leaves the field in battle, pay 500 LP to bring a Level 3 or lower monster back from your discard pile in defense. Once per card name per turn. If the target moves before resolution, summon nothing. This supplies material for a later summon. The other player can move the target in response.

## Artwork and community standards

- Humor should travel across cultures. Avoid jokes based on race, ethnicity or slavery and content that demeans groups.
- Do not target private individuals or invent stories about public figures. Avoid making fun of victims, turning criminal charges into punchlines or encouraging crime.
- Exclude pornography, real gore and private photos. Send only material you can share. When rights are unclear, submit a source link and description. Credit the creator, original page, terms and edits. Corrections and removal requests can identify the artwork by card code.
- Preserve the original file, face, text and punchline. Suggest a focal point within a square. Avoid redrawing the subject, stretching or blurring the sides. See the [art review notes](scripts/images/README.md).

## Development

Create a branch from the latest `main` and target `main` in your pull request. The web prototype has independent rules. Keep each change independently testable and reversible.

| Area | Start here |
|---|---|
| Effects, types, costs | [Assignments](arena/data/rules.tsv), [skills](arena/core/src/skills.rs), [resolution](arena/core/src/resolve.rs). Cover legal, rejected and responding actions. |
| Presets and bots | [Decks](arena/data/presets.json), [strategy](arena/data/strategy.tsv), [bot design](docs/rust/BOT.md). Reuse opponents, seeds and starting orders. |
| Matches, saves, networking | [Private views](arena/core/src/view.rs), [room model](arena/room/README.md). Keep rules deterministic. Each bot and remote player may see only their own hand. |
| Presentation | [Client](unity/MemeDuel/Assets/Scripts/Client/), [2D art](unity/MemeDuel/Assets/Scripts/Illustrations/). Check small windows, reduced motion and mute. Remove personal data from screenshots. |
| Web | [Sources](src/), [tests](tests/). Use strict TypeScript. Keep the rules in `src/engine/` independent of the DOM, networking and `Math.random`. |

Run the relevant checks from the repository root. Stable Rust and Cargo are enough for rules work. See the [Windows build instructions](README.en.md).

```sh
cargo fmt --all -- --check
cargo clippy --locked --workspace --all-targets -- -D warnings
cargo test --locked --workspace --release
cargo run --release --locked -p meme-duel-core --example album_lines -- --check
```

Shared data and web checks use Node.js 24 or newer. The image tests also require `ffmpeg` and `ffprobe` on PATH.

```sh
npm ci
node scripts/arena/export.mjs --check
node scripts/arena/sources.mjs --inputs-only
node --test scripts/images/*.test.mjs
npm run typecheck
npm test
```

Include Unity `.meta` files. Regenerate derived files from their sources. Keep experiments in `arena/local/` and builds in `arena/out/`. Do not commit secrets, invitation codes, personal saves, unlicensed assets or logs containing private paths.

## Check your change

[Choose the relevant checks](docs/rust/QA.md). For collection changes, compare an immediate first open with one after the menu settles. For LAN changes, test as host and guest, interrupt the connection and state whether the two players used separate physical devices.

For translations, keep the Vietnamese button labels next to their explanations and preserve the commands in the English guide. Run `node scripts/arena/community-docs.mjs` to check links. Add `--write` to update the language switchers after adding a translation.

## Reports and review

[Report bugs](https://github.com/JameSteven404/meme-duel/issues/new?template=bao-loi.md) with the version, card codes, decks, reproduction steps and expected result. For sensitive reports, use private reporting in Security if available. Limit public descriptions to the general impact. Include commands, limitations and a verification plan with each PR. Code and writing follow the [project license](LICENSE). Check separate terms for fonts, artwork and audio.
