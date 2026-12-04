# Changelog

## [1.0.0-beta.1] - Sin publicar
### Añadido
- Componente `PrefabLightmaps` para la raíz de un prefab: guarda los lightmaps horneados del prefab (color, direccional y shadowmask), el índice y el `lightmapScaleOffset` de cada renderer y el `LightBakingOutput` de cada luz Baked o Mixed. Campos de editor: **Lighting Settings**, **Bake Environment** y **Apply On Enable**.
- API pública `Apply()`, `Release()`, `IsApplied` y `HasBakeData`. `Apply` y `Release` son síncronos, escriben `LightmapSettings.lightmaps` una sola vez por llamada y tienen marcadores de Profiler (`PrefabLightmaps.Apply` y `PrefabLightmaps.Release`).
- Registro compartido de lightmaps con recuento de uso: las instancias de un mismo bake comparten sus entradas, la última instancia las libera, los huecos se reutilizan y los lightmaps de la escena nunca se retiran.
- Revalidación al cargar o descargar escenas y al cambiar la escena activa: las instancias vivas vuelven a aplicarse cuando Unity reescribe la lista de lightmaps.
- Aviso único cuando el modo de lightmap del bake difiere del de los lightmaps cargados.
- Inspector con los botones **Bake** y **Bake From Open Scenes**, progreso y cancelación, estado del bake (actualizado, desactualizado o ausente), último informe de bake y avisos de configuración. Admite edición múltiple: con varios prefabs seleccionados, **Bake** los encola.
- Bake asíncrono en una escena temporal (copia de la escena de entorno o escena vacía), con `LightingSettings` por defecto cuando el campo está vacío. Las luces Mixed del entorno se hornean como Baked.
- Texturas escritas en `<carpeta del prefab>/<NombrePrefab>/` con nombres fijos, de modo que al hornear de nuevo se conservan las GUID, y se borran los archivos sobrantes.
- Prefabs anidados (cada renderer y luz pertenece al `PrefabLightmaps` más cercano por encima) y variantes de prefab.
- Huella del bake para detectar si está desactualizado.
- Recuperación si el Editor se cierra o recompila a mitad de un bake: se borra la carpeta temporal y se restauran las escenas. Entrar en Play durante un bake lo cancela y restaura las escenas.
- Pruebas EditMode y PlayMode, incluidas pruebas de extremo a extremo con un prefab y una escena horneados de verdad.
