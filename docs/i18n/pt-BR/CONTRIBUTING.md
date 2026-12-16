# Como contribuir com o Meme Duel

<!-- languages -->
[Tiếng Việt](../../../CONTRIBUTING.md) · [English](../../../CONTRIBUTING.en.md) · [日本語](../ja/CONTRIBUTING.md) · [한국어](../ko/CONTRIBUTING.md) · [简体中文](../zh-Hans/CONTRIBUTING.md) · [繁體中文](../zh-Hant/CONTRIBUTING.md) · [Español (Latinoamérica)](../es-419/CONTRIBUTING.md) · **Português (Brasil)** · [Français](../fr/CONTRIBUTING.md) · [Deutsch](../de/CONTRIBUTING.md) · [Italiano](../it/CONTRIBUTING.md)
<!-- /languages -->

[Primeiros passos](README.md) · [Regras em vietnamita](../../../docs/rust/LUAT.md)

Sua sugestão pode ser uma fala de personagem, um exemplo em que uma regra falha ou até uma carta inteiramente nova. Você pode [enviar uma proposta](https://github.com/JameSteven404/meme-duel/issues/new?template=de-xuat-la-bai.md) em inglês ou vietnamita. Use o código impresso na carta para que todos possam identificá-la em qualquer tradução.

## Abra o editor independente

Com o [Meme Duel Studio](../../../studio/README.en.md), você pode editar um modelo e rever, mesmo offline, pares de partidas de teste entre bots. Ao propor um novo meme, informe o nome original, mostre um exemplo de como a comunidade o reutilizou e explique como o adversário pode responder à carta. Anexe o JSON exportado à proposta. Evite incluir clipes privados ou imagens de origem incerta em propostas públicas. A equipe de manutenção pode executar `node studio/review.mjs packet.json` em uma cópia local confiável do repositório.

### Confira primeiro o meme original

Pesquise tanto o nome impresso nas versões anteriores da carta quanto o nome pelo qual o meme é conhecido internacionalmente. A busca por **Kẻ Nhảy Múa** encontra as cartas X1–X6. A busca por **Ricardo Milos** também inclui US18. Se propuser mudar o nome de uma carta, preserve o identificador, a imagem e a compatibilidade com os replays. Inclua o título original na [lista de nomes alternativos para busca](../../../arena/data/print-aliases.json). Teste a busca com e sem acentos e pelo código de cada carta.

Inclua uma fonte do meme original e um exemplo de como a comunidade voltou a usá-lo. Se for um vídeo, indique o minuto e o segundo. Descreva o detalhe que permite reconhecer o meme e que precisa ser preservado. Deixe o espaço da ilustração em branco até encontrar o arquivo correto. Você pode reunir vários originais com a [ferramenta de envio de imagens numeradas](../../../docs/rust/NHAN-ANH.md). Ao exportar o ZIP localmente ou editar no Studio, seus arquivos permanecem no seu computador.

## Da ideia à carta oficial

1. **Procure a carta mais parecida** na coleção ou na [lista de códigos](../../../arena/data/rules.tsv). Se o meme já existe, descreva uma melhoria específica. Você também pode testar uma carta nova como rascunho.
2. **Descreva um turno que dê para jogar.** Informe o tipo da carta, o que ativa o efeito, o custo, os alvos, como o efeito é resolvido, quantas vezes pode ser usado e o que acontece se um alvo desaparecer. Sugira um combo e uma forma de interrompê-lo. Os valores dos atributos são opcionais.
3. **Teste a ideia separadamente.** Envie o rascunho, a referência e um exemplo que outra pessoa consiga reproduzir. A ilustração pode vir depois. Se o novo efeito exigir código, explique qual comportamento as habilidades atuais não permitem representar.
4. **A equipe de desenvolvimento decide o balanceamento.** A equipe de regras testa o que acontece quando cada jogador começa, verifica cartas repetidas, ciclos e informações ocultas e procura confrontos muito desequilibrados. Registre a versão, os adversários, o número de partidas, as sementes usadas nas simulações e uma comparação com as [medições de referência](../../../docs/rust/CAN-BANG.md). Algumas vitórias de um bot não bastam para avaliar o equilíbrio.
5. **A inclusão oficial passa por revisão.** A equipe de manutenção analisa as mudanças efetivas nos dados e os testes. Os rascunhos, os resultados das simulações e os anexos nunca alteram o jogo oficial automaticamente. Preserve os identificadores, explique como reverter a mudança e teste as partidas salvas em versões anteriores.

Veja um exemplo de proposta que dá para testar.

> Quando outro monstro da mesma família sair do campo em batalha, pague 500 LP para invocar em posição de defesa um monstro de nível 3 ou menor do seu cemitério. Use este efeito uma vez por turno para cada nome de carta. Se o alvo sair do cemitério antes da resolução do efeito, não invoque nada. Assim, você consegue material para uma invocação posterior. O adversário pode responder retirando o alvo do cemitério.

## Ilustrações e normas da comunidade

- Pense em piadas que funcionem em culturas diferentes. Evite humor baseado em raça, etnia ou escravidão e conteúdo que rebaixe grupos de pessoas.
- Não use pessoas comuns como alvo de piadas nem invente histórias sobre figuras públicas. Evite ridicularizar vítimas, transformar acusações criminais em piada ou incentivar crimes.
- Não envie pornografia, imagens explícitas de violência real ou fotos privadas. Só envie material que você tenha o direito de compartilhar. Em caso de dúvida sobre os direitos de uso, envie o link da fonte e uma descrição. Informe a autoria, a página original, os termos de uso e as alterações feitas. Use o código da carta para identificar a imagem ao pedir uma correção ou remoção.
- Preserve o arquivo original, o rosto, o texto e o detalhe que dá graça à piada. Sugira o que deve ficar em destaque no enquadramento quadrado. Evite redesenhar o elemento principal, esticar a imagem ou desfocar as laterais. Consulte as [orientações para revisão de imagens](../../../scripts/images/README.md).

## Desenvolvimento

Crie uma branch a partir da versão mais recente da `main` e selecione a `main` como destino do seu pull request (PR). O protótipo web tem regras próprias. Cada alteração deve poder ser testada e revertida de forma independente.

| Área | Por onde começar |
|---|---|
| Efeitos, tipos e custos | [Atribuições](../../../arena/data/rules.tsv), [habilidades](../../../arena/core/src/skills.rs), [resolução](../../../arena/core/src/resolve.rs). Teste jogadas permitidas, jogadas rejeitadas e respostas. |
| Baralhos predefinidos e bots | [Baralhos](../../../arena/data/presets.json), [estratégia](../../../arena/data/strategy.tsv), [lógica dos bots](../../../docs/rust/BOT.md). Use os mesmos adversários e as mesmas sementes. Mantenha a ordem de início de cada partida. |
| Partidas, salvamento e rede | [Informações visíveis para cada jogador](../../../arena/core/src/view.rs), [modelo de sala](../../../arena/room/README.md). Mantenha as regras determinísticas. Cada bot e cada jogador remoto só pode ver a própria mão. |
| Apresentação | [Cliente](../../../unity/MemeDuel/Assets/Scripts/Client/), [ilustrações em 2D](../../../unity/MemeDuel/Assets/Scripts/Illustrations/). Teste em janelas pequenas, com movimento reduzido e com o som desligado. Remova dados pessoais das capturas de tela. |
| Web | [Código-fonte](../../../src/), [testes](../../../tests/). Use TypeScript em modo estrito. Mantenha as regras de `src/engine/` independentes do DOM, da rede e de `Math.random`. |

Execute os testes pertinentes na raiz do repositório. Para trabalhar nas regras, bastam a versão estável do Rust e o Cargo. Consulte as [instruções de compilação para Windows](README.md).

```sh
cargo fmt --all -- --check
cargo clippy --locked --workspace --all-targets -- -D warnings
cargo test --locked --workspace --release
cargo run --release --locked -p meme-duel-core --example album_lines -- --check
```

Os testes dos dados compartilhados e da versão web requerem Node.js 24 ou superior. Para os testes de imagens, `ffmpeg` e `ffprobe` também precisam estar no PATH.

```sh
npm ci
node scripts/arena/export.mjs --check
node scripts/arena/sources.mjs --inputs-only
node --test scripts/images/*.test.mjs
npm run typecheck
npm test
```

Inclua os arquivos `.meta` do Unity. Gere novamente os arquivos derivados a partir das respectivas fontes. Guarde os experimentos em `arena/local/` e as compilações em `arena/out/`. Não inclua segredos, códigos de convite, partidas salvas pessoais, recursos sem licença nem logs com caminhos privados nos seus commits.

## Confira sua alteração

[Escolha os testes adequados](../../../docs/rust/QA.md). Se alterou a coleção, compare a primeira abertura logo ao entrar no menu com a primeira abertura depois que o menu terminar de carregar. Se alterou a conexão em LAN, teste como anfitrião e como convidado, interrompa a conexão e volte a se conectar. Informe se os dois jogadores usaram computadores físicos distintos.

Ao traduzir, mantenha os nomes dos botões em vietnamita ao lado das explicações e preserve os comandos do guia em inglês. Confira os links com `node scripts/arena/community-docs.mjs`. Se incluir um idioma, use a opção `--write` para atualizar o seletor de idiomas.

## Relatos de erros e revisão

Ao [relatar um erro](https://github.com/JameSteven404/meme-duel/issues/new?template=bao-loi.md), informe a versão, os códigos das cartas, os baralhos, os passos para reproduzir o problema e o resultado esperado. Para relatos com informações sensíveis, use a opção de envio privado na seção Security, se disponível. Em público, descreva apenas o impacto geral. Inclua em cada PR os comandos executados, as limitações e um plano de verificação. O código e os textos seguem a [licença do projeto](../../../LICENSE). Consulte os termos específicos das fontes tipográficas, das ilustrações e do áudio.
