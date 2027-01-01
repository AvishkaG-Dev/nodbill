# Nodbill backend

| Project | Holds |
| --- | --- |
| `Nodbill.Domain` | Records and their rules. No packages |
| `Nodbill.Application` | Use cases and access checks. Uses EF Core queries through `INodbillDb` |
| `Nodbill.Infrastructure` | PostgreSQL, migrations, sending invitations |
| `Nodbill.Contracts` | Request and response shapes |
| `Nodbill.Api` | Controllers, Entra token checks, error answers |
| `tests/Nodbill.TestHost` | The real API with test people instead of Entra. Never deploy it |

## Access, checked twice

After sign-in, `UseUserContext` loads the person. Any service can then ask for `IUserContext`: the person, their open organization and their role.

1. Every query is limited to the open organization by a global filter in `NodbillDbContext`. Reading across organizations needs `IgnoreQueryFilters()`, used only for a person's own memberships and invitations. `OrganizationAuthorizer` reads the membership on every request, and `ProjectAuthorizer.VisibleProjects()` is the only project query services start from.
2. PostgreSQL row-level security repeats the same rules. The API signs in as `nodbill_app`, which cannot switch them off. Only migrations and commands use `nodbill_owner`.

## Database

`scripts/db.ps1 start` runs a local PostgreSQL on port 5433. To use your own server instead, run this once as `postgres`, with your own password:

```sql
CREATE ROLE nodbill_owner LOGIN CREATEDB PASSWORD 'YOUR_PASSWORD';
CREATE ROLE nodbill_app LOGIN NOBYPASSRLS PASSWORD 'YOUR_PASSWORD';
```

In development, the API creates the database and updates its tables each time it starts. Elsewhere it never does: run `migrate` first.

Put the connections in `src/Nodbill.Api/appsettings.Development.json`, which Git ignores. If the file is missing, create it with the same names as `appsettings.json`. Use port 5433 for the local PostgreSQL above, or your own server's port:

```json
"ConnectionStrings": {
  "App": "Host=127.0.0.1;Port=5432;Database=nodbill_db;Username=nodbill_app;Password=YOUR_PASSWORD",
  "Owner": "Host=127.0.0.1;Port=5432;Database=nodbill_db;Username=nodbill_owner;Password=YOUR_PASSWORD"
}
```

Never use `postgres` here. It skips row-level security. Never put a real password in `appsettings.json`, which Git keeps.

A deployed API gets only `ConnectionStrings__App`, as an environment setting.

## Commands

```powershell
dotnet run --project src/Nodbill.Api -- migrate
dotnet run --project src/Nodbill.Api -- create-organization "My Organization" owner@example.com   # Prints the owner's invitation link
```

Invitations are sent by email once `Email` is filled in. See `docs/email-setup.md`. Until then, development saves them in `.local/mail`, which Git ignores, and elsewhere they are refused.

API page, in development only: https://localhost:7080/swagger or http://localhost:5080/swagger. For HTTPS, run `dotnet dev-certs https --trust` once. To sign in there, see part 3 of `docs/entra-setup.md`.

Unexpected errors: `GlobalExceptionHandler` logs the full error and answers with a short message and a `traceId`. Search the log for that ID to find the error.

Health: `/health/live` and `/health/ready`.
