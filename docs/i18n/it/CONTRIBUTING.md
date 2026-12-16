# Come contribuire a Meme Duel

<!-- languages -->
[Tiếng Việt](../../../CONTRIBUTING.md) · [English](../../../CONTRIBUTING.en.md) · [日本語](../ja/CONTRIBUTING.md) · [한국어](../ko/CONTRIBUTING.md) · [简体中文](../zh-Hans/CONTRIBUTING.md) · [繁體中文](../zh-Hant/CONTRIBUTING.md) · [Español (Latinoamérica)](../es-419/CONTRIBUTING.md) · [Português (Brasil)](../pt-BR/CONTRIBUTING.md) · [Français](../fr/CONTRIBUTING.md) · [Deutsch](../de/CONTRIBUTING.md) · **Italiano**
<!-- /languages -->

[Primi passi](README.md) · [Regole in vietnamita](../../../docs/rust/LUAT.md)

Puoi suggerire una battuta, indicare un caso in cui una regola non funziona o ideare una carta del tutto nuova. Puoi [presentare una proposta](https://github.com/JameSteven404/meme-duel/issues/new?template=de-xuat-la-bai.md) in inglese o in vietnamita. Usa il codice stampato sulla carta per permettere a chiunque di riconoscerla nelle varie traduzioni.

## Apri l'editor indipendente

Con [Meme Duel Studio](../../../studio/README.en.md) puoi modificare un modello e rivedere offline le coppie di partite di prova tra bot. Se proponi un nuovo meme, indica il nome originale, mostra un esempio di come la comunità lo ha riutilizzato e spiega come l'avversario può rispondere alla carta. Allega alla proposta il file JSON esportato. Evita di includere clip private o immagini di origine incerta nelle proposte pubbliche. Chi cura il progetto può eseguire `node studio/review.mjs packet.json` su una copia locale affidabile del repository.

### Verifica prima il meme originale

Cerca sia il nome stampato sulle versioni precedenti della carta sia quello con cui il meme è noto a livello internazionale. Con **Kẻ Nhảy Múa** trovi le carte X1–X6. Con **Ricardo Milos** trovi anche US18. Se proponi un cambio di nome, conserva l'identificativo della carta, l'immagine e la compatibilità con i replay. Aggiungi il titolo originale agli [alias di ricerca](../../../arena/data/print-aliases.json). Prova la ricerca con e senza segni diacritici e con i singoli codici.

Indica una fonte del meme originale e un esempio di riutilizzo da parte della comunità. Per i video, specifica il minuto e il secondo. Descrivi il particolare che rende riconoscibile il meme e che va preservato. Lascia vuoto lo spazio per l'illustrazione finché non hai il file giusto. Puoi raccogliere più originali con lo [strumento per l'invio delle immagini numerate](../../../docs/rust/NHAN-ANH.md). Sia l'esportazione locale dello ZIP sia le modifiche in Studio mantengono i file sul tuo computer.

## Dall'idea alla carta ufficiale

1. **Cerca la carta più simile** nella collezione o nell'[elenco dei codici](../../../arena/data/rules.tsv). Se il meme è già presente, descrivi un miglioramento concreto. Puoi anche sperimentare con la bozza di una nuova carta.
2. **Descrivi un turno di gioco concreto.** Indica il tipo di carta, le condizioni di attivazione, il costo, i bersagli, come si risolve l'effetto, quante volte può essere usato e cosa succede se un bersaglio scompare. Suggerisci una combinazione e un modo per interromperla. Puoi anche proporre i valori delle statistiche.
3. **Prova la modifica separatamente.** Invia la bozza, la fonte e un esempio riproducibile. L'illustrazione può arrivare in seguito. Se un nuovo effetto richiede codice aggiuntivo, spiega quale comportamento le abilità esistenti non permettono di rappresentare.
4. **Il gruppo di sviluppo decide il bilanciamento.** Chi si occupa delle regole verifica cosa succede quando a iniziare è l'uno o l'altro giocatore e controlla i duplicati, i cicli, le informazioni nascoste e gli scontri troppo sbilanciati. Annota la versione, gli avversari, il numero di partite, i valori iniziali (seed) delle simulazioni e il confronto con le [misurazioni di riferimento](../../../docs/rust/CAN-BANG.md). Qualche vittoria di un bot non basta per trarre conclusioni.
5. **L'inserimento ufficiale richiede una revisione.** Chi cura il progetto esamina le modifiche effettive ai dati e i relativi test. Le bozze, i risultati delle simulazioni e gli allegati non aggiornano mai il gioco ufficiale in automatico. Conserva gli identificativi, descrivi come annullare la modifica e verifica i vecchi salvataggi.

Ecco un esempio di proposta che si può mettere alla prova.

> Quando un altro mostro della stessa famiglia lascia il terreno in battaglia, paga 500 LP per evocare dal tuo cimitero un mostro di livello 3 o inferiore in posizione di difesa. Puoi usare questo effetto una sola volta per turno per ciascun nome di carta. Se il bersaglio lascia il cimitero prima che l'effetto si risolva, non evocare nulla. In questo modo ottieni materiale per un'evocazione successiva. L'avversario può rispondere spostando il bersaglio fuori dal cimitero.

## Illustrazioni e regole della comunità

