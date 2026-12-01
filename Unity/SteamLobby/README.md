# Steam Lobby

A Steamworks.NET lobby layer for a co-op game: creating lobbies, short join codes, Steam invites, lobby lists, and handing off to the PurrNet game transport.

## The problem

The Steamworks API is built on low-level callbacks (`LobbyCreated_t`, `LobbyEnter_t`, …). Used straight from the UI, it ties the game to Steam and spreads callback handling across many classes. There is also the question of how clients find out that the host has started the game.

## The approach

- **One service, plain C# events.** `SteamLobbyService` wraps the callbacks and exposes `OnLobbyEntered`, `OnGameStarted(hostId)`, `OnError` and others. The rest of the game never touches Steam.
- **Lobby data as shared state.** The host writes `code`, `host_id` and `started` into the lobby. Clients react to `LobbyDataUpdate_t` and connect when `started == "1"`, exactly once.
- **Codes you can read out loud.** Five characters with no easily confused ones (`0/O`, `1/I`). Joining is a filtered lobby search.

```csharp
const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
```

## Design decisions

- **The game sees only C# events**, and the transport is chosen in one place.
- **Safe with domain reload off.** `SubsystemRegistration` disposes the callbacks and clears the static events between Play Mode sessions.

## Where to look

`SteamLobbyService.cs`: `HandleLobbyCreated`, `HandleLobbyDataUpdate`, `TryNotifyGameStarted`.
