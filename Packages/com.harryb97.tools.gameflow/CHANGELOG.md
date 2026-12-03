# Changelog

## [1.0.0-beta.1] - 2026-12-02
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
