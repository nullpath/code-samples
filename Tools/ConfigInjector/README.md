# ConfigInjector

Assigns ScriptableObject configs to `static readonly` fields automatically before any scene loads.

## The problem

Static systems need configs. The usual options are `Resources.Load("path")` (magic strings), a MonoBehaviour with a reference (it has to be in the scene and initialized first), or a singleton (global state).

## The approach

```csharp
public static class InputManager
{
    static readonly InputConfig _config;   // set automatically
}
```

At `AfterAssembliesLoaded` the injector:
1. loads the ScriptableObjects from the configured `Resources` folders,
2. collects **only the assemblies that define those types**, so it doesn't scan the whole AppDomain,
3. sets the `static readonly` fields of a matching type with reflection.

## Design decisions

- **The field type is the key.** There are no strings, so renaming an asset breaks nothing.
- **`readonly`**: the code can't overwrite the reference after injection.
- An editor `AssetPostprocessor` (not included here) keeps the list of `Resources` folders up to date automatically.

## Files

| File | What it shows |
|------|---------------|
| `ConfigInjector.cs` | The whole runtime injection |
