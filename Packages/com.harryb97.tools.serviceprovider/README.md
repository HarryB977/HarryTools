# HarryTools Service Provider

Gives your scripts the systems they need (score, saving, audio...) without looking for them in the scene and without a singleton for each one.

A script writes `[Service] private IScoreService m_score;` and receives the score system of the game, ready to use.

## How it works

There are four pieces. You write all of them, and they are small:

| Piece | What it is |
|---|---|
| **Interface** | The list of what the system can do. It is the only thing the other scripts see |
| **Service** | The class that does it |
| **Scope** | The list of services of the game: for this interface, use this class |
| **Provider** | The object in the scene that has the scope and gives out the services |

The advantage of going through the interface is that you can change the class without touching the scripts that use it. For example, a score that is saved in a file, and another one for testing that always starts with 1000 points.

**What the package does not include:** it does not come with any service. It is only the way to share yours.

This pattern is known as *Service Locator*.

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). From your project folder:

```sh
openupm add com.harryb97.tools.serviceprovider
```

To install it by git URL instead, see the [repository page](https://github.com/HarryB977/HarryTools#installing-a-package-in-a-project).

If your scripts are inside an assembly definition, add `HarryTools.ServiceLocator` to its references.

## Getting started

### 1. Write the service

First the interface, with what the others can use:

```csharp
// IScoreService.cs
public interface IScoreService {
    int Points { get; }
    void Add(int _points);
}
```

And the class that does it. It is a normal class, not a component: you do not add it to any object.

```csharp
// ScoreService.cs
public class ScoreService : IScoreService {
    public int Points { get; private set; }

    public void Add(int _points) {
        Points += _points;
    }
}
```

### 2. Write the list of services

```csharp
// GameScope.cs
using HarryTools.ServiceLocator;

public class GameScope : ServiceScope {
    protected override void Configure(IServiceLocator _locator) {
        _locator.Register<IScoreService>(new ScoreService());
        // one line for each service of your game
    }
}
```

Each line says: whoever asks for `IScoreService` receives this `ScoreService`. There is a single object, shared by everyone.

### 3. Create the provider

```csharp
// Services.cs
using HarryTools.ServiceLocator;
using UnityEngine;

[DefaultExecutionOrder(-1000)]   // before any other script needs a service
public class Services : ServiceProviderBase<Services> {
    private IServiceScope m_scope;

    protected override IServiceScope Scope => m_scope;

    protected override void SetScope() {
        m_scope = new GameScope();
    }

    private void Awake() {
        DontDestroyOnLoad(gameObject);
        Initialize();   // calls SetScope and leaves everything ready
    }
}
```

In the first scene of your game, create an empty object and add the `Services` component.

That scene has to be loaded only once. If you go back to it, there would be two providers with two different scores.

### 4. Use the service

```csharp
// Coin.cs
using HarryTools.ServiceLocator;
using UnityEngine;

public class Coin : MonoBehaviour {
    [Service] private IScoreService m_score;

    private void Awake() {
        Services.Instance.GetServices(this);   // fills all the variables with [Service]
    }

    // Call it when the player takes the coin
    public void Take() {
        m_score.Add(1);
        Destroy(gameObject);
    }
}
```

You can have several variables with `[Service]`; a single call to `GetServices(this)` fills them all.

`GetServices` is only for components. In a normal class, ask for each service:

```csharp
// ScoreReport.cs
using UnityEngine;

public class ScoreReport {
    public void Write() {
        Services.Instance.GetService(out IScoreService _score);
        Debug.Log("Points: " + _score.Points);
    }
}
```

## Use different services to test

Write another class with the same interface and another scope, and choose which one to use:

```csharp
// TestScoreService.cs
public class TestScoreService : IScoreService {
    public int Points { get; private set; } = 1000;

    public void Add(int _points) {
        Points += _points;
    }
}
```

```csharp
// TestScope.cs
using HarryTools.ServiceLocator;

public class TestScope : ServiceScope {
    protected override void Configure(IServiceLocator _locator) {
        _locator.Register<IScoreService>(new TestScoreService());
    }
}
```

```csharp
// In Services.cs
[SerializeField] private bool m_useTestServices;

protected override void SetScope() {
    m_scope = m_useTestServices ? new TestScope() : new GameScope();
}
```

`Coin` does not change.

## Use a service inside another one

Create the first one in a variable and pass it to the second one:

```csharp
// In GameScope.cs, inside Configure
ScoreService _score = new();
_locator.Register<IScoreService>(_score);
_locator.Register<IRecordService>(new RecordService(_score));   // RecordService receives it in its constructor
```

## Do something when the game closes

If a service has something to finish, like closing a file, add the `IServiceDispose` interface:

```csharp
// LogService.cs
using HarryTools.ServiceLocator;
using UnityEngine;

public class LogService : ILogService, IServiceDispose {
    public void Write(string _text) {
        Debug.Log(_text);
    }

    // It is called when the provider is disabled or destroyed, which includes closing the game
    public void Dispose() {
        Debug.Log("Log closed");
    }
}
```

```csharp
// ILogService.cs
public interface ILogService {
    void Write(string _text);
}
```

## Give an object of the scene to a service

Services are not in any scene, so you cannot drag objects into them. If one needs an object, like the text where it writes a message, there is a component that gives it.

**1.** In the service, mark the variable with `[ServiceBindable]`:

```csharp
// MessageService.cs
using HarryTools.ServiceLocator;
using UnityEngine.UI;

public class MessageService : IMessageService {
    [ServiceBindable] private Text m_label;

    public void Show(string _message) {
        if (m_label == null) return;   // the scene with the text is not loaded
        m_label.text = _message;
    }
}
```

```csharp
// IMessageService.cs
public interface IMessageService {
    void Show(string _message);
}
```

**2.** Register it in `GameScope`, like the others.

**3.** In the scene, select the object with the text and add the **Service Binding** component.

**4.** In **Service Field**, choose `MessageService > m_label (Text)`. **Target** is filled with the text of that object.

While the object exists, the service has it. When it is destroyed, the variable becomes `null` again, so always check it before using it, as `Show` does.

The variable has to be a component or a `GameObject`.

### Know when the object arrives

Add `IServiceBindingCallbacks` to the service:

```csharp
// In MessageService.cs: public class MessageService : IMessageService, IServiceBindingCallbacks
public void OnBind(string _fieldName) {
    if (_fieldName == nameof(m_label)) m_label.text = "";
}

public void OnUnbind(string _fieldName) { }
```

`_fieldName` is the name of the variable that has been filled, for services with more than one. Compare it with `nameof(...)` instead of writing the text.

## What you will use most

| Member | Where | What it does |
|---|---|---|
| `Register<Interface>(object)` | In the scope | Adds a service |
| `Initialize()` | In the `Awake` of the provider | Creates the services |
| `GetServices(this)` | In a component | Fills its variables with `[Service]` |
| `GetService(out variable)` | Anywhere | Gives one service |
| `IsInitialized` | In the provider | `true` when the services are ready |
| `OnFinishConfigure` | In the provider | Is called when the services are ready |

## If something does not work

**The variable with `[Service]` is `null`.** One of these:

- `GetServices(this)` is missing, or it is called before the provider is ready. Check the `[DefaultExecutionOrder(-1000)]` of `Services`.
- The variable is `private` in a parent class. Make it `protected`.

**`Fallo al recuperar el servicio de tipo ...` in the console.** That service is not in the scope. Add its `Register` line. Ask for the interface, not for the class: if you registered `IScoreService`, the variable has to be `IScoreService`.

**`El servicio de tipo ... ya se encuentra registrado`.** There are two `Register` lines for the same interface.

**`Este servicio no es asignable para el tipo ...`.** The class does not have that interface.

**The code editor says `Field 'm_score' is never assigned to`.** It is only a warning, because it does not know that `GetServices` fills it. Write `= null` after the name to hide it.

**`[ServiceBinding] ... no existe o no tiene [ServiceBindable]`.** You have renamed the variable or the class of the service. Choose it again in **Service Field**.

## Sample

In **Package Manager > HarryTools Service Provider > Samples**, import **Service Provider Sample** and open the `Service Locator Example` scene. It has a provider with two scopes, and a script that uses a service. Change **Context** in the provider and press Play: the message in the console is different.
