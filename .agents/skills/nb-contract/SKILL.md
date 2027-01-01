---
name: nb-contract
description: Agree API and UI behavior before changing a shared interface.
---

# nb-contract

1. Inspect the existing OpenAPI definition and DTO conventions. Record the organization-scoped route, method, access matrix, sample request, response, validation errors, date and money formats. Separate customer and staff projections.

2. Define concurrency and retry semantics, cache keys to refresh, persistence changes and audit events. Map each response to a UI state. Label proposed contracts until implemented. Reconcile generated clients and integration fixtures when the contract changes.
