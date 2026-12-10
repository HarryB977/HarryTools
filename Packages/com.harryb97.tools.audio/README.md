# Audio

Sistema de audio para Unity, inspirado en [JSAM](https://github.com/Jacky-Yang/JSAM) (MIT):

- Catálogo de assets de audio (sonidos, música, voces, conversaciones y perfiles espaciales) con una clase generada para acceder a ellos desde código.
- Reproducción por bus con pooling, límite de instancias, cooldown y prioridades, sin GC en el camino normal.
- Música con crossfade, intro más loop y puntos de loop, y zonas de música.
- Voces y conversaciones con emisores, presets de efecto y colas.
- Volumen, mute, pausa y ducking por bus, con persistencia.
- Módulos acústicos enchufables (oclusión, reverb...) y compatibilidad con WebGL.
- Acciones opcionales para `actions` y un selector con búsqueda y previsualización en el inspector.
- Sample opcional de subtítulos localizados (requiere Unity Localization), con eventos para pintarlos con tu propia UI.

> **Beta:** la API aún puede cambiar antes de la 1.0.0.

## Instalación

Instala el paquete desde [OpenUPM](https://openupm.com/packages/com.harryb97.tools.audio/). La CLI añade también UniTask y los paquetes `com.harryb97.*` de los que depende:

```sh
openupm add com.harryb97.tools.audio@1.0.0-beta.6
```

Para instalarlo por URL de git hay que añadir también sus dependencias, porque Unity no las resuelve en ese caso. UniTask (`com.cysharp.unitask`) se instala desde OpenUPM:

```json
"com.harryb97.tools.audio": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.audio#audio/1.0.0-beta.6",
"com.harryb97.tools.gameloop": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.gameloop#gameloop/1.1.0",
"com.harryb97.tools.logger": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.logger#logger/1.0.3",
"com.harryb97.tools.domainreload": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.domainreload#domainreload/1.0.3",
"com.harryb97.tools.serializereferences": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.serializereferences#serializereferences/1.0.3",
"com.harryb97.harryutils": "https://github.com/HarryB977/HarryUtils.git#2.1.0",
"com.cysharp.unitask": "2.5.10"
```

Las acciones (carpeta `Actions/`, asmdef `HarryTools.Audio.Actions`) solo se compilan si el proyecto tiene los paquetes `actions` y `conditions`.

## Primeros pasos

1. Abre **Edit > Project Settings > HarryTools > Audio** (o **Tools > HarryTools > Audio > Open Settings**). Ahí se crea el `AudioProjectSettings` y se configuran el mixer, el catálogo, los buses, el ducking, los límites de voces y la ruta del fichero de ids generado.
2. Crea la carpeta `Assets/Audio` (es la **Category Root Folder** por defecto). Sus subcarpetas pasan a ser los grupos de la clase generada.
3. Crea un sonido con **Create > HarryTools > Audio > Sound** dentro de, por ejemplo, `Assets/Audio/Player/`, y asigna uno o varios clips.
4. Reprodúcelo:

```csharp
using HarryTools.Audio;

Audio.Play(Sounds.Player.Jump);                       // sin posición: sigue al AudioListener (origen si no hay)
Audio.Play(Sounds.Player.Jump, transform.position);   // 3D en un punto
Audio.Play(Sounds.Player.Footstep, transform);        // 3D siguiendo a un transform
```

El mixer es opcional: si no hay, el volumen se multiplica en cada `AudioSource`.

> Dentro de código en un namespace `HarryTools.*` distinto de `HarryTools.Audio`, `Audio` puede resolverse al namespace en lugar de a la clase. Usa `HarryTools.Audio.Audio` o un alias (`using AudioSystem = HarryTools.Audio.Audio;`), igual que `UI` en el paquete `ui`.

## Tipos de asset

| Asset | Menú | Para qué |
|---|---|---|
| **Sound** | Create > HarryTools > Audio > Sound | Efectos. Bus SFX por defecto |
| **Music** | Create > HarryTools > Audio > Music | Pistas largas con intro y puntos de loop. Bus Music |
| **Voice** | Create > HarryTools > Audio > Voice | Una línea de diálogo con su `Speaker`. Bus Voice |
| **Conversation** | Create > HarryTools > Audio > Conversation | Lista de voces con pausa entre líneas |
| **Speaker** | Create > HarryTools > Audio > Speaker | Quién habla; puede llevar un preset de efecto por defecto |
| **Effect Preset** | Create > HarryTools > Audio > Effect Preset | Filtros paso bajo/alto, distorsión y eco, y una salida de mixer opcional |
| **Spatial Profile** | Create > HarryTools > Audio > Spatial Profile | Ajustes espaciales reutilizables; sustituyen a los inline |
| **Catalog** | Create > HarryTools > Audio > Catalog | Lista de todos los assets; lo mantiene el editor |

Los sonidos, músicas y voces comparten estos ajustes: selección de clip (Random, RandomNoRepeat, Shuffle, Sequence), rango de volumen y pitch aleatorios, delay, **Cooldown**, **Max Instances** con su política (StealOldest, StealQuietest, Ignore), prioridad, bus, salida de mixer propia, ajustes espaciales, loop, FadeIn/FadeOut, *Ignore Pause* y *Follow Time Scale*.

Con el pool lleno, un sonido nuevo quita la voz menos audible (prioridad × volumen × atenuación estimada por distancia) entre las de prioridad igual o menor a la suya, y solo si es menos audible que él; si no, no suena. Una voz de prioridad mayor nunca se quita, por lejos que esté.

### IDs y clase generada

Cada asset recibe un ID estable. Si lo duplicas con Ctrl+D, el duplicado recibe uno nuevo y el original no cambia. El editor mantiene el catálogo y genera un fichero de ids (por defecto `Assets/HarryTools/Audio/AudioIds.g.cs`) con las clases `Sounds`, `Music`, `Voices` y `Conversations`, agrupadas por subcarpeta:

```csharp
Audio.Play(Sounds.Player.Jump);
Audio.Music.Play(Music.Menu.Theme);
Audio.Voices.Play(Voices.Npc.Greeting);
```

- Puedes forzar la regeneración con **Tools > HarryTools > Audio > Regenerate Ids**.
- La ubicación del fichero y el namespace de las clases (por defecto el global) se cambian en Project Settings. Se compila en el assembly de la carpeta donde esté: si el juego usa sus propios asmdef, ponlo dentro de la carpeta de uno de ellos.
- Renombrar o borrar un asset hace que el código que lo usaba deje de compilar. Es a propósito: así no quedan referencias rotas en silencio.
- Los campos `SoundRef`, `MusicRef`, `VoiceRef` y `ConversationRef` guardan el ID, no el asset. Una referencia a un asset que todavía no está en el catálogo se muestra como "Missing" hasta que el catálogo se reconstruye.
- El selector del inspector busca por nombre y tiene un botón ▶ para previsualizar el audio.

## Handles

`Audio.Play` devuelve un `AudioHandle`, una estructura con generación: si la voz ya se reutilizó para otro sonido, el handle antiguo no puede parar ni modificar el nuevo.

```csharp
AudioHandle h = Audio.Play(Sounds.Ambience.Wind, transform)
    .WithVolume(0.6f, 0.8f)
    .WithPitch(0.95f, 1.05f);

h.SetVolume(0.2f, 1.5f);   // a 0.2 en 1.5 s
h.At(otraPosicion);
h.Follow(otroTransform);
h.Pause(); h.Resume();
h.Stop(0.5f);              // con fundido; -1 usa el FadeOut del asset

h.OnEnded(_h => Debug.Log("fin"));
await h.WaitForEnd(token);

Audio.Started += _h => { };  Audio.Ended += _h => { };
Audio.Stop(Sounds.Ambience.Wind);
Audio.StopAll(0.5f);      // sonidos, voces y conversaciones; la música sigue (Audio.Music.Stop)
```

`IsValid`, `IsPlaying`, `IsPaused` y `Asset` consultan el estado actual. `InDelay` es `true` mientras no ha pasado el `Delay` del asset: la reproducción existe (y `Audio.Started` ya se lanzó) pero todavía no se oye. Si el transform que sigue un sonido se destruye, el sonido continúa en su última posición y termina con normalidad.

## Música

```csharp
Audio.Music.Play(Music.Menu.Theme);          // crossfade -1
Audio.Music.Play(Music.Level.Forest, 2f);    // crossfade de 2 s
Audio.Music.Stop();                          // Stop(-1)
Audio.Music.Pause(); Audio.Music.Resume();
Audio.Music.Changed += _asset => { };
```

- Crossfade `-1`: usa el `FadeIn` del asset si no suena nada; si ya suena algo, usa `DefaultCrossfade` de los ajustes. `Stop(-1)` usa el `FadeOut` del asset.
- Una pista puede tener un **Intro** que suena una vez antes del loop (`Clips[0]` es el loop), o **puntos de loop** (LoopStart/LoopEnd) dentro del clip. Los puntos de loop necesitan un rango de al menos 0,5 s.
- El pitch de la música es siempre 1: ni el rango de pitch ni *Follow Time Scale* se aplican.

### Zonas de música

Añade un **MusicZone** (Add Component > HarryTools > Audio > Music Zone) a un objeto con un collider (se recomienda trigger): Box, Sphere, Capsule o MeshCollider convexo. Mientras el listener esté dentro, suena su música; si hay zonas solapadas gana la de mayor `Priority` y, en empate, la última en la que se entró.

- Los `MeshCollider` tienen que ser convexos: la zona se comprueba con `ClosestPoint`.
- Al salir de todas las zonas se restaura la música previa a la primera zona, aunque se haya llamado a `Audio.Music.Play` estando dentro.

## Voces y conversaciones

```csharp
Audio.Voices.Play(Voices.Npc.Greeting, emisor);          // AudioHandle
ConversationHandle c = Audio.Voices.Play(Conversations.Shop.Intro);
await c.WaitForEnd(token);
c.Stop();
int linea = c.CurrentLine;

Audio.Voices.LineStarted += _info => { };
Audio.Voices.LineEnded += (_info, _interrupted) => { };
Audio.Voices.StopAll();
```

- Una conversación reproduce sus líneas en orden, con la `PauseAfter` de cada una. Esa pausa no cuenta mientras el audio (o el bus de la línea) o `AudioListener.pause` están en pausa, salvo que la voz tenga *Ignore Pause*.
- Las líneas en cola reservan una voz del pool: dimensiona **Max Voices** teniendo en cuenta las conversaciones que puedan estar activas a la vez.
- Si a una línea en cola le roban su voz, se descarta sin lanzar eventos.
- La reserva cuenta para `MaxInstances` y arranca el `Cooldown` del asset.

### Emisores

El componente **AudioEmitter** representa a un personaje: tiene un `Speaker`, un `Effect` opcional (si está vacío, usa el `DefaultEffect` del speaker) y una `BusyPolicy` (Queue: las líneas esperan su turno; Interrupt: una línea nueva corta la actual).

```csharp
emisor.Say(voz);       // VoiceAsset (p. ej. asignado en el inspector)
emisor.Play(sonido);   // SoundAsset, con el efecto del emisor
bool habla = emisor.IsSpeaking;
```

`Say` y `Play` del emisor reciben assets (`VoiceAsset`, `SoundAsset`), no las referencias generadas. Con una referencia, usa `Audio.Voices.Play(Voices.Npc.Greeting, emisor)`.

Si se destruye el GameObject del emisor en mitad de una línea, la conversación continúa en 2D.

### Presets de efecto: el teléfono

1. Crea un **Effect Preset** y activa *Low Pass* (cutoff 3000 Hz), *High Pass* (cutoff 500 Hz) y algo de *Distortion*.
2. Asígnalo como `Effect` del emisor del teléfono (o como `DefaultEffect` del speaker "Teléfono").
3. Cualquier línea o sonido que pase por ese emisor suena como una llamada.

## Buses, volumen, pausa y ducking

Los buses son `Master`, `Music`, `SFX`, `Ambience`, `Voice` y `UI`. Cada uno se asigna a un grupo del mixer y a un parámetro de volumen expuesto en dB (`MasterVolume`, `MusicVolume`...).

```csharp
Audio.SetVolume(AudioBus.Music, 0.5f);   // lineal 0..1
Audio.SetMuted(AudioBus.SFX, true);
float v = Audio.GetVolume(AudioBus.Music);
```

El volumen 0 se traduce a -80 dB (nunca `-Infinity`) y quitar el mute restaura el volumen anterior.

**Pausa**: es explícita, solo con `Audio.Pause()` y `Audio.Resume()`; no depende de `Time.timeScale`. `Audio.Pause(AudioBus.Master)` pausa todos los buses. Los assets con *Ignore Pause* siguen sonando, y *Follow Time Scale* (opcional por asset) escala el pitch con `Time.timeScale`.

**Ducking**: cada regla indica un bus disparador, un bus objetivo, la atenuación en dB y los tiempos de ataque y liberación. La atenuación se aplica como un desplazamiento en dB sobre el parámetro de volumen expuesto, y el disparador son las voces del bus que suenan y no están en pausa. Por ejemplo, bajar Music -8 dB mientras suena Voice.

### Persistencia

Los volúmenes y el mute se guardan en `PlayerPrefs` por defecto (clave `PersistenceKey` en los ajustes), con un guardado diferido para no escribir en cada cambio. Para otro sistema de guardado, implementa `IAudioSettingsStore` (por ejemplo, un adaptador para `localdata`) y asígnalo con `Audio.SetStore`, que carga los datos al asignarlo:

```csharp
public sealed class MiStore : IAudioSettingsStore {
    public async UniTask<AudioVolumeData?> Load() {
        // devuelve null si todavía no hay nada guardado
        return null;
    }

    public async UniTask Save(AudioVolumeData _data) {
        // guarda _data donde corresponda
    }
}

Audio.SetStore(new MiStore());
```

## Componentes

- **SoundPlayer** (Add Component > HarryTools > Audio > Sound Player): reproduce un sonido al activarse, al empezar o a mano (`Play`/`Stop`). Puede seguir al objeto y pararse al desactivarse.
- **AudioEmitter** y **MusicZone**: ver arriba.

## Acciones

Si el proyecto tiene `actions`, aparecen estas acciones en el menú **Audio**: *Play Sound*, *Stop Sound*, *Play Music*, *Stop Music*, *Play Voice*, *Play Conversation*, *Set Bus Volume*, *Pause Audio* y *Resume Audio*. Las de reproducción pueden esperar a que termine el audio y, si la lista se cancela, lo paran.

## Módulos acústicos

El núcleo no tiene código de geometría. Los efectos acústicos (oclusión, reverb...) los aportan módulos que implementan `IAcousticModule` y se registran con `Audio.RegisterModule(m)` / `Audio.UnregisterModule(m)`.

```csharp
public sealed class MiOclusion : IAcousticModule {
    public int Order => 0;
    public float UpdateInterval => 0.1f;   // 0 = en cada tick

    public void Evaluate(ReadOnlySpan<AcousticQuery> _queries, Span<AcousticResult> _results) {
        for (int i = 0; i < _queries.Length; i++) {
            bool tapado = Physics.Linecast(_queries[i].ListenerPosition, _queries[i].SourcePosition);
            _results[i].VolumeMultiplier = tapado ? 0.4f : 1f;
            _results[i].LowPassCutoff = tapado ? 1500f : AcousticResult.NeutralLowPass;
        }
    }
}
```

Contrato:

- Cada módulo escribe su propio resultado partiendo de un `AcousticResult.Neutral`; no se acumula sobre lo de otros módulos.
- El núcleo combina los resultados de todos los módulos en orden: los volúmenes se multiplican, gana el paso bajo más bajo y el paso alto más alto, y la posición percibida es la del último módulo que la fija.
- Un módulo con `UpdateInterval` sigue aportando su último resultado entre evaluaciones.
- Solo se simulan hasta `MaxSimulated` voces por tick.
- Un módulo puede escribir reverb (`HasReverb` y `Reverb`). Si varios lo hacen, gana el último en `Order`. Cada voz lleva un `AudioReverbFilter` apagado que se enciende con ese valor y se suaviza igual que el resto. Sin módulos que escriban reverb, el filtro sigue apagado y no hay colas.
- Un módulo que lanza una excepción se registra en la consola y se desregistra.
- `Evaluate` no debe reservar memoria si el juego busca cero GC.

## WebGL

En WebGL no hay efectos ni parámetros de mixer, así que:

- El volumen, el mute y el ducking por bus se aplican a `AudioSource.volume`.
- Los presets de efecto, los filtros y los módulos acústicos no se aplican.
- No se usa `PlayScheduled`.

## Sample de subtítulos

Sample opcional (Package Manager > HarryTools Audio > Samples > Subtitles) que añade subtítulos localizados a los sonidos, las voces y la música del catálogo. No pinta nada: lanza eventos y tu UI decide cómo mostrarlos. El núcleo no depende del sample ni de Unity Localization.

> **Beta:** el sample forma parte de la `1.0.0-beta.2` y su API puede cambiar antes de la 1.0.0.

### Instalación

1. Instala **Unity Localization** (`com.unity.localization`) **antes** de importar el sample; si no, el sample no compila.
2. Importa el sample desde el Package Manager.
3. La demo necesita unos ajustes de localización que un sample no puede traer. Una sola vez: **Edit > Project Settings > Localization > Create** para crear los *Localization Settings*, y en **Locale Generator** añade `English (en)` y `Spanish (es)`. Sin ellos la demo avisa una vez por consola y no muestra textos.
4. Abre `Demo/SubtitlesDemo.unity`. La demo lee el teclado con el **Input System** (`com.unity.inputsystem`); sin ese paquete los scripts de la demo no se compilan (el resto del sample sí) y la escena no hace nada. Si tu escena ya tiene un `AudioListener`, desactívalo: la demo trae el suyo.

### Uso

1. Añade a un asset de audio la extensión **Subtitle Extension** (lista *Extensions*, es un `[SerializeReference]`). Los speakers llevan la **Speaker Subtitle Extension** con el nombre localizado.
2. Cada **entrada** tiene un texto localizado (`LocalizedString`), un tipo (**Dialogue**, texto hablado, o **Caption**, descripción de un sonido), un `Delay` desde que el sonido empieza a oírse y una `Duration` (0 dura hasta la siguiente entrada del mismo tipo o hasta el final del audio).
3. Una **excepción por clip** (`ClipOverrides`) sustituye a las entradas del asset cuando suena ese clip. Es útil con assets de varios clips (un grito, un paso) cuyo texto cambia según el clip.
4. **Distancia:** un sonido 3D solo muestra sus subtítulos si el oyente está dentro de su distancia de escucha (15 m por defecto). Se cambia por asset (*Override Hearing Distance*) o globalmente con un `SubtitleSettings` (`Subtitles.Settings`, que también lleva el margen de salida para que no parpadee en el borde).
5. Engánchate a los eventos:

```csharp
using HarryTools.Audio.Subtitles;

Subtitles.Started += _info => Mostrar(_info.Id, _info.SpeakerName, _info.Text, _info.Kind);
Subtitles.TextChanged += _info => Cambiar(_info.Id, _info.Text);   // cambio de idioma con la línea visible
Subtitles.Ended += _info => Quitar(_info.Id);
```

Cada `Started` recibe exactamente un `Ended` con el mismo `Id`. `SubtitleInfo` lleva `Text`, `Kind`, `Speaker`, `SpeakerName`, `Asset`, `Handle`, `Duration`, `Position` e `Is3D`.

**La UI debe fiarse de `Ended`, no de `Duration`.** `Duration` es el tiempo previsto (`-1` si dura hasta que un sonido en loop pare) y puede no cumplirse: el audio puede pararse antes, o la distancia o las opciones del jugador pueden ocultar la línea.

### Detalles a tener en cuenta

- El texto llega tal cual sale de la tabla: no se interpretan marcas. Un `[wait=1]` en la tabla llega literal al evento (la demo incluye uno).
- Los subtítulos empiezan cuando el sonido empieza a oírse: si el asset tiene su propio `Delay`, ninguna línea sale antes de que pase, y si el sonido se para dentro de ese `Delay` no sale ninguna.
- Un sonido 3D decide si está a distancia de escucha en el primer frame después de `Play`, así que un `.At()` o `.Follow()` encadenado ya cuenta. Por eso sus líneas con `Delay` 0 aparecen un frame después del sonido; las de un sonido 2D salen en el mismo `Play`.
- Dos entradas del mismo tipo con el mismo `Delay`: la anterior no llega a mostrarse. Entradas de tipos distintos pueden coincidir.
- Con *End On Stop* desactivado, al parar el audio las líneas siguen el tiempo que les quedaba. Ese tiempo corre en tiempo no escalado, también con la pausa global.
- Para el hablante solo se usa `VoiceAsset.Speaker`; el speaker de un `AudioEmitter` no cuenta.
- Con una distancia de escucha `<= 0`, un sonido 3D nunca muestra sus subtítulos.
- **Música:** una pista con la extensión muestra sus subtítulos siempre (sin filtro de distancia). No hay `AudioHandle` (`Handle` no es válido). Al pasar del intro al loop la línea de tiempo no se reinicia; al cambiar de pista o pararla, las líneas de la anterior terminan como al parar un sonido: con *End On Stop* activado terminan en ese momento (en un crossfade, cuando empieza); con *End On Stop* desactivado siguen el tiempo que les quedaba.
- **Opciones del jugador:** `Subtitles.ShowDialogue` y `Subtitles.ShowCaptions` (activadas por defecto) ocultan cada tipo. Se guardan en `PlayerPrefs`; para guardarlas en otro sitio implementa `ISubtitleSettingsStore` (`Load` y `Save`) y pásalo a `Subtitles.SetStore`.
- Otra fuente de textos distinta de Unity Localization: implementa `ISubtitleTextSource` y pásala a `Subtitles.SetTextSource`.

### Demo

`SubtitlesDemo.unity` no tiene UI: `SubtitleConsoleLogger` escribe en la consola cada `Started`, `TextChanged` y `Ended`, por ejemplo `[Dialogue] Mara: Hey you! Over here. (2.2s) #2`. Mueve el oyente con WASD o las flechas (hacia la lluvia, a 20 m, para entrar en su distancia de 15 m) y usa las teclas:

| Tecla | Acción |
|---|---|
| 1 | El NPC dice un diálogo de dos entradas escalonadas |
| 2 | Sonido "attention call" con tres clips y excepciones por clip |
| 3 | Cambia de idioma (en/es) |
| 4 | Alterna `ShowDialogue` |
| 5 | Alterna `ShowCaptions` |

## Sample de acústica

Sample opcional (Package Manager > HarryTools Audio > Samples > Acoustics) que hace que los sonidos 3D se oigan distintos según lo que haya entre la fuente y el oyente. Es un módulo que se enchufa al núcleo (`IAcousticModule`); el núcleo no depende del sample.

> **Beta:** el sample forma parte de la `1.0.0-beta.6` y su API puede cambiar antes de la 1.0.0.

### Qué hace

- **Oclusión:** lanza rayos desde la fuente (el centro y puntos de una esfera alrededor) hasta el oyente. Cuantos más quedan tapados, más se apaga el sonido y más se filtran los agudos.
- **Transmisión:** lo que tapa deja pasar parte del sonido según el material y el grosor medido de lo que atraviesa el rayo. Una pared de ladrillo apenas deja pasar nada; una puerta de madera, bastante más.
- **Absorción del aire:** a más distancia, menos agudos.
- **Suelo de audibilidad:** un sonido totalmente tapado no baja de `FloorDb` (-30 dB por defecto), con un paso bajo y un paso alto máximos. Nunca se silencia del todo.
- **Eco por sala:** cada sonido recibe la reverb de la sala donde está él, no la del oyente (ver más abajo).
- **Pathing:** un sonido tapado también llega por puertas y aberturas, oído desde por donde entra (ver más abajo).

### Instalación y uso

1. Importa el sample desde el Package Manager. Necesita siempre el módulo Physics (3D) para compilar. Physics 2D es un añadido para los perfiles 2D (ver *Acústica en 2D*), no una alternativa.
2. Crea un **perfil** (**Create > HarryTools > Audio > Acoustics > Profile**) o usa `Presets/DefaultProfile.asset` (`Presets/DefaultProfile2D.asset` en 2D).
3. Añade a un objeto de la escena el componente **Acoustics Bootstrap** y asígnale el perfil. Simula mientras el componente está activo. También puedes llamar a `Acoustics.Use(perfil)` y `Acoustics.Stop()` desde código.
4. Asigna materiales a los colliders (ver más abajo).

### Perfil y overrides por plataforma

`AcousticProfile` agrupa los interruptores (`Occlusion`, `Transmission`, `AirAbsorption`, `Reverb`, `Pathing`), los presupuestos, las capas que bloquean el sonido (`Geometry`, sin triggers), el material por defecto y los límites del resultado (`FloorDb`, `MinLowPass`, `MaxHighPass`). La lista `PlatformOverrides` sustituye todo el perfil en las plataformas indicadas: por ejemplo, un perfil más barato para móvil con menos rayos y un intervalo mayor.

### Materiales

Un `AcousticMaterial` guarda, para tres bandas (graves, medios, agudos), cuánta energía absorbe y cuánta deja pasar a través de 0,2 m. El sample trae ocho de ejemplo en `Presets/` (ladrillo, hormigón, yeso, madera, vidrio, metal, moqueta y tela). Para un collider, se usa el primero que exista:

1. Un componente **Acoustic Surface** en el propio objeto o en un padre (el más cercano al collider).
2. El `PhysicsMaterial` del collider, si está en la lista `PhysicsMaterials` del perfil.
3. El `DefaultMaterial` del perfil. Sin ninguno, la superficie no deja pasar nada.

Basta con un **Acoustic Surface** en el padre de una pared compuesta de varias piezas. Para los colliders 2D, ver *Acústica en 2D*.

### Extensión por sonido

Añade la extensión **Acoustic Source Extension** a un asset de audio (lista *Extensions*) para ajustar ese sonido: `Radius` (radio en metros de la esfera que representa la fuente), `Exclude` (no simularlo) y `ReverbSend` (cuánto eco recibe ese sonido; 0 lo apaga, 1 es lo normal). Sin la extensión se usan los valores por defecto.

### Coste y presupuestos

Cada sonido simulado lanza 2 rayos centrales más `OcclusionRays` (8 por defecto). Con `Pathing`, cada sonido tapado suma hasta 16 rayos más por evaluación (en 2D, hasta 12: 4 esquinas y 8 candidatos), también de `RayBudgetPerFrame` (ver Pathing). El trabajo se limita por frame con `RayBudgetPerFrame` (256) y `MainThreadBudgetMs` (0,5 ms): lo que no cabe espera al siguiente frame y el sonido conserva su último resultado. Cada voz se reevalúa cada `UpdateInterval` (0,1 s). El núcleo solo simula hasta `MaxSimulated` voces por tick, las más audibles. El módulo no genera basura por tick; solo reserva memoria al crear o ampliar buffers.

### Eco por sala

Cada sonido simulado suena con el eco de la sala en la que está. Alrededor de la fuente se lanzan rayos en todas direcciones; con la distancia media hasta la primera superficie (el recorrido libre medio), cuánto escapa sin chocar y lo que absorbe el material de cada superficie se calcula la reverb: una cochera de hormigón vacía da un eco largo y marcado, un salón con moqueta casi no da. El oyente solo decide qué sonidos se oyen y con qué filtro, no qué eco tienen.

Los rayos se comparten por celdas de espacio: los sonidos que están en la misma celda usan la misma estimación. Cada celda guarda un anillo de muestras que se renueva poco a poco, así que si cambia la geometría (un muro que cae) el eco se actualiza solo sin detectar nada.

**Qué necesita una sala para dar eco:** colliders que la encierren, es decir paredes, suelo y techo. Un rayo que no choca con nada cuenta como espacio abierto, así que una sala sin collider de suelo o de techo suena como si estuviera al aire libre, con poco eco aunque tenga cuatro paredes. Un suelo solo, sin paredes ni techo, cuenta como exterior y no da eco. Los colliders pueden ser objetos solo de collider (invisibles) con un **Acoustic Surface** para fijar su material. La demo lo hace así: los suelos tienen collider y el salón y la cochera tienen un techo invisible (`Ceilings (colliders only)`).

Parámetros del perfil:

- `Reverb`: enciende o apaga el eco por sala.
- `RoomMaxDistance` (30 m): hasta dónde llegan los rayos. Un rayo que no choca cuenta como espacio abierto.
- `RoomCellSize` (2 m): tamaño de la celda. Más pequeña es más precisa y más cara.
- `RoomRays` (32): muestras que guarda cada celda.
- `RoomRaysPerUpdate` (8): rayos que se renuevan por actualización de una celda.
- `ReverbWet`: volumen del eco para todo el perfil. Se multiplica por el `ReverbSend` de cada sonido.

Con los valores por defecto una celda se renueva entera cada 0,4 s (32 rayos a 8 por actualización cada `UpdateInterval` de 0,1 s). Una celda recién creada no tiene eco hasta que llega la mitad de sus muestras; mientras tanto el sonido conserva el que tuviera. Una fuente que cruza celdas deprisa mantiene la última estimación hasta que la celda nueva está lista.

Los rayos de eco comparten presupuesto con la oclusión: cuando el presupuesto de rayos o de tiempo va justo, el sonido directo tiene prioridad sobre el eco.

**Colas:** al acabar un sonido con eco, su reverb se queda sonando unos instantes para que no se corte en seco.

- `Stop()` sin fundido deja el eco; `Stop(0f)` lo corta; `Audio.StopAll` corta también las colas.
- Una cola dura como máximo 5 s.
- `Ended`, `WaitForEnd`, las conversaciones y los subtítulos ocurren al acabar el clip, no al acabar la cola.
- Una voz en cola ocupa un hueco del pool y es la primera que se roba cuando el pool se llena, así que nunca impide un `Play` nuevo. Un handle antiguo no la toca. `Audio.Pause` la congela.

**Coste:** cada voz con eco lleva un `AudioReverbFilter`; el coste del mezclador crece con el número de voces simuladas, que el núcleo limita con `MaxSimulated`; las colas de eco tienen el mismo tope y, al superarlo, se corta la más antigua. El módulo no genera basura por tick.

**WebGL:** no hay reverb ni colas (no hay mixer ni filtros), igual que el resto de la acústica.

### Pathing

Con `Pathing` encendido, un sonido tapado por una pared también se oye por donde pueda llegar: la puerta abierta, el arco, el pasillo. En lugar de oírlo atravesar la pared, el oyente lo oye venir desde la abertura, y suena más fuerte cuanto más corto es el rodeo.

**Cómo funciona:** alrededor del oyente se reparte una rejilla de sondas, fija al mundo, con coordenadas `(k + 0,5) · ProbeSpacing` en los tres ejes. La región es un cilindro: `ProbeRadius` en horizontal y `ProbeVerticalExtent` arriba y abajo, con un tope de `MaxProbes`. La inundación avanza desde el oyente, así que en la inundación inicial con el oyente quieto, al llegar al tope faltan las sondas lejanas, nunca las cercanas. Cada sonda se conecta con sus vecinas (+x, +z, las dos diagonales en planta y +y) lanzando rayos en los dos sentidos; una conexión está abierta si la línea central entre las dos sondas, o una de las dos paralelas a ±`ProbeSpacing / 3`, está libre en los dos sentidos. Un único Dijkstra desde el oyente, troceado por tiempo, da el camino más corto a cada sonda, y su coste no crece con el número de voces.

Solo usan camino las voces cuya fracción abierta es menor que `PathMaxOpen`: un sonido con vista directa no paga nada. El sonido del camino se mezcla por energía con el directo y se oye desde el punto donde el camino llega al oyente (`PerceivedPosition`). El núcleo aplica esa posición al instante y suaviza el volumen en 0,1 s, así que el módulo suaviza la posición con el mismo filtro y da el volumen de la posición final: los dos llegan a la vez y el nivel pasa de uno a otro sin saltos ni subidas. El volumen del camino nunca pasa del que tendría con línea abierta. El suelo de audibilidad se aplica al final, también con camino.

Parámetros del perfil:

- `Pathing`: enciende o apaga todo. Apagado no se lanza ningún rayo de sondas y el resultado de cada voz es el de la beta.4, salvo por el tope de `MaxWallThickness`: una pared de más de 0,6 m deja pasar ahora más sonido que antes.
- `ProbeRadius` (32 m) y `ProbeVerticalExtent` (6 m): tamaño de la región. En 2D se ignora `ProbeVerticalExtent`.
- `ProbeSpacing` (1,5 m): separación entre sondas. Más pequeña detecta huecos más estrechos y cuesta más sondas.
- `MaxProbes` (4096): tope de sondas. Todos los arrays se dimensionan al configurar.
- `PathRaysPerFrame` (96): rayos por frame para el campo. Usa como mucho la mitad de lo que quede del presupuesto, para dejar rayos al eco de sala, que corre después.
- `PathMaxOpen` (0,75): fracción abierta desde la que una voz ya no usa camino.
- `PathMidDbPerMeter` (0,03) y `PathHighDbPerMeter` (0,12): pérdida por metro de rodeo en medios y agudos.
- `MaxWallThickness` (0,6 m): grosor máximo medido para la transmisión. Una malla que forma varias paredes no cuenta como grosor todo lo que hay entre ellas.

**Cambios en la escena:** las conexiones reaccionan a colliders que se mueven, aparecen, se desactivan o se destruyen en unos 0,5 s (una puerta que se abre, un muro que cae). Una conexión bloqueada vigila el collider que la bloquea. Las conexiones abiertas solo se revisan, cada 0,25 s, cuando algún camino las usa.

**Coste:** el campo gasta como mucho `min(PathRaysPerFrame, rayos restantes / 2)` por frame, tomados del mismo presupuesto que la oclusión. Avanza siempre que haya alguna voz simulada, aunque ninguna esté tapada. Una conexión con la línea central libre cuesta dos rayos. Si la central choca se prueban las paralelas, y cada una cuesta hasta seis (la línea y la comprobación desde el punto libre de cada extremo): una conexión bloqueada cuesta hasta 14 rayos (2 + 6 + 6) y una que abre una paralela, normalmente 8. Además, cada voz tapada lanza hasta 16 rayos por evaluación (a las 8 esquinas de su celda y del oyente a 8 sondas de su camino; en 2D, las celdas tienen 4 esquinas y la voz suma hasta 12), que salen de `RayBudgetPerFrame` y no de `PathRaysPerFrame`. Sin GC por tick: la memoria se reserva al configurar. Con el perfil de la demo la casa entera está lista en menos de 0,3 s; llenar las 4096 sondas del cilindro en un exterior abierto tarda unos 13 s, sin afectar a las sondas cercanas, que están listas primero.

**Requisitos:**

- Necesita `Occlusion` o `Transmission` encendidos: sin ellos no hay voces tapadas que encaminar.
- El campo solo lanza rayos en un frame si `min(PathRaysPerFrame, rayos restantes / 2)` llega a 10, es decir, si quedan al menos 20 rayos tras las voces. Con menos no avanza y no hay pathing (el módulo sigue con directo y transmisión).
- Una voz tapada solo traza su camino si le caben en el frame 2 + `OcclusionRays` + hasta 16 rayos. Si no le caben, la siguiente vez va primera; si ni siendo la primera le caben, conserva su último camino como mucho 0,5 s y después vuelve a directo y transmisión.
- Al arrancar o tras un teletransporte del oyente la región se rehace, y durante aproximadamente el primer segundo no hay camino. La voz suena con directo y transmisión mientras tanto. Justo después de un teletransporte puede usarse durante unos frames el árbol de caminos anterior.

**Limitaciones:**

- La rejilla solo conecta en 8 direcciones en planta (más la vertical), así que un rodeo puede medir hasta un 8 % de más.
- Las sondas pueden quedar hasta `ProbeSpacing / 3` dentro de una pared, para que puertas y pasillos más estrechos que la separación se encuentren. Aun así, huecos de menos de ~0,5 m pueden no detectarse.
- Un pasaje estrecho junto a una pared hecha con un `MeshCollider` no convexo puede no encontrarse: el sonido no pasa por él, pero tampoco se cuela. Una malla no convexa cuenta como una sola pared.
- No hay difracción real: el sonido llega por el camino más corto abierto, no se curva alrededor de bordes.
- Una conexión abierta que ningún camino usa puede estar obsoleta hasta que alguno la pasa por revisión.
- Si se alcanza `MaxProbes` faltan las sondas lejanas, y los sonidos que dependan de ellas no tienen camino.
- Los rayos del oyente a las sondas y de la fuente a las esquinas de su celda van en un solo sentido, y un rayo no choca con una cara por detrás. Con una pared de una sola cara (un plano o una malla abierta), un oyente o una fuente a menos de una celda de su lado trasero puede ver sondas al otro lado, y el camino se cuela.
- Un collider que gira sin que cambie su caja envolvente (AABB) no cuenta como cambio.
- Una voz nueva traza su camino a partir de su segunda evaluación, así que un sonido tapado de menos de unos 0,2 s nunca usa camino.
- El campo solo avanza mientras hay alguna voz simulada.
- Una abertura ancha que se cierra puede tardar varias rondas de 0,25 s en dejar de usarse, una por cada conexión abierta que el camino siguiente intenta.
- La memoria del campo ronda los 2,5 MB con 4096 sondas.
- Los gizmos de sondas pesan mucho con muchas sondas.
- Los colliders que se mueven en las capas acústicas hacen que sus conexiones se vuelvan a trazar y el camino se vuelva a buscar cada 0,25 s.

### Acústica en 2D

El campo `Space` del perfil elige qué física se traza: `Physics3D` (por defecto) o `Physics2D`. Con `Physics2D` la geometría son los colliders 2D del plano XY del mundo, y la Z es la profundidad. `Presets/DefaultProfile2D.asset` es el perfil por defecto con `Space = Physics2D` y `RayBudgetPerFrame = 128`. Oclusión, transmisión, absorción del aire, eco por sala y pathing funcionan igual que en 3D, trazados en el plano: los puntos de la esfera de oclusión y las direcciones de los rayos de eco se reparten en un círculo en el plano.

**Requisitos:**

- El módulo Physics 2D (`com.unity.modules.physics2d`). Sin él, un perfil con `Space = Physics2D` escribe un aviso en la consola y la acústica no arranca: los sonidos suenan con el 3D estándar del núcleo. El resto del sample compila sin el módulo Physics 2D, pero siempre necesita el módulo Physics (3D).
- Sonidos con *spatial blend* mayor que 0, como en 3D.

**Materiales:** un **Acoustic Surface** sirve igual en objetos 2D. En lugar de `PhysicsMaterials`, se usa la tabla `PhysicsMaterials2D` del perfil (`PhysicsMaterial2D` → `AcousticMaterial`). Para un collider 2D, se usa el primero que exista:

1. Un **Acoustic Surface** en el propio objeto o en un padre.
2. El `PhysicsMaterial2D` del collider, o el de su `Rigidbody2D` si el collider no tiene, si está en `PhysicsMaterials2D`.
3. El `DefaultMaterial` del perfil.

**Coste:** `Physics2D` no tiene consultas en jobs, así que los rayos 2D se lanzan en el hilo principal mientras el módulo evalúa: cada rayo es una llamada a `Physics2D.Raycast`. `MainThreadBudgetMs` no limita el tiempo de esos rayos: los rayos de un frame se lanzan enteros y de forma síncrona, aunque se pase del plazo. Lo que limita cuántas llamadas hay por frame es `RayBudgetPerFrame`, y por eso el preset 2D usa la mitad de rayos que el 3D. El presupuesto en milisegundos solo aplaza la lectura de resultados, la búsqueda del pathing y el otro módulo. Los resultados se leen en el frame siguiente, como en 3D. El sample no cambia `Physics2D.queriesStartInColliders` ni `Physics2D.queriesHitTriggers`.

**Colliders:** cuenta cualquier `Collider2D` que no sea trigger en las capas de `Geometry`. La profundidad de los colliders no cuenta: `Physics2D` los trata a todos en el mismo plano. Un `EdgeCollider2D`, o un `CompositeCollider2D` en modo contorno, sin `edgeRadius` no tiene interior: el rayo lo cruza en un solo punto y cuenta como una pared de su material con el grosor de referencia (0,2 m). Con `edgeRadius` mayor que 0 tiene interior y se mide como cualquier otro collider. Una pared fina de verdad conserva su grosor medido: el grosor de referencia solo sustituye al medido cuando la entrada y la salida del rayo coinciden.

**Profundidad del oyente:** la oclusión, el eco y el pathing trazan en el plano, así que con el oyente a otra profundidad que las fuentes dan la misma oclusión, el mismo eco y el mismo camino. El rolloff del núcleo usa la distancia 3D: la diferencia de profundidad entre el oyente y la fuente suma distancia y baja el volumen. La longitud del camino del pathing también incluye la profundidad, y la posición percibida conserva la profundidad de la fuente.

**Sondas del pathing:** en 2D hay una sola capa de sondas en el plano, cada celda tiene 4 esquinas en lugar de 8, no hay conexiones verticales y la región es un círculo de `ProbeRadius` alrededor del oyente. `ProbeVerticalExtent` se ignora.

**Eco por sala:** en el plano no hay suelo ni techo, así que una sala cerrada por paredes ya da eco.

**Cambiar de perfil en runtime:** pasar de un perfil 3D a uno 2D, o al revés, detiene la simulación y la vuelve a crear con la otra geometría. Los sonidos siguen sonando, pero las voces se quedan sin efectos acústicos durante al menos uno o dos frames; las celdas de eco y la región de sondas tardan más en llenarse de nuevo.

**Limitaciones:**

- Una fuente y un oyente en el mismo punto XY del plano, aunque estén a distinta profundidad, no reciben oclusión, transmisión ni camino, y el sonido directo solo recibe la absorción del aire. El eco de la sala se aplica igualmente.
- Los rayos 2D cuestan tiempo del hilo principal y no los limita `MainThreadBudgetMs`: el tope por frame es `RayBudgetPerFrame`.
- Un `TilemapCollider2D` o un `CompositeCollider2D` que forma varias paredes cuenta como una sola pared, con el grosor limitado a `MaxWallThickness`, porque `Physics2D` devuelve un impacto por collider.
- Los colliders 2D movidos mediante el `Transform` solo los ven los rayos tras la sincronización de la física (el siguiente `FixedUpdate` o `Physics2D.SyncTransforms`), así que no con el juego en pausa con `Time.timeScale` a 0.

### Qué se simula y qué no

- Solo se simulan los sonidos con *spatial blend* mayor que 0. Un sonido 2D no cambia.
- No funciona en WebGL (no hay mixer ni filtros).
- Un sonido que está realmente enterrado dentro de un collider sólido no lo nota como tapado: ese collider no cuenta como obstáculo.
- La comprobación de si un extremo está dentro de un collider solo se hace en colliders convexos: los `MeshCollider` no convexos y el terreno no se comprueban.
- Una malla abierta no tiene interior definido, así que se le supone un grosor nominal.
- Los presets de materiales y del perfil son valores de partida que conviene ajustar de oído.
- El pathing tiene sus propias limitaciones (ver su sección).
- Una sala sin colliders de suelo o techo se estima como espacio abierto y apenas da eco.
- La reverb es una estimación del espacio alrededor de la fuente con unas decenas de rayos: una sala con huecos pequeños o muy irregulares puede dar un valor aproximado.

### Depuración en la vista de escena

Marca **Debug Gizmos** en el Acoustics Bootstrap y entra en Play: en la vista de escena (con los *Gizmos* activados) cada sonido simulado dibuja la línea hasta el oyente (verde libre, roja tapada), los rayos de oclusión libres o bloqueados, los puntos donde atraviesa superficies con el nombre de su material, y el volumen y los filtros que recibe. Para el eco dibuja la celda de la sala de cada sonido, una esfera con su recorrido libre medio y un color que va de cian (seco) a magenta (mucho eco) según `Wet`, con el tiempo de decay. Para el pathing dibuja las sondas como puntos azules, las conexiones abiertas como líneas tenues, y por cada voz con camino el recorrido elegido en naranja, el ancla (círculo naranja) y la posición percibida (esfera magenta). Solo existe en la vista de escena, no hay UI de juego. Activarlo copia unos datos por voz; déjalo apagado en builds.

### Demo

`Demo/AcousticsHouse.unity` es una casa vista desde arriba con un salón (la radio suena en bucle), un pasillo, una cocina conectada por un arco, y una cochera vacía. Hay una puerta de madera entre el salón y el pasillo y un muro de hormigón entre el salón y la cochera. El salón tiene moqueta y la cochera paredes y techo metálicos con suelo de hormigón, así que la misma radio suena con mucho más eco en la cochera. La esfera verde es el oyente. Lee el teclado con el **Input System** (`com.unity.inputsystem`); sin ese paquete los scripts de la demo no se compilan. Los materiales de la escena usan el shader de URP Lit: en otro pipeline, reasígnalos. Si tu escena ya tiene un `AudioListener`, desactívalo: la demo trae el suyo.

| Tecla | Acción |
|---|---|
| WASD o flechas | Mueve al oyente (atraviesa las paredes) |
| E | Coge la radio si estás a menos de 2,5 m, o la suelta en el suelo |
| F | Abre o cierra la puerta |
| G | Destruye el muro de hormigón |
| R | Suena un chasquido corto en la radio: se oye la cola de eco de la sala después de que acabe |
| T | Apaga o enciende la radio, para oír el eco del chasquido sin el loop encima |

Cada acción escribe una línea en la consola. Activa la pestaña Scene durante Play para ver los gizmos. La demo no añade teclas para el pathing: con la puerta cerrada la radio se oye solo por transmisión desde el pasillo; ábrela con F y se oye venir desde la puerta. El salón y la cochera tienen techo, así que la región no se escapa por arriba desde ellos; la cocina y el pasillo no tienen techo, así que la región se extiende hacia fuera hasta `MaxProbes`. Destruye el muro con G para que la región llegue a la cochera.

`Demo2D/AcousticsTopDown.unity` es la misma casa en 2D, vista desde arriba: sprites y colliders 2D en el plano XY, con el perfil `DefaultProfile2D` y los gizmos activados. El `AudioListener` está en el jugador, en z = 0, y la cámara lo sigue sin listener. Las teclas son las mismas de la tabla anterior; WASD y las flechas mueven al jugador por el plano. En el plano no hay suelo ni techo: los suelos son solo sprites y el eco de cada sala depende de sus paredes. Los sprites usan el material integrado `Sprites-Default`. Sus scripts necesitan el **Input System** y el módulo Physics 2D; sin alguno de los dos no se compilan.

## Limitaciones

- El audio no se pausa solo con `Time.timeScale`; hay que llamar a `Audio.Pause()`.
- Las zonas de música no admiten `MeshCollider` cóncavos.
- Los puntos de loop necesitan un rango de al menos 0,5 s y la música no admite pitch.
- Una conversación necesita voces libres en el pool para las líneas en cola.
- Todavía no hay integración con Timeline, colisiones, partículas, sonidos de UI ni el puente con `signals`, ni registro en `serviceprovider`.

## Comprobaciones manuales

Hay cosas que los tests no pueden juzgar y conviene escuchar: una música con intro más loop (que el salto al loop no se note) y una con puntos de loop (que el corte caiga donde toca).

## Tests

Los tests EditMode y PlayMode están en `Tests/`. Para ejecutarlos, añade el paquete a `testables` en el manifest del proyecto.

## Créditos

- Inspirado en [JSAM](https://github.com/Jacky-Yang/JSAM) (MIT), de Jacky Yang.
