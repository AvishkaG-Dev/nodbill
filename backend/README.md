# Nodbill backend

| Project | Holds |
| --- | --- |
| `Nodbill.Domain` | Records and their rules. No packages |
| `Nodbill.Application` | Use cases and access checks. Uses EF Core queries through `INodbillDb` |
| `Nodbill.Infrastructure` | PostgreSQL, migrations, sending invitations |
| `Nodbill.Contracts` | Request and response shapes |
| `Nodbill.Api` | Endpoints, Entra token checks, error answers |
| `tests/Nodbill.TestHost` | The real API with test people instead of Entra. Never deploy it |

## Access, checked twice

1. `OrganizationAuthorizer` reads the membership on every request, and `ProjectAuthorizer.VisibleProjects()` is the only project query use cases start from.
2. PostgreSQL row-level security repeats the same rules. The API signs in as `nodbill_app`, which cannot switch them off. Only migrations and commands use `nodbill_owner`.

## Database

`scripts/db.ps1 start` runs a local PostgreSQL on port 5433. To use your own server instead, open `scripts/db-init.sql`, choose your own passwords, and run it once as `postgres`.

Store the connections with user secrets, which live outside this folder. Run these from `backend`, with your own values:

```powershell
dotnet user-secrets set "ConnectionStrings:App" "Host=127.0.0.1;Port=5433;Database=nodbill_db;Username=nodbill_app;Password=YOUR_APP_PASSWORD" --project src/Nodbill.Api
dotnet user-secrets set "ConnectionStrings:Owner" "Host=127.0.0.1;Port=5433;Database=nodbill_db;Username=nodbill_owner;Password=YOUR_OWNER_PASSWORD" --project src/Nodbill.Api
```

A deployed API gets only `ConnectionStrings__App`, as an environment setting.

## Commands

```powershell
dotnet run --project src/Nodbill.Api -- migrate
dotnet run --project src/Nodbill.Api -- create-agency "My Agency" owner@example.com   # Prints the owner's invitation link
```

In development, invitation emails are saved in `.local/mail`, which Git ignores. Outside development, invitations are refused until email is added in Step 3.

Health: `/health/live` and `/health/ready`.
