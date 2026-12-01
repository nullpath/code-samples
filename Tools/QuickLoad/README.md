# QuickLoad

A Unity editor tool: press Play from **any scene** and the game still starts through its Init Scene. When Play Mode ends, the editor returns to the scenes you were working on. It works with **Multiplayer Play Mode** (MPPM).

Full source: [github.com/nullpath/quick-load](https://github.com/nullpath/quick-load)

## The problem

The session state, meaning which scenes to return to, has to survive three things:
- entering Play Mode reloads the domain, so static fields are lost,
- in MPPM every virtual player is a **separate OS process**,
- keeping the session in a ScriptableObject would dirty the project in Git.

## The approach

The session is stored in a file in the system temp directory (`RuntimeState.cs`). That survives the domain reload, every MPPM process can read it, and the project doesn't change.

`QuickLoadLifecycle.cs` handles the flow:
1. Save the open scenes and write their paths to the session file.
2. Open the Init Scene and enter Play Mode.
3. After entering Play Mode, load the saved scenes. An MPPM clone loads the Init Scene itself first.
4. After returning to Edit Mode, reopen the scenes in the editor and delete the session.

`QuickLoadSceneResolver.cs` chooses the path: a plain scene load, or a pluggable `INetworkLoader`. In that case the MPPM player tags (`Host`/`Client`) decide the role.

## Design decisions

- **A file instead of memory or an asset**, because state has to be shared between processes and must not change the project.
- **The tool doesn't depend on a networking library.** The network implementation (for example PurrNet) sits behind an interface.

## Files

| File | What it shows |
|------|---------------|
| `RuntimeState.cs` | Session state shared between processes |
| `QuickLoadLifecycle.cs` | Play Mode lifecycle |
| `QuickLoadSceneResolver.cs` | Plain or network path, host/client role |
