# Changelog

## [1.0.0-beta.3] - 2026-12-16
### Añadido
- `GameInput.Icons`, `GameInput.Bindings.DisplayName` y las pulsaciones (`HoldPress`, `MashPress`, `TimedPress`) aceptan un `InputActionReference` además de la acción.
- `[MapName]` se puede usar en cualquier campo `string`, sin tener instalado `actions`: muestra en el inspector la lista de mapeados del asset de acciones. Con un texto, añade una opción para dejar el campo vacío.

### Cambiado
- **Ajustes:** el mapeado inicial, los mapeados siempre activos y los modos de cursor se eligen de una lista en lugar de escribirse.
- Una parte de compuesto vacía equivale a no indicar ninguna.
- Pasar `null` literal como acción a esos métodos requiere indicar el tipo (`(InputAction)null`).

### Documentación
- El README es ahora una guía paso a paso y el detalle está en `REFERENCE.md`.

## [1.0.0-beta.2] - 2026-12-04
### Añadido
- **Rebinding:** cuatro ranuras simétricas (`KeyboardPrimary`, `KeyboardSecondary`, `GamepadPrimary` y `GamepadSecondary`). Los bindings se asignan a un dispositivo por su control scheme, con la ruta original como respaldo, así que se puede añadir una ranura vacía desde el editor de Input Actions (binding con la ruta vacía y el control scheme marcado). `RebindEntry` incluye `Device`, `PrimarySlot` y `SecondarySlot`; `HasSecondary` también vale para el mando.
- **Ajustes:** `GameInputSettings` con los nombres de los grupos de control scheme de teclado y ratón y de mando (`Keyboard&Mouse` y `Gamepad` por defecto). Con un nombre vacío, ese dispositivo se clasifica solo por la ruta.
- **Ajustes de control:** `invertMouseX` e `invertGamepadX`, aplicados por el procesador `harryLookSettings`. `ControlSettingsData` implementa `IEquatable`.
- **Vibración:** `Rumble(grave, agudo, segundos)` con la fuerza de cada motor por separado, `PauseRumble`, `ResumeRumble` e `IsRumblePaused`.
- **Integraciones:** acciones **Pause Rumble** y **Resume Rumble** para `actions`.

### Cambiado
- Las dos ranuras de un mismo dispositivo deben tener la misma forma (dos bindings simples, o dos compuestos con el mismo conjunto de partes). Si no, la segunda ranura no existe para esa acción y se avisa una vez.
- Los prompts (`GetSprite`, `GetTmpTag`, `InputPromptText` y la marca `<input=...>`) usan la ranura secundaria del dispositivo cuando la primaria está vacía; si las dos lo están, el glifo de respaldo.
- Las acciones **Rumble** (`actions`) tienen un campo por motor.

### Cambios que rompen
- `BindingSlot` se renombra: `Primary` pasa a `KeyboardPrimary`, `Secondary` a `KeyboardSecondary` y `Gamepad` a `GamepadPrimary`, y se añade `GamepadSecondary`. Los guardados no se ven afectados, porque guardan ids de binding y no ranuras.
- `GameInput.Controls.Rumble(intensidad, segundos)` pasa a `Rumble(grave, agudo, segundos)`. Para el comportamiento anterior, pasar la misma fuerza en los dos motores.
- `RumbleAction`: el campo `intensity` se sustituye por `lowFrequency` y `highFrequency`, y el constructor `RumbleAction(intensidad, segundos)` por `RumbleAction(grave, agudo, segundos)`. Los assets y escenas guardados con el campo antiguo se migran al cargarse (mediante la serialización de assets y escenas de Unity, no con `JsonUtility`): los dos motores reciben el valor de `intensity`.
- El constructor de `RebindEntry` recibe además el `SlotDevice`: `RebindEntry(acción, parte, dispositivo, tieneSecundaria)`.
- Los assets con control schemes pueden clasificar los bindings de forma distinta a beta.1: cualquier binding marcado con el grupo de teclado y ratón o con el de mando cuenta como ranura de ese dispositivo, sea cual sea su ruta (por ejemplo, rutas de otros layouts como Pointer o Pen dentro del grupo Keyboard&Mouse). Pueden aparecer filas o ranuras secundarias nuevas y cambiar cuál es el binding «segundo». Para evitarlo, se quitan esos bindings del grupo o se colocan después de las dos ranuras del dispositivo.
- Perder el foco la aplicación pausa la vibración en lugar de cortarla: al recuperar el foco continúa con el tiempo que le quedaba.

