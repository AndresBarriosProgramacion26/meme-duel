# Meme Duel

<!-- languages -->
[Tiếng Việt](../../../README.md) · [English](../../../README.en.md) · [日本語](../ja/README.md) · [한국어](../ko/README.md) · [简体中文](../zh-Hans/README.md) · [繁體中文](../zh-Hant/README.md) · [Español (Latinoamérica)](../es-419/README.md) · [Português (Brasil)](../pt-BR/README.md) · [Français](../fr/README.md) · **Deutsch** · [Italiano](../it/README.md)
<!-- /languages -->

[Für Windows (64 Bit) herunterladen](https://github.com/JameSteven404/meme-duel/releases/latest) · [Webprototyp ausprobieren](https://jamesteven404.github.io/meme-duel/home.html) · [Mitmachen](CONTRIBUTING.md) · [Spielregeln auf Vietnamesisch](../../../docs/rust/LUAT.md) · [Entwicklungsplan](../../../docs/rust/LO-TRINH.md) · [Tests](../../../docs/rust/QA.md) · [Projektübersicht](../../../docs/BAN-DO.md)

Beschwöre Mèo “Hả?”, um Mèo Xoay Vòng Vòng aufs Feld zu holen. Nutze dann beide Katzen, um Hoàng Thượng zu beschwören und die Angriffskraft deiner übrigen Monster zu erhöhen. Meme Duel ist ein Kartenspiel der Community rund um Internet-Memes aus aller Welt.

## Spiel ausprobieren

Entpacke das gesamte ZIP-Archiv für Windows und starte **MemeDuel.exe** im entpackten Ordner. Wähle oben im Hauptmenü **VI · Tiếng Việt** und dann **Deutsch**. Das Spiel speichert deine Auswahl.

**Deine erste Partie?** Öffne unter Windows im Hauptmenü **SPIELANLEITUNG**. Die [15 Lektionen mit 39 Übungsschritten](../../../docs/rust/HUONG-DAN-CHOI.md) führen dich durch die drei Stufen **Grundlagen**, **Kombos** und **Fortgeschritten**. Bei einem Fehler kannst du den Schritt gleich wiederholen. Mit `H` blendest du Tipps ein oder aus, mit `Esc` kehrst du zur Lektionsliste zurück. Das Spiel merkt sich, bei welchem Schritt du aufgehört hast.

Im Branch `main` findest du **929 spielbare Karten**, 35 Starterdecks, [vier weitere Decks mit vollständig geprüften, lokal verfügbaren Kartenbildern](../../../docs/rust/BON-BO.md), drei KI-Schwierigkeitsstufen und acht Episoden im Storymodus. In der Sammlung kannst du dir für jede Karte einen regelkonformen Spielzug als Wiederholung ansehen. Das gilt auch für Karten, deren Bild noch fehlt. Das Verzeichnis enthält zusätzlich die Codes von vier vorläufig zurückgezogenen Karten und kommt damit auf insgesamt 933 Einträge.

So findest du dich in der Windows-Version zurecht.

- Unter **Kho bài → Phóng to → Xem trên sân** (Kartensammlung → Vergrößern → Auf dem Spielfeld ansehen) startest du die Wiederholung für eine Karte.
- Suche in **Kho bài** (Kartensammlung) nach dem ursprünglichen Namen eines Memes. Unter **Gốc meme** (Herkunft des Memes) siehst du, woran das Meme und das zugehörige Bild erkannt wurden.
- **Đấu tự do → Học cách đánh** (Freies Duell → Spielen lernen) führt dich durch die ersten Züge mit einem Deck. Mit **Chơi cốt truyện** (Storymodus spielen) startest du die Geschichte. Drücke `H` für einen Tipp und bestätige den vorgeschlagenen Zug mit `Enter`.

**Xem triệu hồi** (Beschwörungen ansehen) zeigt 19 Szenen aus tatsächlich gespielten Partien. Die Beschwörungen zeigen die jeweilige Karte oder ihr Bild in 2D.

Unter [Begleiter](../../../docs/rust/LINH-THU.md) findest du acht 3D-Figuren. Die ersten vier stehen unter **Originale**, vier weitere unter **Feldsets**. Mit **Set anlegen** wählst du Begleiter und Spielfeld zusammen aus. Du kannst sie auch frei kombinieren. Welcher der vier Sockel auf jeder Hälfte des 3D-Spielfelds steht, hängt vom Design dieser Hälfte ab.

Spiele lokal gegen die KI oder wähle [**Đấu với bạn** (Mit Freunden spielen)](../../../docs/rust/LAN.md) für ein Duell in einem privaten Netzwerk. Auf einem einzelnen PC wurden zwei Konfigurationen getestet, einmal mit zwei Windows-Clients und einmal mit einem Linux-Host unter WSL und einem Windows-Client. Der Test auf zwei getrennten physischen Rechnern steht noch aus. Den [TypeScript-Prototyp](../../../design/) startest du separat mit `npm ci` und anschließend `npx vite design`. Er hat eigene Regeln, Spielstände und Netzwerkfunktionen.

Öffne **Doi-chieu-meme.html** im Ordner der Windows-Anwendung, um eine Karte mit den [Quellen zum Meme](../../../arena/data/meme-review.json) zu vergleichen. Die Seite zeigt getrennt an, ob das Meme identifiziert wurde und wie gut das Bild dazu passt. Im Windows-Spiel kannst du unter **Xem triệu hồi → Clip X1 của bạn** (Beschwörungen ansehen → Dein X1-Clip) [deine eigene MP4-Datei für X1 in der Vorschau ansehen und den Moment des Aufpralls markieren](../../../docs/rust/CLIP-X1.md). Diese Auswahl gilt für die laufende Sitzung. Mit **Gom-anh.html** ordnest du Ersatzbilder ihren Nummern zu oder bündelst sie in einer einzigen ZIP-Datei. Beide Seiten arbeiten lokal und senden keine Dateien an einen Server.

Führe `node scripts/arena/balance-book.mjs` aus und öffne `arena/out/guide/Can-bang.html` für den [Vergleich der 35 Decks](../../../docs/rust/DOI-CHIEU-BOT.md). Du kannst nach Gegner filtern, KI-Stufen vergleichen und nachsehen, wie sich der Austausch einer einzigen Karte auf die Siegquote mit allen sechs Teilen auswirkt. Die Offline-Ansicht und die Erläuterungen sind auf Vietnamesisch.

### Die sechs Originalteile finden

Suche nach **Kẻ Nhảy Múa** oder **Vũ Công Người Brazil**, um X1–X6 unter ihren aktuellen Namen zu finden. **Ricardo Milos** liefert zusätzlich die Ausrüstungskarte US18. Für den Sieg brauchst du alle sechs verschiedenen Codes X1–X6. Es zählen nur Karten auf deiner Hand und offene Karten auf deiner Spielfeldhälfte. Unter **Xem triệu hồi → Xem Phá Phong Ấn** (Beschwörungen ansehen → Siegelbruch ansehen) siehst du das Finale noch einmal mit allen sechs Karten in ihrer ursprünglichen Gestaltung.

Der Filter **Đã khớp** (Übereinstimmung bestätigt) umfasst 649 aktive Karten, bei denen sowohl das Meme als auch das passende Bild bestätigt wurden. Für weitere 133 Karten fehlt noch das passende Bild. Die [Anleitung zur Einreichung nach Nummern](../../../docs/rust/NHAN-ANH.md) erklärt, wie du Originaldateien und Quellenangaben in einer ZIP-Datei zusammenfasst.

## Einen Vorschlag einreichen

[Meme Duel Studio](../../../studio/README.en.md) ist ein eigenständiger Offline-Editor. Lass die KI mit der Rust-Engine Vergleichspartien spielen, jeweils eine mit dem Original und eine mit deinem Entwurf. Für jedes Paar gelten dieselben Startbedingungen. Exportiere anschließend deinen Vorschlag zur Prüfung durch das Entwicklungsteam. In der öffentlichen Version bleibt das Bildfeld für deine lokalen Dateien frei. Lege Quellen bei, die das Meme im Original und seine Weiterverwendung durch die Community belegen.

## An den Regeln arbeiten

Für diese Prüfungen genügen die stabile Rust-Version und Cargo.

```sh
cargo test --locked -p meme-duel-core
cargo run --locked --release -p meme-duel-core --example album_lines -- --check
```

## Windows-Version erstellen

Du brauchst Windows x64, PowerShell, Rust, Node.js ab Version 24 und den Unity Editor **6000.3.30f1** mit dem Modul für Windows-Builds. Schließe das Projekt im Editor, bevor du den Build im Batchmodus startest. Führe die folgenden Befehle in PowerShell im Stammverzeichnis des Repositorys aus.

```powershell
npm ci
npx playwright install chromium
.\scripts\arena\build.ps1
.\arena\out\Windows\MemeDuel.exe
```

Bei einer Installation außerhalb des Standardverzeichnisses gibst du den Pfad mit `-Unity 'path-to-Unity.exe'` an. Mit `-StageOnly` bereitest du die nativen Bibliotheken, die fertigen Kartenansichten und die Spieldateien vor, ohne den Editor zu starten.

Um eine Testversion weiterzugeben, führe `.\scripts\arena\build.ps1 -ReleaseZip` aus. Das Skript prüft die Dateien in einem neu angelegten Ausgabeverzeichnis und erstellt `arena/out/Meme-Duel-Windows.zip`. Entpacke das gesamte ZIP-Archiv auf jedem Zielrechner. Prüfe vor einer LAN-Partie, ob die Codes unter **BẢN** (Version) auf beiden Rechnern übereinstimmen. Die Offline-Anleitung findest du in `Choi-ngay.html`.

## Wegweiser durch den Quellcode

| Bereich | Einstiegspunkte |
|---|---|
| Zulässige Aktionen, Effekte, verdeckte Informationen und KI | [Rust-Kern](../../../arena/core/src/) · [Effekte](../../../arena/core/src/skills.rs) · [Individuelle Spielansichten](../../../arena/core/src/view.rs) · [KI](../../../docs/rust/BOT.md) |
| Kartendaten, Deckaufbau und Spielbalance | [Zuordnung der Effekte](../../../arena/data/rules.tsv) · [Decks](../../../arena/data/presets.json) · [Strategien](../../../arena/data/strategy.tsv) · [Vergleichswerte](../../../docs/rust/CAN-BANG.md) |
| Spielclient | [Unity](../../../unity/MemeDuel/Assets/Scripts/) · [Blender](../../../arena/blender/) · [Visuelles Erscheinungsbild](../../../arena/brand/) |
| Leistung und Netzwerk | [Messungen](../../../docs/rust/HIEU-NANG-KHO.md) · [Werkzeuge](../../../docs/rust/REFRAME-TOI-UU.md) · [LAN](../../../docs/rust/LAN.md) · [Spielräume im Internet](../../../docs/rust/CHOI-VOI-BAN.md) |
| Spielmaterial | [Bildprüfung](../../../scripts/images/README.md) · [Kartenvorlagen](../../../arena/print/) · [Quellennachweise](../../../docs/rust/credit/Ghi-cong.md) |

## Community

[Teile eine Idee oder melde einen Fehler](https://github.com/JameSteven404/meme-duel/issues/new/choose). Die Community kann Karten und Effekte vorschlagen. Das Projektteam testet das Zusammenspiel der Karten und legt die endgültigen Werte für den Wettbewerb fest. Mehr dazu steht im [Leitfaden für Mitwirkende](CONTRIBUTING.md). Veröffentliche keine privaten Spielstände, personenbezogenen Daten oder Raumcodes. Wenn du eine Quellenangabe korrigieren oder ein Bild entfernen lassen möchtest, gib den Kartencode und die Quelle an.

Der Quellcode und die Texte des Projekts stehen unter der [GNU AGPL v3](../../../LICENSE). Für Schriftarten und Bilder gelten eigene Quellenangaben und Nutzungsbedingungen. Meme Duel ist ein unabhängiges Communityprojekt ohne Verbindung zu Konami oder Yu-Gi-Oh!
