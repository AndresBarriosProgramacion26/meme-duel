# Meme Duel Studio

The default view covers 929 playable cards. Choose **Tạm rút** or enter BR-12, BR-13, N4 or N22 to see four retired records. They have no active preset for bot trials.

Search for **Kẻ Nhảy Múa** or `ke nhay mua` to see the six X1–X6 seals. A full former title such as **Tay Phải của Kẻ Nhảy Múa** finds X2 alone. Search for **Ricardo Milos** to include the separate equipment card US18. Under **Đề xuất**, check meme evidence and picture fit independently. Expand **Hồ sơ cũ và ghi công ảnh** to see the former title. Only X1 lists **Dancin · Tham chiếu X1** as its video reference. Links open on request. The Windows client can [cue your own local MP4](../docs/rust/CLIP-X1.md).

[Vietnamese guide](README.md) · [Contributing](../CONTRIBUTING.en.md)

Open **Meme-Duel-Studio.html** after extracting the archive. It runs offline in a browser with WebAssembly and Web Workers. It keeps drafts in memory until you save them. No game installation or web server is required.

1. Search for `MM-01` in **Kho bài**. Edit attack in **Lá bài** and compare **Gốc** (original) with **Bản thử** (draft). In **Hiệu ứng**, search effects and choose a compatible route. A change of type can require other adjustments. Review the suggested values before applying them.
2. In **Đấu thử**, select a deck containing the card and an opponent. Every seed runs both starting orders on each version. Each copy of the selected code changes in your deck only. Check the games in which the bots actually used the card, read the paired logs and try other opponents. A small sample is exploratory.
3. To propose a new meme, pick a suitable template and select **Đề xuất lá mới**. Provide the original meme name, a public example of community reuse, its context and a reason for the change. Uploads remain on your machine. **Căn ảnh** saves positioning and a digest of the original image. Keep it separately. Provide attribution and usage terms for any art you submit.
4. **Lưu nháp** (Ctrl + S) saves a draft. **Mở tệp** (Ctrl + O) opens one. **Xuất đề xuất** exports a review packet. You decide where to share it. The development team still reviews rules, identity, image rights, and balance.

Drafts can keep unfinished numeric fields and shuffle seeds. Reopen these drafts in the same Studio build. Complete the fields before testing or exporting a proposal. Verify that the JSON download finished before closing the tab.

**MỚI** marks proposals awaiting a code. The source record belongs to the template. Studio flags known meme names and byte-identical files for review. Explain any differences if you propose a variant. Replacing or removing an image clears its credit. Reframing the same file preserves the credit.

A trial replaces an existing code one for one. The template's ID, family and material restrictions still apply. Only built-in effects run. Proposed new mechanics remain notes. Nineteen codes with dedicated rules, including the six seal pieces, accept notes only.

From the repository root, use Node 24+, stable Rust and the `wasm32-unknown-unknown` target. Put toolchains and build caches on the data drive.

```sh
npm ci
npm run studio -- --zip
cargo test --locked --release --manifest-path studio/sim/Cargo.toml
node studio/sim/tests/wasm.mjs --all
node studio/test/packet.mjs
npx playwright install chromium-headless-shell
node studio/test/browser.mjs
```

The portable package is `arena/out/Meme-Duel-Studio.zip`. The optional `--art` build uses locally staged game art for internal checks. Review artwork permissions before distributing any copy. Use `--offline` when Cargo prerequisites are already available.

Both Studio and the reviewer flag exact matches against registered WebP files and printed JPEGs. Run `node studio/art-index.mjs --check` to check the source fingerprints without the Art directory. After approving an image change, [rebuild the prints and refresh the index](README.md#kiểm-tra-ảnh-đã-dùng). Name-only edits and prose-only suggestions leave gameplay unchanged. Their trials serve as controls.

Maintainers can replay `node studio/review.mjs De-xuat-MM-01.json` with an optional second path to verify the image digest. A different WASM build requires explicit `--recheck` and records both fingerprints. The tool accepts bounded data, rejects duplicate or unexpected fields, and runs the Rust simulation again. It cannot merge a card or approve a change. Include independent tests and maintainer review before shipping.
