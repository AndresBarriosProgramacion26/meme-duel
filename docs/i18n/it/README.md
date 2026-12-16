# Meme Duel

<!-- languages -->
[Tiếng Việt](../../../README.md) · [English](../../../README.en.md) · [日本語](../ja/README.md) · [한국어](../ko/README.md) · [简体中文](../zh-Hans/README.md) · [繁體中文](../zh-Hant/README.md) · [Español (Latinoamérica)](../es-419/README.md) · [Português (Brasil)](../pt-BR/README.md) · [Français](../fr/README.md) · [Deutsch](../de/README.md) · **Italiano**
<!-- /languages -->

[Scarica per Windows a 64 bit](https://github.com/JameSteven404/meme-duel/releases/latest) · [Prova il prototipo web](https://jamesteven404.github.io/meme-duel/home.html) · [Come contribuire](CONTRIBUTING.md) · [Regole in vietnamita](../../../docs/rust/LUAT.md) · [Piano di sviluppo](../../../docs/rust/LO-TRINH.md) · [Verifiche](../../../docs/rust/QA.md) · [Mappa del progetto](../../../docs/BAN-DO.md)

Evoca Mèo “Hả?” per portare in campo Mèo Xoay Vòng Vòng. Usa entrambi per evocare Hoàng Thượng e aumentare l'attacco del resto della squadra. Meme Duel è un gioco di carte creato dalla comunità e ispirato ai meme di tutto il mondo.

## Prova il gioco

Estrai tutto il contenuto del file ZIP per Windows e avvia **MemeDuel.exe** dalla cartella estratta. In alto nel menu principale, scegli **VI · Tiếng Việt** e poi **Italiano**. Il gioco salva la tua scelta.

**È la tua prima partita?** Nel menu principale della versione per Windows, scegli **COME GIOCARE**. Le [15 lezioni in 39 passaggi](../../../docs/rust/HUONG-DAN-CHOI.md) ti guidano attraverso i tre livelli **Basi**, **Combinazioni** e **Avanzato**. Se sbagli, puoi riprovare subito. Premi `H` per mostrare o nascondere i suggerimenti ed `Esc` per tornare all’elenco delle lezioni. Il gioco memorizza il passaggio in corso.

Il ramo `main` include **929 carte giocabili**, 35 mazzi iniziali, [altri quattro mazzi con illustrazioni verificate disponibili in locale](../../../docs/rust/BON-BO.md), tre livelli di difficoltà dell'IA e otto episodi della modalità storia. Per ogni carta della collezione, anche per quelle ancora in attesa di un'immagine, è disponibile un replay che mostra una giocata valida. L'indice di consultazione conserva anche i codici di quattro carte ritirate dal gioco, per un totale di 933 voci.

Nella versione per Windows, apri **Kho bài → Phóng to → Xem trên sân** (Collezione → Ingrandisci → Vedi in campo) per guardare un replay. Cerca il nome originale del meme in **Kho bài → Gốc meme** (Collezione → Origine del meme) per scoprire perché è stato associato a quella carta. Seleziona **Đấu tự do → Học cách đánh** (Duello libero → Impara a giocare) per provare le mosse iniziali di un mazzo con una guida oppure **Chơi cốt truyện** (Gioca in modalità storia) per seguire la storia. Premi `H` per un suggerimento ed `Enter` per confermarlo.

In **Xem triệu hồi** (Guarda le evocazioni) trovi 19 scene tratte da partite reali. Le evocazioni mostrano in 2D la carta o la sua illustrazione.

In [Compagni](../../../docs/rust/LINH-THU.md) puoi scegliere tra otto compagni in 3D. Trovi i primi quattro in **Originali** e gli altri quattro in **Set del terreno**. Scegli **Usa il set completo** oppure abbina liberamente compagno e terreno. Su ciascuna metà del terreno in 3D, il tema scelto determina quale delle quattro basi compare.

Gioca contro l'IA in locale oppure usa [Đấu với bạn](../../../docs/rust/LAN.md) (Gioca con un amico) su una rete privata. Sono state provate due configurazioni su un solo PC, una con due client Windows e una con un host Linux in WSL e un client Windows. Resta da verificare il funzionamento su due computer fisici distinti. Il [prototipo in TypeScript](../../../design/) si avvia separatamente con `npm ci` e `npx vite design`. Ha regole, salvataggi e funzionalità di rete propri.

Nella cartella dell'eseguibile di Windows, apri **Doi-chieu-meme.html** per confrontare una carta con le [fonti del meme](../../../arena/data/meme-review.json). La pagina indica separatamente se è stata verificata l'identità del meme e quanto l'immagine gli corrisponde. Nel gioco per Windows, apri **Xem triệu hồi → Clip X1 của bạn** (Guarda le evocazioni → La tua clip di X1) per [vedere in anteprima il tuo MP4 di X1 e indicare il momento dell'impatto](../../../docs/rust/CLIP-X1.md) per la sessione in corso. Apri **Gom-anh.html** per organizzare le immagini sostitutive per numero o preparare un unico ZIP. Nessuna delle due pagine invia file a un server.

Esegui `node scripts/arena/balance-book.mjs` e apri `arena/out/guide/Can-bang.html` per consultare il [confronto tra i 35 mazzi](../../../docs/rust/DOI-CHIEU-BOT.md). Puoi filtrare per avversario, confrontare i livelli dei bot o vedere come la sostituzione di una sola carta influisce sulla percentuale di vittorie ottenute riunendo i sei pezzi. Il visualizzatore funziona offline. Sia il visualizzatore sia le note sono in vietnamita.

