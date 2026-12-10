# HarryTools Prefab Lightmaps

Lightmaps horneados por prefab. Unity guarda la luz horneada por escena, así que un prefab que se instancia en tiempo de ejecución pierde sus lightmaps. Este paquete hornea la luz de un prefab una vez, guarda el resultado junto al prefab y lo aplica a cada instancia que se crea, en cualquier escena:

- Componente `PrefabLightmaps` en la raíz del prefab, con botón **Bake** en su inspector.
- Las texturas se guardan en una carpeta junto al prefab, con nombres fijos para que sus GUID no cambien al hornear de nuevo.
- Las instancias de un mismo bake comparten sus entradas en `LightmapSettings.lightmaps`; la última que se destruye las libera.
- Aplicar y liberar son síncronos y escriben la lista de lightmaps una sola vez.
- Soporta prefabs anidados, variantes de prefab y escenas aditivas horneadas.

> **Beta:** la API aún puede cambiar antes de la 1.0.0.

## Instalación

Instala el paquete desde [OpenUPM](https://openupm.com/packages/com.harryb97.tools.prefablightmaps/). La CLI añade también los paquetes `com.harryb97.*` de los que depende:

```sh
openupm add com.harryb97.tools.prefablightmaps@1.0.0-beta.1
```

Para instalarlo por URL de git hay que añadir también sus dependencias, porque Unity no las resuelve en ese caso:

```json
"com.harryb97.tools.prefablightmaps": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.prefablightmaps#prefablightmaps/1.0.0-beta.1",
"com.harryb97.tools.logger": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.logger#logger/1.0.3",
"com.harryb97.tools.domainreload": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.domainreload#domainreload/1.0.3"
```

Requiere Unity 6000.0 o superior.

## Configuración del prefab

Añade el componente `PrefabLightmaps` a la raíz del prefab (o de la parte del prefab que se hornea). Solo puede haber uno por GameObject. Sus ajustes:

| Campo | Qué es |
|---|---|
| **Lighting Settings** | Asset `LightingSettings` de Unity con el que se hornea. Se puede compartir entre prefabs. Si está vacío se usan unos valores por defecto del paquete: GI horneado sin GI en tiempo real, lightmapper Progressive GPU (Unity cae a CPU si no hay GPU adecuada), Shadowmask como modo mixto, lightmaps direccionales, resolución 20 texels por unidad, tamaño máximo 1024 y compresión de calidad normal. |
| **Bake Environment** | Escena opcional que sirve de base del bake: aporta luces que no son del prefab, el cielo y la luz ambiente. Varios prefabs pueden compartirla. Su contenido no viaja con el prefab. |
| **Apply On Enable** | Activo por defecto. Aplica la luz en `OnEnable`. Si se desactiva, hay que llamar a `Apply()`. |

Los datos del bake (lightmaps, renderers, luces, modo de lightmap y huella) se serializan en el prefab y son de solo lectura en el inspector.

Para recibir lightmap, un renderer necesita el flag **Contribute GI** y UV de lightmap en su malla.

## Bake

El botón **Bake** del inspector hornea el prefab seleccionado. No hay menús globales: todo se hace desde el inspector.

1. Guarda la configuración de escenas abiertas y pide guardar las que tengan cambios. Si se cancela el diálogo, no se hornea.
2. Crea una escena temporal guardada en `Assets/__PrefabLightmapsBake__/`: una copia de la escena de entorno, o una escena vacía si no hay entorno.
3. Instancia el prefab en el origen, sin rotación y con escala 1, y lanza el bake asíncrono de Unity con su barra de progreso. Se puede cancelar.
4. Al terminar, lee los índices y offsets de cada renderer, el estado de cada luz y las texturas usadas.
5. Copia las texturas a `<carpeta del prefab>/<NombrePrefab>/`, con los mismos ajustes de importación, y escribe los datos en el componente del asset del prefab.
6. Borra la escena temporal y su carpeta y restaura las escenas abiertas.

Si el bake falla o se cancela, el prefab conserva su bake anterior. Un bake en el que ningún renderer recibe lightmap cuenta como fallo: no escribe nada y el prefab conserva su bake anterior.

- **Luces del entorno:** no existen en el juego, así que solo aportan luz horneada. Las luces Mixed del entorno se hornean como Baked y las Realtime no aportan nada. Las luces Mixed del propio prefab se conservan como Mixed, con sus datos de shadowmask.
- **Selección múltiple:** el inspector admite edición múltiple. Con varios prefabs seleccionados, **Bake** los encola y se hornean uno tras otro, cada uno con su escena temporal.
- **Prefab Mode:** con cambios sin guardar en el modo prefab, **Bake** queda desactivado hasta guardar el prefab. El bake cierra temporalmente el modo prefab y lo vuelve a abrir al terminar.
- **Modo Play:** **Bake** y **Bake From Open Scenes** están desactivados en Play. Entrar en Play durante un bake lo cancela y restaura las escenas, salvo que se cancele el diálogo para guardar escenas con cambios: entonces las escenas abiertas se dejan tal cual.
- **Escenas sin título:** una escena Untitled sin cambios se sustituye por una escena nueva por defecto al terminar el bake. Con varias escenas abiertas, la escena Untitled no se restaura.
- **Cambios sin guardar al terminar:** si al terminar un bake hay escenas con cambios sin guardar aparte de la temporal, se pide guardarlas. Si se cancela ese diálogo, las escenas abiertas se dejan tal cual, sin restaurar las de antes del bake, y el resto de la cola se cancela.
- **Recuperación:** si el Editor se cierra o recompila a mitad de un bake, al volver se borra la carpeta temporal con un aviso y se restauran las escenas guardadas.

### Bake From Open Scenes

Visible solo en una instancia del prefab colocada en una escena. Hornea las escenas abiertas tal como están, sin escena temporal ni restauración, y escribe el resultado en el asset del prefab de esa instancia, igual que el bake normal. Sirve para montar el entorno a mano. Como el resultado va a la carpeta del prefab, una sola escena puede servir para varios prefabs.

- Reescribe los datos de iluminación de las escenas abiertas.
- Hornea con la iluminación de las escenas abiertas. El estado de actualización del inspector, en cambio, compara con los **Lighting Settings** y el **Bake Environment** del propio componente.
- Rechaza instancias con objetos o componentes añadidos o quitados. Aplica o revierte esos overrides antes de hornear.

## Carpeta de texturas

Las texturas se guardan en `<carpeta del prefab>/<NombrePrefab>/` con los nombres `<NombrePrefab>_Lightmap-<i>_light`, `_dir` y `_shadowmask`, con la extensión del archivo de origen. Al hornear de nuevo se sobrescriben los mismos archivos, así que sus GUID y las referencias que los apunten (Addressables incluidos) se mantienen. Los archivos que sobran, si el nuevo bake produce menos lightmaps, se borran.

## Comportamiento en runtime

- **Aplicar:** registra los lightmaps, asigna índice y `lightmapScaleOffset` a cada renderer y `bakingOutput` a cada luz, todo en el mismo frame y con una sola escritura de `LightmapSettings.lightmaps`. Llamar a `Apply()` varias veces no hace nada. Un renderer o luz destruido se salta.
- **Compartir:** las entradas se identifican por su textura de color. Si el lightmap ya está en la lista, porque lo añadió otra instancia o lo puso una escena, se reutiliza su índice y no se duplica. La lista nunca se reordena ni se compacta: los huecos que deja el paquete se reutilizan, y los suyos que quedan al final se recortan.
- **Liberar:** `OnDestroy` llama a `Release()`. Al soltar la última instancia que usa una entrada, esta pasa a un `LightmapData` vacío y la textura deja de estar referenciada. Los huecos se reutilizan, y los propios que quedan al final de la lista se recortan. Los lightmaps de la escena nunca se retiran. Desactivar una instancia no libera, para que el pooling sea barato.
- **Objetos nunca activados:** Unity no llama a `OnDestroy` en un objeto que nunca estuvo activo. Si se llama a `Apply()` en uno de ellos, hay que llamar a `Release()` antes de destruirlo.
- **Cambios de escena:** cargar o descargar escenas puede reescribir `LightmapSettings.lightmaps`. El paquete lo comprueba al cargar y descargar escenas y al cambiar la escena activa, y si algún índice cambió, vuelve a aplicar las instancias vivas.
- **Modo de lightmap:** si la lista de lightmaps está vacía antes de aplicar, `LightmapSettings.lightmapsMode` pasa al modo del bake. Si ya tiene lightmaps en otro modo, no cambia nada y se emite un warning una sola vez por escena activa y bake.
- **Texturas ausentes:** si una textura del bake no está disponible en tiempo de ejecución, se emite un warning una vez por componente, no se aplica nada y no hay excepción.
- **Profiler:** marcadores `PrefabLightmaps.Apply` y `PrefabLightmaps.Release`.

## Instancias en escenas horneadas y Apply On Enable

Si una instancia colocada a mano en una escena también recibió lightmap en el bake de esa escena, con **Apply On Enable** activo manda el bake del prefab. Con **Apply On Enable** desactivado, la instancia conserva la luz de la escena hasta que se llame a `Apply()`.

## Prefabs anidados y variantes

- Cada renderer y cada luz pertenece al `PrefabLightmaps` más cercano por encima, incluido el del propio GameObject. Así nunca hay dos componentes aplicando al mismo renderer.
- Al hornear el prefab exterior, los datos de un prefab interior con su propio componente se escriben como override de esa instancia anidada dentro del asset exterior. El asset del prefab interior no se toca, y instanciado solo conserva su propio bake.
- Una variante hereda el bake del prefab base mientras no se hornee por su cuenta. Si se hornea, sus datos se guardan en la variante y sus texturas en su propia carpeta.

## Avisos del inspector

- El objeto no forma parte de un prefab.
- El prefab no tiene datos de bake.
- **Bake desactualizado:** cambió algo de lo que depende el bake (mallas, materiales, transforms, Contribute GI, Receive GI y Scale In Lightmap de los renderers, luces del prefab, el asset `LightingSettings` o la escena de entorno). Detecta los cambios habituales, no pretende ser exacto.
- Faltan texturas del bake.
- Renderers sin Contribute GI o sin UV de lightmap: no reciben lightmap.
- Renderers con Batching Static: el static batching rompe los lightmaps de las instancias.
- Último informe de bake: avisos de las luces del entorno y de otros pasos del bake. Se guarda en memoria del editor, por prefab.

## Builds

El paquete no reasigna shaders. Dos puntos a tener en cuenta:

- **Stripping de variantes:** en **Project Settings > Graphics > Lightmap Modes**, usa **Custom** y deja activos los modos de lightmap que usen tus bakes (direccional, shadowmask). Con **Automatic**, Unity decide según las escenas incluidas en la build y puede quitar variantes que solo usan las instancias de prefab.
- **Primera compilación de variantes:** para evitar el tirón de la primera aparición de cada variante, sobre todo en móvil, añade las variantes de lightmap a un `ShaderVariantCollection` y precaliéntalo (`ShaderVariantCollection.WarmUp`) antes de instanciar.

## Limitaciones

- **Sin light probes:** el paquete no guarda ni aplica datos de light probes.
- **Sin vista previa en modo edición:** el componente no usa `[ExecuteAlways]`. Una instancia colocada a mano se ve sin su luz fuera de Play, porque Unity pisa los lightmaps asignados en modo edición al recargar los datos de iluminación.
- **Static batching:** rompe los lightmaps de piezas instanciadas. Los renderers de un prefab no deben ser Batching Static.
- **Terrain** no está soportado.