## [1.0.0-beta.1] - 2026-12-02
### Añadido
- **Ajustes y puesta en marcha:** `GameInputSettings` (asset de acciones, mapeado inicial, mapeados siempre activos, modos de cursor, acciones de cámara, control de cancelación, umbrales de detección, gestión de selección, ajustes de control por defecto e Icon Sets) con página en **Project Settings > HarryTools > Input** (también desde **Tools > HarryTools > Input > Open Settings**). `GameInput` como punto de entrada, con inicialización automática antes de la primera escena y al primer acceso, y `GameInput.UsePlayerInput` para operar sobre la copia de acciones de un `PlayerInput`.
- **Mapeados:** `MapSwitcher` con `SwitchTo`, `Push` y `Pop` (pila), mapeados siempre activos y evento `Changed`.
- **Dispositivo:** `DeviceTracker` con `DeviceKind` (teclado y ratón, Xbox, PlayStation y genérico), umbral de movimiento de ratón y zona muerta de stick, y eventos `Changed` y `GamepadDisconnected`.
- **Rebinding:** ranuras `Primary`, `Secondary` y `Gamepad`, `RebindEntry` y `GetEntries` para construir pantallas de controles, `Rebind` con detección de conflictos dentro del mapeado y resolución (`Swap`, `KeepBoth`, `Cancel`), `Clear`, `Reset`, `ResetMap` y `ResetAll`. Una acción cuyo mapeado está apagado queda tan desactivada como estaba al terminar.
- **Guardado:** formato `InputSaveData` que solo guarda los paths cambiados, guardado automático asíncrono con `localdata` (si está instalado) o `PlayerPrefs`, `IInputSaveStore` y `GameInput.SetSaveStore`. Los ids que ya no existen en el asset se ignoran con un aviso.
- **Ajustes de control:** `ControlSettings` con sensibilidad de ratón y de mando, inversión del eje vertical y vibración con intensidad; procesador `harryLookSettings` aplicado a las acciones de cámara; `Rumble` con parada al perder el foco, al desconectar el mando y al salir de Play.
- **Iconos:** `IconSet` con sprite asset de TextMeshPro generado y registrado de forma automática, auto-relleno desde una hoja de sprites, `InputIcons`, componentes **Input Icon Image** e **Input Prompt Text**, y marca `<input=Acción>`, `<input=Mapa/Acción>` o `<input=Mapa/Acción:parte>`. Los bindings vaciados o sin icono usan el glifo de respaldo. Sobrecargas por ranura (`GetSprite` y `GetTmpTag` con `BindingSlot`) para pantallas de controles.
- **Pulsaciones:** `HoldPress`, `MashPress` y `TimedPress`, avanzadas por un ejecutor interno con tiempo escalado o sin escalar.
- **Cursor:** `CursorController` con modo por mapeado y peticiones temporales (`CursorRequest`); el cursor se oculta mientras se usa un mando.
- **Selección de UI:** `SelectionPanel` y selección automática al usar mando o teclado, con limpieza al volver el ratón.
- **Servicio:** interfaz `IInputService` y adaptador `InputService`.
- **Integraciones opcionales:** `localdata` (guardado), `texteffects` (marca `<input=...>` en `EffectText` con refresco sin perder el progreso del typewriter), `actions` y `conditions` (acciones **Switch Map**, **Push Map**, **Pop Map** y **Rumble**, y condición **Device Kind**). El paquete compila sin ellas.
- **Sample** *Controls Screen*: pantalla de controles con rebinding y popup de conflicto, ajustes de control, iconos por dispositivo y una zona con los tres tipos de pulsación.
- Cero allocations por frame en la detección de dispositivo, las pulsaciones y el procesador de cámara.
