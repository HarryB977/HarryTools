# Changelog

## [1.0.0-beta.2] - 2026-12-17
### Documentación
- README reescrito como guía para empezar, con código completo para copiar. El manual detallado pasa a `REFERENCE.md`.

## [1.0.0-beta.1] - 2026-12-10
### Añadido
- Componente `PrefabLightmaps` para la raíz de un prefab: guarda los lightmaps horneados del prefab (color, direccional y shadowmask), el índice y el `lightmapScaleOffset` de cada renderer y el `LightBakingOutput` de cada luz Baked o Mixed. Campos de editor: **Lighting Settings**, **Bake Environment** y **Apply On Enable**.
- API pública `Apply()`, `Release()`, `IsApplied` y `HasBakeData`. `Apply` y `Release` son síncronos, escriben `LightmapSettings.lightmaps` una sola vez por llamada y tienen marcadores de Profiler (`PrefabLightmaps.Apply` y `PrefabLightmaps.Release`).
- Registro compartido de lightmaps con recuento de uso: las instancias de un mismo bake comparten sus entradas, la última instancia las libera, los huecos se reutilizan y los lightmaps de la escena nunca se retiran.
- Revalidación al cargar o descargar escenas y al cambiar la escena activa: las instancias vivas vuelven a aplicarse cuando Unity reescribe la lista de lightmaps.
- Modo de lightmap: si la lista está vacía antes de aplicar, pasa al modo del bake. Si no, aviso único por escena activa y bake cuando el modo difiere del de los lightmaps cargados.
- Inspector con los botones **Bake** y **Bake From Open Scenes** (desactivados en Play), progreso y cancelación, estado del bake (actualizado, desactualizado o ausente), último informe de bake y avisos de configuración. Admite edición múltiple: con varios prefabs seleccionados, **Bake** los encola.
- Bake asíncrono en una escena temporal (copia de la escena de entorno o escena vacía), con `LightingSettings` por defecto cuando el campo está vacío. Las luces Mixed del entorno se hornean como Baked. Un bake en el que ningún renderer recibe lightmap falla y conserva el bake anterior.
- Texturas escritas en `<carpeta del prefab>/<NombrePrefab>/` con nombres fijos, de modo que al hornear de nuevo se conservan las GUID, y se borran los archivos sobrantes.
- Prefabs anidados (cada renderer y luz pertenece al `PrefabLightmaps` más cercano por encima) y variantes de prefab.
- Huella del bake para detectar si está desactualizado, calculada al empezar el bake. Usa transforms relativos a la raíz del componente e incluye Contribute GI, Receive GI y Scale In Lightmap de cada renderer.
- Recuperación si el Editor se cierra o recompila a mitad de un bake: se borra la carpeta temporal y se restauran las escenas. Entrar en Play durante un bake lo cancela y restaura las escenas. Si al terminar hay escenas con cambios sin guardar aparte de la temporal, se pide guardarlas antes de cambiar de escena.
- Pruebas EditMode y PlayMode, incluidas pruebas de extremo a extremo con un prefab y una escena horneados de verdad.
