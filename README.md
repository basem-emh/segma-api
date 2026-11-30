# segma-api

ASP.NET Core (.NET 10) API for SEGMA — Level 0: waitlist with double opt-in, consent records and admin export.
Modular monolith + Clean Architecture, following the team's engineering standards. See `docs/PROJECT_PROFILE.md` and `docs/adr/`.

## Run locally (≈10 minutes)

```bash
docker compose up -d                        # SQL Server :1433 + Mailpit (emails) http://localhost:8025
dotnet tool install -g dotnet-ef            # once
dotnet restore Segma.slnx

# First time only — create the migrations (one set per module), review them, then apply:
dotnet ef migrations add Initial -p src/Modules/Directory/Segma.Modules.Directory  -s src/Segma.Api -c DirectoryDbContext  -o Infrastructure/Migrations
dotnet ef migrations add Initial -p src/Modules/Engagement/Segma.Modules.Engagement -s src/Segma.Api -c EngagementDbContext -o Infrastructure/Migrations
dotnet ef migrations add Initial -p src/Segma.Api -s src/Segma.Api -c AdminDbContext -o Identity/Migrations
dotnet ef database update -p src/Modules/Directory/Segma.Modules.Directory  -s src/Segma.Api -c DirectoryDbContext
dotnet ef database update -p src/Modules/Engagement/Segma.Modules.Engagement -s src/Segma.Api -c EngagementDbContext
dotnet ef database update -p src/Segma.Api -s src/Segma.Api -c AdminDbContext

# Dev admin password (never in appsettings)
dotnet user-secrets --project src/Segma.Api set "AdminSeed:InitialPassword" "<12+ chars>"

dotnet run --project src/Segma.Api          # http://localhost:5080 — API docs at /scalar
```

## Endpoints (v1)

| Method | Path | Auth | Purpose |
|---|---|---|---|
| POST | `/api/v1/waitlist` | public, 5/min/IP, Turnstile | Register interest → 202, sends confirmation email (outbox) |
| POST | `/api/v1/waitlist/confirm` | public | Double opt-in from the emailed link |
| GET | `/api/v1/admin/waitlist` | Admin + 2FA | Paged list, filter `type`, `status` |
| GET | `/api/v1/admin/waitlist/stats` | Admin + 2FA | Counts by type / confirmed — the investor metric |
| GET | `/api/v1/admin/waitlist/export.csv` | Admin + 2FA | Streaming CSV (Excel-safe UTF-8, formula-injection safe) |
| POST | `/api/v1/auth/login` (+ 2FA, refresh, manage) | — | Team login (`MapIdentityApi`, registration disabled) |
| GET | `/health/live`, `/health/ready` | public | Health checks |

## Configuration

| Key | Notes |
|---|---|
| `ConnectionStrings:Segma` | App DB user with least privileges; a separate user runs migrations |
| `Engagement:WebBaseUrl` | segma-web URL used in confirmation links |
| `Email:Provider` | `Smtp` (required in Production) or `Log` |
| `Email:Host/Port/Username/Password/UseStartTls` | SMTP — secrets via env vars / Key Vault |
| `Turnstile:SecretKey` | Required in Production (startup fails without it) |
| `Cors:AllowedOrigins` | segma-web origins |
| `ForwardedHeaders:KnownProxies` | Reverse proxy IPs — needed for correct per-IP rate limits |
| `AdminSeed:Email`, `AdminSeed:InitialPassword` | First SuperAdmin, created once |
| `RateLimits:WaitlistJoinPerMinute` | Default 5 |

## Tests

```bash
dotnet test Segma.slnx    # unit + architecture + integration (integration needs Docker: Testcontainers SQL Server)
```

## Production deploy notes
- Apply migrations with a reviewed SQL script or migration bundle (`dotnet ef migrations bundle`), never `Database.Migrate()` at startup.
- Backups scheduled + one real restore test before launch (standards §6).
