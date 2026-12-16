# Meme Duel

<!-- languages -->
[Tiếng Việt](../../../README.md) · [English](../../../README.en.md) · [日本語](../ja/README.md) · [한국어](../ko/README.md) · [简体中文](../zh-Hans/README.md) · [繁體中文](../zh-Hant/README.md) · [Español (Latinoamérica)](../es-419/README.md) · **Português (Brasil)** · [Français](../fr/README.md) · [Deutsch](../de/README.md) · [Italiano](../it/README.md)
<!-- /languages -->

[Baixar para Windows de 64 bits](https://github.com/JameSteven404/meme-duel/releases/latest) · [Testar o protótipo web](https://jamesteven404.github.io/meme-duel/home.html) · [Como contribuir](CONTRIBUTING.md) · [Regras em vietnamita](../../../docs/rust/LUAT.md) · [Plano de desenvolvimento](../../../docs/rust/LO-TRINH.md) · [Testes](../../../docs/rust/QA.md) · [Mapa do projeto](../../../docs/BAN-DO.md)

Invoque Mèo “Hả?” para trazer Mèo Xoay Vòng Vòng ao campo. Use os dois para invocar Hoàng Thượng e aumentar o ataque do resto da equipe. Meme Duel é um jogo de cartas criado pela comunidade e inspirado em memes do mundo todo.

## Experimente o jogo

Extraia todo o conteúdo do arquivo ZIP para Windows e abra **MemeDuel.exe** na pasta extraída. Na parte superior do menu principal, selecione **VI · Tiếng Việt** e depois **Português (Brasil)**. O jogo salva sua escolha.

**É sua primeira partida?** No menu principal da versão para Windows, selecione **COMO JOGAR**. As [15 aulas com 39 passos práticos](../../../docs/rust/HUONG-DAN-CHOI.md) abrangem os níveis **Básico**, **Combos** e **Avançado**. Se errar, tente de novo. Pressione `H` para mostrar ou ocultar as dicas e `Esc` para voltar à lista de aulas. O jogo lembra em qual passo você parou.

A branch `main` inclui **929 cartas jogáveis**, 35 baralhos iniciais, [mais quatro baralhos com imagens verificadas disponíveis no próprio computador](../../../docs/rust/BON-BO.md), três níveis de dificuldade da IA e oito episódios do modo história. Cada carta da coleção tem um replay que mostra uma jogada válida, inclusive as que ainda aguardam uma imagem. O índice de consulta preserva os códigos de quatro cartas retiradas de jogo, totalizando 933 registros.

Na versão para Windows, abra **Kho bài → Phóng to → Xem trên sân** (Coleção → Ampliar → Ver no campo) para assistir a um replay. Em **Kho bài → Gốc meme** (Coleção → Origem do meme), busque pelo nome original do meme para entender o que o liga à carta. Selecione **Đấu tự do → Học cách đánh** (Duelo livre → Aprenda a jogar) para praticar as primeiras jogadas com um baralho ou **Chơi cốt truyện** (Jogar o modo história) para acompanhar a história. Pressione `H` para ver uma dica e `Enter` para confirmá-la.

Em **Xem triệu hồi** (Ver invocações), você encontra 19 cenas de partidas reais. As invocações mostram a própria carta ou a ilustração dela em 2D.

Em [Companheiros](../../../docs/rust/LINH-THU.md), você pode escolher entre oito companheiros em 3D. Os quatro primeiros ficam em **Originais** e os outros quatro em **Conjuntos de campo**. Escolha **Usar o conjunto** ou combine qualquer companheiro com o campo que quiser. Em cada metade do campo em 3D, o tema escolhido determina qual das quatro bases aparece.

Jogue contra a IA no seu computador ou use [Đấu với bạn](../../../docs/rust/LAN.md) (Jogar com um amigo) em uma rede privada. Foram testadas duas configurações em um mesmo computador, uma com dois clientes Windows e outra com um servidor Linux no WSL e um cliente Windows. Ainda falta testar uma partida em dois computadores físicos distintos. O [protótipo em TypeScript](../../../design/) roda separadamente com `npm ci` e `npx vite design`. Ele tem regras, partidas salvas e recursos de rede próprios.

Na pasta do executável para Windows, abra **Doi-chieu-meme.html** para comparar uma carta com as [fontes do meme](../../../arena/data/meme-review.json). A página mostra separadamente se o meme foi identificado e até que ponto a imagem corresponde a ele. No jogo para Windows, acesse **Xem triệu hồi → Clip X1 của bạn** (Ver invocações → Seu clipe de X1) para [pré-visualizar seu próprio MP4 de X1 e marcar o instante do impacto](../../../docs/rust/CLIP-X1.md) durante a sessão atual. Abra **Gom-anh.html** para organizar as imagens de substituição por número ou preparar um único ZIP. Nenhuma das duas páginas envia arquivos a um servidor.

Execute `node scripts/arena/balance-book.mjs` e abra `arena/out/guide/Can-bang.html` para consultar a [comparação dos 35 baralhos](../../../docs/rust/DOI-CHIEU-BOT.md). Filtre por adversário, compare os níveis dos bots ou veja como a troca de uma única carta afeta a taxa de vitórias por reunir as seis peças. O visualizador funciona offline. Tanto ele quanto as notas estão em vietnamita.

### Encontre as seis peças originais

Busque por **Kẻ Nhảy Múa** ou **Vũ Công Người Brazil** para ver as cartas X1–X6 com os nomes atuais. A busca por **Ricardo Milos** também traz a carta de Equipamento US18. Para vencer com as seis peças, reúna os seis códigos distintos de X1 a X6 entre as cartas na sua mão e as que estão com a face para cima no seu campo. Acesse **Xem triệu hồi → Xem Phá Phong Ấn** (Ver invocações → Ver a quebra do selo) para rever o desfecho com as seis cartas em suas versões impressas originais.

O filtro **Đã khớp** (Correspondência confirmada) reúne 649 cartas ativas com o meme verificado e a imagem correspondente. Outras 133 ainda precisam de uma imagem. O [guia de envio de imagens numeradas](../../../docs/rust/NHAN-ANH.md) explica como reunir os arquivos originais e as notas sobre as fontes em um único ZIP.

## Faça uma proposta

O [Meme Duel Studio](../../../studio/README.en.md) é um editor independente que funciona offline. Compare um rascunho com a carta original, execute testes em pares com bots em Rust e exporte a proposta para análise da equipe de desenvolvimento. Na versão pública, o espaço da ilustração fica em branco para você usar arquivos locais. Inclua referências que comprovem que o meme existe e que outras pessoas já o reutilizaram.

## Trabalhe nas regras

Para executar estes testes, bastam a versão estável do Rust e o Cargo.

```sh
cargo test --locked -p meme-duel-core
cargo run --locked --release -p meme-duel-core --example album_lines -- --check
```

## Compile o jogo para Windows

Use Windows x64, PowerShell, Rust, Node.js 24 ou superior e Unity Editor **6000.3.30f1** com o módulo de compilação para Windows. Feche o projeto no editor antes de iniciar a compilação em lote. Execute os comandos a seguir na raiz do repositório.

```powershell
npm ci
npx playwright install chromium
.\scripts\arena\build.ps1
.\arena\out\Windows\MemeDuel.exe
```

Se o Unity estiver instalado fora do local padrão, passe o argumento `-Unity 'path-to-Unity.exe'`. A opção `-StageOnly` prepara as bibliotecas nativas, os arquivos de impressão das cartas e os recursos sem abrir o editor. Para distribuir uma versão de teste, execute `.\scripts\arena\build.ps1 -ReleaseZip`. O script verifica o conteúdo de uma nova pasta de preparação e cria `arena/out/Meme-Duel-Windows.zip`. Extraia todo o conteúdo do ZIP em cada computador. Antes de iniciar uma partida em LAN, confiram se os códigos **BẢN** (Versão) são iguais nos dois computadores. O guia offline está em `Choi-ngay.html`.

## Mapa do código-fonte

| Área | Por onde começar |
|---|---|
| Jogadas permitidas, efeitos, privacidade e IA | [Núcleo em Rust](../../../arena/core/src/) · [Efeitos](../../../arena/core/src/skills.rs) · [Informações visíveis para cada jogador](../../../arena/core/src/view.rs) · [IA](../../../docs/rust/BOT.md) |
| Dados das cartas, montagem de baralhos e balanceamento | [Atribuições](../../../arena/data/rules.tsv) · [Baralhos](../../../arena/data/presets.json) · [Estratégias](../../../arena/data/strategy.tsv) · [Medições de referência](../../../docs/rust/CAN-BANG.md) |
| Cliente do jogo | [Unity](../../../unity/MemeDuel/Assets/Scripts/) · [Blender](../../../arena/blender/) · [Identidade visual](../../../arena/brand/) |
| Desempenho e LAN | [Medições](../../../docs/rust/HIEU-NANG-KHO.md) · [Ferramentas](../../../docs/rust/REFRAME-TOI-UU.md) · [LAN](../../../docs/rust/LAN.md) · [Salas pela internet](../../../docs/rust/CHOI-VOI-BAN.md) |
| Recursos | [Verificação das imagens](../../../scripts/images/README.md) · [Modelos de impressão](../../../arena/print/) · [Créditos](../../../docs/rust/credit/Ghi-cong.md) |

## Comunidade

[Envie uma ideia ou relate um erro](https://github.com/JameSteven404/meme-duel/issues/new/choose). A comunidade pode propor cartas e efeitos. A equipe responsável pelo projeto testa as interações e define os valores finais para o jogo competitivo. Consulte o [guia de contribuição](CONTRIBUTING.md). Não publique partidas salvas pessoais, informações que identifiquem alguém ou códigos de sala. Para corrigir os créditos ou pedir a remoção de uma imagem, informe o código da carta e a fonte.

O código e os textos do projeto são distribuídos sob a licença [GNU AGPL v3](../../../LICENSE). As fontes tipográficas e as imagens têm créditos e termos de uso próprios. Este projeto independente da comunidade não tem vínculo com a Konami nem com a franquia Yu-Gi-Oh!
