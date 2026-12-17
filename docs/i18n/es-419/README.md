# Meme Duel

<!-- languages -->
[Tiếng Việt](../../../README.md) · [English](../../../README.en.md) · [日本語](../ja/README.md) · [한국어](../ko/README.md) · [简体中文](../zh-Hans/README.md) · [繁體中文](../zh-Hant/README.md) · **Español (Latinoamérica)** · [Português (Brasil)](../pt-BR/README.md) · [Français](../fr/README.md) · [Deutsch](../de/README.md) · [Italiano](../it/README.md)
<!-- /languages -->

[Descargar para Windows de 64 bits](https://github.com/JameSteven404/meme-duel/releases/latest) · [Probar el prototipo web](https://jamesteven404.github.io/meme-duel/home.html) · [Cómo contribuir](CONTRIBUTING.md) · [Reglas en vietnamita](../../../docs/rust/LUAT.md) · [Plan de desarrollo](../../../docs/rust/LO-TRINH.md) · [Pruebas](../../../docs/rust/QA.md) · [Mapa del proyecto](../../../docs/BAN-DO.md)

Invoca a Mèo “Hả?” para que traiga al campo a Mèo Xoay Vòng Vòng. Usa a los dos para invocar a Hoàng Thượng y aumentar el ataque del resto del equipo. Meme Duel es un juego de cartas creado por la comunidad inspirado en memes de todo el mundo.

## Prueba el juego

Extrae todo el archivo ZIP para Windows y abre **MemeDuel.exe** en la carpeta extraída. En la parte superior del menú principal, selecciona **VI · Tiếng Việt** y luego **Español (Latinoamérica)**. El juego guarda tu elección.

**¿Es tu primera partida?** En el menú principal de la versión para Windows, elige **CÓMO JUGAR**. Las [15 lecciones con 39 pasos prácticos](../../../docs/rust/HUONG-DAN-CHOI.md) se dividen en tres niveles llamados **Fundamentos**, **Combos** y **Avanzado**. Si te equivocas, puedes volver a intentarlo. Presiona `H` para mostrar u ocultar las pistas y `Esc` para volver a la lista de lecciones. El juego recuerda en qué paso te quedaste.

La rama `main` incluye **929 cartas jugables**, 35 mazos iniciales, [cuatro mazos adicionales con imágenes verificadas disponibles en el equipo](../../../docs/rust/BON-BO.md), tres niveles de dificultad de la IA y ocho episodios del modo historia. Cada carta de la colección tiene una repetición que muestra una jugada válida, incluso si todavía falta la imagen. El índice de consulta conserva los códigos de cuatro cartas retiradas, lo que suma 933 registros.

En la versión de Windows, abre **Kho bài → Phóng to → Xem trên sân** (**Catálogo de cartas → Ampliar → Ver en el campo**) para ver una repetición. En **Kho bài → Gốc meme** (**Catálogo de cartas → Origen del meme**), busca el nombre original del meme para ver qué elementos lo vinculan con la carta. Elige **Đấu tự do → Học cách đánh** (**Duelo libre → Practicar con el deck**) para practicar las primeras jugadas con un mazo o **Chơi cốt truyện** (**Modo historia**) para seguir la historia. Presiona `H` para ver una sugerencia y `Enter` para confirmarla.

En **Xem triệu hồi** (**Galería de invocaciones**) encontrarás 19 escenas de partidas reales. Las invocaciones muestran la carta o su ilustración en 2D.

En [Compañeros](../../../docs/rust/LINH-THU.md) puedes elegir entre ocho compañeros en 3D. Encontrarás a los primeros cuatro en **Originales** y a los otros cuatro en **Sets de campo**. Elige **Usar todo el set** o combina cualquier compañero con el campo que quieras. En cada mitad del campo en 3D, el tema elegido determina cuál de las cuatro bases aparece.

Juega contra la IA en tu equipo o usa [Đấu với bạn](../../../docs/rust/LAN.md) (Jugar con un amigo) en una red privada. En una misma computadora se probaron dos configuraciones, una con dos clientes de Windows y otra con un servidor Linux en WSL y un cliente de Windows. Aún falta verificar el juego en dos equipos físicos distintos. El [prototipo en TypeScript](../../../design/) se ejecuta por separado con `npm ci` y `npx vite design`. Tiene sus propias reglas, partidas guardadas y funciones de red.

Abre **Doi-chieu-meme.html** en la carpeta del ejecutable de Windows para comparar una carta con las [fuentes del meme](../../../arena/data/meme-review.json). La página indica por separado si se verificó la identidad del meme y qué tan bien coincide la imagen. En el juego para Windows, usa **Xem triệu hồi → Clip X1 của bạn** (**Galería de invocaciones → Tu clip X1**) para [previsualizar tu propio MP4 de X1 y marcar el momento del impacto](../../../docs/rust/CLIP-X1.md) durante esa sesión. Abre **Gom-anh.html** para organizar las imágenes de reemplazo por número o preparar un solo ZIP. Ninguna de las dos páginas envía archivos a un servidor.

Ejecuta `node scripts/arena/balance-book.mjs` y abre `arena/out/guide/Can-bang.html` para consultar la [comparación de los 35 mazos](../../../docs/rust/DOI-CHIEU-BOT.md). Puedes filtrar por rival, comparar los niveles de los bots o ver cómo cambia el porcentaje de victorias al reunir las seis piezas si reemplazas una sola carta. El visor funciona sin conexión. Tanto el visor como las notas están en vietnamita.

### Encuentra las seis piezas originales

Busca **Kẻ Nhảy Múa** o **Vũ Công Người Brazil** para ver las cartas X1–X6 con sus nombres actuales. Si buscas **Ricardo Milos**, también aparecerá la carta de Equipo US18. Para ganar con las seis piezas, reúne los seis códigos distintos de X1 a X6 entre las cartas que tienes en la mano y las que están boca arriba en tu campo. Abre **Xem triệu hồi → Xem Phá Phong Ấn** (**Galería de invocaciones** → Ver cómo se rompe el sello) para volver a ver el desenlace con las seis cartas originales.

El filtro **Đã khớp** (Coincidencia verificada) incluye 649 cartas activas con el meme verificado y una imagen que coincide. Otras 133 todavía necesitan una imagen. La [guía para enviar imágenes numeradas](../../../docs/rust/NHAN-ANH.md) explica cómo reunir los archivos originales y las notas sobre sus fuentes en un solo ZIP.

## Haz una propuesta

[Meme Duel Studio](../../../studio/README.en.md) es un editor independiente que funciona sin conexión. Compara un borrador con la carta original, ejecuta pruebas por pares con bots en Rust y exporta la propuesta para que la revise el equipo de desarrollo. En la versión pública, el espacio para la ilustración queda libre para que uses archivos locales. Incluye fuentes que demuestren que el meme existe y que otras personas lo han reutilizado.

## Trabaja en las reglas

Para estas pruebas basta con la versión estable de Rust y Cargo.

```sh
cargo test --locked -p meme-duel-core
cargo run --locked --release -p meme-duel-core --example album_lines -- --check
```

## Compila el juego para Windows

Necesitas Windows x64, PowerShell, Rust, Node.js 24 o posterior y Unity Editor **6000.3.30f1** con el módulo de compilación para Windows. Cierra el proyecto en el editor antes de compilar en modo por lotes. Ejecuta estos comandos desde la raíz del repositorio.

```powershell
npm ci
npx playwright install chromium
.\scripts\arena\build.ps1
.\arena\out\Windows\MemeDuel.exe
```

Si instalaste Unity en otra ubicación, usa `-Unity 'path-to-Unity.exe'`. La opción `-StageOnly` prepara las bibliotecas nativas, los archivos de impresión de las cartas y los recursos sin abrir el editor. Para distribuir una versión de prueba, ejecuta `.\scripts\arena\build.ps1 -ReleaseZip`. El script verifica el contenido de una nueva carpeta de preparación y crea `arena/out/Meme-Duel-Windows.zip`. Descomprime el ZIP completo en cada equipo. Antes de iniciar un duelo por LAN, comprueben que coincidan los códigos **BẢN** (Versión). La guía sin conexión está en `Choi-ngay.html`.

## Guía del código fuente

| Área | Por dónde empezar |
|---|---|
| Jugadas válidas, efectos, privacidad e IA | [Núcleo en Rust](../../../arena/core/src/) · [Efectos](../../../arena/core/src/skills.rs) · [Información visible para cada jugador](../../../arena/core/src/view.rs) · [IA](../../../docs/rust/BOT.md) |
| Datos de las cartas, diseño de mazos y equilibrio | [Asignaciones](../../../arena/data/rules.tsv) · [Mazos](../../../arena/data/presets.json) · [Estrategias](../../../arena/data/strategy.tsv) · [Mediciones de referencia](../../../docs/rust/CAN-BANG.md) |
| Cliente del juego | [Unity](../../../unity/MemeDuel/Assets/Scripts/) · [Blender](../../../arena/blender/) · [Identidad visual](../../../arena/brand/) |
| Rendimiento y LAN | [Mediciones](../../../docs/rust/HIEU-NANG-KHO.md) · [Herramientas](../../../docs/rust/REFRAME-TOI-UU.md) · [LAN](../../../docs/rust/LAN.md) · [Salas por Internet](../../../docs/rust/CHOI-VOI-BAN.md) |
| Recursos | [Verificación de imágenes](../../../scripts/images/README.md) · [Diseños de impresión](../../../arena/print/) · [Créditos](../../../docs/rust/credit/Ghi-cong.md) |

## Comunidad

[Envía una idea o reporta un error](https://github.com/JameSteven404/meme-duel/issues/new/choose). La comunidad puede proponer cartas y efectos. El equipo responsable del juego prueba las interacciones y define los valores finales para el juego competitivo. Consulta la [guía de contribución](CONTRIBUTING.md). Evita publicar partidas guardadas privadas, datos que permitan identificar a alguien o códigos de sala. Para corregir los créditos o pedir que se retire una imagen, incluye el código de la carta y la fuente.

El código y los textos del proyecto se distribuyen bajo la licencia [GNU AGPL v3](../../../LICENSE). Las fuentes tipográficas y las imágenes tienen sus propios créditos y condiciones de uso. Este proyecto independiente de la comunidad no está afiliado a Konami ni a la franquicia Yu-Gi-Oh!
