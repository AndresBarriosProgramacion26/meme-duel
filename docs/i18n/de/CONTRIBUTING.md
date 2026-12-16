# Bei Meme Duel mitmachen

<!-- languages -->
[Tiếng Việt](../../../CONTRIBUTING.md) · [English](../../../CONTRIBUTING.en.md) · [日本語](../ja/CONTRIBUTING.md) · [한국어](../ko/CONTRIBUTING.md) · [简体中文](../zh-Hans/CONTRIBUTING.md) · [繁體中文](../zh-Hant/CONTRIBUTING.md) · [Español (Latinoamérica)](../es-419/CONTRIBUTING.md) · [Português (Brasil)](../pt-BR/CONTRIBUTING.md) · [Français](../fr/CONTRIBUTING.md) · **Deutsch** · [Italiano](../it/CONTRIBUTING.md)
<!-- /languages -->

[Erste Schritte](README.md) · [Spielregeln auf Vietnamesisch](../../../docs/rust/LUAT.md)

Ein einzelner Spruch, ein Gegenbeispiel zu einer Regel oder eine völlig neue Karte können schon ein guter Beitrag sein. Du kannst [auf Englisch oder Vietnamesisch einen Vorschlag einreichen](https://github.com/JameSteven404/meme-duel/issues/new?template=de-xuat-la-bai.md). Gib den aufgedruckten Kartencode an, damit andere die Karte unabhängig von der Übersetzung finden.

## Den eigenständigen Editor öffnen

In [Meme Duel Studio](../../../studio/README.en.md) kannst du Vorlagen bearbeiten und Vergleichspartien zwischen Bots paarweise offline wiederholen. Mit **Đề xuất lá mới** (Neue Karte vorschlagen) nutzt du eine bestehende Karte als Vorlage. Gib bei einem neuen Meme den ursprünglichen Namen an, zeige an einem Beispiel, wie die Community es aufgegriffen hat, und erkläre, wie man die Karte kontern kann. Hänge die exportierte JSON-Datei an deinen Vorschlag an. Halte private Clips und Bilder unklarer Herkunft aus öffentlichen Einreichungen heraus. Wer den Vorschlag prüft, kann die Tests mit `node studio/review.mjs packet.json` in einer vertrauenswürdigen lokalen Kopie des Repositorys wiederholen.

### Zuerst das ursprüngliche Meme prüfen

Suche sowohl nach dem früheren Kartennamen als auch nach dem international gebräuchlichen Namen des Memes. **Kẻ Nhảy Múa** findet X1–X6. Bei **Ricardo Milos** erscheint zusätzlich US18. Wenn du eine Umbenennung vorschlägst, behalte die Karten-ID und das Bild bei. Achte darauf, dass alte Partien weiterhin abgespielt werden können. Nimm den ursprünglichen Titel in die [Liste der Suchbegriffe](../../../arena/data/print-aliases.json) auf. Prüfe die Suche mit und ohne diakritische Zeichen sowie mit jedem einzelnen Code.

Gib eine Quelle für das Original und ein Beispiel für die Weiterverwendung durch die Community an. Nenne bei Videos die Zeitmarke. Beschreibe, welches unverwechselbare Detail sichtbar bleiben muss. Lass das Bildfeld frei, solange die passende Datei fehlt. Mit dem [Werkzeug zum Sammeln nach Nummern](../../../docs/rust/NHAN-ANH.md) kannst du mehrere Originale bündeln. Beim lokalen ZIP-Export und bei der Bearbeitung in Studio bleiben die Dateien auf deinem Rechner.

## Von der Idee zur offiziellen Karte

1. **Finde die ähnlichste Karte** in der Sammlung oder im [Verzeichnis der Kartencodes](../../../arena/data/rules.tsv). Falls das Meme bereits vorkommt, beschreibe eine konkrete Verbesserung. Du kannst auch eine ganz neue Karte als Entwurf ausprobieren.
2. **Beschreibe einen spielbaren Zug.** Nenne Kartentyp, Auslöser, Kosten, Ziele, Ablauf der Effektauflösung, Nutzungslimit und die Folgen, wenn ein Ziel wegfällt. Schlage eine Kombination vor und zeige, wie man sie unterbrechen kann. Konkrete Kartenwerte kannst du offenlassen.
3. **Teste den Entwurf für sich.** Reiche ihn zusammen mit einer Quelle und einem reproduzierbaren Beispiel ein. Das Bild kann später folgen. Falls ein neuer Effekt programmiert werden muss, erkläre, was sich mit den vorhandenen Fähigkeiten noch nicht abbilden lässt.
4. **Das Entwicklungsteam entscheidet über die Spielbalance.** Das Regelteam testet beide Startreihenfolgen, Mehrfachkopien, Schleifen, verdeckte Informationen und einseitige Deckpaarungen. Halte die Version, die Gegner, die Anzahl der Partien und die Startwerte des Zufallsgenerators (Seeds) fest. Vergleiche die Ergebnisse mit den [bisherigen Referenzwerten](../../../docs/rust/CAN-BANG.md). Ein paar Siege gegen Bots haben nur wenig Aussagekraft.
5. **Lass die Änderung vor der Übernahme prüfen.** Das Projektteam prüft die konkreten Änderungen an den Daten und die zugehörigen Tests. Entwürfe, Simulationsergebnisse und Anhänge ändern das offizielle Spiel nie automatisch. Behalte die Kennungen bei, beschreibe den Weg zurück zum vorherigen Stand und teste alte Spielstände.

### Beispiel für einen überprüfbaren Vorschlag

> Verlässt ein anderes Monster derselben Familie durch einen Kampf das Spielfeld, zahle 500 LP, um ein Monster der Stufe 3 oder niedriger aus deinem Ablagestapel in Verteidigungsposition zu beschwören. Pro Kartenname und Zug ist dieser Effekt nur einmal einsetzbar. Verlässt das Ziel vor der Auflösung des Effekts den Ablagestapel, wird kein Monster beschworen. Das zurückgeholte Monster kann als Material für eine spätere Beschwörung dienen. Die Gegenseite kann reagieren, indem sie das Ziel aus dem Ablagestapel entfernt.

## Bilder und Umgang miteinander

- Wähle Humor, der auch in anderen Kulturen verständlich ist. Vermeide Witze, die auf rassistischen Klischees, ethnischer Herkunft oder Sklaverei beruhen. Verzichte auch auf Inhalte, die Gruppen herabwürdigen.
- Nimm keine Privatpersonen ins Visier und erfinde keine Geschichten über Personen des öffentlichen Lebens. Mach dich nicht über Opfer lustig, verwende strafrechtliche Vorwürfe nicht als Pointe und ermutige niemanden zu Straftaten.
- Pornografie, reale Aufnahmen blutiger Gewalt und private Fotos gehören nicht in eine Einreichung. Teile nur Material, das du weitergeben darfst. Bei unklaren Rechten genügen ein Link zur Quelle und eine Beschreibung. Nenne die Urheber, die Originalseite, die Nutzungsbedingungen und die vorgenommenen Änderungen. Mit dem Kartencode kannst du bei einer Korrektur oder einem Antrag auf Entfernung das betreffende Bild angeben.
- Bewahre die Originaldatei auf. Gesicht, Text und Pointe sollen erhalten bleiben. Gib an, welches Detail im quadratischen Bildausschnitt im Mittelpunkt stehen soll. Vermeide es, das Motiv nachzuzeichnen, das Bild zu verzerren oder die Ränder weichzuzeichnen. Weitere Hinweise findest du im [Leitfaden zur Bildprüfung](../../../scripts/images/README.md).

## Entwicklung

Erstelle deinen Branch auf Grundlage des neuesten Stands von `main` und wähle für deinen Pull Request den Zielbranch `main`. Der Webprototyp hat eigene Regeln. Jede Änderung muss sich einzeln testen und rückgängig machen lassen.

| Bereich | Hier geht’s los |
|---|---|
| Effekte, Kartentypen und Kosten | [Zuordnung der Effekte](../../../arena/data/rules.tsv), [Fähigkeiten](../../../arena/core/src/skills.rs), [Auflösung](../../../arena/core/src/resolve.rs). Teste zulässige und abgelehnte Aktionen sowie mögliche Reaktionen. |
| Vorgefertigte Decks und Bots | [Decks](../../../arena/data/presets.json), [Strategien](../../../arena/data/strategy.tsv), [Funktionsweise der Bots](../../../docs/rust/BOT.md). Verwende für Vergleiche dieselben Gegner, Seeds und Startreihenfolgen. |
| Partien, Spielstände und Netzwerk | [Individuelle Spielansichten](../../../arena/core/src/view.rs), [Raummodell](../../../arena/room/README.md). Halte die Regeln deterministisch. Bots und über das Netzwerk verbundene Spieler dürfen jeweils nur die eigene Hand sehen. |
| Darstellung | [Spielclient](../../../unity/MemeDuel/Assets/Scripts/Client/), [2D-Illustrationen](../../../unity/MemeDuel/Assets/Scripts/Illustrations/). Teste kleine Fenster, reduzierte Bewegung und stummgeschalteten Ton. Entferne personenbezogene Daten aus Bildschirmfotos. |
| Web | [Quellcode](../../../src/), [Tests](../../../tests/). Nutze den strikten Modus von TypeScript. Die Regeln in `src/engine/` müssen unabhängig von DOM, Netzwerk und `Math.random` bleiben. |

Führe die passenden Prüfungen im Stammverzeichnis des Repositorys aus. Für die Arbeit an den Regeln genügen die stabile Rust-Version und Cargo. Die [Anleitung zum Erstellen der Windows-Version](README.md) findest du in der README.

```sh
cargo fmt --all -- --check
cargo clippy --locked --workspace --all-targets -- -D warnings
cargo test --locked --workspace --release
cargo run --release --locked -p meme-duel-core --example album_lines -- --check
```

Für die Prüfung der gemeinsamen Daten und der Webversion brauchst du Node.js ab Version 24. Für die Bildtests müssen außerdem `ffmpeg` und `ffprobe` über `PATH` erreichbar sein.

```sh
npm ci
node scripts/arena/export.mjs --check
node scripts/arena/sources.mjs --inputs-only
node --test scripts/images/*.test.mjs
npm run typecheck
npm test
```

Nimm die `.meta`-Dateien von Unity mit auf. Erzeuge abgeleitete Dateien erneut aus den jeweiligen Quelldateien. Lege Experimente in `arena/local/` und Builds in `arena/out/` ab. Zugangsdaten und andere Geheimnisse, Einladungscodes, persönliche Spielstände, Dateien ohne Nutzungslizenz und Protokolle mit privaten Pfaden gehören nicht ins Repository.

## Die eigene Änderung prüfen

[Wähle die passenden Tests aus](../../../docs/rust/QA.md). Wenn du die Kartensammlung änderst, miss die Ladezeit in zwei Fällen. Öffne die Sammlung einmal sofort beim Erscheinen des Menüs und einmal, nachdem das Menü vollständig geladen ist. Teste Änderungen am LAN-Modus sowohl als Host als auch als Gast. Unterbrich die Verbindung und stelle sie wieder her. Gib an, ob die beiden Spieler getrennte physische Rechner verwendet haben.

Lass beim Übersetzen die vietnamesischen Schaltflächenbezeichnungen neben den Erklärungen stehen und übernimm die Befehle aus der englischen Anleitung unverändert. Prüfe die Links mit `node scripts/arena/community-docs.mjs`. Wenn du eine Sprache hinzufügst, aktualisiere die Sprachauswahl mit der Option `--write`.

## Fehler melden und Änderungen prüfen lassen

Gib in deiner [Fehlermeldung](https://github.com/JameSteven404/meme-duel/issues/new?template=bao-loi.md) die Version, die Kartencodes, die Decks, die Schritte zum Nachstellen und das erwartete Ergebnis an. Nutze für sensible Meldungen die private Meldefunktion unter Security, sofern sie verfügbar ist. Beschreibe öffentlich nur die allgemeinen Auswirkungen. Gib bei jedem Pull Request die ausgeführten Befehle, die Grenzen der bisherigen Tests und einen Prüfplan an. Für Code und Texte gilt die [Projektlizenz](../../../LICENSE). Prüfe die gesonderten Bedingungen für Schriftarten, Bilder und Tonaufnahmen.
