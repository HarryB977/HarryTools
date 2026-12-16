# Changelog

## [1.0.0-beta.2] - 2026-12-16
### Cambiado
- **Cada estado declara lo que carga:** `GameState.OnLoad(LoadPlan)` sustituye a las definiciones obligatorias y `OnUnload(LoadSteps)` a `GetExitTasks()`. `OnLoad` se llama al construir la transición, antes de ejecutar nada.
- **`LoadPlan` sustituye a `TransitionPlan`:** los pasos se añaden con `LoadScene` y `Then`, sin nombres de fase. También da acceso a la petición y al payload.
- `DefineEnter` y `DefineClose` reciben un `Action<LoadPlan>` en lugar de devolver un plan, y se usan en lugar del `OnLoad` del estado.
- **`LoadTask.Create` solo necesita el método** (`Func<ILoadContext, UniTask>`). El id, el sistema, el peso y la clave de texto son opcionales, y el token de cancelación está en `ILoadContext.Token`.
- `ILoadContext` implementa `IProgress<float>`.
- Los ids de las tareas solo tienen que ser únicos cuando se indican.
- `LoadFailure.TaskId` pasa a llamarse `TaskName`: sin id, da el método o la escena de la tarea.
- `GameFlow.Register` acepta varios estados.

### Añadido
- **Eventos de carga en `GameFlow`:** `LoadingStarted`, `LoadingProgress`, `WaitingForContinue` y `LoadingEnded`. `LoadPlan.ShowLoading` decide si una transición los lanza; por defecto, solo si tiene algo que cargar.
- `LoadTask.Scene` y `LoadSteps.LoadScene` cargan una escena, con un error claro si no está en la lista de escenas.
- `LoadOperation` se puede crear a partir de un `LoadSteps`.
- Los fallos de carga se escriben en la consola con la tarea que falló.

### Eliminado
- `TransitionPlan`, `ScreenKey`, `GameState.GetExitTasks` y `LoadTask.FromProgress`.

### Documentación
- El README es ahora una guía paso a paso y el detalle está en `REFERENCE.md`.

## [1.0.0-beta.1] - 2026-12-03
### Añadido
- **Capa de carga:** `LoadOperation` con fases secuenciales de tareas en paralelo (`LoadPhase`, `ILoadTask`, `LoadTask.Create` y `LoadTask.FromProgress`), progreso general ponderado y monótono, progreso por sistema, progreso y clave de texto por tarea, y eventos en el hilo principal. `ILoadContext.Report` y `SetTextKey` se pueden llamar desde cualquier hilo.
- **Fases diferidas:** `LoadPhase.Deferred` decide sus tareas al llegar a la fase y reserva un peso en la barra general mientras tanto.
- **Esperar para continuar:** `LoadOptions.WaitForContinue` y `Continue()`, sin depender del tiempo.
- **Fallos y reintento:** `LoadStatus.Failed` con `LoadFailure` (tarea, fase y excepción) sin lanzar excepciones, y `RetryAsync` que ejecuta solo las tareas sin terminar y continúa con las fases restantes.
- **Capa de flujo:** `GameFlow` con pila de `GameState` (`StateMode.Replace` y `StateMode.Stack`), `GoTo`, `Close`, `Continue` y `Retry`, resultados `TransitionOutcome`, y eventos `TransitionStarted`, `TransitionFailed` y `TransitionCompleted`.
- **Definiciones de transición:** `DefineEnter<TTo>`, `DefineEnter<TFrom, TTo>` y `DefineClose<T>` devuelven un `TransitionPlan` (clave de pantalla, fases, esperar para continuar y detección). Sin definición la transición se ejecuta igual. Payload en `TransitionRequest` y en `OnEnter`.
- **Fases de salida:** cada estado que sale ejecuta las tareas de `GetExitTasks()` antes de `OnExit`, de arriba abajo.
- **Detección de tareas en escenas:** con `DetectSceneTasks`, los `ILoadTaskProvider` de componentes activos de las escenas cargadas durante la transición aportan tareas en una fase diferida.
- **Peticiones desde callbacks:** las hechas desde `OnEnter`, `OnUncovered` y los manejadores de `TransitionCompleted` y `TransitionFailed` se encolan (una); el resto de peticiones durante una transición se ignoran con un aviso.
- **Integración opcional con `gameloop`:** `GameState.LoopsPausedWhileCovered` pausa los loops mientras el estado está cubierto y reanuda solo los que el flujo pausó. El paquete compila sin `gameloop`.
