# 参与 Meme Duel 的开发

<!-- languages -->
[Tiếng Việt](../../../CONTRIBUTING.md) · [English](../../../CONTRIBUTING.en.md) · [日本語](../ja/CONTRIBUTING.md) · [한국어](../ko/CONTRIBUTING.md) · **简体中文** · [繁體中文](../zh-Hant/CONTRIBUTING.md) · [Español (Latinoamérica)](../es-419/CONTRIBUTING.md) · [Português (Brasil)](../pt-BR/CONTRIBUTING.md) · [Français](../fr/CONTRIBUTING.md) · [Deutsch](../de/CONTRIBUTING.md) · [Italiano](../it/CONTRIBUTING.md)
<!-- /languages -->

[快速上手](README.md) · [游戏规则（越南语）](../../../docs/rust/LUAT.md)

一句台词、一个能说明规则问题的反例，甚至一张全新的卡，都可以成为提案。欢迎用英语或越南语[提交提案](https://github.com/JameSteven404/meme-duel/issues/new?template=de-xuat-la-bai.md)。请注明卡面上印的编号，方便不同语言的玩家找到同一张卡。

## 打开独立编辑器

[Meme Duel Studio](../../../studio/README.en.md) 支持离线编辑卡牌模板，并在相同条件下重现两组 AI 对战。通过 **Đề xuất lá mới**（提议新卡）引入新梗时，请写出它原来的名称、社区再次使用它的例子，以及对手可以如何应对这张卡。请将导出的 JSON 文件附在提案中。个人视频和来源不明的图片请勿公开提交。维护者可在从可信来源检出的代码目录中运行 `node studio/review.mjs packet.json` 进行审核。

### 先核对原梗

请分别搜索旧卡名和国际上常用的梗名。搜索 **Kẻ Nhảy Múa** 会找到 X1–X6，搜索 **Ricardo Milos** 还会找到 US18。修改卡名时，请保留卡牌 ID 和原图，确保旧对局仍可回放。将旧卡名加入[搜索别名列表](../../../arena/data/print-aliases.json)，分别用带越南语附加符号的写法、去掉符号的写法和各张卡的编号测试搜索。

请附上原始出处和一个社区复用的例子。如果来源是视频，请标明具体时间点，并说明卡面上要保留哪些能让人认出这个梗的细节。在找到合适的原图之前，请将图片栏留空。可以用[按编号收集图片的工具](../../../docs/rust/NHAN-ANH.md)一次整理多个原始文件。在 Studio 中编辑和将文件导出为 ZIP 都在你的电脑上完成。

## 从创意到正式卡牌

1. **寻找最接近的卡牌。** 在 **Kho bài**（卡库）或[编号列表](../../../arena/data/rules.tsv)中查找。如果已经收录了同一个梗，请具体说明希望改进的地方和适用场景。也可以先以草案形式试做一张新卡。
2. **写出一个实际能打出的回合。** 说明卡牌类型、发动条件、费用、对象、结算过程、使用次数限制，以及对象消失时如何处理。举出一种连招并说明对手如何打断。可以暂不填写建议数值。
3. **单独测试。** 提交草案、参考资料和能复现该场景的操作步骤。卡图可以之后再补。如果新效果需要额外编写代码，请解释现有效果无法实现哪一部分。
4. **由开发团队决定平衡性。** 规则维护者会交换先后手进行测试，检查同名卡重复使用、循环、隐藏信息和明显一边倒的卡组对局。请记录版本、对手卡组、对局数、随机种子，以及与[现有基准测试](../../../docs/rust/CAN-BANG.md)的对比结果。只赢了几局 AI 对战还不足以下结论。
5. **审核通过后正式加入。** 维护者会审核实际的数据修改和测试。草案、模拟结果和附件都不会自动改动正式游戏。请保留原有标识符，说明如何回滚，并检查旧存档。

### 可实际测试的提案例子

> 另一只同系列的怪兽因战斗离场时，可以支付 500 LP，以自己墓地中一只等级为 3 或以下的怪兽为对象，将其以守备表示召唤。同一卡名每回合只能使用一次。若对象在结算前离开墓地，则不召唤任何怪兽。这个效果可以为下一次召唤准备素材。对手可以在效果发动后将对象移出墓地来阻止召唤。

## 图片与社区规范

- 尽量选择不同文化背景的玩家都能理解的笑点。避免拿种族、族裔或奴隶制开玩笑，也不要贬低特定群体。
- 不要针对普通个人，也不要编造公众人物的故事。避免嘲笑受害者、拿刑事指控当笑点或鼓励犯罪。
- 请勿提交色情内容、真实血腥画面或私人照片。只提交你有权分享的素材。权利归属不明确时，请提供来源链接和描述。注明创作者、原始页面、使用条款和修改内容。要求更正或移除图片时，可以用卡牌编号指明具体图片。
- 保留原文件，确保面部、文字和关键笑点完整可见。请建议正方形画框中应突出的位置。避免重画主体、拉伸图片或用模糊的边缘填满画框。参阅[图片审核说明](../../../scripts/images/README.md)。

## 开发

请从最新的 `main` 创建分支，并在拉取请求（PR）中将目标分支设为 `main`。网页原型采用独立的规则。请确保每项修改都能单独测试和回滚。

| 模块 | 参考入口与检查要点 |
|---|---|
| 效果、类型与费用 | 查看[卡牌配置](../../../arena/data/rules.tsv)、[技能](../../../arena/core/src/skills.rs)和[效果结算](../../../arena/core/src/resolve.rs)。测试合法操作、应被拒绝的操作和响应对手的操作。 |
| 预组卡组与 AI | 查看[卡组](../../../arena/data/presets.json)、[策略](../../../arena/data/strategy.tsv)和[对战 AI 设计](../../../docs/rust/BOT.md)。比较时保持对手、随机种子和先后手顺序一致。 |
| 对局、存档与联网 | 查看[各玩家可见的信息](../../../arena/core/src/view.rs)和[房间模型](../../../arena/room/README.md)。保证相同的种子和操作会产生相同的结果。AI 和远程玩家都只能看到自己的手牌内容。 |
| 画面与演出 | 查看[客户端](../../../unity/MemeDuel/Assets/Scripts/Client/)和[2D 插画](../../../unity/MemeDuel/Assets/Scripts/Illustrations/)。测试小窗口、减少动态效果和静音设置。分享截图前请清除个人信息。 |
| 网页版 | 查看[源码](../../../src/)和[测试](../../../tests/)。使用 TypeScript 严格模式，确保 `src/engine/` 中的规则不依赖 DOM、网络或 `Math.random`。 |

在仓库根目录运行相关检查。修改规则只需稳定版 Rust 和 Cargo。另请参阅[Windows 版构建说明](README.md)。

```sh
cargo fmt --all -- --check
cargo clippy --locked --workspace --all-targets -- -D warnings
cargo test --locked --workspace --release
cargo run --release --locked -p meme-duel-core --example album_lines -- --check
```

共享数据和网页版的检查需要 Node.js 24 或更高版本。测试图片还需要在 PATH 中配置 `ffmpeg` 和 `ffprobe`。

```sh
npm ci
node scripts/arena/export.mjs --check
node scripts/arena/sources.mjs --inputs-only
node --test scripts/images/*.test.mjs
npm run typecheck
npm test
```

提交时请包含 Unity 的 `.meta` 文件。自动生成的文件应从源文件重新生成。实验文件放在 `arena/local/`，构建产物放在 `arena/out/`。请勿提交密钥、邀请码、个人存档、未经授权的素材或包含私人路径的日志。

## 提交前自查

请[根据改动选择相应的检查](../../../docs/rust/QA.md)。若修改了卡库，请比较启动后立即打开卡库与等待菜单加载稳定后再打开的表现。若修改了局域网功能，请分别以房主和加入者的身份测试，中途断开连接再重连，并注明两名玩家是否使用了两台独立的实体设备。

翻译时，请在说明旁保留越南语按钮名称，命令与英文版保持一致。运行 `node scripts/arena/community-docs.mjs` 检查链接。添加新语言后，附加 `--write` 参数即可更新语言切换菜单。

## 问题反馈与审核

[报告问题](https://github.com/JameSteven404/meme-duel/issues/new?template=bao-loi.md)时，请附上版本、卡牌编号、卡组、复现步骤和预期结果。如果涉及敏感信息且 Security 中提供了私密报告功能，请通过该功能提交，公开内容只概述影响。每个 PR 都应列出执行过的命令、验证范围的局限和后续验证计划。代码和文字内容适用[项目许可协议](../../../LICENSE)。字体、图片和音频的使用条款请分别确认。
