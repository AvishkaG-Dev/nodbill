---
name: nb-flow
description: Coordinate a new feature, resume work or report status across React and .NET.
---

# nb-flow

1. Find docs/features/<id>.md or copy TEMPLATE.md for new work. Status requests are read-only. Read the plan and changed files. Record the current stage and next action. For plan-only requests stop after scope and contract.

2. Select nb-plan and nb-contract for new behavior. Route implementation to nb-api and nb-web as applicable. Use nb-access for identity, private data and permissions, nb-history for durable business events and nb-performance for expensive paths. Finish with nb-test and nb-release.

3. Run each skill in this session unless delegation is explicitly requested and available. Pass the feature path, acceptance IDs, owned files, dependencies and expected evidence. Reconcile results with the actual diff. Reopen failed steps, rerun affected checks and leave blocked or unrun items visible.
