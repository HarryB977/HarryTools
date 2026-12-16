# Changelog

## [1.0.0-beta.4] - 2026-12-16
### Añadido
- `ChoiceView` crea los botones de las respuestas: con un botón en **Option Prefab** (prefab o botón de la escena) hace una copia por respuesta, la elige al pulsarla, sigue la selección con ratón, teclado y mando, y muestra las bloqueadas con su motivo y las ya elegidas atenuadas. Sin **Option Prefab** funciona como antes.
- `ChoiceView`: **Option Parent**, **Timer Fill** (imagen que se vacía con el temporizador), **Seen Alpha**, la lista `Buttons` y el método `RefreshOption` para cambiar el aspecto de cada respuesta en una subclase.

### Arreglado
- Una misma pulsación ya no responde una pregunta y completa la línea siguiente: `Advance` se ignora en el frame en que se responde, y los botones no responden en el frame en que aparece la pregunta.

### Documentación
- El README es ahora una guía paso a paso y el detalle está en `REFERENCE.md`.
- Instalación de PrimeTween explicada paso a paso, desde el Package Manager o desde la Asset Store.

## [1.0.0-beta.3] - 2026-11-19
### Añadido
- Comentario de contexto en cada entrada de las tablas, para quien traduce: tipo de texto, diálogo, personaje de origen, de dónde viene en el recorrido y nota para traducción.
- Orden de las entradas por el recorrido del diálogo. Comentarios y orden se actualizan al guardar el diálogo, antes de subir a la hoja y después de bajar.
- Las entradas se borran de todas las tablas al borrar un nodo o una respuesta, en el mismo paso de Undo, y **Clean orphan entries** limpia las que quedaron huérfanas.
- Las colecciones de diálogo y la de personajes reciben su tabla al añadir un idioma al proyecto.
- Traducciones desactualizadas: cada traducción guarda el texto de origen con el que se escribió o revisó (`SourceSnapshot`). Se marcan como **Outdated** en el panel lateral, con el texto anterior, y se dan por revisadas con **Mark as reviewed** y **Mark all as reviewed**. Una traducción anterior a esta versión se marca cuando cambia su original, y duplicar un diálogo conserva las marcas.
- Colección propia `DialogueCharacters` para los nombres de los personajes, con ID estable por personaje, traducciones y marcas de revisión en su Inspector, y el botón **Move to dialogue characters table**, que copia a la colección el nombre de los que usan otra tabla. Un personaje duplicado cuyo nombre es su propia entrada copia el nombre a una entrada nueva.
- Sincronización con Google Sheets: pestaña por diálogo y pestaña `Characters`, columnas de clave, comentarios, texto por idioma y `<código> Status`, **Push all / Pull all**, botones **Push** y **Pull** en la barra del graph, **Test connection** y configuración solo de editor fuera de las builds. Subir baja siempre primero, la hoja gana solo si la misma traducción cambió en los dos sitios y una celda vacía nunca borra una traducción. Las filas desconocidas se conservan al final y no se importan, y las notas de celda de la clave y de cada idioma siguen a su fila al subir. Las columnas se localizan por el título de su cabecera, y las de idioma por su código. La pestaña de cada colección se recuerda por hoja. Con una clave de API solo se puede bajar.
- Avisos del validador: textos sin traducir, traducciones desactualizadas, diferencias de marcas o eventos entre el original y una traducción, y nombre de personaje sin traducir.
- Guía de Google Sheets desde cero en el README.

## [1.0.0-beta.2] - 2026-11-18
### Añadido
- Ventana del graph (**Window > HarryTools > Dialogue Graph**, doble clic en el asset o **Open Graph** en el Inspector) para crear, conectar y editar todos los nodos, con deshacer y sin botón de guardar.
- Creación rápida de nodos con Espacio o clic derecho, y al soltar una conexión en un hueco vacío. Los nodos muestran un resumen de solo lectura (personaje y texto cortado con "…", sin marcas de texto) con un ancho común; Start y End son compactos, y las conexiones que vuelven atrás se dibujan más tenues.
- Panel lateral con las propiedades del nodo en secciones plegables por tipo (su estado se recuerda en la sesión), o los ajustes del diálogo sin selección. Las traducciones de líneas, respuestas y motivos de bloqueo se editan en él, una por idioma del proyecto.
- Grupos con título y color (Ctrl+G, sacar con Shift o **Remove from Group**) y notas, guardados en el asset. Ajuste a cuadrícula, minimapa, alinear y distribuir, **Auto Layout** (se ejecuta solo una vez en los diálogos cuyos nodos están todos en el origen), copiar, pegar y duplicar con IDs nuevos.
- Buscador de nodos (Ctrl+F) por texto, personaje, nota de guion y tipo.
- Validación en la ventana con lista de avisos y notas informativas, marcas en los nodos y **Revalidate all**, que también detecta los diálogos lanzados como ambientales desde `DialogueLauncher` de escenas abiertas y prefabs.
- Depuración en Play: nodo activo iluminado, conexiones recorridas marcadas, selector de conversación y **Follow**, que cambia de diálogo con los saltos. El lienzo y el panel son de solo lectura en Play.
- Eventos `Dialogue.NodeEntered` y `DialogueRun.NodeEntered`, lanzados al entrar en cada nodo.
- Aviso en consola, una vez por diálogo y sesión, cuando una conversación ambiental llega a una decisión.