- Scegli battute che funzionino in culture diverse. Evita le battute basate sulla razza, sull'origine etnica o sulla schiavitù e i contenuti che denigrano gruppi di persone.
- Non prendere di mira persone comuni e non inventare storie sui personaggi pubblici. Evita di deridere le vittime, di trasformare le accuse penali in battute o di incoraggiare reati.
- Escludi la pornografia, le immagini cruente di fatti reali e le foto private. Invia soltanto materiale che hai il diritto di condividere. Se hai dubbi sui diritti, fornisci un link alla fonte e una descrizione. Indica l'autore, la pagina originale, le condizioni d'uso e le modifiche apportate. Per chiedere una correzione o la rimozione di un'immagine, identificala con il codice della carta.
- Conserva il file originale, il volto, il testo e il dettaglio che rende divertente la battuta. Indica cosa mettere in risalto nell'inquadratura quadrata. Evita di ridisegnare il soggetto, deformare l'immagine o sfocare i bordi laterali. Consulta le [indicazioni per la revisione delle immagini](../../../scripts/images/README.md).

## Sviluppo

Crea un ramo a partire dalla versione più recente di `main` e scegli `main` come ramo di destinazione della tua pull request (PR). Il prototipo web ha regole proprie. Ogni modifica deve poter essere verificata e annullata separatamente.

| Area | Da dove cominciare |
|---|---|
| Effetti, tipi e costi | [Assegnazioni](../../../arena/data/rules.tsv), [abilità](../../../arena/core/src/skills.rs), [risoluzione](../../../arena/core/src/resolve.rs). Verifica le mosse consentite, quelle rifiutate e quelle giocate in risposta. |
| Mazzi predefiniti e bot | [Mazzi](../../../arena/data/presets.json), [strategia](../../../arena/data/strategy.tsv), [logica dei bot](../../../docs/rust/BOT.md). Riutilizza gli stessi avversari e gli stessi seed. Mantieni lo stesso ordine di gioco in ogni partita. |
| Partite, salvataggi e rete | [Informazioni visibili a ciascun giocatore](../../../arena/core/src/view.rs), [modello della stanza](../../../arena/room/README.md). Mantieni le regole deterministiche. Ogni bot e ogni giocatore remoto può vedere soltanto la propria mano. |
| Presentazione | [Client](../../../unity/MemeDuel/Assets/Scripts/Client/), [illustrazioni 2D](../../../unity/MemeDuel/Assets/Scripts/Illustrations/). Prova il gioco in finestre piccole, con le animazioni ridotte e con l'audio disattivato. Rimuovi i dati personali dalle schermate. |
| Web | [Sorgenti](../../../src/), [test](../../../tests/). Usa TypeScript in modalità rigorosa. Mantieni le regole di `src/engine/` indipendenti dal DOM, dalla rete e da `Math.random`. |

Esegui le verifiche pertinenti dalla radice del repository. Per lavorare sulle regole bastano la versione stabile di Rust e Cargo. Consulta le [istruzioni di compilazione per Windows](README.md).

```sh
cargo fmt --all -- --check
cargo clippy --locked --workspace --all-targets -- -D warnings
cargo test --locked --workspace --release
cargo run --release --locked -p meme-duel-core --example album_lines -- --check
```

I controlli sui dati condivisi e sulla versione web richiedono Node.js 24 o successivo. Per i test sulle immagini servono anche `ffmpeg` e `ffprobe` nel PATH.

```sh
npm ci
node scripts/arena/export.mjs --check
node scripts/arena/sources.mjs --inputs-only
node --test scripts/images/*.test.mjs
npm run typecheck
npm test
```

Includi i file `.meta` di Unity. Rigenera i file derivati a partire dai rispettivi sorgenti. Conserva gli esperimenti in `arena/local/` e le build in `arena/out/`. Non includere nei commit segreti, codici d'invito, salvataggi personali, risorse prive di licenza o log contenenti percorsi privati.

## Verifica la modifica

[Scegli le verifiche pertinenti](../../../docs/rust/QA.md). Se hai modificato la collezione, confronta due prove di prima apertura. In una aprila appena compare il menu, nell'altra attendi che il menu si stabilizzi. Se hai modificato il gioco in LAN, prova sia come host sia come ospite, interrompi la connessione e riconnettiti. Specifica se i due giocatori hanno usato dispositivi fisici distinti.

Quando traduci, affianca alle spiegazioni i nomi dei pulsanti in vietnamita e mantieni invariati i comandi della guida inglese. Controlla i link con `node scripts/arena/community-docs.mjs`. Quando aggiungi una lingua, usa l’opzione `--write` per aggiornare il menu delle lingue.

## Segnalazioni e revisione

Quando [segnali un errore](https://github.com/JameSteven404/meme-duel/issues/new?template=bao-loi.md), indica la versione, i codici delle carte, i mazzi, i passaggi per riprodurlo e il risultato previsto. Se la segnalazione contiene informazioni sensibili, usa la funzione di segnalazione privata nella sezione Security, se disponibile. In pubblico descrivi soltanto l'impatto generale. Includi in ogni PR i comandi eseguiti, i limiti e un piano di verifica. Il codice e i testi sono soggetti alla [licenza del progetto](../../../LICENSE). Consulta le condizioni specifiche per i caratteri tipografici, le illustrazioni e l'audio.
