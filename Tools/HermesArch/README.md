# HermesArch

Dependency injection for Unity with the wiring **written into IL at compile time**. Services are plain C# classes, not MonoBehaviours, and declare their dependencies with attributes.

## The problem

Unity steers architecture toward `GetComponent`, singletons and Inspector references. That gives hidden dependencies and a fragile initialization order. Reflection-based DI containers fix the architecture, but they pay for reflection at startup and report wiring errors only at runtime.

## The approach

```csharp
[Initialize] public class LocomotionModel  { [FromResources] LocomotionConfig _config; }
[Initialize] public partial class PlayerPresenter
{
    [FromBoot] LocomotionModel _lModel;
    [FromScene("PlayerSpawn")] Transform _spawnPoint;
}
[EntryPoint] public partial class GameLogic : IGameBootstrapper { ... }
```

`AttributesWeaver` (an `ILPostProcessor`) rewrites the compiled assembly:
1. It finds the `IGameBootstrapper` and calls the generated `Initialize()` and `BootstrapperInjection()` from `Bootstrap()`.
2. `Initialize()` gets one `newobj` for every field of an `[Initialize]` type.
3. `BootstrapperInjection()` gets the IL for each attribute:
   - copy a field (`[FromBoot]`),
   - `Resources.Load<T>` (`[FromResources]`),
   - a generic scene query (`[FromScene]`/`[FromDDOL]`). Array fields get the whole result; single fields get `FirstOrDefault`.

## Design decisions

- **The composition root is generated.** There is no wiring code to keep up to date, and the dependency graph is visible on the classes themselves.
- **Generic methods are instantiated in IL** (`GenericInstanceMethod`) for each field type.
- **The weaver writes into private fields of other classes.** A source generator can't do that.

## Where to look

`Process()` is the whole pipeline. Then `WeaveSceneQuery()` (generics and arrays) and `WeaveFromBootAttribute()`.

The full framework also includes the runtime (`BootstrapArchitect`: scene snapshot and DontDestroyOnLoad access) and an earlier Roslyn variant. Source available on request.