### Cambiado
- El Inspector del `DialogueAsset` deja de ser el editor de nodos: muestra los ajustes del diálogo, un resumen y **Open Graph**.
- El campo `[DialogueText]` ya no muestra los demás idiomas de solo lectura: se editan en la sección **Translations** del panel lateral.

### Corregido
- Al salir de Play sin recarga de dominio, `Dialogue.Main` y `Dialogue.Active` conservaban las conversaciones de la sesión y un `Dialogue.Start` principal posterior en modo edición devolvía `null`. Ahora se descartan al volver al modo edición.

## [1.0.0-beta.1] - 2026-11-17
### Añadido
- `DialogueAsset` con nodos de inicio, línea, decisión, rama, acciones, salto a otro diálogo (continuar o entrar y volver) y fin, conectados por IDs estables. Ajustes por diálogo: tiempo propio, política de ambientales propia y permitir saltar.
- `DialogueCharacter` (nombre localizado y voz de tecleo de `texteffects`) y `ChoiceTag`.
- Servicio `Dialogue` y `DialogueRun`: conversaciones principales (una a la vez) y ambientales, `Advance`, `Skip`, `Pause`, `Resume`, `Stop`, `PauseAll`, `ResumeAll`, `StopAll`, y eventos `Started`, `Ended`, `LineStarted`, `LineEnded`, `ChoicePresented` y `ChoiceMade`.
- Líneas con delays antes y después, acciones antes, al empezar y al terminar, tabla de eventos del texto y vida y avance propios opcionales.
- Decisiones con temporizador opcional (elegir la seleccionada o tomar "sin respuesta"), etiquetas, condiciones de visibilidad y disponibilidad con motivo de bloqueo, respuesta por defecto, selección inicial configurable, estado tras elegir (marcar como vista, desactivar u ocultar) y acciones al elegir. Control con `MoveSelection`, `Select`, `Confirm` y `Choose`.
- Políticas de ambientales al empezar una principal (`Continue`, `Pause`, `Silence`), por llamada, por diálogo o en Settings.
- Saltar conversaciones hasta la siguiente decisión o el final, ejecutando en orden sus acciones y eventos salvo los marcados para no ejecutarse al saltar.
- Tiempo escalado o no escalado por conversación (por defecto no escalado).
- `DialogueActor` y resolución de actores (asignados, el más cercano al origen o el primero registrado), como `Self` de las acciones y eventos de sus líneas.
- `LineContainer` (líneas máximas, reutilizar la vista con una sola línea, salida de líneas por antigüedad, por tiempo o ambas, vida, avance, contenedor principal y ambiental por defecto, enrutado) y vistas base `LineView` y `ChoiceView` sobre UGUI y `EffectText`.
- `DialogueMemory`: veces reproducido y respuestas elegidas por diálogo, con `Capture` / `Restore` y el ayudante `DialogueMemoryLocalSave` sobre `localdata`.
- `DialogueHistory` opcional con máximo de entradas y borrado al terminar cada conversación principal o manual.
- `DialogueLauncher` (manual, en `Start` o al activarse).
- Condiciones **Choice Was Chosen**, **Play Count** e **Is Main Dialogue Running** y acciones **Start Dialogue**, **Stop Dialogue**, **Skip Dialogue**, **Advance Dialogue** y **Forget Dialogue**.
- Localización automática: una String Table Collection por diálogo, claves derivadas de los IDs y texto escrito en el idioma de origen desde el inspector, con las demás traducciones visibles de solo lectura. Duplicar un diálogo crea una copia independiente con su propia colección.
- Inspector provisional del `DialogueAsset` para añadir, editar y quitar nodos, y `DialogueSettings` en **Project Settings > HarryTools > Dialogue**.
