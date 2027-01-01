---
name: nb-release
description: Prepare a delivery review and deployment checklist for a verified change.
---

# nb-release

1. Inspect the final diff and acceptance evidence. Check frontend build, .NET build, tests, migration ordering, public configuration and secret handling. Verify the combined Azure Container Apps image serves deep links and returns JSON for unknown API paths when a test deployment is available.

2. Summarize user impact, changed paths, known risks, deployment order, rollback limits and monitoring of failed outbox jobs. Flag unresolved access, financial or data-loss issues as release blockers. Produce a draft handoff only unless publication is explicitly authorized.
