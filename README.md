# Code Samples

**Tobiasz Mazurek**: Unity / C# developer. I build game systems, compile-time tooling for Unity (Roslyn, IL weaving) and .NET backends.

[Portfolio](https://tobiaszmazurek.com) · [CV](https://tobiaszmazurek.com/CV_Tobiasz_Mazurek_ENG.pdf) · [tobiasz7182@gmail.com](mailto:tobiasz7182@gmail.com) · Shipped on Steam: [Nerd Simulator](https://store.steampowered.com/app/3128220/Nerd_Simulator/), [Mr Toilet](https://store.steampowered.com/app/3930150/Mr_Toilet/)

Each sample is a short excerpt (1–3 files) of real project code: the core of the solution, readable in a few minutes. Its README describes **the problem, the approach and the design decisions**.

## Highlights

- **[SimplySignals](Tools/SimplySignals):** an event bus with no subscription code. A Roslyn generator writes the API and an IL weaver (Mono.Cecil) injects subscribe and unsubscribe calls into `Awake`/`OnDestroy`.
- **[Networked Game Start](Unity/NetworkedGameStart):** clock sync with the host and a countdown that ends at the same moment on every client, whatever the latency.
- **[Project Management App](.NET/ProjectManagementApp):** a rich domain model and correct handling of time zones and daylight saving time, with tests.

## All samples

### Tools: compile-time and editor tooling for Unity
| Sample | Problem → solution |
|--------|--------------------|
| [SimplySignals](Tools/SimplySignals) | Events without boilerplate → Roslyn source generator + IL weaving |
| [HermesArch](Tools/HermesArch) | Dependencies hidden in MonoBehaviours → DI woven into IL at compile time |
| [QuickLoad](Tools/QuickLoad) | Play from any scene, including Multiplayer Play Mode processes → session state in a file shared between processes |
| [ConfigInjector](Tools/ConfigInjector) | Configs in static systems → automatic injection into `static readonly` fields, keyed by type |

### Unity: gameplay and networking
| Sample | Problem → solution |
|--------|--------------------|
| [Networked Game Start](Unity/NetworkedGameStart) | Countdown offset by ping → clock sync + broadcasting a target server time |
| [Request System](Unity/RequestSystem) | Input buffering and action states scattered across flags in `Update` → a declarative request queue (fluent builder) used in a 2D controller |
| [Platformer Controller](Unity/PlatformerController) | A monolithic controller tuned with "magic numbers" → MVC + physics derived from jump height and time to apex |
| [Steam Lobby](Unity/SteamLobby) | A low-level callback API → a service with events, lobby data as shared state |

### .NET: backend
| Sample | Problem → solution |
|--------|--------------------|
| [Project Management App](.NET/ProjectManagementApp) | Business rules and time → domain model, `TimeProvider`, local time zone + DST |

---

**Tech in these samples:** C# · Unity 6 · Roslyn · Mono.Cecil · PurrNet · Steamworks.NET · ASP.NET Core (.NET 10) · xUnit

> These are excerpts that show architecture and code quality. They won't compile outside their original projects.
