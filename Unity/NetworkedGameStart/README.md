# Networked Game Start

The start of an online co-op match (PurrNet): the server waits for every player, then a countdown finishes **at the same moment on every client**, whatever its latency.

## The problem

The obvious approach is for the server to send "start a 4-second countdown". Each client then starts when the packet arrives, so a client with 150 ms of ping finishes 150 ms after the host.

## The approach

**1. Clock synchronization.** One RPC round trip, the same idea as NTP:

```csharp
double roundTrip = now - clientSentAt;
_offset = (hostTime + roundTrip / 2) - now;
```

**2. Send a moment in time, not a duration.** The server sends the server time at which the countdown should end, and each client works out its remaining time from its own synced clock:

```csharp
void StartCountdown() => PlayCountdownRpc(_clock.GetServerNow() + _startUI.CountdownDuration);

[ObserversRpc(runLocally: true)]
void PlayCountdownRpc(double targetServerTime) =>
    _startUI.PlayCountdown((float)(targetServerTime - _clock.GetServerNow()));
```

**3. Waiting for every player.** `GameStartZone` listens to PurrNet's `ScenePlayersModule`, and when everyone is in the scene it unsubscribes and raises `AllPlayersReady`.

## Files

| File | What it shows |
|------|---------------|
| `GameStartClock.cs` | Offset from the host clock |
| `LevelGameInstaller.cs` | Connecting the parts, sending the target time |
| `GameStartZone.cs` | Server-side readiness detection |
