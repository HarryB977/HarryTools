# Changelog

## [1.0.0-beta.1] - Sin publicar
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
