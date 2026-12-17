# Changelog

## [1.0.0-beta.8] - 2026-12-17
### Cambiado
- El asset de ajustes se crea en `Assets/HarryTools/Audio/Resources`, como en el resto de HarryTools, en lugar de en `Assets/Resources/HarryTools`. Si está en la carpeta anterior sigue funcionando, y al abrir la página de ajustes se mueve a la nueva conservando sus valores.

### Documentación
- El paquete ya está en OpenUPM: se instala con un solo comando, `openupm add com.harryb97.tools.audio@1.0.0-beta.8`.

## [1.0.0-beta.7] - 2026-12-16
### Añadido
- `AudioEmitter.Play` y `AudioEmitter.Say` aceptan también las referencias generadas del catálogo (`SoundRef` y `VoiceRef`).

### Documentación
- El README es ahora una guía paso a paso y el detalle está en `REFERENCE.md`.
- Corregida la instalación: el paquete no está en OpenUPM y se instala por URL de git, con sus dependencias antes.

## [1.0.0-beta.6] - 2026-12-10
### Añadido
- Sample de acústica: geometría sobre `Physics2D` (`PhysicsGeometry2D`). Traza los colliders 2D en el plano XY del mundo, en el hilo principal, y reescala la distancia de cada impacto a la longitud 3D del rayo. Ignora los triggers y los impactos a distancia 0 de un collider que contiene el origen del rayo, sin tocar `Physics2D.queriesStartInColliders` ni `Physics2D.queriesHitTriggers`.
- `Space` en el perfil de acústica (`Physics3D` por defecto o `Physics2D`) y la tabla `PhysicsMaterials2D` (`PhysicsMaterial2D` → `AcousticMaterial`). `AcousticSurface` sirve igual en objetos 2D. Un collider 2D sin material físico usa el de su `Rigidbody2D`.
- El sample compila sin el módulo Physics 2D: lo que depende de él va bajo el símbolo `HARRYTOOLS_ACOUSTICS_PHYSICS2D`, que el asmdef define cuando el módulo está instalado.
- Oclusión, transmisión, eco por sala y pathing sobre `Physics2D`. En el plano, los puntos de oclusión y las direcciones del eco forman un círculo, y las sondas del pathing ocupan una sola capa con 4 esquinas por celda, sin conexiones verticales, en una región circular de `ProbeRadius`. `ProbeVerticalExtent` se ignora en 2D.
- Los rayos 2D se lanzan en el hilo principal, enteros y de forma síncrona: `MainThreadBudgetMs` no limita su tiempo, el tope por frame es `RayBudgetPerFrame`. El presupuesto en milisegundos solo aplaza la lectura, la búsqueda del pathing y el otro módulo.
- En 2D, la diferencia de profundidad entre el oyente y la fuente suma distancia al rolloff del núcleo y a la longitud del camino del pathing, y la posición percibida conserva la profundidad de la fuente.
- Una superficie sin grosor (`EdgeCollider2D`, o `CompositeCollider2D` en modo contorno sin `edgeRadius`) cuenta como una pared con el grosor de referencia: el grosor de referencia se usa cuando la entrada y la salida del rayo coinciden. Una pared fina conserva su grosor medido.
- Una fuente y un oyente en el mismo punto XY del plano, aunque a distinta profundidad, no reciben oclusión, transmisión ni camino; el sonido directo solo recibe la absorción del aire y el eco de la sala se aplica.
- Si el perfil pide `Physics2D` y el proyecto no tiene el módulo Physics 2D, un aviso en la consola y la acústica no arranca: los sonidos suenan con el 3D estándar del núcleo.
- Cambiar en runtime entre un perfil 3D y uno 2D detiene la simulación y la vuelve a crear con la otra geometría. Las voces siguen sonando, sin efectos acústicos durante al menos uno o dos frames; las celdas de eco y la región de sondas tardan más en llenarse.
- Preset `Presets/DefaultProfile2D.asset`: `Space = Physics2D` y `RayBudgetPerFrame = 128`.
- Demo `AcousticsTopDown` (`Demo2D/`): la casa de la demo 3D vista desde arriba, con sprites y colliders 2D, el oyente en el plano y las mismas teclas. Requiere el Input System y el módulo Physics 2D.

## [1.0.0-beta.5] - 2026-11-10
### Añadido
- `SpatialSettings.GainAt(distancia)`: ganancia de la curva de rolloff a una distancia del oyente. Es la misma estimación que usa el núcleo para elegir qué voces robar o simular.
- Sample de acústica: fórmulas de camino (`PathMath`) y los campos de perfil del pathing (`Pathing`, `ProbeRadius`, `ProbeSpacing`, `ProbeVerticalExtent`, `MaxProbes`, `PathRaysPerFrame`, `PathMaxOpen`, `PathMidDbPerMeter`, `PathHighDbPerMeter`).
- `MaxWallThickness` en el perfil de acústica (0,6 m por defecto): limita el grosor medido para la transmisión.
- Pathing en el sample de acústica: rejilla de sondas fija al mundo alrededor del oyente, conexiones por rayos (con dos líneas paralelas para puertas más estrechas que la separación), búsqueda de camino troceada por tiempo y detección de colliders que se mueven, aparecen o se destruyen en unos 0,5 s. Un sonido tapado se oye por la puerta o abertura por la que llega, con su volumen y filtros según el rodeo.
- Gizmos del pathing en la vista de escena: sondas, conexiones abiertas, y por voz el camino elegido, el ancla y la posición percibida.

