# Changelog

## [1.0.0-beta.4] - 2026-12-16
### Documentación
- El README es ahora una guía paso a paso y el detalle está en `REFERENCE.md`.
- Instalación de PrimeTween explicada paso a paso, desde el Package Manager o desde la Asset Store.

## [1.0.0-beta.3] - 2026-12-02
### Añadido
- Marcas de sustitución: `ITextSubstitution` y el registro `TextSubstitutions` permiten que otros paquetes añadan marcas `<nombre=argumento>` que se sustituyen por marcado de TextMeshPro. No se cierran, no se tocan dentro de `<noparse>` y, si no se pueden resolver, se quitan con un aviso. `ParsedText.SubstitutionTags` lista las que contiene un texto.
- `EffectText.RefreshSubstitutions()`: vuelve a resolver las marcas de sustitución conservando el progreso del typewriter, los comandos pendientes y el tiempo de los efectos cuando el número de letras y de comandos no cambia. Cada `EffectText` activo lo llama al recibir `TextSubstitutions.Changed` con una marca que contiene su texto.
- `TextValidator.ValidateText` valida las marcas de sustitución registradas con su `Validate`.

## [1.0.0-beta.2] - 2026-11-17
### Añadido
- `EffectText.TimeMode` pasa a ser público y se puede cambiar en cualquier momento; `Update` usa siempre el valor actual.
- `EffectText.Pause()`, `Resume()` e `IsPaused`: en pausa el typewriter, las pausas del texto, los efectos y la desaparición no avanzan. El componente sigue activo y la cola de eventos no se pausa.
- `EffectText.SetEventContext(GameObject)`: objeto que reciben como `Self` las acciones de los eventos de texto. `null` vuelve al propio componente.
- `TextValidator` (`ValidateText` y `ValidateLocales`) pasa a ser público para poder validar textos desde otros paquetes de editor.

## [1.0.0-beta.1] - 2026-11-16
### Añadido
- Componente `EffectText` para `TMP_Text` (UGUI y 3D): typewriter con velocidad base, tiempo escalado o sin escalar, mostrar al activarse, `SetText`, `Show`, `Skip`, `Continue`, `Hide` y `HideImmediate`, estado consultable y los eventos `CharacterShown`, `EventReached`, `WaitingInput`, `TypingCompleted` y `Hidden`.
- Marcado dentro del texto: `<pause>`, `<speed>`, `<waitinput>`, `<event>`, `<voice>`, `<instant>` y marcas de presets con parámetros opcionales. Cierre con `</>` o `</nombre>`, marcas sin cerrar hasta el final del texto, `<noparse>` y respeto de las marcas de TextMeshPro.
- Efectos de aparición, continuos, de un golpe y de desaparición como `TextEffectPreset`, con 10 presets incluidos (`fade`, `scale`, `slide`, `fadeout`, `shake`, `wave`, `pulse`, `colorpulse`, `shakeonce`, `punch`) y efectos propios heredando de `TextEffect`. Desaparición letra a letra (en ambos sentidos) o todo a la vez.
- `TypingVoice`: voz de tecleo con frecuencia, filtro de espacios y puntuación, variación de tono y sonido del catálogo del paquete `audio` (opcional).
- Tabla de eventos con `ActionList` por evento, opción de ejecutar al saltar y cola secuencial de acciones. `ITextEventProvider` para sustituir la tabla por código.
- Acciones **Show Text**, **Hide Text**, **Skip Text** y **Continue Text** para `actions`.
- Texto localizado en el propio componente con `LocalizedString` (opcional, `com.unity.localization`), con reglas de cambio de idioma que no repiten los eventos ya disparados.
- `TextEffectsSettings`: registro global de presets y voces, efectos por defecto, tiempo y velocidad por defecto, con página en **Project Settings > HarryTools > Text Effects** (también desde **Tools > HarryTools > Text Effects > Open Settings**) que crea el asset y mantiene el registro al importar presets y voces.
- Validación del marcado en el inspector y entre idiomas, y menú **Tools > HarryTools > Text Effects > Validate String Tables**.
- Vista previa en edit mode desde el inspector, sin sonido y sin ejecutar las acciones de los eventos.
- Cero allocations por frame mientras el texto se escribe, se anima o se oculta; los frames que ejecutan acciones de eventos o hacen sonar una voz pueden reservar memoria (la de las acciones y la del paquete audio).
