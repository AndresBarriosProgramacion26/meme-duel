# Cómo contribuir a Meme Duel

<!-- languages -->
[Tiếng Việt](../../../CONTRIBUTING.md) · [English](../../../CONTRIBUTING.en.md) · [日本語](../ja/CONTRIBUTING.md) · [한국어](../ko/CONTRIBUTING.md) · [简体中文](../zh-Hans/CONTRIBUTING.md) · [繁體中文](../zh-Hant/CONTRIBUTING.md) · **Español (Latinoamérica)** · [Português (Brasil)](../pt-BR/CONTRIBUTING.md) · [Français](../fr/CONTRIBUTING.md) · [Deutsch](../de/CONTRIBUTING.md) · [Italiano](../it/CONTRIBUTING.md)
<!-- /languages -->

[Primeros pasos](README.md) · [Reglas en vietnamita](../../../docs/rust/LUAT.md)

Puedes proponer una línea de diálogo, mostrar un caso en el que falla una regla o diseñar una carta completamente nueva. Puedes [presentar tu propuesta](https://github.com/JameSteven404/meme-duel/issues/new?template=de-xuat-la-bai.md) en inglés o vietnamita. Usa el código impreso en la carta para que otras personas la identifiquen sin importar el idioma.

## Abre el editor independiente

Con [Meme Duel Studio](../../../studio/README.en.md) puedes modificar una plantilla y revisar sin conexión pares de partidas de prueba entre bots. Si propones un meme nuevo, incluye el nombre original, un ejemplo de cómo lo ha reutilizado la comunidad y una forma de contrarrestar la carta. Adjunta el JSON exportado a la propuesta. Evita incluir en envíos públicos clips privados o imágenes de origen incierto. Quienes revisan las propuestas pueden ejecutar `node studio/review.mjs packet.json` en una copia local de confianza del repositorio.

### Verifica primero el meme original

Busca tanto el nombre que figuraba en las primeras versiones de la carta como el nombre más conocido del meme a nivel internacional. **Kẻ Nhảy Múa** encuentra las cartas X1–X6. **Ricardo Milos** también encuentra US18. Si propones un cambio de nombre, conserva el identificador, la imagen y la compatibilidad con las repeticiones. Agrega el título original a los [alias de búsqueda](../../../arena/data/print-aliases.json). Prueba las búsquedas con y sin signos diacríticos y por el código de cada carta.

Incluye una fuente del meme original y un ejemplo de cómo lo ha reutilizado la comunidad. Si es un video, indica el minuto y el segundo. Señala el detalle que permite reconocer el meme y que debe conservarse. Deja vacío el espacio de la ilustración hasta que esté disponible el archivo correcto. Puedes reunir varios originales con la [herramienta para enviar imágenes numeradas](../../../docs/rust/NHAN-ANH.md). Tanto al exportar el ZIP localmente como al editar en Studio, los archivos permanecen en tu computadora.

## De la idea a la carta oficial

1. **Busca la carta más parecida** en la colección o en la [lista de códigos](../../../arena/data/rules.tsv). Si el meme ya existe, describe una mejora concreta. También puedes probar una carta nueva como borrador.
2. **Describe un turno que se pueda jugar.** Indica el tipo de carta, qué activa el efecto, el costo, los objetivos, cómo se resuelve, cuántas veces se puede usar y qué pasa si desaparece un objetivo. Propón una combinación y una forma de interrumpirla. Sugerir valores para los atributos es opcional.
3. **Prueba la idea por separado.** Envía el borrador, la referencia y un ejemplo que otra persona pueda reproducir. La ilustración puede llegar después. Si hace falta programar un efecto nuevo, explica qué comportamiento no se puede representar con las habilidades existentes.
4. **El equipo de desarrollo decide los ajustes de equilibrio.** El equipo de reglas prueba qué pasa cuando empieza cada jugador y revisa las cartas duplicadas, los bucles, la información oculta y los enfrentamientos muy desiguales. Registra la versión, los rivales, la cantidad de partidas, las semillas usadas en las simulaciones y una comparación con las [mediciones de referencia](../../../docs/rust/CAN-BANG.md). Unas pocas victorias de un bot no bastan para sacar conclusiones.
5. **Incorpora la carta mediante un cambio revisado.** El equipo de mantenimiento revisa los cambios concretos en los datos y las pruebas. Los borradores, los resultados de las simulaciones y los adjuntos nunca modifican el juego oficial de forma automática. Conserva los identificadores, explica cómo revertir el cambio y prueba las partidas guardadas anteriores.

Este es un ejemplo de propuesta que se puede poner a prueba.

> Cuando otro monstruo de la misma familia deje el campo en combate, paga 500 LP para invocar en posición de defensa a un monstruo de nivel 3 o inferior de tu cementerio. Solo puedes usar este efecto una vez por turno por cada nombre de carta. Si el objetivo sale del cementerio antes de que se resuelva el efecto, no invoques nada. Así puedes conseguir material para una invocación posterior. Tu rival puede responder sacando al objetivo del cementerio.

## Ilustraciones y normas de la comunidad

- Busca un humor que se entienda en distintas culturas. Evita los chistes basados en la raza, el origen étnico o la esclavitud y los contenidos que denigren a un grupo.
- No conviertas a particulares en el blanco de las bromas ni inventes historias sobre figuras públicas. Evita burlarte de las víctimas, usar acusaciones penales como remate de un chiste o fomentar delitos.
- Excluye la pornografía, las imágenes explícitas de violencia real y las fotos privadas. Envía solo material que tengas derecho a compartir. Si tienes dudas sobre los derechos, incluye un enlace a la fuente y una descripción. Indica la autoría, la página original, las condiciones de uso y los cambios realizados. Usa el código de la carta para identificar una imagen al solicitar una corrección o su retiro.
- Conserva el archivo original, el rostro, el texto y el remate del chiste. Sugiere qué parte destacar dentro de un encuadre cuadrado. Evita redibujar al protagonista, estirar la imagen o desenfocar los bordes. Consulta la [guía de revisión de imágenes](../../../scripts/images/README.md).

## Desarrollo

Crea una rama a partir de la última versión de `main` y elige `main` como rama de destino de tu solicitud de cambios (PR). El prototipo web tiene sus propias reglas. Cada cambio debe poder probarse y revertirse por separado.

| Área | Por dónde empezar |
|---|---|
| Efectos, tipos y costos | [Asignaciones](../../../arena/data/rules.tsv), [habilidades](../../../arena/core/src/skills.rs), [resolución](../../../arena/core/src/resolve.rs). Prueba las jugadas válidas, las rechazadas y las respuestas. |
| Mazos prediseñados y bots | [Mazos](../../../arena/data/presets.json), [estrategia](../../../arena/data/strategy.tsv), [diseño de los bots](../../../docs/rust/BOT.md). Usa los mismos rivales y las mismas semillas. Respeta quién empieza en cada partida. |
| Partidas, guardado y red | [Información visible para cada jugador](../../../arena/core/src/view.rs), [modelo de sala](../../../arena/room/README.md). Mantén el comportamiento determinista de las reglas. Cada bot y cada jugador remoto solo puede ver su propia mano. |
| Presentación | [Cliente](../../../unity/MemeDuel/Assets/Scripts/Client/), [ilustraciones en 2D](../../../unity/MemeDuel/Assets/Scripts/Illustrations/). Prueba con ventanas pequeñas, movimiento reducido y sonido desactivado. Elimina los datos personales de las capturas de pantalla. |
| Web | [Código fuente](../../../src/), [pruebas](../../../tests/). Usa TypeScript en modo estricto. Mantén las reglas de `src/engine/` independientes del DOM, de la red y de `Math.random`. |

Ejecuta las pruebas que correspondan desde la raíz del repositorio. Para trabajar en las reglas basta con la versión estable de Rust y Cargo. Consulta las [instrucciones para compilar el juego en Windows](README.md).

```sh
cargo fmt --all -- --check
cargo clippy --locked --workspace --all-targets -- -D warnings
cargo test --locked --workspace --release
cargo run --release --locked -p meme-duel-core --example album_lines -- --check
```

Las pruebas de los datos compartidos y de la versión web requieren Node.js 24 o posterior. Las pruebas de imágenes también necesitan que `ffmpeg` y `ffprobe` estén en PATH.

```sh
npm ci
node scripts/arena/export.mjs --check
node scripts/arena/sources.mjs --inputs-only
node --test scripts/images/*.test.mjs
npm run typecheck
npm test
```

Incluye los archivos `.meta` de Unity. Vuelve a generar los archivos derivados a partir de sus fuentes. Guarda los experimentos en `arena/local/` y las compilaciones en `arena/out/`. No incluyas secretos, códigos de invitación, partidas guardadas personales, recursos sin licencia ni registros con rutas privadas en tus commits.

## Comprueba los cambios

[Elige las pruebas correspondientes](../../../docs/rust/QA.md). Si modificaste la colección, compara la primera apertura al entrar al menú con la primera apertura después de esperar a que termine de cargarse. Si modificaste la conexión LAN, prueba como anfitrión y como invitado, interrumpe la conexión y vuelve a conectarte. Indica si los dos jugadores usaron equipos físicos distintos.

Al traducir, conserva los nombres de los botones en vietnamita junto a sus explicaciones y los comandos de la guía en inglés. Verifica los enlaces con `node scripts/arena/community-docs.mjs`. Si agregas un idioma, usa la opción `--write` para actualizar el selector de idiomas.

## Reportes y revisión

Al [reportar un error](https://github.com/JameSteven404/meme-duel/issues/new?template=bao-loi.md), incluye la versión, los códigos de las cartas, los mazos, los pasos para reproducirlo y el resultado esperado. Si el reporte incluye información sensible, usa la opción de reporte privado de Security cuando esté disponible. En público, describe solo el impacto general. Incluye en cada PR los comandos utilizados, las limitaciones y un plan de verificación. El código y los textos se rigen por la [licencia del proyecto](../../../LICENSE). Revisa por separado las condiciones de uso de las fuentes tipográficas, las ilustraciones y el audio.
