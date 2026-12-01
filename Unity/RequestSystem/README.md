# Request System

A queue of gameplay actions, each with an entry condition, a time limit and a progress-driven execution phase. The example is the 2D character controller (CharControl2D), whose jump, dash, roll and fall states are all built on this system.

## The problem

Action games need to decide things like these on every frame:
- jump was pressed 80 ms *before* landing: should it happen? (**input buffering**)
- a dash lasts 0.2 s, takes its speed from a curve and can be interrupted. Where does that state live?
- "jump, then fall" is a sequence, and each step has its own condition.

Without a shared mechanism this becomes `bool` flags and timers scattered through `Update`.

## The approach

Every action goes through two phases:
1. **Request:** waits until `EntryCondition` is true, but no longer than `RequestingTime`. That is the input buffer. Then it calls `Success` or `Failed`.
2. **Event:** runs for `CallbacksTime` or `Until`, calling `Tick(progress)` / `TickFixed(progress)` with progress from 0 to 1, and finally `End`.

```csharp
_dash = RequestBuilder.
    WithCondition(() => _model.CanDash).
    WithRequestTime(() => Data.Dash.InputBuffer).
    WithSuccess(() => { ProcessDashCooldown(); PrepareDash(); }).
    WithTickTime(() => Data.Dash.Duration).
    WithFixedTick(Dash).
    WithEnd(StopDash).
    Build();

internal void RequestJump() => _request.AsSequence(_jump, _flying);
```

## Design decisions

- **Behavior is data.** Each character state is one builder expression, and the controller has no state machine of its own.
- **Values are read lazily** (`Func<float>`), so tuning in the Inspector at runtime takes effect immediately.
- **Requests that are ready run together.** Queued requests whose condition is already true run in the same frame, so a sequence doesn't lose a frame between steps.
- **Starting a new request interrupts the current one** (`Interrupt` is called and the queue is cleared), which gives predictable priority.
- **The "no active action" state is an event** (`OnEmptyTick`), and locomotion lives there.

## Files

| File | What it shows |
|------|---------------|
| `RequestSystem.cs` | The queue and both phases: `TickRequests`, `TickEvent` |
| `RequestData.cs` | Action description: callbacks and conditions |
| `Example/CharController.cs` | Character states built on requests (`InitializeStates`) |
