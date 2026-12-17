# Change Log:

## 1.1.0

    - Las capas se eligen en un desplegable en lugar de escribir su nombre, y se avisa si la capa no existe en el proyecto. Los valores guardados se conservan
    - `collisionLayersMask` incluye `Default` por defecto
    - Paredes y escaleras: se usaba el número de la capa como si fuera la máscara, así que se buscaban en otras capas y no se detectaban
    - La dirección hacia arriba del personaje estaba inclinada 45º: no subía bien las cuestas hacia un lado y sus pies no quedaban a ras del suelo. Revisa los valores que ajustaras para compensarlo, por ejemplo `MaxWalkableSlope`
    - El salto de pared se hace estando en la pared, no en el suelo junto a ella
    - El `BoxCollider2D` recibe su tamaño al iniciar: antes podía quedarse flotando hasta tocar el suelo
    - `AddFrameForce` hacia arriba funciona también desde el suelo
    - Los triggers ya no cuentan como suelo
    - Se conserva el ajuste `Queries Hit Triggers` de Physics 2D del proyecto, que antes se modificaba
    - El agarre a la pared funciona con un stick que no está a tope
    - README reescrito como guía para empezar, con código completo para copiar. El manual detallado pasa a `REFERENCE.md`

## 1.0.4

    - `displayName` de `Platformer 2D Controller` a `HarryTools Platformer 2D Controller`, para distinguirlo en la carpeta Packages y en el Package Manager. Los samples nuevos se importan en `Assets/Samples/HarryTools Platformer 2D Controller/`

## 1.0.3

    - Añadido README con la instalación, el uso y la configuración
    - Dependencia `com.harryb97.harryutils` de 1.1.2 a 2.0.1: la 1.1.2 no está publicada y no se podía resolver desde OpenUPM

## 1.0.2

    - Publicado en OpenUPM: se instala con `openupm add com.harryb97.tools.platformer2dcontroller` y el Package Manager avisa de las actualizaciones
    - `package.json`: añadido `repository` y el autor ya no incluye email
    - LICENSE: el titular pasa a ser HarryB97

## 1.0.1

    - Fix: Los archivos .meta tenían GUIDs repetidos con los de otros paquetes, lo que provocaba errores de conflicto de GUID al tener ambos paquetes instalados

    - Los Assembly Definitions ahora referencian por GUID en vez de por nombre, así que siguen funcionando aunque se renombre un ensamblado

## 1.0.0

    - Primera versión