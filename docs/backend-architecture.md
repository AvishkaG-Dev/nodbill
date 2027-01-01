# Nodbill backend | Clean Architecture

**Release plan v3 · .NET 10 · Modular monolith**

One ASP.NET Core host serves the product. Five production projects enforce the dependency boundaries. Use feature folders for business capabilities. House the React application alongside backend in the repository root.

## Getting started

Extract the ZIP at the repository root. It contains the backend directory. Run these commands from that directory with a .NET 10 SDK and NuGet access.

```sh
dotnet restore Nodbill.slnx
dotnet build Nodbill.slnx --no-restore
dotnet test tests/Nodbill.ArchitectureTests --no-build
dotnet run --project src/Nodbill.Api -- --urls http://localhost:5080
```

GET http://localhost:5080/health/live returns a process health response. This starter contains project references, a minimal host, folder placeholders and a project dependency test. The following business files are implementation guidance. No database, sign-in flow, protected business endpoint or external integration has been implemented. The unit and integration test projects start empty.

## Project reference rules

| Project | Direct project references | Owns |
|---|---|---|
| Nodbill.Domain | None | Entities, value objects, invariants and domain events |
| Nodbill.Application | Domain | Use cases, validation, business permissions and ports |
| Nodbill.Infrastructure | Application, Domain | Persistence, integrations and job processing |
| Nodbill.Contracts | None | Versioned HTTP request and response shapes |
| Nodbill.Api | Application, Contracts, Infrastructure | Controllers, token validation, middleware and dependency registration |

Api references Infrastructure at startup to register implementations. Controllers inherit `NodbillController`, call application services through their interfaces and contain no rules. `Controllers/Mapping.cs` holds all conversion between contracts and service types. `OrganizationAccessFilter` runs for every controller and checks membership whenever the address has `{orgId}`, so controllers configure nothing. Map transport types to application inputs explicitly. Keep HTTP, EF Core, Azure and Entra SDK types out of Domain. Each feature folder in Application has an interface, its service and its models, such as `ICustomerService`, `CustomerService` and `CustomerModels` (decided by the owner, 1 January 2027; this replaces one handler per use case). Register each pair in `Application/DependencyInjection.cs`. Add a mediator only when needed. Services read the person, organization and role from `IUserContext`, and never filter by organization themselves: the global filter in `NodbillDbContext` does it, and PostgreSQL row-level security repeats it.

## Folder map

What exists today. Add a folder when its first file arrives, and keep the same shape.

```text
backend/
    Nodbill.slnx
    README.md
    src/
        Nodbill.Api/
            Authentication/    Entra token checks, current person
            Authorization/     Access policy, organization access filter
            Controllers/       NodbillController (base), one controller per resource, Mapping
            ErrorHandling/     Service errors to HTTP answers, global exception handler
            Middleware/        Private responses, rate limits, user context
            Swagger/           Development only
            NodbillApi.cs      Registration, health checks
            Program.cs         Startup and the order of the middleware
        Nodbill.Application/
            Abstractions/      Identity, Messaging, Persistence, Storage
            Authorization/     Who may open what
            Common/            Result, AuditLog
            Features/          Customers, Invitations, Organizations, People, Projects, Quotes, Requests, Users
            DependencyInjection.cs
        Nodbill.Contracts/     Common, Customers, Organizations, Projects, Quotes, Requests, Users
        Nodbill.Domain/        Common, Customers, Organizations, Projects, Quotes, Requests, Users
        Nodbill.Infrastructure/
            Messaging/
            Persistence/       Configurations, Migrations
            Storage/           Private files
    tests/
        Nodbill.ArchitectureTests/
        Nodbill.IntegrationTests/
        Nodbill.TestHost/      The real API with test people. Never deploy it
        Nodbill.UnitTests/
```

## Where the first files go

Paths are relative to the named project under src. The names below describe future files.

