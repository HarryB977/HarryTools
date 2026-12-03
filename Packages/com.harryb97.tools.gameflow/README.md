# HarryTools Game Flow

Estados de juego con transiciones que ejecutan cargas por fases y publican su progreso. El paquete tiene dos capas que se pueden usar por separado:

- **Capa de carga:** `LoadOperation` ejecuta fases de tareas con progreso general, progreso por sistema, progreso por tarea y claves de texto. No sabe nada de estados ni de pantallas.
- **Capa de flujo:** `GameFlow` mantiene una pila de estados y ejecuta cada cambio como una transición, que es una `LoadOperation` armada a partir de una definición.

El paquete no incluye pantallas de carga: publica el estado de la carga y la interfaz lo lee.

> **Beta:** la API aún puede cambiar antes de la 1.0.0.

## Instalación

Instala el paquete desde [OpenUPM](https://openupm.com/packages/com.harryb97.tools.gameflow/). La CLI añade también UniTask y los paquetes `com.harryb97.*` de los que depende:

```sh
openupm add com.harryb97.tools.gameflow@1.0.0-beta.1
```

Para instalarlo por URL de git hay que añadir también sus dependencias, porque Unity no las resuelve en ese caso. UniTask (`com.cysharp.unitask`) se instala desde OpenUPM:

```json
"com.harryb97.tools.gameflow": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.gameflow#gameflow/1.0.0-beta.1",
"com.harryb97.tools.logger": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.logger#logger/1.0.3",
"com.harryb97.tools.domainreload": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.domainreload#domainreload/1.0.3",
"com.cysharp.unitask": "2.5.10"
```

Requiere Unity 6000.0 o superior. `com.harryb97.tools.gameloop` es opcional (ver [Integración con gameloop](#integración-con-gameloop)).

Todo el código está en el namespace `HarryTools.GameFlow`.

## Capa de carga

### Tareas

Una tarea es un `ILoadTask`: un `Id` único dentro de la operación, el nombre del sistema al que pertenece (`SystemId`), su `Weight` (no negativo) y un método `Run(ILoadContext, CancellationToken)`. `LoadTask` construye tareas a partir de delegados:

```csharp
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HarryTools.GameFlow;

LoadTask _a = LoadTask.Create("a", "SystemA", async (_context, _token) => {
    _context.SetTextKey("key.a");
    for (int _i = 1; _i <= 10; _i++) {
        await UniTask.Yield(_token);
        _context.Report(_i / 10f);
    }
}, _weight: 2f);
LoadTask _c = LoadTask.Create("c", "SystemA", (_context, _token) => UniTask.CompletedTask);

// Variante con IProgress<float> (y opcionalmente IProgress<string> para las claves de texto)
LoadTask _b = LoadTask.FromProgress("b", "SystemB", async (_progress, _token) => {
    await UniTask.Yield(_token);
    _progress.Report(1f);
});
```

`ILoadContext.Report` y `ILoadContext.SetTextKey` se pueden llamar desde cualquier hilo. El progreso de una tarea se limita a [0,1], ignora `NaN` y nunca baja; una tarea que termina sin error vale 1 aunque no haya informado nada. El parámetro opcional `_textKey` de `LoadTask` fija la clave de texto al empezar la tarea.

Una tarea debe parar y lanzar `OperationCanceledException` cuando se cancela su token. Un `OperationCanceledException` que lanza una tarea sin que nadie haya cancelado cuenta como fallo de esa tarea.

### Fases y operación

Una operación ejecuta sus `LoadPhase` una detrás de otra; las tareas de una misma fase corren en paralelo. Si hay un id de tarea repetido, `new LoadOperation(...)` lanza `ArgumentException`.

```csharp
LoadOperation _operation = new LoadOperation(new[] {
    new LoadPhase("First", _a, _b),
    new LoadPhase("Second", _c)
}, new LoadOptions { WaitForContinue = true });

float _total = _operation.Progress;                    // [0,1], monótono
float _system = _operation.GetSystemProgress("SystemA"); // 0 si el sistema no tiene tareas
bool _known = _operation.TryGetTaskProgress("a", out float _taskProgress);
string _key = _operation.CurrentTextKey;               // última clave puesta por cualquier tarea
string _taskKey = _operation.GetTaskTextKey("a");

LoadStatus _status = await _operation.RunAsync();
```

`RunAsync` solo se puede llamar una vez. Estados: `NotStarted`, `Running`, `WaitingForContinue`, `Completed`, `Failed` y `Cancelled`. `PhaseIndex` y `PhaseName` indican la fase en curso.

Eventos: `Started`, `PhaseStarted(index, name)`, `PhaseCompleted(index, name)`, `TextKeyChanged(taskId, key)`, `WaitingForContinue`, `Completed` y `Failed(LoadFailure)`. **Se disparan siempre en el hilo principal.** Las excepciones de los suscriptores se registran en el log y no cambian el resultado de la operación.

### Fases diferidas

`LoadPhase.Deferred(name, resolver, reservedWeight)` decide sus tareas cuando la operación llega a la fase. Mientras no se resuelve ocupa `reservedWeight` (1 por defecto) en la barra general; al resolverse, sus tareas se reparten ese peso según su propio `Weight`. Si resuelve 0 tareas cuenta como completa. Si el resolver lanza una excepción o devuelve un id repetido (también respecto a otras fases), la operación falla con `LoadFailure.TaskId` nulo.

### Progreso

- El peso de una fase fija es la suma de los pesos de sus tareas; el de una fase diferida es su `reservedWeight` hasta que se resuelve.
- El progreso general es `Σ(peso de fase · progreso de fase) / Σ peso de fase`, y nunca baja: se guarda el máximo alcanzado.
- Si el peso total es 0, el progreso es 0 hasta completar y 1 al completar.
- `GetSystemProgress` pondera por `Weight` solo las tareas de ese sistema.

### Claves de texto

Las tareas publican claves (no textos): `CurrentTextKey` devuelve la última que se puso y `GetTaskTextKey` la de una tarea. La traducción o el formato los hace quien lee la clave.

### Esperar para continuar

Con `LoadOptions.WaitForContinue` la operación queda en `WaitingForContinue` tras la última fase y no completa hasta que se llama a `Continue()`. La espera no depende del tiempo (funciona con `Time.timeScale = 0`). `Continue()` no hace nada en cualquier otro estado.

### Fallos y reintento

Un fallo nunca lanza: `RunAsync` devuelve `LoadStatus.Failed` y `Failure` (`LoadFailure`) trae `TaskId`, `PhaseIndex`, `PhaseName` y `Exception`. Al primer fallo de una fase se cancelan las tareas hermanas.

`RetryAsync()` (solo válido en `Failed`) vuelve a la fase que falló y ejecuta únicamente las tareas que no habían terminado (o la resolución de la fase diferida); después siguen las fases restantes. `PhaseStarted` se vuelve a disparar para la fase reintentada. Hay que llamarlo cuando `RunAsync` (o el evento `Failed`) ya ha terminado de devolver, no desde dentro de un manejador de `Failed`: en ese caso `RunAsync` devolvería `Failed` aunque `Status` ya haya cambiado.

## Capa de flujo

### Estados

Un estado hereda de `GameState`. Se registra una sola instancia por tipo y se reutiliza, así que conserva sus datos entre visitas.

```csharp
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using HarryTools.GameFlow;

public class StateA : GameState {
    public override StateMode Mode => StateMode.Replace;

    protected override void OnEnter(object _payload) { }
    protected override IEnumerable<ILoadTask> GetExitTasks() => new ILoadTask[] { LoadTask.Create("exit", "SystemA", (_context, _token) => UniTask.CompletedTask) };
    protected override void OnExit() { }
}

public class OverlayState : GameState {
    public override StateMode Mode => StateMode.Stack;
    public override IReadOnlyList<string> LoopsPausedWhileCovered => new[] { "LoopName" };

    protected override void OnCovered() { }
    protected override void OnUncovered() { }
}
```

- `StateMode.Replace`: sustituye toda la pila.
- `StateMode.Stack`: entra encima del estado actual, que queda cubierto pero sigue en la pila. Solo los estados de este modo se pueden cerrar, y apilar uno cuando la pila está vacía o cuando ya está en la pila se ignora.
- `OnEnter(payload)` se llama al final de la transición que entra en el estado. `OnExit` al terminar su fase de salida. `OnCovered` cuando se apila otro encima y `OnUncovered` cuando se cierra el de encima.
- `GetExitTasks()` aporta las tareas de la fase de salida del estado.

### Registro y peticiones

```csharp
using HarryTools.GameFlow;

GameFlow _flow = new GameFlow();
_flow.Register(new StateA());
_flow.Register(new OverlayState());

TransitionOutcome _outcome = await _flow.GoTo<StateA>(_payload);
await _flow.GoTo<OverlayState>();
await _flow.Close();
```

`Stack` es la pila de abajo arriba (solo lectura), `Top` el estado de arriba, `IsTransitioning` indica si hay una transición en curso y `Current` es la transición en curso o la última que falló. `GetState<T>()` devuelve el estado registrado. Registrar dos veces el mismo tipo lanza `ArgumentException`.

`GoTo`, `Close` y `Retry` devuelven un `TransitionOutcome`: `Completed`, `Failed`, `Ignored` (la petición se rechaza, no cambia nada y se registra un aviso) o `Cancelled`. Una petición durante una transición, también si está esperando para continuar, se ignora. `GameFlow.Continue()` libera una transición que espera.

El flujo es el dueño de `Transition.Operation`: se puede leer (estado, progreso, claves de texto), pero para reintentar o continuar hay que usar `GameFlow.Retry()` y `GameFlow.Continue()`, no `RunAsync`, `RetryAsync` ni `Continue` de la operación. Si se maneja la operación por fuera, el flujo no se entera y `Retry()` se ignora.

### Definiciones de transición

Una definición recibe un `TransitionRequest` (`Kind`, `From`, `To`, `Closing`, `Payload`) y devuelve un `TransitionPlan` con la clave de pantalla, las fases, `WaitForContinue` y `DetectSceneTasks`:

```csharp
// _a, _b y _c son las tareas creadas en la sección de tareas
_flow.DefineEnter<StateB>(_request => new TransitionPlan {
    ScreenKey = "screen.a",
    WaitForContinue = true,
    Phases = { new LoadPhase("Load", _a, _b) }
});

// Con origen y destino concretos tiene prioridad sobre la definición hacia StateB desde cualquier origen
_flow.DefineEnter<StateA, StateB>(_request => new TransitionPlan { ScreenKey = "screen.b" });
_flow.DefineClose<OverlayState>(_request => new TransitionPlan());
```

Resolución: primero la definición exacta (origen, destino), después la de cualquier origen hacia el destino; un cierre usa la definición del estado que se cierra. Sin definición, la transición se ejecuta igual (con las fases de salida) y con `ScreenKey` nulo. Qué hacer con un `ScreenKey` nulo lo decide la pantalla propia del proyecto, que es quien lo lee.

Los payloads son `object` y se entregan tanto en `TransitionRequest.Payload` como en `OnEnter`.

### Orden de una transición

1. `TransitionStarted` (no se dispara si falla la construcción de la transición: ese fallo llega directamente como `TransitionFailed`).
2. Fases de salida, de arriba abajo, una por estado que sale, con nombre `Exit/<TipoDelEstado>` y las tareas de `GetExitTasks()`. Al terminar cada una se llama a `OnExit` y el estado sale de la pila.
3. Las fases declaradas del plan, en orden.
4. La fase de detección (`Detect`), si el plan tiene `DetectSceneTasks`.
5. La espera de continuar, si el plan tiene `WaitForContinue`.
6. El cambio de pila: `OnCovered` del estado cubierto al apilar, y después `OnEnter` o `OnUncovered`.
7. `TransitionCompleted`.

Si falla una fase se dispara `TransitionFailed(transition, failure)` y la petición devuelve `Failed`. `Retry()` reejecuta solo las tareas sin terminar y continúa la transición sin disparar otro `TransitionStarted`. Si lo que falló fue la construcción de la transición (la definición lanzó una excepción, el plan no es válido, por ejemplo con ids de tarea repetidos, o `GetExitTasks()` de un estado que sale lanzó una excepción), `TransitionFailed` se dispara sin un `TransitionStarted` previo, y el `LoadFailure` del evento trae `TaskId` nulo y `PhaseIndex` -1. En ese caso `Current.Operation` es una operación que nunca se ejecutó (`Status` en `NotStarted` y `Failure` nulo): los detalles del fallo solo están en el argumento del evento. `Retry()` vuelve a construir el plan, con un nuevo `TransitionStarted`. `Retry()` se ignora si no hay una transición fallida.

### Pila tras un fallo

Los estados que ya habían salido (`OnExit` llamado) no vuelven: un `Replace` fallido puede dejar la pila vacía. Un fallo antes de que salga ningún estado la deja intacta. `Current` conserva la transición fallida hasta que otra petición empieza una transición nueva (un `Retry()` que continúa la misma transición la mantiene); una petición ignorada no la cambia.

Si un `Close` falla después de su fase de salida, el estado que queda arriba de la pila sigue cubierto: no recibe `OnUncovered` y sus loops siguen en pausa hasta una transición posterior.

### Eventos, hilos y excepciones

Los eventos de `GameFlow` (`TransitionStarted`, `TransitionFailed`, `TransitionCompleted`) y los métodos de los estados se llaman siempre en el hilo principal. `GoTo`, `Close` y `Retry` se pueden llamar desde cualquier hilo; `Continue()` y `Dispose()` solo desde el hilo principal. Las excepciones de los suscriptores de los eventos y las de `OnEnter`, `OnExit`, `OnCovered` y `OnUncovered` se registran en el log y no cambian el resultado de la transición.

Una excepción de `GetExitTasks()` no se trata así: ocurre mientras se construye la transición y la hace fallar igual que una definición que lanza (`Failed`, `TaskId` nulo, `PhaseIndex` -1; `Retry()` vuelve a construirla).

### Peticiones desde callbacks

- Desde `OnEnter`, `OnUncovered` y desde los manejadores de `TransitionCompleted` y `TransitionFailed`: la petición se encola y empieza cuando la transición en curso ha terminado de notificar, es decir, después de que vuelvan todos los suscriptores de `TransitionCompleted` o de `TransitionFailed`, no cuando termina `OnEnter` u `OnUncovered`. Solo cabe una; cualquier petición extra se ignora.
- Desde `OnExit` y `OnCovered`: se ignora.
- Durante una transición: se ignora.

### Detección de tareas en escenas

Con `DetectSceneTasks`, la transición añade al final una fase diferida `Detect` (peso reservado 1) que pregunta a los `ILoadTaskProvider` de las escenas cargadas desde que empezó la transición. Solo cuentan las escenas que lanzan `SceneManager.sceneLoaded` durante la transición (también durante un `Retry`) y solo los componentes en objetos activos. Las escenas ya cargadas antes no se miran. Si un proveedor lanza una excepción o devuelve `null`, la fase falla; el reintento vuelve a resolverla con las mismas escenas.

```csharp
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using HarryTools.GameFlow;
using UnityEngine;

public class SceneSetup : MonoBehaviour, ILoadTaskProvider {
    public IEnumerable<ILoadTask> GetLoadTasks() {
        yield return LoadTask.Create("setup", "SystemA", (_context, _token) => UniTask.CompletedTask);
    }
}
```

## Aportar cargas sin depender del paquete

Un sistema puede ofrecer cargas sin referenciar `gameflow`: basta con exponer un método que reciba `IProgress<float>` y, opcionalmente, `IProgress<string>` para las claves de texto, además de un `CancellationToken`. Quien orquesta lo adapta con `LoadTask.FromProgress`:

```csharp
using System;
using System.Threading;
using Cysharp.Threading.Tasks;

// En el sistema (sin referencia a gameflow)
public async UniTask Initialize(IProgress<float> _progress, IProgress<string> _textKey, CancellationToken _token) {
    _textKey.Report("key.system");
    await UniTask.Yield(_token);
    _progress.Report(1f);
}

// En el código que usa gameflow, con una instancia _system del sistema
LoadTask _task = LoadTask.FromProgress("systemA", "SystemA", (_progress, _textKey, _token) => _system.Initialize(_progress, _textKey, _token));
```

Para dar soporte a `gameflow` solo cuando está instalado, el asmdef del sistema añade un `versionDefines` y el código se protege con la constante:

```json
"versionDefines": [
    { "name": "com.harryb97.tools.gameflow", "expression": "", "define": "MYSYSTEM_GAMEFLOW" }
]
```

```csharp
#if MYSYSTEM_GAMEFLOW
public class SystemLoadTask : HarryTools.GameFlow.ILoadTask {
    public string Id => "system";
    public string SystemId => "SystemA";
    public float Weight => 1f;
    public UniTask Run(HarryTools.GameFlow.ILoadContext _context, CancellationToken _token) => UniTask.CompletedTask;
}
#endif
```

Si el asmdef del sistema referencia el de `gameflow` por GUID, Unity ignora esa referencia mientras el paquete no está instalado, y el código protegido por la constante no se compila. Es el mismo mecanismo que usa `gameflow` con `gameloop`.

## Integración con gameloop

`com.harryb97.tools.gameloop` es opcional y no se declara como dependencia. El código que lo usa se compila solo cuando está instalado en la versión 1.1.0 o posterior (`versionDefines` define `HARRYTOOLS_GAMEFLOW_GAMELOOP`); con una versión anterior la integración queda desactivada. El paquete compila y funciona sin él.

Con él, `GameState.LoopsPausedWhileCovered` lista los nombres de los loops que se pausan mientras el estado está cubierto por otro:

- Al cubrirse (`OnCovered`) se pausan solo los loops que estaban en marcha. Un loop que no existe se ignora sin aviso.
- Al descubrirse (`OnUncovered`), al salir el estado cubierto de la pila o al hacer `Dispose` del flujo, solo se reanudan los loops que el propio flujo había pausado. Un loop que ya estaba pausado de antes sigue pausado.

## Limitaciones

- La clase `GameFlow` comparte nombre con el namespace `HarryTools.GameFlow`. Desde código que esté dentro de otro namespace `HarryTools.*`, `GameFlow` se resuelve como el namespace y hay que calificar la clase (`HarryTools.GameFlow.GameFlow`). Un alias solo sirve si se declara dentro del bloque del namespace, porque uno declarado al principio del fichero se busca después de encontrar el namespace:

```csharp
namespace HarryTools.Other {
    using Flow = HarryTools.GameFlow.GameFlow;

    public class Example {
        private readonly Flow m_flow = new Flow();
    }
}
```

  Fuera de los namespaces `HarryTools.*` basta con `using HarryTools.GameFlow;`.
- `GameFlow` no es un singleton ni se crea solo: el proyecto crea y guarda su instancia. `Dispose()` cancela la transición activa y cualquier petición posterior se ignora.
- Los estados se registran por tipo, una instancia por tipo.
- No hay cancelación de una transición concreta: solo `Dispose()` del flujo.
- Ningún componente del paquete usa `Time.*` ni esperas por tiempo: las tareas que esperan tiempo lo hacen por su cuenta.
- Los eventos de `LoadOperation` y de `GameFlow` se disparan en el hilo principal; `LoadOperation.Progress`, `GetSystemProgress` y las demás lecturas se pueden hacer desde cualquier hilo.
