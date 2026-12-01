# Project Management App

A REST API for team task management (ASP.NET Core, .NET 10, EF Core + PostgreSQL, JWT, xUnit), with a layered Domain / Application / Infrastructure / Api architecture.

## The problem

CRUD on tasks is easy. The real difficulty is in:
- **business rules:** what you can do with a task in a given state, without leaking those rules into controllers,
- **time:** "weekly stats" and "a due date no earlier than the creation day" depend on the *team's* time zone, and a week can cross a **daylight-saving change**.

## The approach

**A rich domain model.** `TaskItem` guards its own state, and each transition is a method that throws a named domain error:

```
Todo ──Start──▶ InProgress ──Complete──▶ Done ──Reopen──▶ Todo
```

**One place that maps errors to HTTP.** `DomainExceptionHandler` turns domain exceptions into 404/409/422/401 `ProblemDetails`, so controllers stay one-liners.

**Time as a dependency.** `WeeklyStatsService` takes the time from `TimeProvider`, works out Monday at local midnight and converts it to UTC for the query. The tests cover a week that crosses the DST change (+02:00 → +01:00).

## Files

| File | What it shows |
|------|---------------|
| `TaskItem.cs` | Domain model and its invariants |
| `WeeklyStatsService.cs` | Statistics aware of time zones and DST |
| `DomainExceptionHandler.cs` | Domain exception → ProblemDetails |
| `WeeklyStatsServiceTests.cs` | Deterministic tests, including DST |

The full project also includes PBKDF2 password hashing (210k iterations, constant-time comparison), JWT, EF repositories with escaped `ILIKE`, and a React + TypeScript frontend.
