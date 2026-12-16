# Meme Duel

<!-- languages -->
[Tiếng Việt](../../../README.md) · [English](../../../README.en.md) · [日本語](../ja/README.md) · [한국어](../ko/README.md) · **简体中文** · [繁體中文](../zh-Hant/README.md) · [Español (Latinoamérica)](../es-419/README.md) · [Português (Brasil)](../pt-BR/README.md) · [Français](../fr/README.md) · [Deutsch](../de/README.md) · [Italiano](../it/README.md)
<!-- /languages -->

[下载 Windows 64 位版](https://github.com/JameSteven404/meme-duel/releases/latest) · [试玩网页原型](https://jamesteven404.github.io/meme-duel/home.html) · [参与贡献](CONTRIBUTING.md) · [游戏规则（越南语）](../../../docs/rust/LUAT.md) · [开发路线图](../../../docs/rust/LO-TRINH.md) · [测试指南](../../../docs/rust/QA.md) · [项目结构](../../../docs/BAN-DO.md)

召唤 Mèo “Hả?”，把 Mèo Xoay Vòng Vòng 带上场，再用这两只猫作素材召唤 Hoàng Thượng，就能提升其他猫咪的攻击力。Meme Duel 是一款由社区共同开发的卡牌游戏，收录了来自世界各地的网络梗。

## 开始试玩

将 Windows 版 ZIP 压缩包完整解压后，打开解压目录中的 **MemeDuel.exe**。在主菜单顶部点击 **VI · Tiếng Việt**，然后选择 **简体中文**。游戏会记住你的语言设置。

**第一次玩？** 在 Windows 版主菜单中选择 **玩法教学**。[15 节课，共 39 个练习步骤](../../../docs/rust/HUONG-DAN-CHOI.md)，分为 **基础**、**配合** 和 **进阶** 三个级别。选错了可以立即重试。按 `H` 显示或隐藏提示，按 `Esc` 返回课程列表。游戏会记住当前步骤，方便下次继续练习。

`main` 分支提供 **929 张可用卡牌**、35 套预组卡组和[另外 4 套已逐张核对配图的卡组](../../../docs/rust/BON-BO.md)，另有 3 档 AI 难度和 8 集剧情。卡库为每张卡提供一段符合规则的实战演示，包括仍在等待配图的卡牌。资料库还保留了 4 张暂停使用的卡牌编号，共有 933 条记录。

在 Windows 版中，打开 **Kho bài → Phóng to → Xem trên sân**（卡库 → 放大 → 查看场上演示）即可观看回放。按原梗名称搜索，再打开 **Kho bài → Gốc meme**（卡库 → 梗的出处），就能查看认定依据。选择 **Đấu tự do → Học cách đánh**（自由对战 → 学习打法）跟着提示练习卡组的起手操作，或选择 **Chơi cốt truyện**（剧情模式）体验故事。按 `H` 键查看提示，按 `Enter` 键确认并执行推荐操作。

**Xem triệu hồi**（查看召唤演出）收录了 19 段来自实际对局的场景。召唤演出以 2D 形式展示卡面或插画。

打开[灵兽](../../../docs/rust/LINH-THU.md)，可从 8 只 3D 灵兽中任选一只。「初始灵兽」里有 4 只，「场地套装」里另有 4 只，每个主题各 1 只。选择「使用整套」可同时装备灵兽和配套场地，也可以自由搭配。底座共有 4 款，3D 对战场地的两侧各按自己的场地主题显示对应的底座。

你可以在本机与 AI 对战，也可以在专用局域网中选择 [Đấu với bạn](../../../docs/rust/LAN.md)（与好友对战）。目前已在同一台电脑上测试两种连接方式，一种是两个 Windows 客户端互连，另一种是由 WSL 中的 Linux 主机开房、Windows 客户端加入。两台独立实体电脑之间的对战仍有待验证。

[TypeScript 原型](../../../design/)可单独运行，依次执行 `npm ci` 和 `npx vite design` 即可。它的规则、存档和联网功能均独立于 Windows 版。

打开 Windows 游戏主程序旁的 **Doi-chieu-meme.html**，可以将卡牌与[梗的参考资料](../../../arena/data/meme-review.json)逐一对照。页面分别记录是否已认出具体的梗，以及卡图与原梗的吻合程度。在 Windows 版中选择 **Xem triệu hồi → Clip X1 của bạn**（查看召唤演出 → 我的 X1 视频），即可[预览本机的 X1 MP4 并标记动作时点](../../../docs/rust/CLIP-X1.md)。设置只在本次运行期间有效。要按编号选择替换图片或打包成一个 ZIP 文件，请打开 **Gom-anh.html**。这两个页面都不会把文件上传到服务器。

执行 `node scripts/arena/balance-book.mjs` 后打开 `arena/out/guide/Can-bang.html`，即可查看[35 套卡组的对比结果](../../../docs/rust/DOI-CHIEU-BOT.md)。你可以按对手筛选，比较不同难度的 AI，或查看替换一张卡后，集齐六块碎片取胜的概率有何变化。离线查看器和说明均为越南语。

### 找齐最初的六块碎片

搜索 **Kẻ Nhảy Múa** 或 **Vũ Công Người Brazil**，即可看到以现用卡名显示的 X1–X6。搜索 **Ricardo Milos** 还会找到装备卡 US18。达成胜利条件需要集齐 X1–X6 六个不同的编号，只计算自己手牌中和自己场上以表侧表示存在的卡。选择 **Xem triệu hồi → Xem Phá Phong Ấn**（查看召唤演出 → 查看封印解除），可以重温六张原版卡面同时出现的获胜场景。

选择 **Đã khớp**（已核对），可以筛出 649 张已确认原梗且图片吻合的可用卡牌。另有 133 张卡仍需配图。[按编号提交图片的指南](../../../docs/rust/NHAN-ANH.md)介绍了如何将原图和来源说明打包成一个 ZIP 文件。

## 提交卡牌提案

[Meme Duel Studio](../../../studio/README.en.md) 是一款可独立运行的离线编辑器。你可以将草案与原卡对照，用 Rust 在相同条件下分别进行 AI 对战，再导出提案供开发团队审核。公开版预留空白图片栏，方便选择本机文件。请附上能证明这个梗确实存在的资料，以及社区再次使用它的实例。

## 验证游戏规则

只需稳定版 Rust 和 Cargo 即可执行以下检查。

```sh
cargo test --locked -p meme-duel-core
cargo run --locked --release -p meme-duel-core --example album_lines -- --check
```

## 构建 Windows 版

请准备 Windows x64、PowerShell、Rust、Node.js 24 或更高版本、Unity Editor **6000.3.30f1** 和相应的 Windows 构建支持模块。批量构建前，请先在 Unity 编辑器中关闭本项目。然后在仓库根目录执行以下命令。

```powershell
npm ci
npx playwright install chromium
.\scripts\arena\build.ps1
.\arena\out\Windows\MemeDuel.exe
```

如果 Unity 安装在非默认位置，请传入 `-Unity 'path-to-Unity.exe'`。使用 `-StageOnly` 可在不启动编辑器的情况下准备原生库、卡面和游戏资源。

要分发测试版，请执行 `.\scripts\arena\build.ps1 -ReleaseZip`。脚本会在新建的打包目录中检查文件，然后生成 `arena/out/Meme-Duel-Windows.zip`。在每台目标电脑上完整解压 ZIP，开始局域网对战前请核对双方的 **BẢN**（版本）代码是否一致。离线指南见 `Choi-ngay.html`。

## 源码与资料导航

| 模块 | 参考入口 |
|---|---|
| 合法操作、卡牌效果、隐藏信息与 AI | [Rust 核心](../../../arena/core/src/) · [效果](../../../arena/core/src/skills.rs) · [各玩家可见的信息](../../../arena/core/src/view.rs) · [AI](../../../docs/rust/BOT.md) |
| 卡牌数据、卡组设计与平衡 | [卡牌配置](../../../arena/data/rules.tsv) · [卡组](../../../arena/data/presets.json) · [策略](../../../arena/data/strategy.tsv) · [基准测试](../../../docs/rust/CAN-BANG.md) |
| 游戏客户端 | [Unity](../../../unity/MemeDuel/Assets/Scripts/) · [Blender](../../../arena/blender/) · [视觉识别设计](../../../arena/brand/) |
| 性能与局域网 | [实测结果](../../../docs/rust/HIEU-NANG-KHO.md) · [工具](../../../docs/rust/REFRAME-TOI-UU.md) · [局域网对战](../../../docs/rust/LAN.md) · [互联网房间](../../../docs/rust/CHOI-VOI-BAN.md) |
| 素材 | [图片检查](../../../scripts/images/README.md) · [卡面排版](../../../arena/print/) · [署名信息](../../../docs/rust/credit/Ghi-cong.md) |

## 社区

欢迎[提交想法或报告问题](https://github.com/JameSteven404/meme-duel/issues/new/choose)。社区成员可以提议新卡和效果，维护者负责测试卡牌之间的互动，并敲定竞技对战中的数值。详情请参阅[贡献指南](CONTRIBUTING.md)。公开报告中请勿包含个人存档、身份信息或房间码。申请更正署名或下架图片时，请提供卡牌编号和来源。

项目代码和文字内容按照 [GNU AGPL v3](../../../LICENSE) 许可协议发布。字体和图片另有署名和使用条款。Meme Duel 是一个独立的社区项目，与 Konami 和《游戏王》没有隶属或合作关系。
