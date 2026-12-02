# Platformer Controller

A Rigidbody-based character controller from a co-op arcade game: Model / View / Controller, with physics calculated from parameters designers think in.

## The problem

A good-feeling jump needs coyote time, a jump buffer, variable height and faster falling. In one MonoBehaviour that becomes hundreds of lines of mixed state, physics and input. Designers also end up tuning "gravity = -47", which doesn't map to anything they can picture.

## The approach

**Designer-facing parameters.** Designers set jump height and time to apex, and the physics is calculated from those:

```csharp
GravityStrength => -(2 * JumpHeight) / (JumpTimeToApex * JumpTimeToApex);   // g = -2h / t²
JumpForce       => Mathf.Sqrt(2 * JumpHeight * Mathf.Abs(GravityStrength));  // v = √(2h|g|)
```

**Each class has one job:**
- `PlayerModel`: state and rules (coyote timer, jump buffer, jump cut, choosing the gravity scale). It is a plain C# class, so it is easy to test.
- `PlayerController`: per-frame logic that connects the model to the view, which is the only class touching the Rigidbody.

## Design decisions

- **Rules are separate from physics:** the model decides, the view executes.
- **Variable height comes from a gravity change** inside an apex window (`JumpMinCutPercent`…`JumpMaxCutPercent`), not from cutting velocity, so the jump arc stays smooth.
- In the full project, input arrives through [SimplySignals](../../Tools/SimplySignals) and the config is injected by [ConfigInjector](../../Tools/ConfigInjector).

## Files

| File | What it shows |
|------|---------------|
| `PlayerConfig.cs` | Parameters and the physics math |
| `PlayerModel.cs` | State and rules |
| `PlayerController.cs` | Applying the rules each frame |
