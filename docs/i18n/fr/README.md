# Meme Duel

<!-- languages -->
[Tiếng Việt](../../../README.md) · [English](../../../README.en.md) · [日本語](../ja/README.md) · [한국어](../ko/README.md) · [简体中文](../zh-Hans/README.md) · [繁體中文](../zh-Hant/README.md) · [Español (Latinoamérica)](../es-419/README.md) · [Português (Brasil)](../pt-BR/README.md) · **Français** · [Deutsch](../de/README.md) · [Italiano](../it/README.md)
<!-- /languages -->

[Télécharger pour Windows 64 bits](https://github.com/JameSteven404/meme-duel/releases/latest) · [Essayer le prototype web](https://jamesteven404.github.io/meme-duel/home.html) · [Contribuer](CONTRIBUTING.md) · [Règles en vietnamien](../../../docs/rust/LUAT.md) · [Feuille de route](../../../docs/rust/LO-TRINH.md) · [Vérifications](../../../docs/rust/QA.md) · [Plan du projet](../../../docs/BAN-DO.md)

Invoquez Mèo “Hả?” pour faire entrer Mèo Xoay Vòng Vòng sur le terrain. Utilisez ensuite ces deux chats pour invoquer Hoàng Thượng et augmenter l’attaque du reste de l’équipe. Meme Duel est un jeu de cartes créé par la communauté autour des mèmes du monde entier.

## Essayer le jeu

Extrayez tout le contenu du fichier ZIP pour Windows, puis ouvrez **MemeDuel.exe** dans le dossier obtenu. En haut du menu principal, sélectionnez **VI · Tiếng Việt**, puis **Français**. Le jeu mémorise votre choix.

**Première partie ?** Dans le menu principal de la version Windows, choisissez **COMMENT JOUER**. Les [15 leçons en 39 étapes](../../../docs/rust/HUONG-DAN-CHOI.md) couvrent les trois niveaux **Les bases**, **Combos** et **Perfectionnement**. En cas d’erreur, vous pouvez réessayer aussitôt. Appuyez sur `H` pour afficher ou masquer les indices et sur `Esc` pour revenir à la liste des leçons. Le jeu mémorise l’étape en cours.

La branche `main` propose **929 cartes jouables**, 35 decks de départ, [quatre decks supplémentaires dont toutes les illustrations ont été vérifiées et sont disponibles hors ligne](../../../docs/rust/BON-BO.md), trois niveaux de difficulté pour l’IA et huit épisodes en mode histoire. La collection propose un exemple de jeu conforme aux règles pour chaque carte, y compris celles qui attendent encore une illustration. Le répertoire conserve aussi les codes de quatre cartes temporairement retirées, soit 933 fiches au total.

Dans la version Windows, les libellés suivants vous permettront de vous repérer.

- **Kho bài → Phóng to → Xem trên sân** (Collection → Agrandir → Voir sur le terrain) permet de revoir l’exemple d’une carte.
- Dans **Kho bài** (Collection), recherchez le nom d’origine du mème, puis ouvrez **Gốc meme** (Origine du mème) pour voir ce qui a permis d’identifier le mème et son illustration.
- **Đấu tự do → Học cách đánh** (Duel libre → Apprendre à jouer) vous guide dans les premiers coups avec un deck. **Chơi cốt truyện** (Jouer en mode histoire) lance la campagne. Appuyez sur `H` pour obtenir un conseil et sur `Enter` pour valider le coup proposé.

**Xem triệu hồi** (Voir les invocations) présente 19 séquences tirées de vraies parties. Chaque invocation met en scène la carte elle-même ou son illustration en 2D.

Dans [Compagnons](../../../docs/rust/LINH-THU.md), choisissez parmi huit compagnons en 3D. L’onglet **D’origine** regroupe les quatre premiers et **Ensembles de terrain** en propose quatre autres. Choisissez **Équiper l’ensemble** ou associez librement compagnon et terrain. Sur chaque moitié du plateau en 3D, le thème du terrain détermine lequel des quatre socles apparaît.

Vous pouvez affronter l’IA en local ou choisir [**Đấu với bạn** (Jouer avec un ami)](../../../docs/rust/LAN.md) sur un réseau privé. Les essais sur un seul PC ont porté sur deux configurations, l’une avec deux clients Windows, l’autre avec un hôte Linux sous WSL et un client Windows. Il reste à vérifier le déroulement d’une partie sur deux machines physiques distinctes. Le [prototype TypeScript](../../../design/) se lance séparément avec `npm ci`, puis `npx vite design`. Il dispose de ses propres règles, sauvegardes et fonctions réseau.

Ouvrez **Doi-chieu-meme.html** dans le dossier de l’exécutable Windows pour comparer une carte aux [sources du mème](../../../arena/data/meme-review.json). La page indique séparément si le mème a pu être identifié et si l’image lui correspond. Dans le jeu Windows, **Xem triệu hồi → Clip X1 của bạn** (Voir les invocations → Votre clip X1) permet de [prévisualiser votre propre MP4 et de repérer l’image de l’impact](../../../docs/rust/CLIP-X1.md) pour la session en cours. Ouvrez **Gom-anh.html** pour associer les images de remplacement à leur numéro ou les regrouper dans une seule archive ZIP. Aucune de ces deux pages n’envoie de fichiers à un serveur.

Exécutez `node scripts/arena/balance-book.mjs`, puis ouvrez `arena/out/guide/Can-bang.html` pour [comparer les 35 decks](../../../docs/rust/DOI-CHIEU-BOT.md). Vous pouvez filtrer les résultats par adversaire, comparer les niveaux de l’IA ou mesurer l’effet du remplacement d’une seule carte sur le taux de victoire en réunissant les six fragments. L’outil hors ligne et ses notes sont en vietnamien.

### Retrouver les six fragments d’origine

Recherchez **Kẻ Nhảy Múa** ou **Vũ Công Người Brazil** pour retrouver les cartes X1–X6 sous leurs noms actuels. **Ricardo Milos** permet également de trouver la carte d’équipement US18. Pour gagner, vous devez réunir les six codes distincts X1–X6 entre votre main et les cartes face visible de votre côté du terrain. Ouvrez **Xem triệu hồi → Xem Phá Phong Ấn** (Voir les invocations → Voir la rupture du sceau) pour revoir la fin avec les six cartes dans leur présentation d’origine.

Le filtre **Đã khớp** (Correspondance vérifiée) regroupe 649 cartes actives dont le mème a été identifié et l’image confirmée. Il manque encore une image à 133 autres cartes. Le [guide d’envoi par numéro](../../../docs/rust/NHAN-ANH.md) explique comment réunir les originaux et les indications de source dans un seul ZIP.

## Soumettre une proposition

[Meme Duel Studio](../../../studio/README.en.md) est un éditeur autonome qui fonctionne hors ligne. Comparez un brouillon à l’original en faisant jouer les deux versions à l’IA dans les mêmes conditions avec le moteur Rust. Exportez ensuite votre proposition pour que l’équipe de développement l’examine. La version publique laisse l’emplacement de l’illustration libre pour vos fichiers locaux. Joignez des sources qui attestent l’existence du mème et montrent comment la communauté l’a repris.

## Travailler sur les règles

Rust en version stable et Cargo suffisent pour ces vérifications.

```sh
cargo test --locked -p meme-duel-core
cargo run --locked --release -p meme-duel-core --example album_lines -- --check
```

## Compiler le jeu pour Windows

Il vous faut Windows x64, PowerShell, Rust, Node.js 24 ou une version ultérieure et Unity Editor **6000.3.30f1** avec le module de compilation pour Windows. Fermez le projet dans l’éditeur avant de lancer la compilation par lots. Depuis la racine du dépôt, exécutez les commandes suivantes dans PowerShell.

```powershell
npm ci
npx playwright install chromium
.\scripts\arena\build.ps1
.\arena\out\Windows\MemeDuel.exe
```

Si Unity est installé ailleurs qu’à l’emplacement habituel, indiquez son chemin avec `-Unity 'path-to-Unity.exe'`. L’option `-StageOnly` prépare les bibliothèques natives, les cartes prêtes à afficher et les ressources sans ouvrir l’éditeur.

Pour distribuer une version de test, exécutez `.\scripts\arena\build.ps1 -ReleaseZip`. Le script vérifie le contenu d’un nouveau répertoire de préparation et crée `arena/out/Meme-Duel-Windows.zip`. Extrayez toute l’archive sur chaque machine. Vérifiez que les codes **BẢN** (Version) sont identiques avant de commencer une partie en réseau local. Le guide hors ligne se trouve dans `Choi-ngay.html`.

## Se repérer dans les sources

| Domaine | Points d’entrée |
|---|---|
| Actions autorisées, effets, informations cachées et IA | [Moteur Rust](../../../arena/core/src/) · [Effets](../../../arena/core/src/skills.rs) · [Vue propre à chaque joueur](../../../arena/core/src/view.rs) · [IA](../../../docs/rust/BOT.md) |
| Données des cartes, construction des decks et équilibrage | [Attribution des effets](../../../arena/data/rules.tsv) · [Decks](../../../arena/data/presets.json) · [Stratégies](../../../arena/data/strategy.tsv) · [Mesures de référence](../../../docs/rust/CAN-BANG.md) |
| Client de jeu | [Unity](../../../unity/MemeDuel/Assets/Scripts/) · [Blender](../../../arena/blender/) · [Identité visuelle](../../../arena/brand/) |
| Performances et jeu en réseau | [Mesures](../../../docs/rust/HIEU-NANG-KHO.md) · [Outils](../../../docs/rust/REFRAME-TOI-UU.md) · [Réseau local](../../../docs/rust/LAN.md) · [Salons en ligne](../../../docs/rust/CHOI-VOI-BAN.md) |
| Ressources | [Vérification des images](../../../scripts/images/README.md) · [Maquettes des cartes](../../../arena/print/) · [Crédits](../../../docs/rust/credit/Ghi-cong.md) |

## Communauté

[Partagez une idée ou signalez un bug](https://github.com/JameSteven404/meme-duel/issues/new/choose). La communauté peut proposer des cartes et des effets. L’équipe du projet teste les interactions et fixe les valeurs définitives pour le jeu compétitif. Consultez le [guide de contribution](CONTRIBUTING.md). Ne publiez ni sauvegardes personnelles, ni données permettant d’identifier quelqu’un, ni codes de salon. Pour faire corriger un crédit ou demander le retrait d’une image, indiquez le code de la carte et la source.

Le code et les textes du projet sont distribués sous [licence GNU AGPL v3](../../../LICENSE). Les polices et les images ont leurs propres crédits et conditions d’utilisation. Ce projet communautaire indépendant n’est affilié ni à Konami ni à Yu-Gi-Oh!