### Trova i sei pezzi originali

Cerca **Kẻ Nhảy Múa** o **Vũ Công Người Brazil** per vedere le carte X1–X6 con i nomi attuali. Cercando **Ricardo Milos** troverai anche la carta Equipaggiamento US18. Per vincere con i sei pezzi, devi riunire i sei codici distinti da X1 a X6 tra le carte che hai in mano e quelle scoperte sul tuo terreno. Apri **Xem triệu hồi → Xem Phá Phong Ấn** (Guarda le evocazioni → Guarda la rottura del sigillo) per rivedere il finale con le sei carte nella loro veste grafica originale.

Il filtro **Đã khớp** (Corrispondenza verificata) include 649 carte attive con un meme verificato e un'immagine corrispondente. Altre 133 sono in attesa di un'immagine. La [guida all'invio delle immagini numerate](../../../docs/rust/NHAN-ANH.md) spiega come raccogliere i file originali e le note sulle fonti in un unico ZIP.

## Presenta una proposta

[Meme Duel Studio](../../../studio/README.en.md) è un editor indipendente che funziona offline. Confronta una bozza con la carta originale, esegui in Rust coppie di partite di prova tra bot ed esporta la proposta per sottoporla al gruppo di sviluppo. La versione pubblica lascia libero lo spazio per l'illustrazione, così puoi usare i tuoi file locali. Includi riferimenti che dimostrino l'esistenza del meme e il suo riutilizzo da parte di altre persone.

## Lavora sulle regole

Per queste verifiche bastano la versione stabile di Rust e Cargo.

```sh
cargo test --locked -p meme-duel-core
cargo run --locked --release -p meme-duel-core --example album_lines -- --check
```

## Compila il gioco per Windows

Servono Windows x64, PowerShell, Rust, Node.js 24 o successivo e Unity Editor **6000.3.30f1** con il modulo di compilazione per Windows. Chiudi il progetto nell'editor prima di avviare la compilazione in modalità batch. Esegui questi comandi dalla radice del repository.

```powershell
npm ci
npx playwright install chromium
.\scripts\arena\build.ps1
.\arena\out\Windows\MemeDuel.exe
```

Se hai installato Unity in un percorso diverso da quello predefinito, usa `-Unity 'path-to-Unity.exe'`. L'opzione `-StageOnly` prepara le librerie native, i file di stampa delle carte e le risorse senza avviare l'editor. Per distribuire una versione di prova, esegui `.\scripts\arena\build.ps1 -ReleaseZip`. Lo script verifica il contenuto di una nuova cartella di preparazione e crea `arena/out/Meme-Duel-Windows.zip`. Estrai tutto il contenuto dello ZIP su ciascun computer. Prima di iniziare una partita in LAN, verificate che i codici **BẢN** (Versione) coincidano. Trovi la guida offline in `Choi-ngay.html`.

## Mappa dei sorgenti

| Area | Da dove cominciare |
|---|---|
| Mosse consentite, effetti, riservatezza e IA | [Motore in Rust](../../../arena/core/src/) · [Effetti](../../../arena/core/src/skills.rs) · [Informazioni visibili a ciascun giocatore](../../../arena/core/src/view.rs) · [IA](../../../docs/rust/BOT.md) |
| Dati delle carte, composizione dei mazzi e bilanciamento | [Assegnazioni](../../../arena/data/rules.tsv) · [Mazzi](../../../arena/data/presets.json) · [Strategie](../../../arena/data/strategy.tsv) · [Misurazioni di riferimento](../../../docs/rust/CAN-BANG.md) |
| Client di gioco | [Unity](../../../unity/MemeDuel/Assets/Scripts/) · [Blender](../../../arena/blender/) · [Identità visiva](../../../arena/brand/) |
| Prestazioni e LAN | [Misurazioni](../../../docs/rust/HIEU-NANG-KHO.md) · [Strumenti](../../../docs/rust/REFRAME-TOI-UU.md) · [LAN](../../../docs/rust/LAN.md) · [Stanze via Internet](../../../docs/rust/CHOI-VOI-BAN.md) |
| Risorse | [Verifica delle immagini](../../../scripts/images/README.md) · [Modelli di stampa](../../../arena/print/) · [Riconoscimenti](../../../docs/rust/credit/Ghi-cong.md) |

## Comunità

[Invia un'idea o segnala un errore](https://github.com/JameSteven404/meme-duel/issues/new/choose). La comunità può proporre carte ed effetti. Chi cura il progetto verifica le interazioni e decide i valori definitivi per il gioco competitivo. Consulta la [guida per chi contribuisce](CONTRIBUTING.md). Evita di pubblicare salvataggi privati, dati identificativi o codici delle stanze. Per correggere un'attribuzione o chiedere la rimozione di un'immagine, indica il codice della carta e la fonte.

Il codice e i testi del progetto sono distribuiti con licenza [GNU AGPL v3](../../../LICENSE). I caratteri tipografici e le immagini hanno attribuzioni e condizioni d'uso proprie. Questo progetto indipendente della comunità non è affiliato a Konami né al franchise di Yu-Gi-Oh!
