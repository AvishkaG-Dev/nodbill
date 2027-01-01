---
name: nb-api
description: Implement .NET 10 use cases, EF Core persistence and background delivery.
---

# nb-api

1. Follow existing project references. Keep HTTP and Microsoft.Identity.Web setup in Api, public DTOs in Contracts, use cases in Application, invariants in Domain and EF Core, Blob and Resend adapters in Infrastructure.

2. Resolve the actor and current project rights. Calculate money server-side using decimals and explicit currency. Guard state transitions with concurrency checks and database uniqueness. Commit decisions, numbering, date impact, history and outbox atomically. Run PDF and mail delivery after commit with retry-safe identifiers.

3. Review migrations against disposable PostgreSQL. Provide changed paths, rollback limits and tests for success, denial and repeated requests.
