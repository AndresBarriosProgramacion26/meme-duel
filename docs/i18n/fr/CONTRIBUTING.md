# Contribuer à Meme Duel

<!-- languages -->
[Tiếng Việt](../../../CONTRIBUTING.md) · [English](../../../CONTRIBUTING.en.md) · [日本語](../ja/CONTRIBUTING.md) · [한국어](../ko/CONTRIBUTING.md) · [简体中文](../zh-Hans/CONTRIBUTING.md) · [繁體中文](../zh-Hant/CONTRIBUTING.md) · [Español (Latinoamérica)](../es-419/CONTRIBUTING.md) · [Português (Brasil)](../pt-BR/CONTRIBUTING.md) · **Français** · [Deutsch](../de/CONTRIBUTING.md) · [Italiano](../it/CONTRIBUTING.md)
<!-- /languages -->

[Premiers pas](README.md) · [Règles en vietnamien](../../../docs/rust/LUAT.md)

Une réplique, un contre-exemple à une règle ou une carte entièrement nouvelle peuvent faire l’objet d’une contribution. Vous pouvez [soumettre une proposition](https://github.com/JameSteven404/meme-duel/issues/new?template=de-xuat-la-bai.md) en anglais ou en vietnamien. Indiquez le code imprimé sur la carte pour que chacun puisse la retrouver, quelle que soit la traduction.

## Ouvrir l’éditeur autonome

[Meme Duel Studio](../../../studio/README.en.md) permet de modifier un modèle et de rejouer hors ligne des paires de parties entre IA pour comparer les deux versions. Pour proposer une nouvelle carte, partez d’un modèle avec **Đề xuất lá mới** (Proposer une nouvelle carte). Si le mème est inédit dans le jeu, donnez son nom d’origine, un exemple de reprise par la communauté et un moyen de contrer la carte. Joignez le fichier JSON exporté à votre proposition. Évitez de publier des clips privés ou des illustrations d’origine incertaine. L’équipe qui examine les propositions peut reproduire les essais avec `node studio/review.mjs packet.json` depuis une copie de confiance du dépôt.

### Vérifier d’abord le mème d’origine

Recherchez l’ancien nom imprimé sur la carte ainsi que le nom courant du mème à l’international. **Kẻ Nhảy Múa** permet de retrouver X1–X6. Avec **Ricardo Milos**, les résultats incluent aussi US18. Si vous renommez une carte, conservez son identifiant et son image, et vérifiez que les anciennes parties peuvent toujours être rejouées. Ajoutez le titre d’origine aux [alias de recherche](../../../arena/data/print-aliases.json). Testez la recherche avec et sans accents, puis avec chaque code.

Joignez une source pour l’original et un exemple de reprise par la communauté. Pour une vidéo, indiquez le repère temporel. Précisez quel détail permet de reconnaître le mème et doit rester visible. Tant que vous n’avez pas le bon fichier, laissez l’emplacement de l’illustration vide. L’[outil de collecte par numéro](../../../docs/rust/NHAN-ANH.md) permet de regrouper plusieurs originaux. L’export du ZIP et les modifications effectuées dans Studio laissent les fichiers sur votre ordinateur.

## De l’idée à la carte officielle

1. **Cherchez la carte qui se rapproche le plus de votre idée** dans la collection ou la [liste des codes](../../../arena/data/rules.tsv). Si le mème existe déjà, décrivez une amélioration précise. Vous pouvez aussi tester une carte inédite sous forme de brouillon.
2. **Décrivez un tour de jeu concret.** Indiquez le type de carte, la condition de déclenchement, le coût, les cibles, la résolution de l’effet, sa limite d’utilisation et ce qui se passe si une cible disparaît. Proposez un enchaînement et un moyen de l’interrompre. Les valeurs chiffrées sont facultatives.
3. **Testez séparément.** Envoyez votre brouillon, la source de référence et un exemple reproductible. L’illustration peut venir plus tard. Si un nouvel effet demande du code, expliquez ce que les capacités existantes ne permettent pas de faire.
4. **L’équipe de développement tranche les questions d’équilibrage.** Les responsables des règles testent les deux ordres de jeu possibles, les doublons, les boucles, les informations cachées et les duels trop déséquilibrés. Notez la version, les adversaires, le nombre de parties et les valeurs d’initialisation du générateur aléatoire (seeds). Comparez les résultats aux [mesures de référence](../../../docs/rust/CAN-BANG.md). Quelques victoires contre l’IA ne suffisent pas pour conclure.
5. **Faites examiner la modification avant son intégration.** L’équipe de maintenance vérifie les changements apportés aux données et les tests correspondants. Les brouillons, les résultats de simulation et les pièces jointes ne modifient jamais le jeu officiel automatiquement. Préservez les identifiants, expliquez comment annuler le changement et testez les anciennes sauvegardes.

### Exemple de proposition vérifiable

> Quand un autre monstre de la même famille quitte le terrain à la suite d’un combat, payez 500 LP pour invoquer en position de défense un monstre de niveau 3 ou moins depuis votre défausse. Cet effet est limité à une utilisation par nom de carte et par tour. Si la cible quitte la défausse avant la résolution, aucun monstre n’est invoqué. Le monstre ainsi ramené peut servir de matériel pour une prochaine invocation. En réponse, l’adversaire peut déplacer la cible hors de la défausse.

## Illustrations et respect de la communauté

- Privilégiez un humour qui se comprend d’une culture à l’autre. Évitez les plaisanteries fondées sur la race, l’origine ethnique ou l’esclavage, ainsi que les contenus qui dénigrent un groupe.
- Ne prenez pas de particuliers pour cible et n’inventez pas d’histoires sur des personnalités publiques. Évitez de vous moquer des victimes, de plaisanter sur des accusations pénales ou d’encourager des actes criminels.
- Excluez la pornographie, les images réelles de violence sanglante et les photos privées. Partagez uniquement du contenu que vous avez le droit de diffuser. En cas de doute, envoyez un lien vers la source et une description. Mentionnez l’auteur, la page d’origine, les conditions d’utilisation et les retouches. Le code de la carte permet d’identifier l’illustration lors d’une demande de correction ou de retrait.
- Conservez le fichier original, le visage, le texte et le détail qui fait rire. Indiquez quel élément centrer dans un cadre carré. Évitez de redessiner le sujet, d’étirer l’image ou de flouter ses bords. Consultez le [guide de vérification des images](../../../scripts/images/README.md).

## Développement

Créez une branche à partir de la dernière version de `main` et choisissez `main` comme branche cible de votre pull request. Le prototype web a ses propres règles. Chaque modification doit pouvoir être testée et annulée séparément.

| Domaine | Par où commencer |
|---|---|
| Effets, types et coûts | [Attribution des effets](../../../arena/data/rules.tsv), [capacités](../../../arena/core/src/skills.rs), [résolution](../../../arena/core/src/resolve.rs). Testez les actions autorisées, celles qui doivent être refusées et les réponses possibles. |
| Decks de départ et IA | [Decks](../../../arena/data/presets.json), [stratégies](../../../arena/data/strategy.tsv), [conception de l’IA](../../../docs/rust/BOT.md). Gardez les mêmes adversaires, les mêmes seeds et le même ordre de jeu pour les comparaisons. |
| Parties, sauvegardes et réseau | [Vue propre à chaque joueur](../../../arena/core/src/view.rs), [modèle de salon](../../../arena/room/README.md). Les règles doivent rester déterministes. Chaque joueur à distance et chaque IA ne doivent avoir accès qu’à leur propre main. |
| Présentation | [Client](../../../unity/MemeDuel/Assets/Scripts/Client/), [illustrations 2D](../../../unity/MemeDuel/Assets/Scripts/Illustrations/). Testez le jeu dans une petite fenêtre, avec les animations réduites et avec le son coupé. Retirez les données personnelles des captures d’écran. |
| Web | [Sources](../../../src/), [tests](../../../tests/). Utilisez TypeScript en mode strict. Les règles de `src/engine/` doivent rester indépendantes du DOM, du réseau et de `Math.random`. |

Lancez les vérifications pertinentes depuis la racine du dépôt. Pour travailler sur les règles, Rust en version stable et Cargo suffisent. Consultez les [instructions de compilation pour Windows](README.md).

```sh
cargo fmt --all -- --check
cargo clippy --locked --workspace --all-targets -- -D warnings
cargo test --locked --workspace --release
cargo run --release --locked -p meme-duel-core --example album_lines -- --check
```

Les vérifications des données partagées et de la version web nécessitent Node.js 24 ou une version ultérieure. Pour les tests d’images, `ffmpeg` et `ffprobe` doivent également être accessibles via `PATH`.

```sh
npm ci
node scripts/arena/export.mjs --check
node scripts/arena/sources.mjs --inputs-only
node --test scripts/images/*.test.mjs
npm run typecheck
npm test
```

Joignez les fichiers `.meta` d’Unity. Régénérez les fichiers dérivés à partir de leurs sources. Placez les essais dans `arena/local/` et les versions compilées dans `arena/out/`. Gardez les secrets, les codes d’invitation, les sauvegardes personnelles, les ressources sans licence et les journaux contenant des chemins privés hors du dépôt.

## Vérifier votre modification

[Choisissez les vérifications adaptées](../../../docs/rust/QA.md). Pour une modification de la collection, comparez le temps d’ouverture dès l’arrivée au menu avec celui mesuré après stabilisation du menu. Pour le réseau local, jouez tour à tour le rôle d’hôte et d’invité, interrompez la connexion et essayez de la rétablir. Précisez si les deux joueurs utilisaient des machines physiques distinctes.

Pour les traductions, conservez les libellés vietnamiens des boutons à côté des explications et reprenez les commandes du guide anglais. Vérifiez les liens avec `node scripts/arena/community-docs.mjs`. Après avoir ajouté une langue, utilisez l’option `--write` pour actualiser le sélecteur de langue.

## Signaler un problème et demander une revue

[Signalez les bugs](https://github.com/JameSteven404/meme-duel/issues/new?template=bao-loi.md) en précisant la version, les codes des cartes, les decks, les étapes de reproduction et le résultat attendu. Pour un signalement sensible, utilisez la fonction de signalement privé de l’onglet Security si elle est disponible. En public, limitez-vous aux répercussions générales. Joignez à chaque pull request les commandes exécutées, les limites des essais et un plan de vérification. Le code et les textes relèvent de la [licence du projet](../../../LICENSE). Vérifiez les conditions distinctes qui s’appliquent aux polices, aux illustrations et aux ressources audio.
