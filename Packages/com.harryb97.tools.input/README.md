# HarryTools Input

Capa sobre el Input System de Unity que se queda con lo repetitivo de la entrada:

- Cambio de mapeados de acciones con pila y mapeados siempre activos.
- Detección del dispositivo en uso (teclado y ratón, Xbox, PlayStation, genérico) sin parpadeos.
- Rebinding interactivo con cuatro ranuras (dos de teclado y ratón y dos de mando), detección de conflictos y guardado.
- Ajustes de control del jugador: sensibilidad de cámara, inversión de los ejes horizontal y vertical y vibración con pausa.
- Iconos de las acciones según el dispositivo, en `Image`, en textos TextMeshPro y en la marca `<input=...>`.
- Pulsaciones especiales: mantener, machacar y a tiempo.
- Control del cursor del ratón por mapeado y por petición.
- Selección de UI coherente al cambiar entre ratón y mando.
- Integración opcional con `localdata`, `texteffects`, `conditions` y `actions`.
- Sin allocations por frame en el camino normal (detección de dispositivo, pulsaciones y procesador de cámara).

> **Beta:** la API aún puede cambiar antes de la 1.0.0.

## Instalación

Instala el paquete desde [OpenUPM](https://openupm.com/packages/com.harryb97.tools.input/). La CLI añade también los paquetes `com.harryb97.*` de los que depende:

```sh
openupm add com.harryb97.tools.input@1.0.0-beta.2
```

Para instalarlo por URL de git hay que añadir también sus dependencias, porque Unity no las resuelve en ese caso:

```json
"com.harryb97.tools.input": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.input#input/1.0.0-beta.2",
"com.harryb97.tools.logger": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.logger#logger/1.0.3",
"com.harryb97.tools.domainreload": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.domainreload#domainreload/1.0.3"
```

Requiere Unity 6000.0 o superior, `com.unity.inputsystem` 1.18.0 y `com.unity.ugui` 2.0.0 (TextMeshPro). El proyecto debe usar el Input System como sistema de entrada activo.

**Paquetes opcionales** (el paquete compila y funciona sin ellos; el código que los usa se activa solo al detectarlos):

| Paquete | Qué añade |
|---|---|
| `com.harryb97.tools.localdata` | El guardado de rebindings y ajustes pasa a `localdata`. Sin él se usa `PlayerPrefs`. |
| `com.harryb97.tools.texteffects` | La marca `<input=...>` dentro de los textos con efectos. |
| `com.harryb97.tools.actions` (y `conditions`) | Las acciones de mapeados y vibración, y la condición de dispositivo. |

## Configuración

1. Abre **Project Settings > HarryTools > Input** (o el menú **Tools > HarryTools > Input > Open Settings**). La primera vez que se abre la página, fuera de Play, se crea el asset `GameInputSettings` en `Assets/HarryTools/Input/Resources/`. Este asset va en git y en la build.
2. Asigna el **asset de acciones** (`InputActionAsset`) con el que trabaja el paquete. Puede ser un asset propio, no hace falta el de acciones de todo el proyecto.
3. Crea un **Icon Set** por cada familia de dispositivo que quieras ilustrar (**Create > HarryTools > Input > Icon Set**) y añádelos a `Icon Sets`.
4. Rellena el resto de ajustes si lo necesitas.

El paquete arranca solo antes de cargar la primera escena cuando encuentra el asset en Resources. Un `GameInputSettings` fuera de Resources se asigna con `GameInputSettings.Use`; en ese caso el paquete arranca con el primer acceso a la API. `Use` está pensado para llamarse antes de que nada se suscriba: reinicia el paquete, y los suscriptores existentes (`Changed` de `Device`, `Bindings`, `Controls` e `Icons`, y los componentes ya activos) dejan de recibir eventos.

### GameInputSettings

| Campo | Qué hace |
|---|---|
| **Actions** | Asset de acciones sobre el que opera el paquete. |
| **Initial Map** | Mapeado activo al arrancar. Vacío usa el primero del asset. |
| **Always Active Maps** | Mapeados que siguen activos sea cual sea el mapeado actual. |
| **Cursor Modes** | Modo de cursor (`Free`, `Confined`, `LockedHidden`) de cada mapeado. |
| **Look Actions** | Acciones de cámara que reciben la sensibilidad y la inversión de los ajustes de control. |
| **Cancel Rebind Path** | Control que cancela un rebinding (por defecto `<Keyboard>/escape`). |
| **Mouse Switch Threshold** | Píxeles de movimiento acumulado del ratón necesarios para pasar a teclado y ratón (10 por defecto). |
| **Stick Deadzone** | Magnitud de un stick que cuenta como entrada de mando (0,3 por defecto). |
| **Keyboard Mouse Group** | Nombre del control scheme que marca un binding como de teclado y ratón (`Keyboard&Mouse` por defecto). |
| **Gamepad Group** | Nombre del control scheme que marca un binding como de mando (`Gamepad` por defecto). |
| **Manage Selection** | Mantiene un elemento de UI seleccionado mientras se usa mando o teclado y limpia la selección cuando vuelve el ratón. |
| **Default Controls** | Ajustes de control hasta que el jugador los cambia. |
| **Icon Sets** | Un Icon Set por familia de dispositivo. |

Los nombres de grupo se comparan sin distinguir mayúsculas y minúsculas, y son los nombres de los control schemes del asset de acciones. Si un nombre se deja vacío, los bindings de ese dispositivo se clasifican solo por su path. Un binding sin grupo coincidente también se clasifica por su path.

### Icon Sets

Un `IconSet` agrupa los iconos de una familia (`KeyboardMouse`, `Xbox`, `PlayStation` o `Generic`):

- **Fallback**: sprite que se usa cuando un control no tiene icono o el binding está vacío. Es obligatorio: sin él no se puede generar el sprite asset.
- **Entries**: una fila por control, con su path (`<Keyboard>/space`, `<Gamepad>/buttonSouth`), su sprite y un nombre opcional que sustituye al que da el Input System.
- Todos los sprites de un Icon Set deben salir de la misma textura.
- El paquete genera y mantiene un **TMP Sprite Asset** como subasset del Icon Set (`HarryInput_<nombre>`) y lo registra al iniciar, así que las marcas `<sprite>` funcionan sin pasos manuales ni Resources de TextMeshPro.
- El inspector del Icon Set puede rellenar las filas a partir de una hoja de sprites por nombre.
- Un mando genérico sin Icon Set propio usa el de Xbox.

## API

El punto de entrada es `GameInput`, que se inicializa solo antes de que cargue la primera escena y al primer acceso. No necesita componentes en escena. Sin `GameInputSettings` o sin asset de acciones avisa una vez y la API no hace nada.

| Propiedad | Área |
|---|---|
| `GameInput.Maps` | Cambio de mapeados. |
| `GameInput.Device` | Dispositivo en uso. |
| `GameInput.Bindings` | Rebinding, vaciado y reseteo. |
| `GameInput.Controls` | Ajustes de control y vibración. |
| `GameInput.Icons` | Iconos de las acciones. |
| `GameInput.Cursor` | Cursor. |
| `GameInput.Actions` | El asset de acciones en uso. |

Las áreas (`Bindings`, `Icons`, las pulsaciones) reciben la `InputAction`. Una `InputActionReference` se convierte con `GameInput.Resolve(referencia)`, que la busca en el asset activo por id, así que también funciona con la copia de un `PlayerInput`; los componentes del paquete aceptan la referencia directamente. `GameInput.Find("Mapa/Accion")` busca por nombre.

`GameInput.UsePlayerInput(PlayerInput)` hace que el paquete opere sobre la copia de acciones de ese `PlayerInput`, conservando los rebindings, y re-apunta el mapeado actual. `PlayerInput` es opcional.

### Mapeados

```csharp
GameInput.Maps.SwitchTo("NombreDelMapa");   // vacía la pila
GameInput.Maps.Push("NombreDelMapa");       // recuerda el actual
GameInput.Maps.Pop();                       // vuelve al anterior
```

- `Current` es el mapeado activo, `Depth` la altura de la pila y `Changed(anterior, nuevo)` se lanza en cada cambio.
- Al cambiar se activa el mapeado y los siempre activos, y se desactiva el resto.
- `Pop` con la pila vacía avisa y no hace nada.
- Módulo de UI: si el `InputSystemUIInputModule` de la escena usa acciones de un mapeado (por ejemplo `UI`) que el asset activo también tiene, el paquete apunta el módulo a ese asset y lo activa solo mientras ese mapeado está activo. Si el asset no tiene ese mapeado, el módulo no se toca: conserva sus acciones y sigue activo.

### Dispositivo

`GameInput.Device.Current` es un `DeviceKind` (`KeyboardMouse`, `Xbox`, `PlayStation`, `Generic`). `IsGamepad`, `CurrentGamepad`, `Changed(anterior, nuevo)` y `GamepadDisconnected`.

- `XInputController` es Xbox; `DualShockGamepad` (incluye DualSense) es PlayStation; cualquier otro `Gamepad` es genérico.
- El teclado y los botones del ratón cambian al instante; el movimiento del ratón, al acumular `Mouse Switch Threshold` píxeles (el acumulado se reinicia tras 0,5 s sin movimiento); un stick, al superar `Stick Deadzone`.
- El resto de dispositivos se ignora.

### Rebinding

Cada acción tiene cuatro **ranuras** simétricas (`BindingSlot`): `KeyboardPrimary` y `KeyboardSecondary` (los dos primeros bindings de teclado o ratón del asset original) y `GamepadPrimary` y `GamepadSecondary` (los dos primeros bindings de mando, compartidos por todas las marcas de mando). Una ranura vaciada sigue siendo la misma ranura.

Un binding se asigna a un dispositivo por su control scheme: si pertenece al grupo de teclado y ratón o al de mando de `GameInputSettings` (y solo a uno de los dos), ese grupo decide; en cualquier otro caso decide el path original. Por eso un binding con la ruta vacía mantiene su ranura.

El grupo manda sobre la ruta: cualquier binding marcado con el grupo de un dispositivo cuenta como ranura de ese dispositivo aunque su ruta sea de otro layout (por ejemplo, Pointer o Pen dentro del grupo de teclado y ratón). Un binding de ese tipo puede crear filas o ranuras secundarias y cambiar cuál es el segundo binding del dispositivo; para evitarlo, se quita del grupo o se coloca después de las dos ranuras. En un compuesto con partes de varios dispositivos decide el grupo de la mayoría de las partes que lo tienen; solo si ninguna parte tiene grupo decide la ruta, y un empate lo gana la primera parte.

Para añadir una ranura vacía, en el editor de Input Actions se añade el binding a la acción, se deja la ruta vacía y se marca su control scheme. La ranura existe y se puede asignar en juego. En un compuesto, el editor solo ofrece la casilla del control scheme en cada parte, así que hay que marcarlo en todas.

```csharp
RebindOperation _op = GameInput.Bindings.Rebind(_action, BindingSlot.KeyboardSecondary);
_op.ConflictDetected += _o => _o.Resolve(ConflictChoice.Swap);
_op.Completed += _o => { };
_op.Canceled += _o => { };
```

- **Misma forma:** las dos ranuras de un dispositivo deben tener la misma forma, ya sean dos bindings simples o dos compuestos con el mismo conjunto de nombres de parte. Si no la tienen, la segunda ranura no existe para esa acción y se avisa una vez.
- `Rebind(acción, ranura, parte)` escucha un control y cancela el rebinding en marcha, si lo hay. Las acciones compuestas piden la parte (`"Up"`).
- Mientras escucha, la acción se desactiva; al terminar queda como estaba (si su mapeado estaba apagado, sigue apagado).
- El rebinding de las ranuras de mando solo acepta controles genéricos (botones, gatillos, sticks, cruceta) y guarda el path como `<Gamepad>/<control>`. El de teclado y ratón excluye la posición y el delta del ratón.
- Si el control elegido ya lo usa otra ranura del mismo mapeado, la operación pasa a `Conflict` y espera `Resolve(ConflictChoice)`: `Swap` (los demás reciben el path anterior), `KeepBoth` o `Cancel`.
- `Clear` vacía una ranura (un compuesto sin parte vacía todas sus partes), `Reset` y `ResetMap` quitan los overrides de path de una acción o un mapeado, y `ResetAll` los de todo el asset. Los overrides de processors se conservan.
- `GetEntries(mapa, SlotDevice, lista)` rellena una `RebindEntry` por acción (o por parte de compuesto) con binding para ese dispositivo, lista para construir una pantalla de controles. Cada entrada trae `Device`, `HasSecondary` (hay segundo binding para ese dispositivo; es falso si las dos ranuras del dispositivo tienen formas distintas) y las ranuras de su fila, `PrimarySlot` y `SecondarySlot`. `DisplayName` da el texto del binding, vacío si está vaciado.
- `Changed` se lanza tras completar un rebinding, vaciar, resetear o cargar lo guardado.

### Guardado

Los overrides de path y los ajustes de control se guardan solos en cada cambio y se cargan al iniciar, con un formato propio (`InputSaveData`) que solo guarda los paths cambiados. Los ids de acciones o bindings que ya no existen en el asset se ignoran con un aviso y el resto se aplica.

Lo cargado sustituye a los overrides de path del asset: antes de aplicarlo se quitan todos (los de processors se conservan), así que un guardado vacío, borrado o de otro almacén no hereda lo que dejó una sesión anterior.

- Con `localdata`: `LocalDataSystem` (grupo `HarryTools`, clave `Input`).
- Sin él: `PlayerPrefs` (`HarryTools.Input`).
- `GameInput.SetSaveStore(IInputSaveStore)` lo sustituye por uno propio; con `null` vuelve al de por defecto.

### Ajustes de control

`GameInput.Controls.Current` es un `ControlSettingsData` con `mouseSensitivity`, `stickSensitivity`, `invertMouseX`, `invertMouseY`, `invertGamepadX`, `invertGamepadY`, `vibrationEnabled` y `vibrationIntensity`. `Set(datos)`, `ResetToDefaults()` y `Changed`.

- Las acciones marcadas en `Look Actions` reciben automáticamente un procesador (`harryLookSettings`) que aplica la sensibilidad y la inversión de ambos ejes, distinguiendo ratón y mando por el dispositivo del control. No hay que tocar el código de la cámara.
- `GameInput.Controls.Rumble(grave, agudo, segundos)` hace vibrar el mando en uso, con la fuerza del motor de baja frecuencia (grave) y la del de alta frecuencia (agudo), de 0 a 1. Ambas se multiplican por `vibrationIntensity`; no hace nada con la vibración desactivada o sin mando. La vibración se detiene al desconectar el mando y al salir de Play. `StopRumble()` la corta.
- `PauseRumble()` silencia los motores y conserva el tiempo que le quedaba a la vibración en marcha; una vibración iniciada durante la pausa espera a `ResumeRumble()`, que la continúa con el tiempo restante. `IsRumblePaused` indica si hay una pausa pedida con `PauseRumble()`.
- Perder el foco la aplicación también pausa la vibración, en lugar de cortarla, y la reanuda al recuperarlo. Esa pausa es independiente de `PauseRumble()` y no cuenta para `IsRumblePaused`: la vibración solo continúa cuando ninguna de las dos pausas está activa. `ResumeRumble()` continúa en el mando en uso en ese momento y descarta la vibración pendiente si no hay ninguno.

### Iconos

`GameInput.Icons` sigue al dispositivo en uso: `GetSprite(acción, parte)`, `GetTmpTag(acción, parte)` y `GetDisplayName(acción, ranura, parte)`. `Changed` se lanza al cambiar de dispositivo o de bindings.

- Los iconos de los prompts usan la ranura primaria del dispositivo en uso (`KeyboardPrimary` con teclado y ratón, `GamepadPrimary` con mando). Si la primaria está vacía y la secundaria tiene un control, el prompt usa la secundaria; si las dos están vacías, usa la primaria y por tanto el glifo de respaldo. Un compuesto sin parte usa el icono de su primera parte.
- `GetSprite(acción, ranura, parte)` y `GetTmpTag(acción, ranura, parte)` dan el icono de una ranura concreta (`KeyboardPrimary`, `KeyboardSecondary`, `GamepadPrimary` o `GamepadSecondary`), para pantallas de controles. Las ranuras de teclado usan el Icon Set de teclado y ratón; las de mando usan el del mando en uso, o el de Xbox mientras se usa el teclado.
- Los paths de mando con un layout concreto (`<XInputController>/buttonSouth`, `<DualShockGamepad>/...`) se buscan en el Icon Set como `<Gamepad>/...`.
- Un binding vaciado o sin icono usa siempre el glifo `fallback`, nunca un texto vacío, así que el prompt sigue ocupando un carácter.
- El nombre del glifo es el path del control sin `<>` y con `/` convertido en `_` (`Keyboard_space`, `Gamepad_buttonSouth`).
- `GetDisplayName` devuelve el nombre de la fila del Icon Set y, si no lo tiene, el del Input System (en inglés).

Componentes:

| Componente | Qué hace |
|---|---|
| **Input Icon Image** | Pone en un `Image` el icono de una acción (`InputActionReference` y parte opcional). Se oculta si no hay icono. |
| **Input Prompt Text** | Sobre un `TMP_Text`, sustituye las marcas `<input=...>` del texto por los iconos y se actualiza al cambiar de dispositivo o de bindings. |

### Marca `<input=...>`

```text
<input=Accion>
<input=Mapa/Accion>
<input=Mapa/Accion:parte>
```

- Sin mapa se busca en todos; si hay ambigüedad gana el primero y se avisa.
- Una marca inválida da el glifo de respaldo y un aviso. Una acción vaciada o sin icono da el glifo de respaldo sin aviso. La marca nunca desaparece del texto.
- `InputPromptText` la resuelve sobre cualquier `TMP_Text`. Con `texteffects` instalado también funciona dentro de un `EffectText`, y el texto se vuelve a resolver al cambiar de dispositivo sin perder el progreso del typewriter ni la cola de comandos.
- El validador de `texteffects` comprueba las marcas contra el asset de acciones.
- Resolver la marca no arranca el paquete. Hasta que arranca, con el asset en Resources o con el primer acceso a la API, la marca muestra el icono de teclado y ratón.

### Pulsaciones especiales

Tres clases con `Start()`, `Stop()`, `Paused` y `UseUnscaledTime`. Una pulsación en marcha se avanza cada frame con `Time.deltaTime` (o `unscaledDeltaTime`); `Tick(dt)` permite avanzarla a mano y no hace nada con `dt` de 0 o menos, así que con `timeScale = 0` la pulsación no reacciona. La acción que lee la pulsación debe estar activada por el juego.

Una pulsación iniciada desde un callback de su propia acción ve esa pulsación en su primer `Tick` (`WasPressedThisFrame` sigue siendo verdadero en ese frame): una `TimedPress` la juzga al instante y una `MashPress` la cuenta.

| Clase | Qué hace |
|---|---|
| `HoldPress(acción, duración, decaimiento)` | `Progress` sube mientras se mantiene y lanza `Completed` al llegar a 1. El decaimiento es lo que baja por segundo al soltar; con 0 se reinicia al instante. |
| `MashPress(acción, porPulsación, decaimiento, límite)` | Cada pulsación suma a `Progress`, que decae con el tiempo. Lanza `Won` al llegar a 1 y `Lost` si se acaba el límite. |
| `TimedPress(acción, duración, ventanaPerfecta, ventanaBuena)` | Una pulsación juzgada por cuándo ocurre, con las ventanas centradas en la mitad de la duración. `Finished` da un `TimedResult` (`Perfect`, `Good` o `Miss`). |

### Cursor

`GameInput.Cursor` aplica el modo del mapeado actual (`Cursor Modes` de los ajustes) y oculta el cursor mientras se usa un mando.

```csharp
using (GameInput.Cursor.Request(MapCursorStyle.Free)) {
    // el cursor queda libre hasta liberar la petición
}
```

- `Request` pone un modo por encima del del mapeado hasta soltar el `CursorRequest` (`Release` o `Dispose`). Con varias peticiones vivas gana la más reciente.
- `Effective` es el modo en vigor.

### Selección de UI

Con `Manage Selection`, mientras se usa un mando o el teclado el paquete mantiene seleccionado un elemento de UI y limpia la selección cuando vuelve el ratón. **SelectionPanel** marca un grupo de elementos: recuerda el último usado y, si no lo hay, selecciona `Initial`. El panel activado más recientemente recibe la selección.

### IInputService

`IInputService` expone `Maps`, `Device`, `Bindings`, `Controls`, `Icons`, `Cursor` y `Find` como interfaz, con el adaptador `InputService` que delega en `GameInput`. El paquete no depende de ningún proveedor de servicios: el juego lo registra en el suyo.

## Integraciones opcionales

| Con | Qué aparece |
|---|---|
| `actions` | Acciones **Switch Map**, **Push Map**, **Pop Map**, **Rumble** (con fuerza grave y aguda), **Pause Rumble** y **Resume Rumble**. |
| `conditions` | Condición **Device Kind** (un tipo concreto o cualquier mando). |
| `texteffects` | La marca `<input=...>` dentro de `EffectText` (ver arriba). |
| `localdata` | Guardado de rebindings y ajustes en `localdata`. |

El campo de mapeado de las acciones usa un selector con los mapeados del asset de acciones de `GameInputSettings`.

## Sample

**Controls Screen** (Package Manager > HarryTools Input > Samples): una pantalla de controles completa con una escena de ejemplo.

- Pestañas Teclado y Mando, y se abre la del dispositivo en uso.
- Filas generadas con `GetEntries`, columnas principal y secundaria en teclado y una en mando, botón para vaciar la secundaria, popup de conflicto (intercambiar, usar en ambos, cancelar) y reseteo de todo.
- Ajustes de control: sensibilidad, inversión, vibración y botón de prueba de vibración.
- Una zona con los tres tipos de pulsación (dos barras y un anillo), textos con `InputPromptText` y, si `texteffects` está instalado, un `EffectText` con `<input=...>`.
- Sprites de color generados para el sample, con un Icon Set por familia, y un `GameInputSettings` fuera de Resources que el sample asigna con `GameInputSettings.Use`.

## Limitaciones

- **Steam Input** puede presentar los mandos como Xbox, así que se detectan como Xbox.
- **Un solo jugador:** no hay soporte de varios jugadores ni de varios mandos con asignación por jugador.
- **El paquete es dueño del cursor:** el estado de bloqueo y visibilidad lo fija `GameInput.Cursor`; el código que lo cambie a mano será sobrescrito en el siguiente cambio de mapeado, dispositivo o petición.
- Los nombres de los controles en texto están **en inglés** si la fila del Icon Set no tiene nombre propio.
- El rebinding del mando guarda `<Gamepad>/<control>` con una lista de controles genéricos, así que no distingue controles específicos de un modelo.