| Project | Suggested path | Responsibility |
|---|---|---|
| Api | Authentication/EntraAuthentication.cs | Register Microsoft.Identity.Web and validate API access tokens |
| Api | Authentication/CurrentActor.cs | Adapt verified claims to the application identity interface |
| Application | Abstractions/Identity/ICurrentActor.cs | Expose identity without HttpContext |
| Application | Features/Users/UserService.cs | Resolve internal profile and authorized organizations |
| Domain | Users/ExternalIdentity.cs | Associate a unique directory tenant and object ID pair with a user |
| Domain | Organizations/Membership.cs | Represent the user’s role in one studio |
| Domain | Projects/ProjectAccess.cs | Represent assigned project and decision authority |
| Application | Authorization/ProjectAuthorizer.cs | Check active membership, role, client relationship and assignment |
| Infrastructure | Persistence/NodbillDbContext.cs | Configure one EF Core context and PostgreSQL transaction boundary |
| Infrastructure | Persistence/Configurations/QuoteConfiguration.cs | Map tables, money precision, foreign keys and unique indexes |
| Infrastructure | Storage/AzureBlob/BlobDocumentStore.cs | Use Azurite locally and private Blob storage when deployed |
| Infrastructure | Messaging/Resend/ResendEmailSender.cs | Deliver application mail with environment-specific restrictions |

## Trace one feature through the layers

**POST /api/v1/orgs/{orgId}/quotes/{quoteId}/decision**

1. **Contracts/Approvals/DecideQuoteRequest.cs** contains decision, quote revision and optional comment. Never accept the actor, rate or total from the client.
2. **Api/Controllers/QuoteDecisionsController.cs** requires a valid access token and delegated scope. Map the route, body, concurrency version and idempotency key to an application command.
3. **Application/Features/Approvals/** contains IApprovalService.cs, ApprovalService.cs and ApprovalModels.cs. `DecideQuoteAsync` must recheck organization and project approval rights, load the current quote and coordinate the transaction.
4. **Domain/Quotes/Quote.cs** enforces current-version and single-decision rules. **Domain/Approvals/Approval.cs** retains the accepted price, scope, actor and time. A decline preserves history and consumes no CR number.
5. **Infrastructure/Persistence/** implements the application transaction and persistence interfaces. Allocate project numbering atomically. Commit the decision, one schedule adjustment, audit entry, idempotent result and outbox records together.
6. **Infrastructure/BackgroundJobs/** renders the receipt after commit, stores it and sends notifications. Retry failures independently. A sleeping demo host needs a scheduled trigger before live use.
7. **Contracts/Approvals/DecideQuoteResponse.cs** reports the decision, CR number when approved and receipt status. Receipt processing can remain pending after a successful approval.

## Access and storage boundaries

- React uses MSAL and authorization code with PKCE. Entra External ID owns sign-in and password recovery. Nodbill owns invitations, profiles, memberships and permissions.
- Distinguish the Entra directory tenant from the selected Nodbill agency. A validated identity alone grants no project access. GET /api/v1/me lists permitted organizations.
- Scope lists, downloads, background tasks, aggregates and writes by organization. Validate project membership and team-only visibility. Enforce tenant-aware relationships in PostgreSQL. Check current access even for an idempotent retry.
- Store production credentials outside Git. Use local user secrets or environment configuration. Allow mock identities only in isolated tests.
- WorkItems holds contracted tasks. ChangeRequests covers extra work. Keep completion, invoicing and payment separate. Reporting projects read models without changing records.

## Build order and testing

1. Implement GetMe, invitation acceptance and project access. Test that a revoked member cannot retrieve a project with a previously valid session.
2. Add customer, project, request and quote creation. Unit-test six hours at USD 40, producing USD 240.
3. Add approval and the outbox. Integration-test simultaneous decisions against PostgreSQL and assert one CR number, one deadline adjustment and one receipt job.
4. Add manual hours, completion and external invoice references. Verify completed unbilled value moves from USD 0 to USD 240 and returns to zero after invoice recording.
5. Add reports as queries. Introduce AI, subscriptions and richer invoicing only when their use cases are scheduled.

The supplied architecture test checks direct production project references. Add namespace and package rules as implementation grows.
