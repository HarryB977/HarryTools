# Unity Service Locator
Simple implementation of a system that provides services in Unity.

## What is it exactly?
Service Locator is a design pattern that decouples the logic of in-game entities from how they get methods, through services exposed as interfaces.
It is an alternative to similar patterns such as **Dependency Injection**.

It works through a central object, called "ServiceProvider", which creates and hands out service instances (Managers) that hold the services as interfaces.
To create these instances, the "ServiceProvider" uses a "Scope" where the services are registered.

Services are immutable, but instances can behave differently depending on the Scope they belong to.
This way, an entity in the game can get a service through "ServiceProvider" and call one of its methods, or read the value of a variable, without a direct connection between the Manager and the entity.

# Installation
From [OpenUPM](https://openupm.com/packages/com.harryb97.tools.serviceprovider/), with the CLI in the project folder:

```sh
openupm add com.harryb97.tools.serviceprovider
```

Or by git URL in `Packages/manifest.json`:

```json
"com.harryb97.tools.serviceprovider": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.serviceprovider#serviceprovider/1.3.2"
```

## Binding
Lets a scene object fill a field of a service without the service having to look for it.

1. Mark the service field with `[ServiceBindable]` (it must be a `GameObject` or a component):
```csharp
public class ViewsService : IViewsService {
    [ServiceBindable] private ViewStack viewStack;
}
```
2. Add the **Service Binding** component to the scene object.
3. In **Service Field**, pick `ViewsService/viewStack (ViewStack)`. **Target** is filled with the matching component on the same object.

The binding is applied in `Awake` (or when the `ServiceProvider` initializes, if that happens first) and removed in `OnDestroy`. The service can implement `IServiceBindingCallbacks` to react to both moments.

## Sample
The package includes a sample of how to initialize Service Provider and how Scopes work.
