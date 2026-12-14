# Hop — URL Shortener
 
Hop turns long URLs into short links, redirects them quickly, and records click analytics.
It is built with **.NET 9 + .NET Aspire** on the backend and **Angular 18** on the frontend.
 
> Status: **initial setup (P0)**. See the [Roadmap](#roadmap) for what's done and what's next.
 
---
 
## Architecture
 
```
Angular SPA ──REST + JWT──► Hop.Api ─────────────► PostgreSQL
                                │                      ▲
Browser GET /{code} ──► Hop.Redirect ──cache-aside──► Redis
                                │
                          ClickEvent (MassTransit)
                                ▼
                           RabbitMQ ──► Hop.AnalyticsWorker ──► ClickEvents store
```
 
- **Redirects** run in their own Minimal API service so they can scale on their own. Redis serves most lookups, so they rarely reach the database.
- **Click analytics** never block a redirect. Events are published fire-and-forget and the worker inserts them in batches.
- **Short codes** are made by encoding unique IDs as Base62 with Sqids, so they never collide. Each instance reserves a range of IDs from Redis at a time (`INCRBY 1000`).
- **Redirects return 302, not 301**, because browsers cache a 301 and those repeat clicks would never be counted.
 
## Solution layout
 
| Project | Responsibility | References |
|---|---|---|
| `Hop.Domain` | Entities (`Link`, `ClickEvent`), value objects (`ShortCode`, `LongUrl`), domain rules. No dependencies. | — |
| `Hop.Application` | CQRS commands/queries (MediatR), FluentValidation, ports (`ILinkRepository`, `ICodeGenerator`, `ILinkResolver`) | Domain |
| `Hop.Infrastructure` | EF Core (`HopDbContext`), Redis cache + ID allocator, MassTransit publisher | Application |
| `Hop.Api` | `/api/links`, auth, stats, QR codes | Infrastructure, ServiceDefaults |
| `Hop.Redirect` | `GET /{code}` → 302 | Infrastructure, ServiceDefaults |
| `Hop.AnalyticsWorker` | Consumes `ClickEvent`, enriches (GeoIP, UA), batch-inserts | Infrastructure, ServiceDefaults |
| `Hop.ServiceDefaults` | OpenTelemetry, health checks, HTTP resilience, service discovery | — |
| `Hop.AppHost` | .NET Aspire orchestration: Postgres, Redis, RabbitMQ + the three hosts | all hosts |