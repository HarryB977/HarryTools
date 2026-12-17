# Change Log:

## 2.0.0

    - **Incompatible**: eliminados `delayBeforeLoading` y `delayAfterLoading` de `SceneLoader.Properties`. La carga empieza y termina sin esperas añadidas. Para actualizar, quita esos campos de tu código
    - Nueva sobrecarga `LoadSceneGroupAsync(string, IProgress<float>, CancellationToken, Properties)`: informa del progreso, se puede cancelar y lanza una excepción si el grupo no existe o alguna escena no se puede cargar
    - Nueva sobrecarga `SceneGroupHelper.LoadScenes(SceneGroup, IProgress<float>, CancellationToken, bool)` con el mismo comportamiento
    - Al cancelar, se espera a que terminen las escenas que ya se están cargando antes de lanzar `OperationCanceledException`

## 1.3.1

    - Descargar un grupo con una escena que no está cargada ya no impide la siguiente carga: antes lanzaba `ArgumentException: Scene to unload is invalid`
    - README reescrito como guía para empezar, con código completo para copiar. El manual detallado pasa a `REFERENCE.md`

## 1.3.0

    - `OnSceneLoaded` y `ISceneAction.OnSceneLoaded` se lanzan cuando la escena termina de cargarse, no al iniciar su carga. Si una escena Addressable falla, no se lanzan y se registra un error
    - `TargetProgress` empieza en 0 en cada carga: antes empezaba en 1 y no avanzaba
    - El progreso de `LoadScenes` pondera cada escena por igual: con escenas solo de la build o solo Addressables ya no se quedaba en 0.5. Se informa cada frame y al terminar se informa 1
    - Las esperas `delayBeforeLoading` y `delayAfterLoading` usan tiempo real, y las de carga y descarga esperan por frames: con `Time.timeScale = 0` la carga ya no se queda bloqueada
    - Si `SceneManager.LoadSceneAsync` no puede iniciar la carga de una escena, se registra un error y se sigue con las demás

## 1.2.5

    - `displayName` de `MultiScene` a `HarryTools MultiScene`, para distinguirlo en la carpeta Packages y en el Package Manager. Los samples nuevos se importan en `Assets/Samples/HarryTools MultiScene/`

## 1.2.4

    - Añadido README con la instalación, el uso y la configuración
    - Dependencia `com.harryb97.tools.serializereferences` de 1.0.0 a 1.0.2: la 1.0.0 no está publicada y no se podía resolver desde OpenUPM
    - Dependencia `com.harryb97.harryutils` de 1.0.1 a 2.0.1: la 1.0.1 no está publicada y no se podía resolver desde OpenUPM

## 1.2.3

    - Publicado en OpenUPM: se instala con `openupm add com.harryb97.tools.multiscene` y el Package Manager avisa de las actualizaciones
    - `package.json`: añadido `repository` y el autor ya no incluye email
    - LICENSE: el titular pasa a ser HarryB97

## 1.2.2

    - El menú de creación ahora está en 'Assets > Create > HarryTools > MultiScene' en vez de 'Tools > MultiScene'

## 1.2.1

    - Los Assembly Definitions ahora referencian por GUID en vez de por nombre, así que siguen funcionando aunque se renombre un ensamblado

## 1.2.0

    - Feat: 'SceneReference' propio, sin dependencias externas. Guarda el GUID de la escena y sincroniza en el Editor su ruta y su dirección de Addressables
    - Feat: Las escenas que no están en la build ni son Addressables se omiten con un aviso en vez de fallar
    - Fix: Las escenas Addressables se cargan por su dirección y no por su ruta

### Dependencias

    - Eliminadas 'com.eflatun.scenereference', 'com.mackysoft.serializereference-extensions' y 'com.jsteinhauer.unitydomainreloadhelper'
    - Añadida 'com.harryb97.tools.serializereferences'

## 1.1.1

    - Los Assembly Definitions ahora usan el nombre en vez del GUID
    
## 1.1.0

    - Se ha añadido la posibilidad de cargar y descargar escenas marcadas como Addressables

### Dependencias

    - Añadida dependencia 'com.unity.addressables'
    - Se ha cambiado la dependencia 'devlocker.utils.scenereference' por 'com.eflatun.scenereference'

## 1.0.0

    - Primera versión