### Cambiado
- Una malla que forma varias paredes ya no mide como grosor todo lo que hay entre ellas: el grosor se limita a `MaxWallThickness`.
- Los perfiles de acústica existentes reciben `Pathing = true` al actualizar, lo que cuesta rayos, CPU y memoria (unos 2,5 MB con 4096 sondas). Apágalo en el perfil para volver al comportamiento de la beta.4 (salvo por el tope de `MaxWallThickness`).

## [1.0.0-beta.4] - 2026-11-09
### Añadido
- Canal de reverb por voz en el contrato acústico: `AcousticResult.HasReverb` y `AcousticResult.Reverb` (`AcousticReverb` con `Wet`, `DecayTime`, `HighFrequencyRatio` y `ReflectionsDelay`). Cada voz lleva un `AudioReverbFilter` apagado que se enciende con la reverb de los módulos acústicos y se suaviza igual que el resto de valores.
- Colas de reverb: al acabar una voz con eco, su reverb sigue sonando hasta 5 s. `Ended` ocurre al acabar el clip, no la cola. `Stop(0f)` y `Audio.StopAll` la cortan.
- `RoomModule` en el sample de acústica: cada sonido recibe el eco de la sala donde está, calculado con rayos compartidos por celdas (`Reverb`, `RoomMaxDistance`, `RoomCellSize`, `RoomRays`, `RoomRaysPerUpdate` y `ReverbWet` en el perfil, y `ReverbSend` en la extensión por sonido).
- Gizmos del eco en la vista de escena: celda de la sala, esfera del recorrido libre medio y color según `Wet`.
- Demo `AcousticsHouse`: tecla R para oír un sonido corto con su cola, salón con moqueta y cochera metálica.

### Cambiado
- `AcousticResult` gana el canal de reverb y cada voz lleva un `AudioReverbFilter`.
- Si varios módulos acústicos escriben reverb, gana el último en `Order`. Sin módulos que la escriban el núcleo se comporta igual que antes (filtro apagado y sin colas). En WebGL no hay reverb ni colas.

## [1.0.0-beta.3] - 2026-11-09
### Añadido
- Sample de acústica (`Samples~/Acoustics`): materiales acústicos (`AcousticMaterial`, `AcousticSurface`), perfiles de calidad con overrides por plataforma (`AcousticProfile`), extensión por asset (`AcousticSourceExtension`) y ocho materiales de ejemplo.
- Módulo de propagación del sample de acústica: oclusión por rayos, transmisión por materiales y grosor, absorción del aire y suelo de audibilidad, con un presupuesto de rayos por frame sin basura por tick.
- Gizmos de depuración en la vista de escena (opción *Debug Gizmos* del `AcousticsBootstrap`): rayos libres o bloqueados, superficies atravesadas y resultado por voz.
- Demo `AcousticsHouse` del sample de acústica: una casa con radio que se puede coger, una puerta que se abre y un muro que se destruye.

## [1.0.0-beta.2] - 2026-11-06
### Añadido
- `AudioHandle` expone `Clip`, `Duration`, `IsLooping`, `Position`, `Is3D` y `Elapsed` (tiempo de audio sonado, sin el `Delay` ni el tiempo en pausa).
- `AudioHandle.InDelay`: `true` mientras no ha pasado el `Delay` del asset (la reproducción existe pero aún no se oye).
- `MusicChannel.Elapsed`: segundos sonados de la pista actual, sin reinicio en el paso de intro a loop y congelados con la pausa.
- Sample de subtítulos (`Samples~/Subtitles`, requiere Unity Localization): extensión de subtítulos para los assets, eventos `Started`, `TextChanged` y `Ended`, distancia de escucha, opciones del jugador y escena de demo con un logger de consola.

### Cambiado
- `MusicChannel.Stop` sin fundido ahora lanza `Changed(null)`.

## [1.0.0-beta.1] - 2026-11-05
### Añadido
- Assets de audio: sonidos, música, voces, conversaciones, speakers y perfiles espaciales, con IDs estables y catálogo mantenido por el editor.
- Clase de ids generada (`Sounds`, `Music`, `Voices`, `Conversations`) y referencias serializables (`SoundRef`, `MusicRef`, `VoiceRef`, `ConversationRef`).
- Reproducción por bus con pooling, `AudioHandle` con generación, límite de instancias, cooldown, prioridades y selección de clips, sin GC en el camino normal.
- Música con crossfade, intro más loop, puntos de loop y `MusicZone`.
- Voces y conversaciones, `AudioEmitter` con política de cola e interrupción, y presets de efecto (paso bajo/alto, distorsión, eco).
- Buses con volumen, mute y ducking, pausa explícita y persistencia en `PlayerPrefs` o en un `IAudioSettingsStore` propio.
- Módulos acústicos enchufables (`IAcousticModule`) y soporte de WebGL sin mixer.
- `SoundPlayer` y nueve acciones para el paquete `actions`.
- Project Settings (`Project/HarryTools/Audio`), selector con búsqueda y previsualización en el inspector, y menú **Tools > HarryTools > Audio**.
