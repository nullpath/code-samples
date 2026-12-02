# SimplySignals

A typed event bus for Unity where listeners never subscribe or unsubscribe by hand. A **Roslyn source generator** writes the bus, and an **IL weaver** (Mono.Cecil) wires listeners into it at compile time.

## The problem

A Unity event bus is usually either keyed by strings or types, which is not type-safe and fails at runtime, or built from C# events, where every `+=` needs a matching `-=`. A forgotten unsubscribe leaks memory or calls into a destroyed object.

## The approach

```csharp
public interface ISignals : ISignalsSource { void OnLoadLevel(string level); }   // declare

Signals.OnLoadLevel("Level-1");                                                  // send

[OnLoadLevel] void LoadLevel(string sceneName) { ... }                           // listen
```

1. **Roslyn** (`SignalsSourceView.cs`) generates a static `Signals` class from each interface: delegate fields, `Register`/`Unregister` methods, invokers, and one attribute per signal.
2. **IL weaving** (`SignalsMemberGenerator.cs`) finds methods marked with a signal attribute. It inserts `ldarg.0 / ldftn / newobj Action<..> / call Register` into `Awake` or the constructor, and the matching `Unregister` call into `OnDestroy` or `Dispose`.

## Design decisions

- **Plain C# listeners must implement `IDisposable`.** A finalizer can't unregister: the static delegate keeps the listener reachable, so the GC never collects it and the finalizer never runs.
- **Each tool does what it is good at:** Roslyn can't change existing methods, and IL weaving is a poor way to generate a public API.
- **No reflection at runtime.** The delegate types are built in IL from the method signature.
- **Field names include the full signature** (`_isEnemyDeadIntBool`), so overloaded signals never collide.
- **Exception tables stay valid.** If the injection point starts a `try` block, the handler's `TryStart` is moved with it.

## Files

| File | What it shows |
|------|---------------|
| `SignalsSourceView.cs` | Code generation: what the Roslyn generator produces |
| `SignalsMemberGenerator.cs` | IL injection of subscribe and unsubscribe calls |

The full system also includes syntax and symbol analysis, diagnostics (warning SIG002), and lifecycle-method creation (`Awake`/`OnDestroy`, constructor/`Dispose`). Source available on request.
